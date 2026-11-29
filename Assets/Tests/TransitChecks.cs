#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class TransitChecks
    {
        [MenuItem("City Foundry/Tests/Check landmarks and rail")]
        public static void Run()
        {
            void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
            var zoning = new LotZoning();
            var roads = new RoadNetwork();
            roads.Place(Interstate.Gate,Interstate.StarterEnd);
            zoning.Survey(roads);
            var budget = new CityBudget();
            int developed = 0;
            foreach (var project in CityProjects.All)
            {
                var p = project.Tool;
                var cell = p == BuildTool.Dock ? RoadNetwork.Snap(new Vector3(CoastalMap.Coast(0),0,0)) : Vector2Int.zero;
                Check(!zoning.Unlocked(p) && zoning.ProjectSite(p,cell,roads) == null, "Gate " + p);
                while (developed < project.Milestone)
                {
                    Check(zoning.Mark(zoning.Available[0],BuildTool.Residential,0),"Mark home");
                    developed++;
                }
                Check(!zoning.Unlocked(p),"Construction is not completion");
                zoning.Grow(10);
                var lot = zoning.ProjectSite(p,cell,roads);
                Check(lot != null && zoning.Unlocked(p),"Site for " + p);
                if (p == BuildTool.Dock) Check(zoning.ProjectSite(p,Vector2Int.zero,roads)==null,"Dock needs a shoreline");
                long start = budget.Cash;
                Check(budget.Purchase(p, CityBudget.UnitPrice(p), () => zoning.MarkField(lot,p,10,roads)),"Purchase " + p);
                Check(zoning.ProjectSite(p,cell,roads)==null && budget.Cash == start-project.Cost,"Reserve site and pay");
                zoning.Grow(20);
                Check(zoning.Count(p)==1,"Complete " + p);
                budget.Undo(_=>zoning.UndoLastLot(roads));
                Check(zoning.Count(p)==0 && budget.Cash==start && budget.Upkeep==0,"Undo " + p);
            }
            zoning.UndoLastLot(roads);
            Check(zoning.Unlocked(BuildTool.LaunchPad),"Keep earned milestone");

            var rail = zoning.Rail;
            var a = new Vector2Int(-4,0);
            var b = Vector2Int.zero;
            var c = new Vector2Int(0,3);
            var d = new Vector2Int(3,3);
            bool Track(Vector2Int from, Vector2Int to) => rail.PlaceTrack(from,to,roads,zoning.Marked);
            bool Station(Vector2Int at) => rail.PlaceStation(at,roads,zoning.Marked);
            Check(Track(a,b) && !Track(b,a) && !Track(a,a) && !Track(a,c),"Track geometry");
            Check(Track(c,d) && Station(a) && Station(d) && rail.Trains.Count==0,"Disconnected stations");
            Check(!Station(a) && !Station(new Vector2Int(4,4)),"Station requires unused track point");
            Check(Track(b,c) && rail.Trains.Count==1,"Connect through a bend");
            Check(rail.BlocksRoad(new Road(a,b)) && !rail.BlocksRoad(new Road(new(-2,-2),new(-2,2))),"Parallel pavement and grade crossing");
            Check(zoning.FieldSite(new(-2,0),roads)==null,"Track protects land");
            var train = rail.Trains[0];
            rail.Advance(0);
            Check(train.Position==RoadNetwork.World(a) && rail.Arrivals==0,"Pause trains");
            rail.Advance(2);
            Check(train.Position.x>a.x*4 && train.Position.x<0 && train.Position.z==0,"Travel on rails");
            rail.Advance(8);
            Check(rail.Arrivals==1 && train.Position.z==12,"Reached the far platform");
            rail.Undo(BuildTool.Track);
            Check(rail.Trains.Count==0 && rail.Stations.Count==2,"Break route without deleting stations");
            Check(Track(b,c) && Station(b) && rail.Trains.Count==1,"Reopen and add intermediate station");
            rail.Advance(45);
            Check(rail.Arrivals>=7,"Multiple station calls");
            Debug.Log("LANDMARKS AND RAIL VERIFIED");
        }
    }
}
#endif
