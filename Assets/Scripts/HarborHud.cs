using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public BuildTool HarborTool;
        public Vector3 HarborPoint;
        int portIndex;
        PlanningAction DrawHarbor(float x,float y)
        {
            var h=Operations.Harbor.Data;
            GUI.Label(new Rect(x+22,y+101,790,32),"Waterfront",darkNumber);
            GUI.Label(new Rect(x+22,y+136,790,24),"Build on the eastern shore. Leave a clear approach within 18 m of a sidewalk or footpath.",darkText);
            for (int i=0;i<3;i++)
            {
                var kind=(BuildTool)((int)BuildTool.FerryPier+i);
                if (ToolButton(new Rect(x+22+262*i,y+169,250,32),CityHarbor.Name(kind)+"   "+CityBudget.Money(CityBudget.UnitPrice(kind)),false))
                { HarborTool=kind; return PlanningAction.PlacePier; }
            }
            GUI.Label(new Rect(x+22,y+215,790,23),$"Ferry   ·   {h.ferry.phase}   ·   {h.boardings} boardings   ·   {h.completed} trips completed   ·   {CityBudget.Money(h.fares)} fares",darkText);
            GUI.Label(new Rect(x+22,y+243,790,23),$"Cargo ship   ·   {h.freighter.phase}   ·   {h.imports} crates bought   ·   {h.exports} crates exported",darkText);
            GUI.Label(new Rect(x+22,y+271,790,23),$"Cruise ship   ·   {h.liner.phase}   ·   {h.guests} tourists   ·   {CityBudget.Money((long)h.guests*CityHarbor.LandingFee+h.admissions)} landing fees and admissions",darkText);
            GUI.Label(new Rect(x+22,y+302,795,22),"Ferries need two stops. Cargo needs road access. Cruise guests pay $5 to land and can walk to attractions.",darkSmall);
            if (h.ports.Count==0) return PlanningAction.None;
            portIndex=Mathf.Clamp(portIndex,0,h.ports.Count-1);
            if (ToolButton(new Rect(x+22,y+339,48,31),"‹",false)) portIndex=(portIndex+h.ports.Count-1)%h.ports.Count;
            if (ToolButton(new Rect(x+76,y+339,48,31),"›",false)) portIndex=(portIndex+1)%h.ports.Count;
            var port=h.ports[portIndex];
            GUI.Label(new Rect(x+140,y+342,470,27),$"{portIndex+1}/{h.ports.Count}   {CityHarbor.Name(port.kind)}   ·   {(port.connected?"Connected":"Needs access")}",darkText);
            if (ToolButton(new Rect(x+640,y+339,164,31),"Locate pier",false)) { HarborPoint=port.Entrance; return PlanningAction.LocatePier; }
            if (port.kind==BuildTool.CargoPier)
            {
                if (ToolButton(new Rect(x+22,y+385,235,33),"Order: "+CityTrade.CargoNames[(int)port.order],false)) port.order=(Cargo)(((int)port.order+1)%4);
                GUI.Label(new Rect(x+269,y+389,540,25),$"{port.Stock(port.order)} ordered material   ·   {port.goods} goods   ·   {port.WaitingCargo} awaiting export",darkText);
            }
            return PlanningAction.None;
        }
    }
}
