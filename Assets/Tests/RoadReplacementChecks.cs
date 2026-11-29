#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class RoadReplacementChecks
    {
        [MenuItem("City Foundry/Tests/Check road replacement")]
        public static void Run()
        {
            void Check(bool ok,string reason) { if (!ok) throw new Exception(reason); }
            var roads = new RoadNetwork();
            var zoning = new LotZoning();
            var budget = new CityBudget();
            var west = new Vector2Int(-10,0);
            var east = new Vector2Int(0,0);
            int cost = CityBudget.QuoteSpan(BuildTool.Road,40,RoadType.Street);
            Check(budget.Purchase(BuildTool.Road,cost,() => roads.Place(west,east)),"Build test street");
            long initial = budget.Cash;
            zoning.Survey(roads);
            var home = zoning.Available.First(l => l.Path.HalfDepth > 4 && l.Center.x < -20);
            var shop = zoning.Available.First(l => l.Path.HalfDepth > 4 && l.Center.x > -16);
            zoning.Mark(home,BuildTool.Residential,0);
            zoning.Mark(shop,BuildTool.Commercial,0);
            zoning.Grow(10);
            var routes = new StreetRoutes();
            routes.Rebuild(roads,zoning);
            Check(routes.RoundTrip(home,shop),"Original two-way route");
            var originalCurb = home.Path.Point(0,-home.Path.HalfDepth);
            int id = roads.PickSegment(new Vector3(-20,0,1.3f));
            Check(id == 0 && roads.PickSegment(new Vector3(-20,0,12)) == -1,"Hit test");
            bool Change(RoadType type) => budget.ReplaceRoad(roads,id,type,zoning);
            void Undo() => budget.Undo(tool => { Check(tool==BuildTool.ReplaceRoad,"Correct history entry"); roads.UndoReplacement(zoning); });
            Check(Change(RoadType.Collector) && budget.Cash==initial-2640 && budget.Upkeep==30,"Upgrade price and maintenance difference");
            Check(roads.Segments.Count==1 && roads.TotalLength==40 && home.Completed && zoning.Marked.Contains(home) &&
                (originalCurb-home.Path.Point(0,-home.Path.HalfDepth)).magnitude > 1,"Preserve lots and move curb");
            Check(!Change(RoadType.Collector) && !Change(RoadType.Expressway) && budget.Cash==initial-2640,"No charge for unchanged or lost frontage");
            Check(Change(RoadType.OneWay) && budget.Upkeep==18 && budget.Cash==initial-3000,"Downgrade resurfacing and lower upkeep");
            routes.Rebuild(roads,zoning);
            Check(!routes.RoundTrip(home,shop) && roads.Segments[id].Start==west,"One-way uses original direction");
            Undo(); Undo();
            routes.Rebuild(roads,zoning);
            Check(roads.Segments[id].Type==RoadType.Street && routes.RoundTrip(home,shop) &&
                Vector3.Distance(originalCurb,home.Path.Point(0,-home.Path.HalfDepth))<.001f && budget.Upkeep==10 && budget.Cash==initial,"Exact two-step refund and access restoration");

            var front = zoning.Available.First(l => l.Path.HalfDepth < 1.1f);
            zoning.Mark(front,BuildTool.Residential,11);
            Check(!Change(RoadType.Arterial) && front.Zoned && budget.Cash==initial,"Protect zoned frontage still under construction");
            Check(Change(RoadType.Alley),"Narrow an occupied street");
            Undo();

            var empty = new LotZoning();
            var starter = new RoadNetwork();
            var grant = new CityBudget();
            starter.Place(Interstate.Gate,Interstate.StarterEnd,starterGrant:true);
            for (int i=1; i<RoadProfile.Count; i++)
            {
                Check(grant.ReplaceRoad(starter,0,(RoadType)i,empty),"Supported road profile "+i);
                Check(grant.Upkeep>=0,"Starter upkeep subsidy has a floor");
            }
            var poor = new CityBudget();
            poor.Purchase(BuildTool.Residential,50000,() => true);
            Check(!poor.ReplaceRoad(starter,0,RoadType.Street,empty) && starter.Segments[0].Type==RoadType.Expressway,"Cannot resize without funds");

            var tight = new RoadNetwork();
            tight.Place(new(-10,0),new(0,0),RoadType.Alley);
            tight.Place(new(-10,1),new(0,1),RoadType.Alley);
            Check(!grant.ReplaceRoad(tight,0,RoadType.Boulevard,empty),"Parallel street clearance");
            var boundary = new RoadNetwork();
            Check(boundary.Place(new(-10,16),new(-2,16),RoadType.Alley) &&
                !grant.ReplaceRoad(boundary,0,RoadType.Arterial,empty),"Reject wider shoulders across an unowned boundary");
            var railTown = new RoadNetwork();
            var railLots = new LotZoning();
            Check(railTown.Place(new(-10,0),new(0,0),RoadType.Alley) &&
                railLots.Rail.PlaceTrack(new(-10,1),new(0,1),railTown,railLots.Marked) &&
                !grant.ReplaceRoad(railTown,0,RoadType.Collector,railLots),"Protect existing parallel rail");
            Debug.Log("ROAD UPGRADES, DOWNGRADES, FRONTAGE, ROUTES AND REFUNDS VERIFIED");
        }
    }
}
#endif
