using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RoadNetwork
    {
        readonly Stack<(int index,Road road)> retired=new();
        public string ClearanceIssue(int index,LotZoning zones)
        {
            if (index<0 || index>=segments.Count) return "Choose a building or street";
            if (segments[index].StarterGrant) return "The interstate entrance must stay open";
            foreach (var lot in zones.Marked)
                if (lot.FrontageRoad==index) return "Clear the buildings served by this street first";
            return null;
        }
        internal bool Demolish(int index,LotZoning zones)
        {
            if (ClearanceIssue(index,zones)!=null) return false;
            var road=segments[index];
            retired.Push((index,road)); segments.RemoveAt(index); TotalLength-=road.Length;
            foreach (var lot in zones.Marked) if (lot.FrontageRoad>index) lot.FrontageRoad--;
            RefreshIslands(); zones.Survey(this);
            return true;
        }
        internal void RestoreDemolition(LotZoning zones)
        {
            var entry=retired.Pop();
            foreach (var lot in zones.Marked) if (lot.FrontageRoad>=entry.index) lot.FrontageRoad++;
            segments.Insert(entry.index,entry.road); TotalLength+=entry.road.Length;
            RefreshIslands(); zones.Survey(this);
        }
    }
    internal sealed partial class LotZoning
    {
        readonly Stack<(int index,BuildingLot lot)> retired=new();
        internal bool Demolish(BuildingLot lot,RoadNetwork roads)
        {
            int index=marked.IndexOf(lot); if (index<0 || lot.Preserved) return false;
            if (lot.Use==BuildTool.Landfill)
            {
                CitySanitation.ReturnStoredWaste(lot,marked);
                lot.Trash=0;
            }
            // Released responders and household records are reassigned by the next network refresh.
            lot.Responder=null; lot.Campus=null; lot.Employees=0;
            retired.Push((index,lot)); marked.RemoveAt(index);
            if (lot.Completed) { completed[(int)lot.Use]--; completedCount--; }
            Survey(roads); return true;
        }
        internal void RestoreDemolition(RoadNetwork roads)
        {
            var entry=retired.Pop(); marked.Insert(entry.index,entry.lot);
            if (entry.lot.Completed) { completed[(int)entry.lot.Use]++; completedCount++; }
            Survey(roads);
        }
    }
    internal sealed partial class CityBudget
    {
        void RecordRemoval(BuildTool action,BuildTool account,int upkeep)
        {
            Upkeep-=upkeep; Funding.Register(account,-upkeep);
            purchases.Push((action,0,-upkeep,account));
        }
        internal bool Demolish(BuildingLot lot,RoadNetwork roads,LotZoning zones)
        {
            if (lot==null || !zones.Demolish(lot,roads)) return false;
            RecordRemoval(BuildTool.Bulldoze,lot.Use,IsZone(lot.Use)?0:Maintenance(UnitPrice(lot.Use)));
            return true;
        }
        internal bool Demolish(int index,RoadNetwork roads,LotZoning zones)
        {
            if (roads.ClearanceIssue(index,zones)!=null) return false;
            int upkeep=RoadUpkeep(roads.Segments[index]);
            if (!roads.Demolish(index,zones)) return false;
            RecordRemoval(BuildTool.RemoveStreet,BuildTool.Road,upkeep);
            return true;
        }
    }
    public sealed partial class RoadSandbox
    {
        string demolitionHint="Select a building or an empty street";
        void UpdateBulldozer(Vector3? point,bool click)
        {
            var lot=point.HasValue ? zoning.At(point.Value) : null;
            if (lot?.Zoned!=true) lot=null;
            int index=lot==null && point.HasValue ? roads.PickSegment(point.Value) : -1;
            if (!click && lot==hoverLot && index==replacementIndex) return;
            hoverLot=lot; replacementIndex=index;
            zoneDrawing.Hover(lot,tool);
            roadDrawing.Preview(null,null,false);
            if (lot!=null)
            {
                demolitionHint=lot.Preserved?"Protected property · release its designation in the property register":$"Clear {PropertyRegister.Name(lot.Use)} · Z restores the building";
                if (click && budget.Demolish(lot,roads,zoning)) RefreshReplacement();
                return;
            }
            if (index<0) { demolitionHint="Select a building or an empty street"; return; }
            var road=roads.Segments[index]; var issue=roads.ClearanceIssue(index,zoning);
            demolitionHint=issue??$"Clear {road.Profile.Name} · {road.Length:0} m";
            roadDrawing.Preview(road.Start,road.End,false,road.Type);
            if (click && issue==null && budget.Demolish(index,roads,zoning)) RefreshReplacement();
        }
    }
}
