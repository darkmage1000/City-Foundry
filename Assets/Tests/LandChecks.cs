#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class LandChecks
    {
        [MenuItem("City Foundry/Tests/Check land purchases and construction rights")]
        public static void Run()
        {
            void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
            var roads = new RoadNetwork();
            var land = roads.Land;
            var zoning = new LotZoning();
            var budget = new CityBudget();
            var a = new Vector2Int(-16,12);
            var b = new Vector2Int(-16,23);
            var site = new Vector2Int(-19,22);
            var trackStart = new Vector2Int(-13,20);
            var trackEnd = new Vector2Int(-13,25);
            Check(land.OwnedCount == 1 && land.Available(1) && !land.Available(4) &&
                !land.Buy(4,budget) && budget.Cash == 50000, "Only neighboring parcels for sale");
            Check(!roads.Place(a,b) && zoning.FieldSite(site,roads)==null &&
                !zoning.Rail.CanTrack(trackStart,trackEnd,roads,zoning.Marked) &&
                !zoning.Links.Place(BuildTool.Trench,RoadNetwork.World(a),RoadNetwork.World(b),land), "Locked construction");
            Check(land.Buy(1,budget) && budget.Cash == 45000 && budget.Upkeep == 0 &&
                !land.Buy(1,budget) && land.Available(4) && !land.Available(5), "Atomic purchase and edge adjacency");
            Check(zoning.FieldSite(site,roads)!=null && zoning.Rail.PlaceTrack(trackStart,trackEnd,roads,zoning.Marked) &&
                zoning.Rail.CanStation(trackEnd,roads,zoning.Marked), "Facilities, rail and platforms on acquired land");
            Check(zoning.Links.Place(BuildTool.Trench,RoadNetwork.World(a),RoadNetwork.World(b),land), "Utilities through newly owned boundary");
            int roadCost = CityBudget.QuoteSpan(BuildTool.Road,new Road(a,b).Length);
            Check(budget.Purchase(BuildTool.Road,roadCost,() => roads.Place(a,b)), "Cross-border street");
            zoning.Survey(roads);
            Check(zoning.Available.Any(lot => lot.Center.z>72), "New frontage for zoning");
            budget.Undo(last => Check(last == BuildTool.Road && roads.Undo(), "Undo construction before land"));
            zoning.Rail.Undo(BuildTool.Track);
            zoning.Links.Undo(BuildTool.Trench);
            budget.Undo(last => { Check(last == BuildTool.Land,"Undo purchase"); land.UndoLast(); });
            zoning.Survey(roads);
            Check(budget.Cash == 50000 && !roads.CanPlace(a,b) && land.OwnedCount == 1, "Refund and restore boundary");

            land.Buy(1,budget); land.Buy(3,budget);
            var left = new Vector2Int(-16,23); var right = new Vector2Int(13,23);
            Check(!roads.CanPlace(left,right) && !zoning.Rail.CanTrack(left,right,roads,zoning.Marked) &&
                !land.CoversSpan(RoadNetwork.World(left),RoadNetwork.World(right)), "Owned ends cannot bridge an unowned parcel");
            var borderSite = new BuildingLot(new Vector3(-31,0,90),Vector3.right,Vector3.forward,4);
            Check(!land.AllowsFootprint(borderSite), "Reject partial building footprint");
            land.Buy(2,budget);
            Check(roads.CanPlace(left,right) && land.AllowsFootprint(borderSite), "Contiguous parcels support whole spans and lots");
            var poor = new CityBudget();
            poor.Purchase(BuildTool.Industrial,49999,() => true);
            Check(!land.Buy(4,poor) && poor.Cash==1 && !land[4].Owned, "Insufficient treasury");
            // Fund a fresh treasury for each remaining title to exercise the full atlas.
            for (int id=1; id<CityLand.Count; id++)
                if (!land[id].Owned) Check(land.Buy(id,new CityBudget()),"Acquire parcel "+id);
            Check(land.OwnedCount==13 && land.Owns(new Vector3(-80,0,201)) &&
                land.Owns(new Vector3(45,0,-201)) && !RoadNetwork.IsBuildable(new Vector2Int(0,52)), "Reach both final survey edges");
            Debug.Log("LAND PURCHASES, COMPLETE EXPANSION, BOUNDARIES AND REFUNDS VERIFIED");
        }
    }
}
#endif
