using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public ZoneBrush BrushMode;
        bool zoneBrushOpen;
        static Rect BrushPanel=>new(BusinessPalette.x,BusinessPalette.y-37,BusinessPalette.width,34);
        bool DrawZoneBrush()
        {
            var r=BrushPanel; Box(r,Ink);
            GUI.Label(new Rect(r.x+11,r.y+8,128,22),"Zoning brush",body);
            for (int i=0;i<3;i++)
            {
                var mode=(ZoneBrush)i;
                if (ToolButton(new Rect(r.x+142+i*163,r.y+4,157,26),i==0?"Paint lots":i==1?"Facing block":"Rectangle",BrushMode==mode))
                { BrushMode=mode; return true; }
            }
            return false;
        }
    }
    public sealed partial class RoadSandbox
    {
        readonly List<BuildingLot> batchSites=new();
        Vector3? zoneCorner,brushPoint;
        int brushAvailable=-1;
        long brushCash;
        void ResetZoneBrush() { zoneCorner=brushPoint=null; batchSites.Clear(); brushAvailable=-1; }
        string ZoneBrushPrompt()
        {
            if (hud.BrushMode==ZoneBrush.Rectangle && !zoneCorner.HasValue) return "Click the first corner of the zoning rectangle";
            if (batchSites.Count==0) return hud.BrushMode==ZoneBrush.Frontage?"Point at lots on one side of a street":"Choose the opposite corner around open lots";
            return batchSites.Count*CityBudget.UnitPrice(tool)>budget.Cash ? $"Insufficient funds for {batchSites.Count} lots" : $"Click to zone {batchSites.Count} lots   ·   Z undoes this order";
        }
        void UpdateZoneBrush(Vector3? point,bool click)
        {
            if (point.HasValue) point=new Vector3(Mathf.Round(point.Value.x*2)*.5f,0,Mathf.Round(point.Value.z*2)*.5f);
            if (point==brushPoint && !click && brushAvailable==zoning.Available.Count && budget.Cash==brushCash) return;
            brushPoint=point; brushAvailable=zoning.Available.Count; brushCash=budget.Cash;
            batchSites.Clear(); hoverLot=null;
            if (point.HasValue)
            {
                if (hud.BrushMode==ZoneBrush.Frontage) zoning.BlockSites(batchSites,zoning.At(point.Value),tool,roads,traffic.Streets);
                else if (zoneCorner.HasValue) zoning.RectSites(batchSites,zoneCorner.Value,point.Value,tool);
                else if (click) { zoneCorner=point; click=false; }
            }
            if (click && budget.ZoneBatch(batchSites,tool,(float)clock.Elapsed,zoning))
            {
                ResetZoneBrush(); demand.Assess(zoning,residents); zoneDrawing.Batch(batchSites,null,null,tool,true);
                zoneDrawing.Rebuild(zoning); zoneDrawing.ShowFrontage(zoning,tool); map.UpdateWoodland(roads,zoning); return;
            }
            zoneDrawing.Batch(batchSites,zoneCorner,point,tool,budget.Cash>=(long)batchSites.Count*CityBudget.UnitPrice(tool));
        }
    }
}
