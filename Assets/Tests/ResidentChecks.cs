#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class ResidentChecks
    {
        [MenuItem("City Foundry/Tests/Check residents and local journeys")]
        public static void Run()
        {
            void Check(bool ok,string message) { if (!ok) throw new Exception(message); }
            var roads=new RoadNetwork();
            var zoning=new LotZoning();
            var routes=new StreetRoutes();
            var residents=new Residents();
            void Refresh(bool removed=false)
            {
                routes.Rebuild(roads,zoning);
                residents.Refresh(zoning,roads,routes,removed);
            }
            var west=new Vector2Int(-6,0); var east=new Vector2Int(6,0);
            roads.Place(west,east,RoadType.OneWay);
            zoning.Survey(roads);
            BuildingLot Add(BuildTool use,float near)
            {
                var lot=zoning.Available.OrderBy(l=>Mathf.Abs(l.Center.x-near)+Mathf.Abs(l.Center.z)).First();
                Check(zoning.Mark(lot,use,0),"Place test lot"); return lot;
            }
            var home=Add(BuildTool.Residential,-14);
            var shop=Add(BuildTool.Commercial,13);
            Refresh();
            Check(residents.People.Count==0,"No resident until house is completed");
            zoning.Grow(20); Refresh();
            var person=residents.People.Single(); residents.Select(person);
            Check(person.Home==home && person.Work==null && !routes.RoundTrip(home,shop),"One-way dead end cannot support return trip");
            Check(person.Car==Residents.Parking(home,0),"Car starts in its driveway");
            bool walked=false;
            for(int i=0;i<200;i++) { residents.Step(.1f); walked|=person.Purpose==Errand.Walk && person.Mode==Motion.Walking; }
            Check(walked && person.Car==Residents.Parking(home,0),"Walk when no employment can be reached");
            var corner=new Vector2Int(6,6);
            roads.Place(east,corner,RoadType.OneWay);
            roads.Place(corner,west,RoadType.OneWay);
            zoning.Survey(roads); Refresh();
            Check(person==residents.People.Single() && person.Work==shop && residents.Selected==person,"Identity persists when a local job opens");
            var back=routes.LocalPath(shop,home);
            Check(back.Any(p=>RoadNetwork.Snap(p)==corner),"Residential trip uses legal return loop");
            bool worked=false, shopped=false, drove=false, returned=false;
            for(int i=0;i<3500;i++)
            {
                residents.Step(.1f);
                if (person.Mode==Motion.Driving)
                {
                    drove=true;
                    var parked=person.Car; string task=person.Task;
                    residents.Step(0);
                    Check(person.Car==parked && person.Task==task,"Pausing freezes current trip");
                }
                worked|=person.Task=="Working a shift" && person.Site==shop;
                shopped|=person.Task=="Shopping" && person.Site==shop;
                returned|=worked && person.Task=="At home" && person.Car==Residents.Parking(home,0);
            }
            Check(drove && worked && shopped && returned,"Door to car, commute, shopping and return home");
            zoning.UndoLastLot(roads); Refresh();
            Check(person.Work==null && residents.People.Count==1,"Removing business releases employee");
            zoning.UndoLastLot(roads); Refresh();
            Check(residents.Selected==null && residents.People.Count==0,"Removing home clears car, person and inspection");
            Check(RoadProfile.For(RoadType.Street).Sidewalks && !RoadProfile.For(RoadType.Expressway).Sidewalks,"Urban sidewalks");
            Debug.Log("RESIDENTS, DRIVEWAYS, INSPECTION AND LOCAL TRIPS VERIFIED");
        }
    }
}
#endif
