using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    [Flags]
    internal enum LocalPolicy { None=0, Recycling=1, WaterMeters=2, AirFilters=4, SmokeAlarms=8, FreeFares=16, Insulation=32, HealthOutreach=64, HousingRelief=128 }

    internal sealed partial class CityDistricts
    {
        internal sealed class District
        {
            public string Name;
            public LocalPolicy Policies;
            public int Cells, Homes, JobsFilled, Properties, TotalValue, MonthlyCost;
            public readonly long[] Taxable=new long[3];
            public int ServedHomes, HappinessSum, Incidents, WaitingBins, PendingProjects;
            public District(string name) { Name=name; }
        }

        public const int Limit=8, CellSize=4;
        public static readonly int[] Colors={0x86c298,0x729fce,0xe5b865,0xba95ce,0xe08e70,0x62b5b4,0xc6c56f,0xcc8da2};
        public static readonly LocalPolicy[] Policies={LocalPolicy.Recycling,LocalPolicy.WaterMeters,LocalPolicy.AirFilters,LocalPolicy.SmokeAlarms,LocalPolicy.FreeFares,
            LocalPolicy.Insulation,LocalPolicy.HealthOutreach,LocalPolicy.HousingRelief};
        public static readonly string[] PolicyNames={"Recycling collection","Water meters","Industrial air filters","Home smoke alarms","Free transit","Home insulation","Clinic outreach","Housing tax relief"};
        public static readonly string[] Effects={"Half the garbage from zoned lots","Save one water and sewer unit on lots using 2+","Cut industrial emissions by 40%","Halve the fire risk in homes","Waive bus and rail fares for trips starting here",
            "Avoid extra residential power use in heat or cold","Reduce illness risk at home by 35%","Reduce the taxable value of homes by 20%"};
        // Charged per completed, eligible property each simulation month.
        public static int Rate(LocalPolicy policy) => policy switch {
            LocalPolicy.Recycling=>3, LocalPolicy.WaterMeters=>2, LocalPolicy.AirFilters=>12, LocalPolicy.SmokeAlarms=>2, LocalPolicy.Insulation=>4, LocalPolicy.HealthOutreach=>5, _=>0
        };
        readonly List<District> districts=new();
        readonly Dictionary<Vector2Int,int> cells=new();
        readonly Stack<Dictionary<Vector2Int,int>> history=new();
        Dictionary<Vector2Int,int> stroke;
        public IReadOnlyList<District> All=>districts;
        public IEnumerable<KeyValuePair<Vector2Int,int>> Cells=>cells;
        public int MonthlyCost { get; private set; }
        public bool CanUndo=>history.Count>0;
        public static Vector2Int Cell(Vector3 p)=>new(Mathf.FloorToInt(p.x/CellSize),Mathf.FloorToInt(p.z/CellSize));
        public static Vector3 Center(Vector2Int c)=>new((c.x+.5f)*CellSize,0,(c.y+.5f)*CellSize);
        public int At(Vector3 p)=>cells.TryGetValue(Cell(p),out int id) ? id : -1;
        public LocalPolicy AtPolicy(Vector3 p) { int id=At(p); return id<0 ? LocalPolicy.None : districts[id].Policies; }
        public int Create()
        {
            if (districts.Count==Limit) return -1;
            string[] names={"Old Town","Cedar Heights","Eastbank","Foundry Quarter","Harbor Point","Westfield","Northgate","Southbank"};
            districts.Add(new District(names[districts.Count]));
            return districts.Count-1;
        }
        public bool Rename(int id,string name)
        {
            name=(name??"").Trim();
            if (id<0 || id>=districts.Count || name.Length==0 || name.Length>25) return false;
            districts[id].Name=name;
            return true;
        }

        // Valid districts own whole survey cells. Keep the brush out of unowned parcels and water.
        public bool Paint(Vector3 point,int id,int brush,CityLand land)
        {
            if (id < -1 || id>=districts.Count) return false;
            var center=Cell(point);
            bool changed=false;
            for (int dx=-brush;dx<=brush;dx++)
            for (int dz=-brush;dz<=brush;dz++)
            {
                if (dx*dx+dz*dz>brush*brush) continue;
                var key=center+new Vector2Int(dx,dz);
                var p=Center(key);
                if (!land.Owns(p) || p.x>Waterfront.BankX(p.z)) continue;
                int old=cells.TryGetValue(key,out var existing)?existing:-1;
                if (old==id) continue;
                stroke??=new Dictionary<Vector2Int,int>();
                stroke.TryAdd(key,old);
                Set(key,id);
                changed=true;
            }
            return changed;
        }
        void Set(Vector2Int key,int id)
        {
            if (cells.TryGetValue(key,out int previous)) districts[previous].Cells--;
            if (id<0) cells.Remove(key);
            else { cells[key]=id; districts[id].Cells++; }
        }
        public void EndStroke() { if (stroke!=null) history.Push(stroke); stroke=null; }
        public bool Undo()
        {
            EndStroke();
            if (history.Count==0) return false;
            foreach (var change in history.Pop()) Set(change.Key,change.Value);
            return true;
        }
        public void Trim(CityLand land)
        {
            var expired=new List<Vector2Int>();
            foreach (var pair in cells) if (!land.Owns(Center(pair.Key))) expired.Add(pair.Key);
            foreach (var key in expired) Set(key,-1);
            // History may refer to parcels whose title was returned, even if currently erased.
            history.Clear(); stroke=null;
        }
        public void Assign(IReadOnlyList<BuildingLot> lots)
        {
            foreach (var lot in lots) lot.Policies=AtPolicy(lot.Center);
        }
        public void Summarize(IReadOnlyList<BuildingLot> lots)
        {
            MonthlyCost=0;
            foreach (var d in districts)
            {
                d.Homes=d.JobsFilled=d.Properties=d.TotalValue=d.MonthlyCost=0;
                d.ServedHomes=d.HappinessSum=d.Incidents=d.WaitingBins=d.PendingProjects=0;
                Array.Clear(d.Taxable,0,d.Taxable.Length);
            }
            foreach (var lot in lots)
            {
                int id=At(lot.Center); if (id<0) continue;
                var d=districts[id];
                if (!lot.Completed) { d.PendingProjects++; continue; }
                if (!CityBudget.IsZone(lot.Use)) continue;
                int homes=UrbanDensity.Homes(lot.Use);
                if (lot.Supply==Supply.All) d.ServedHomes+=homes;
                d.HappinessSum+=homes*lot.Happiness;
                d.WaitingBins+=lot.Trash;
                if (lot.Incident!=Incident.None) d.Incidents++;
                d.Taxable[CityBudget.Sector(lot.Use)]+=CityBudget.TaxableAssessment(lot);
                d.Properties++; d.TotalValue+=lot.Value.Assessed; d.JobsFilled+=lot.Employees;
                d.Homes+=UrbanDensity.Homes(lot.Use);
                foreach (var p in Policies)
                {
                    if ((d.Policies&p)==0) continue;
                    if (p==LocalPolicy.AirFilters && !CityTrade.IsIndustry(lot.Use)) continue;
                    if ((p==LocalPolicy.SmokeAlarms || p==LocalPolicy.Insulation || p==LocalPolicy.HealthOutreach) && homes==0) continue;
                    if (p==LocalPolicy.WaterMeters && CityServices.Units(lot.Use)<2) continue;
                    d.MonthlyCost+=Rate(p);
                }
            }
            foreach (var d in districts) MonthlyCost+=d.MonthlyCost;
        }
    }
}
