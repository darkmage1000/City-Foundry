using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class CityQuality
    {
        readonly struct Source
        {
            readonly Vector3 a,b;
            readonly float strength,radius;
            public Source(Vector3 a,Vector3 b,float strength,float radius) { this.a=a; this.b=b; this.strength=strength; this.radius=radius; }
            public float At(Vector3 p)
            {
                Vector3 d=b-a; float len=d.sqrMagnitude;
                var nearest=len>0 ? a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/len) : a;
                float distance=(p-nearest).magnitude;
                return distance>=radius ? 0 : strength*(1-distance/radius);
            }
        }
        const int Bin=24;
        readonly Dictionary<Vector2Int,List<Source>> bins=new();
        RoadNetwork roads;
        TrafficSurvey traffic;
        internal CityEvents Events;
        public int Average {get;private set;}
        public int NoisyHomes {get;private set;}
        public int Households {get;private set;}
        public readonly int[] Levels=new int[3];
        public int Revision {get;private set;}
        public void Bind(RoadNetwork network,TrafficSurvey survey) { roads=network; traffic=survey; }
        static Vector2Int Key(Vector3 p)=>new(Mathf.FloorToInt(p.x/Bin),Mathf.FloorToInt(p.z/Bin));
        void Add(Vector3 a,Vector3 b,float strength,float radius)
        {
            var low=Key(Vector3.Min(a,b)-new Vector3(radius,0,radius));
            var high=Key(Vector3.Max(a,b)+new Vector3(radius,0,radius));
            var source=new Source(a,b,strength,radius);
            for (int x=low.x;x<=high.x;x++)
            for (int z=low.y;z<=high.y;z++)
            {
                var cell=new Vector2Int(x,z);
                if (!bins.TryGetValue(cell,out var group)) bins[cell]=group=new List<Source>();
                group.Add(source);
            }
        }
        public void Survey(IReadOnlyList<BuildingLot> lots)
        {
            foreach (var group in bins.Values) group.Clear();
            Average=NoisyHomes=Households=0;
            System.Array.Clear(Levels,0,Levels.Length);
            if (roads!=null)
            {
                for (int i=0;i<roads.Segments.Count;i++)
                {
                    var r=roads.Segments[i];
                    int baseline=r.Type switch {RoadType.Expressway=>52,RoadType.Arterial=>37,RoadType.Boulevard=>24,
                        RoadType.Collector=>18,RoadType.Gravel=>5,_=>10};
                    var count=traffic==null?0:traffic[i].Vehicles;
                    Add(RoadNetwork.World(r.Start),RoadNetwork.World(r.End),(baseline+Mathf.Min(20,count*3))*(r.Trees?.78f:1f),8+baseline*.42f);
                }
            }
            foreach (var lot in lots)
            {
                if (!lot.Completed) continue;
                int strength=lot.Use switch {
                    BuildTool.Airport=>90,BuildTool.Stadium=>62,BuildTool.LaunchPad=>58,BuildTool.Dock=>52,
                    BuildTool.Mine or BuildTool.OilField=>53,BuildTool.Industrial=>46,BuildTool.Power=>38,
                    BuildTool.Incinerator=>34,BuildTool.Logging=>32,BuildTool.WindTurbine=>25,
                    BuildTool.SportsCourt=>19,BuildTool.Plaza=>12,BuildTool.ShoppingCenter=>22,BuildTool.Commercial=>8,_=>0 };
                if (Events?.Live==true && Events.Venue==lot) strength+=32;
                if (strength>0) Add(lot.Center,lot.Center,strength,9+strength*.39f);
            }
            Revision++;
        }
        public int NoiseAt(Vector3 p)
        {
            if (!bins.TryGetValue(Key(p),out var sources)) return 0;
            float score=0; foreach (var s in sources) score+=s.At(p);
            return Mathf.Clamp(Mathf.RoundToInt(score),0,100);
        }
        public static int Bonus(int level)=>level>=3 ? 25 : level==2 ? 12 : 0;
        public void Evaluate(BuildingLot lot,int rate)
        {
            int services=((lot.Supply&Supply.Power)!=0?1:0)+((lot.Supply&Supply.Water)!=0?1:0)+((lot.Supply&Supply.Sewage)!=0?1:0);
            int cover=0;
            for (int bit=0;bit<4;bit++) if ((lot.Coverage&(1<<bit))!=0) cover++;
            int industry=CityTrade.IsIndustry(lot.Use)?0:lot.Pollution/4;
            lot.Happiness=Mathf.Clamp(45+services*11+lot.Value.ParkBonus/2+(lot.LeisureMonths>0?5:0)+(lot.Campus!=null?5:0)+cover*2
                -lot.FloodLevel*12-lot.WaterPollution/6-lot.Noise/(UrbanDensity.IsHome(lot.Use)?4:8)-industry-Mathf.Min(20,lot.Trash/2)
                -Mathf.Max(0,rate-10)*2-(lot.Incident!=Incident.None?22:0)-(lot.FreightIdle?12:0),0,100);
            int homes=UrbanDensity.Homes(lot.Use);
            Households+=homes; Average+=homes*lot.Happiness;
            if (lot.Noise>=45) NoisyHomes+=homes;
            Levels[Mathf.Clamp(lot.Level-1,0,2)]++;
        }
        public void Finish() { if (Households>0) Average=Mathf.RoundToInt((float)Average/Households); }

        public static bool Advance(IReadOnlyList<BuildingLot> lots)
        {
            bool upgraded=false;
            foreach (var lot in lots)
            {
                if (!lot.Completed || !CityBudget.IsZone(lot.Use) || lot.Level>=3) continue;
                int target=lot.Level==1 ? 65 : 80;
                bool occupied=!Offices.IsOffice(lot.Use) || lot.Employees>0;
                bool eligible=lot.Supply==Supply.All && lot.Incident==Incident.None && !lot.FreightIdle && occupied && lot.Happiness>=target;
                lot.GoodMonths=eligible ? lot.GoodMonths+1 : 0;
                if (lot.GoodMonths < (lot.Level==1 ? 3 : 5)) continue;
                lot.Level++; lot.GoodMonths=0; upgraded=true;
            }
            return upgraded;
        }
        public static Color Shade(int percent)=>percent<=50
            ? Color.Lerp(MapMesh.Tint(0xc15c4e),MapMesh.Tint(0xd8b267),percent/50f)
            : Color.Lerp(MapMesh.Tint(0xd8b267),MapMesh.Tint(0x5aaa80),(percent-50)/50f);
    }
}
