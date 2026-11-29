#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace CityFoundry
{
    public static class WaterfrontChecks
    {
        internal static void ConnectCoast(RoadNetwork roads)
        {
            if (!roads.Place(Interstate.StarterEnd, new(18,0)) ||
                !roads.Place(new(18,0),new(19,5)) || !roads.Place(new(19,5),new(19,12)))
                throw new Exception("Connect test city's coast road");
        }

        [MenuItem("City Foundry/Tests/Check waterfront utility sites")]
        public static void Run()
        {
            void Check(bool condition,string reason) { if (!condition) throw new Exception(reason); }
            var roads = new RoadNetwork();
            roads.Place(Interstate.Gate,Interstate.StarterEnd);
            var zoning = new LotZoning();
            zoning.Survey(roads);
            var budget = new CityBudget();
            foreach (var tool in new[]{BuildTool.Water,BuildTool.Sewage})
            {
                var inland = zoning.Available[0];
                Check(!budget.Purchase(tool,CityBudget.UnitPrice(tool),()=> zoning.Mark(inland,tool,0)), "Reject inland road");
                var field = zoning.FieldSite(new(18,6),roads);
                Check(field!=null && !zoning.MarkField(field,tool,0,roads), "Reject shoreline ground without a road");
            }
            Check(budget.Cash==50000 && !budget.CanUndo,"No charge or undo for invalid sites");
            ConnectCoast(roads);
            zoning.Survey(roads);
            Check(!roads.CanPlace(new(19,5),new(22,5)),"Road into water");
            Check(!roads.CanPlace(new(18,-16),new(18,0)),"Road cutting across a bay");
            Check(!roads.CanPlace(new(19,2),new(19,6),RoadType.Expressway),"Wide pavement crosses the bank");
            var coastal = zoning.Available.Where(l=>l.WaterfrontFrontage).ToList();
            Check(coastal.Count>=2 && coastal.All(l=>l.Path.HalfDepth<=LotZoning.CellSize/2 && l.InsideSurvey()),"Dry first-row sites");
            var back = zoning.Available.First(l => l.Center.x>55 && l.Path.HalfDepth>3 && !l.WaterfrontFrontage);
            Check(!zoning.Mark(back,BuildTool.Sewage,0),"Back rows are ineligible");
            var home = zoning.Available[0];
            zoning.Mark(home,BuildTool.Residential,0);
            zoning.Mark(zoning.Available[0],BuildTool.Power,0);
            foreach (var tool in new[]{BuildTool.Water,BuildTool.Sewage})
                Check(budget.Purchase(tool,CityBudget.UnitPrice(tool),()=>zoning.Mark(zoning.Available.First(l=>l.Accepts(tool)),tool,0)),"Buy waterfront works");
            zoning.Grow(20);
            new StreetRoutes().Rebuild(roads,zoning);
            Check(home.Supply==Supply.All && budget.Cash==41000,"Both shoreline services reach inland");
            budget.Undo(_=>zoning.UndoLastLot(roads));
            new StreetRoutes().Rebuild(roads,zoning);
            Check(home.Supply==(Supply.Power|Supply.Water) && budget.Cash==46000,"Undo and refund");
            Debug.Log("WATERFRONT UTILITIES VERIFIED");
        }
    }
}
#endif
