using System;
using UnityEngine;

namespace CityFoundry
{
    internal static class StreetDirectory
    {
        static readonly string[] names={"Adler","Alder","Aspen","Bay","Birch","Cedar","Cherry","Elm","Fern","Foundry","Harbor","Juniper","Linden","Maple","Mill","Oak","Orchard","Pine","River","Spruce","Sycamore","Willow"};
        static readonly string[] suffix={"Street","Way","Road","Lane","Avenue","Drive"};
        public static float Factor(int pace)=>pace<0?.66f:pace>0?1.22f:1f;
        static bool Before(Vector2Int a,Vector2Int b)=>a.x<b.x || (a.x==b.x && a.y<b.y);
        public static string Name(Road road)
        {
            if (!string.IsNullOrWhiteSpace(road.StreetName)) return road.StreetName;
            if (road.StarterGrant) return "Foundry Approach";
            var a=Before(road.Start,road.End)?road.Start:road.End; var b=a==road.Start?road.End:road.Start;
            int code=unchecked(a.x*73856093 ^ a.y*19349663 ^ b.x*83492791 ^ b.y*359) & int.MaxValue;
            return names[code%names.Length]+" "+suffix[(code/names.Length)%suffix.Length];
        }
        public static string Address(Road road,BuildingLot lot)
        {
            var start=RoadNetwork.World(Before(road.Start,road.End)?road.Start:road.End);
            var end=RoadNetwork.World(Before(road.Start,road.End)?road.End:road.Start);
            var direction=(end-start).normalized;
            int block=Mathf.Max(0,Mathf.RoundToInt(Vector3.Dot(lot.StreetAddress-start,direction)));
            int depth=Mathf.Max(0,Mathf.FloorToInt(Vector3.Distance(lot.Center,lot.StreetAddress)/LotZoning.CellSize));
            int side=Vector3.Dot(lot.Center-lot.StreetAddress,Vector3.Cross(Vector3.up,direction))<0 ? 1 : 0;
            return $"{100+block*10+2*depth+side} {Name(road)}";
        }
    }
    internal sealed partial class RoadNetwork
    {
        internal bool CycleStreet(int index,LotZoning zoning)
        {
            if ((uint)index>=segments.Count) return false;
            var road=segments[index];
            if (!road.Profile.Sidewalks) return false;
            replacements.Push((index,road));
            SetSegment(index,new Road(road.Start,road.End,road.Type,road.StarterGrant,road.StreetName,road.Pace,road.Trees,!road.Cycle),zoning);
            return true;
        }
        internal bool PlantStreet(int index,LotZoning zoning)
        {
            if ((uint)index>=segments.Count) return false;
            var road=segments[index];
            if (road.Trees || !road.Profile.Sidewalks || road.Length<12) return false;
            replacements.Push((index,road));
            SetSegment(index,new Road(road.Start,road.End,road.Type,road.StarterGrant,road.StreetName,road.Pace,true,road.Cycle),zoning);
            return true;
        }
        internal bool EditStreet(int index,string name,int pace,bool reverse,LotZoning zoning)
        {
            if ((uint)index>=segments.Count || pace< -1 || pace>1) return false;
            var before=segments[index]; if (reverse && !before.Profile.OneWay) return false;
            name=(name??"").Trim(); if (name.Length>28) name=name.Substring(0,28);
            if (name==StreetDirectory.Name(before)) name=before.StreetName;
            if (string.IsNullOrWhiteSpace(name)) name=null;
            if (!reverse && name==before.StreetName && pace==before.Pace) return false;
            replacements.Push((index,before));
            SetSegment(index,new Road(reverse?before.End:before.Start,reverse?before.Start:before.End,before.Type,before.StarterGrant,name,pace,before.Trees,before.Cycle),zoning);
            return true;
        }
    }
    internal sealed partial class CityBudget
    {
        internal static int CyclePrice(Road road)=>Mathf.CeilToInt(road.Length*(road.Cycle?1:5));
        internal bool CycleStreet(RoadNetwork roads,int index,LotZoning zoning)
        {
            if ((uint)index>=roads.Segments.Count) return false;
            return Purchase(BuildTool.StreetEdit,CyclePrice(roads.Segments[index]),0,()=>roads.CycleStreet(index,zoning));
        }
        internal static int PlantingPrice(Road road)=>Mathf.CeilToInt(road.Length*6);
        internal bool PlantStreet(RoadNetwork roads,int index,LotZoning zoning)
        {
            return (uint)index<roads.Segments.Count && Purchase(BuildTool.StreetEdit,PlantingPrice(roads.Segments[index]),()=>roads.PlantStreet(index,zoning));
        }
        internal bool EditStreet(RoadNetwork roads,int index,string name,int pace,bool reverse,LotZoning zoning)
        {
            if (!roads.EditStreet(index,name,pace,reverse,zoning)) return false;
            purchases.Push((BuildTool.StreetEdit,0,0,BuildTool.StreetEdit)); return true;
        }
    }
    internal sealed partial class RoadHud
    {
        public int StreetIndex {get;private set;}
        public string StreetName {get;private set;}
        public int StreetPace {get;private set;}
        public void SelectStreet(int index)
        {
            int count=Operations.Roads.Segments.Count;
            if (count==0) return;
            StreetIndex=(index%count+count)%count; var road=Operations.Roads.Segments[StreetIndex];
            StreetName=StreetDirectory.Name(road); StreetPace=road.Pace; PlanMessage="";
        }
        PlanningAction DrawStreet(float x,float y,TrafficSurvey survey)
        {
            var roads=Operations.Roads; if (roads.Segments.Count==0) return PlanningAction.None;
            if (StreetName==null || StreetIndex>=roads.Segments.Count) SelectStreet(0);
            var road=roads.Segments[StreetIndex]; var sample=survey[StreetIndex];
            float left=x+22;
            Caption(new Rect(left,y+101,395,32),"Street directory",darkNumber);
            if (ToolButton(new Rect(x+527,y+102,68,30),"Prev",false)) SelectStreet(StreetIndex-1);
            Caption(new Rect(x+606,y+109,121,23),$"{StreetIndex+1} / {roads.Segments.Count}",darkText);
            if (ToolButton(new Rect(x+734,y+102,71,30),"Next",false)) SelectStreet(StreetIndex+1);
            Caption(new Rect(left,y+153,780,25),$"{road.Profile.Name}    ·    {road.Length:0} m    ·    {sample.Vehicles} vehicles observed    ·    {sample.Flow}% flow",darkText);
            Caption(new Rect(left,y+195,160,24),"Street name",darkText);
            StreetName=InputField(new Rect(x+180,y+192,415,30),StreetName,28);
            Caption(new Rect(left,y+247,160,22),"Speed policy",darkText);
            for (int i=-1;i<=1;i++)
            {
                string title=i<0?"Calmed":i==0?"Standard":"Priority";
                int speed=Mathf.RoundToInt(3.6f*road.Profile.Speed*StreetDirectory.Factor(i));
                if (ToolButton(new Rect(x+180+(i+1)*160,y+240,155,31),$"{title}   {speed} km/h",StreetPace==i)) StreetPace=i;
            }
            if (ToolButton(new Rect(x+180,y+293,185,31),"Apply street settings",false)) return PlanningAction.UpdateStreet;
            if (road.Profile.OneWay && ToolButton(new Rect(x+376,y+293,222,31),"Reverse one-way direction",false)) return PlanningAction.ReverseStreet;
            int sites=0; foreach (var lot in Operations.Zoning.Marked) if (lot.FrontageRoad==StreetIndex) sites++;
            Caption(new Rect(left,y+344,780,26),PlanMessage.Length>0?PlanMessage:$"{sites} properties have addresses on this street. Drivers use posted speeds when choosing routes.",darkText);
            if (ToolButton(new Rect(left,y+386,220,33),"Locate on traffic map",false)) return PlanningAction.SeeStreet;
            if (ToolButton(new Rect(x+559,y+386,246,33),"Cycle network",road.Cycle)) return PlanningAction.BikeMap;
            if (road.Trees) Caption(new Rect(x+258,y+390,290,25),"Trees reduce traffic noise",darkText);
            else if (road.Profile.Sidewalks && road.Length>=12 &&
                ToolButton(new Rect(x+253,y+386,296,33),"Plant street trees   ·   "+CityBudget.Money(CityBudget.PlantingPrice(road)),false)) return PlanningAction.PlantStreet;
            return PlanningAction.None;
        }
    }
}
