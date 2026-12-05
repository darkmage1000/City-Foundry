#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class PassengerRailChecks
    {
        [MenuItem("City Foundry/Tests/Check passenger railway")]
        public static void Run()
        {
            void Check(bool yes,string why) { if (!yes) throw new Exception(why); }
            var w=new CitySave.World(); var z=w.Zoning; var roads=w.Roads; var rail=z.Rail;
            roads.Place(new(-16,0),new(-9,0)); roads.Place(new(-2,0),new(5,0));
            var a=new Vector2Int(-12,3); var b=new Vector2Int(1,3);
            Check(rail.PlaceTrack(a,b,roads,z.Marked) && rail.PlaceStation(a,roads,z.Marked) && rail.PlaceStation(b,roads,z.Marked),"Isolated neighborhoods share a railway");
            z.Survey(roads);
            BuildingLot Lot(BuildTool tool,Vector2Int station)
            {
                var site=z.Available.Where(l=>l.Center.z<0).OrderBy(l=>(l.Center-RoadNetwork.World(station)).sqrMagnitude).First();
                if (!z.Mark(site,tool,0)) throw new Exception("Rail town site");
                return site;
            }
            var home=Lot(BuildTool.Residential,a); var shop=Lot(BuildTool.Commercial,b); z.Grow(20);
            var graph=new StreetRoutes(); graph.Rebuild(roads,z); w.RailPeople.Bind(rail,graph.Feet);
            w.People.Buses=w.Buses; w.People.Refresh(z,roads,graph,false);
            Check(graph.Feet.Platforms.Count==2 && !graph.RoundTrip(home,shop),"Two clear walking entrances with no driving route");
            var person=w.People.People.Single();
            Check(person.Work==shop,"Rail opens a job in a disconnected neighborhood");
            bool seated=false,worked=false,returned=false;
            for (int i=0;i<6000 && !returned;i++)
            {
                w.People.Step(.05f); rail.Advance(.05f);
                if (!seated && person.Ticket?.Stage==RideStage.Riding)
                {
                    seated=true; var restored=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(w.Capture(default,30))).Restore();
                    Check(restored.RailPeople.Tickets.Single().Stage==RideStage.Riding && restored.Budget.PendingFares==3,"Saved rail passenger and collected ticket");
                }
                worked|=person.Site==shop && person.Purpose==Errand.Work;
                returned=worked && person.Site==home && person.CarSite==home;
            }
            Check(seated && worked && returned && w.RailPeople.Boardings>=2 && w.RailPeople.Completions>=2,"Walk, ride, work and return by train");
            Check(w.Budget.PendingFares>=6 && w.Budget.RailUpkeep==45,"Rail fares and operations cost");
            var ticket=w.RailPeople.Find(home,shop,graph); w.RailPeople.Register(ticket); ticket.Stage=RideStage.Waiting;
            rail.Undo(BuildTool.RailStation); graph.Rebuild(roads,z); w.RailPeople.Bind(rail,graph.Feet);
            Check(ticket.Stage==RideStage.Cancelled && w.RailPeople.Tickets.Count==0 && w.Budget.RailUpkeep==0,"Removing rail service releases passengers and costs");
            Debug.Log("PASSENGER RAIL, STATION WALKS, CROSS-TOWN EMPLOYMENT, FARES AND LIVE RIDERS VERIFIED");
        }
    }
}
#endif
