using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public BuildingLot ReserveSite;
        public ReserveMode ReservePolicy;
        int reserveIndex;
        PlanningAction DrawReserves(float x,float y)
        {
            float left=x+21; var utility=Operations.Zoning.Utilities;
            GUI.Label(new Rect(left,y+101,560,33),"Utility reserves",darkNumber);
            if (ToolButton(new Rect(x+418,y+101,190,29),"Water quality map",false)) return PlanningAction.WaterMap;
            if (ToolButton(new Rect(x+619,y+101,184,29),"Weather forecast",false)) return PlanningAction.Calendar;
            int power=0,powerMax=0,water=0,waterMax=0;
            foreach (var s in utility.Stores)
            {
                if (s.Use==BuildTool.Battery) { power+=s.Reserve; powerMax+=UtilityReserve.Capacity(s.Use); }
                else { water+=s.Reserve; waterMax+=UtilityReserve.Capacity(s.Use); }
            }
            void Gauge(float at,string label,int stored,int max,int color)
            {
                GUI.Label(new Rect(at,y+151,365,26),$"{label}    {stored:N0} / {max:N0}",darkText);
                Box(new Rect(at,y+184,366,9),Tint(0xd5d8cc));
                if (stored>0) Box(new Rect(at,y+184,366f*stored/max,9),Tint(color));
            }
            Gauge(left,"Battery reserves",power,powerMax,0x73a883); Gauge(x+434,"Water reserves",water,waterMax,0x719eaf);
            if (utility.Stores.Count==0)
            {
                GUI.Label(new Rect(left,y+235,780,60),"Build a battery station or a water tower in the utilities palette. Streets, power lines and pipes can connect storage to a service area.",darkText);
                GUI.Label(new Rect(left,y+318,781,45),"Surplus fills a reserve. When demand exceeds supply, the stored units keep that network running.",darkText);
                return PlanningAction.None;
            }
            reserveIndex=Mathf.Clamp(reserveIndex,0,utility.Stores.Count-1);
            if (ToolButton(new Rect(left,y+226,68,29),"Prev",false)) reserveIndex=(reserveIndex+utility.Stores.Count-1)%utility.Stores.Count;
            if (ToolButton(new Rect(x+341,y+226,68,29),"Next",false)) reserveIndex=(reserveIndex+1)%utility.Stores.Count;
            ReserveSite=utility.Stores[reserveIndex]; var site=ReserveSite;
            GUI.Label(new Rect(x+100,y+230,237,25),$"{UtilityReserve.Name(site.Use)}   {reserveIndex+1}/{utility.Stores.Count}",darkText);
            GUI.Label(new Rect(x+434,y+230,365,26),$"{UtilityReserve.Status(site)}    ·    {site.Reserve}/{UtilityReserve.Capacity(site.Use)}",darkText);
            var names=new[]{"Automatic","Charge only","Discharge only"};
            for (int i=0;i<3;i++)
                if (ToolButton(new Rect(left+i*187,y+287,181,30),names[i],(int)site.StorageMode==i))
                { ReservePolicy=(ReserveMode)i; return PlanningAction.ReservePolicy; }
            GUI.Label(new Rect(left,y+337,781,43),"Automatic uses surplus to charge and covers local shortfalls. Charge only holds stock for a later shortage.",darkText);
            if (ToolButton(new Rect(left,y+391,223,32),"Locate on map",false)) return PlanningAction.FindReserve;
            return PlanningAction.None;
        }
    }
}
