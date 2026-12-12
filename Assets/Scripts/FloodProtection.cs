using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    // The coastal shelf is measured from the same sampled bank used by intakes.
    // Drains catch local runoff. Walls block the surge for the whole stretch inland.
    internal sealed class FloodProtection
    {
        public const float DrainRadius=16,WallHalf=12;
        public const int DrainPrice=480,WallPrice=1250;
        [Serializable] public struct Defence
        {
            public Vector3 center;
            public bool wall;
            public int Cost=>wall?WallPrice:DrainPrice;
            public bool Covers(Vector3 p)=>wall ? Mathf.Abs(center.z-p.z)<=WallHalf :
                (center-p).sqrMagnitude<=DrainRadius*DrainRadius;
        }
        [Serializable] internal sealed class Record
        {
            public Defence[] works;
            public int lastBill,prevented;
        }
        public readonly List<Defence> Works=new();
        public int LastBill,Prevented;
        public int Revision {get;private set;}
        public Record Save()=>new() {works=Works.ToArray(),lastBill=LastBill,prevented=Prevented};
        public void Restore(Record saved)
        {
            if (saved==null) return;
            Works.Clear();
            if (saved.works!=null) Works.AddRange(saved.works);
            LastBill=saved.lastBill; Prevented=saved.prevented; Revision++;
        }
        public static float Reach(int month)=>CoastalWeather.At(month).Kind switch
            {WeatherKind.Storm=>27,WeatherKind.Showers=>7,_=>0};
        public static int Potential(Vector3 point,float reach)
        {
            if (reach<=0) return 0;
            float inland=Waterfront.BankX(point.z)-point.x;
            if (inland<0 || inland>=reach) return 0;
            return reach>10 && inland<11 ? 2 : 1;
        }
        public int Risk(Vector3 point,float reach)
        {
            int risk=Potential(point,reach);
            if (risk==0) return 0;
            foreach (var d in Works)
                if (d.Covers(point)) risk=d.wall?0:Mathf.Min(risk,Potential(point,reach)-1);
            return risk;
        }
        public static bool Exposed(BuildingLot lot)=>lot.Completed && CityBudget.IsZone(lot.Use);
        public static int Bill(int level)=>level==2?160:level==1?60:0;
        public int Estimate(IReadOnlyList<BuildingLot> lots,float reach,out int hit,out int avoided)
        {
            int total=0; hit=avoided=0;
            if (reach==0) return 0;
            foreach (var lot in lots)
            {
                if (!Exposed(lot)) continue;
                int risk=Risk(lot.Center,reach);
                if (risk>0) hit++;
                total+=Bill(risk);
                avoided+=Bill(Potential(lot.Center,reach))-Bill(risk);
            }
            return total;
        }
        public int Settle(IReadOnlyList<BuildingLot> lots,int month)
        {
            LastBill=Estimate(lots,Reach(month),out _,out int avoided);
            Prevented+=avoided;
            return LastBill;
        }
        public string Site(Vector3 point,bool wall,RoadNetwork roads,out Defence proposed)
        {
            proposed=new Defence {wall=wall};
            if (wall)
            {
                float z=Mathf.Round(point.z/24)*24;
                proposed.center=new Vector3(Waterfront.BankX(z),0,z);
                if (Mathf.Abs(point.x-Waterfront.BankX(point.z))>12) return "Choose the eastern shoreline to place a 24 m wall.";
                for (int k=-12;k<=12;k+=2)
                    if (!roads.Land.Owns(new Vector3(Mathf.Min(RoadNetwork.MaxX*4-1,Waterfront.BankX(z+k)-3),0,z+k)))
                        return "The full 24 m wall needs owned land.";
            }
            else
            {
                var site=CityBuses.Snap(roads,point);
                if (!site.HasValue) return "Choose a street with roadside zoning for a storm drain.";
                proposed.center=site.Value;
            }
            foreach (var d in Works)
                if (d.wall==wall && (d.center-proposed.center).sqrMagnitude<16) return "Already protected here. Leave 4 m between drains.";
            return null;
        }
        public bool Add(Defence proposed)
        {
            Works.Add(proposed); Revision++; return true;
        }
        public void Undo()
        {
            Works.RemoveAt(Works.Count-1); Revision++;
        }
    }
    internal sealed partial class CityBudget
    {
        public readonly FloodProtection Flood=new();
        public bool Protect(FloodProtection.Defence proposed)=>Purchase(BuildTool.FloodDefence,proposed.Cost,()=>Flood.Add(proposed));
    }
}
