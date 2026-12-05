#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityGrowthChecks
    {
        static void Check(bool ok,string message) {if (!ok) throw new Exception(message);}
        [MenuItem("City Foundry/Tests/Check footpaths, neighborhood growth, funding and demolition")]
        public static void Run()
        {
            var city=new CitySave.World();
            var roads=city.Roads; var zones=city.Zoning; var budget=city.Budget; var graph=new StreetRoutes();
            bool Road(Vector2Int a,Vector2Int b)=>budget.Purchase(BuildTool.Road,CityBudget.QuoteSpan(BuildTool.Road,new Road(a,b).Length),()=>roads.Place(a,b));
            Check(Road(new(-6,0),new(6,0)) && Road(new(-6,6),new(6,6)) && Road(new(-6,10),new(6,10)),"Three independent streets");
            var a=Vector3.zero; var b=new Vector3(0,0,24);
            Check(budget.Purchase(BuildTool.Walkway,192,()=>zones.Walkways.Place(a,b,roads,zones)),"Connect two neighborhoods on foot");
            Check(zones.Walkways.Issue(a,b,roads,zones)!=null && zones.Walkways.Issue(a,new(200,0,0),roads,zones)!=null,"Reject overlapping and unowned paths");
            zones.Survey(roads);
            BuildingLot Add(BuildTool use,int street,float x)
            {
                var lot=zones.Available.Where(l=>l.FrontageRoad==street).OrderBy(l=>Mathf.Abs(l.Center.x-x)+Vector3.Distance(l.Center,l.StreetAddress)).First();
                Check(budget.Purchase(use,CityBudget.UnitPrice(use),()=>zones.Mark(lot,use,0)),"Build "+use);
                return lot;
            }
            var home=Add(BuildTool.Residential,0,-6); var shop=Add(BuildTool.Commercial,1,-6);
            var park=Add(BuildTool.Park,1,6); var plant=Add(BuildTool.Power,2,12);
            zones.Grow(15); graph.Rebuild(roads,zones); city.People.Refresh(zones,roads,graph,false);
            var person=city.People.People.Single();
            Check(!graph.RoundTrip(home,shop) && graph.Walkable(home,shop) && person.Work==shop,"Pedestrian-only commute opens a job without connecting street networks");
            bool atWork=false,atPark=false,homeAgain=false;
            for (int i=0;i<4500;i++)
            {
                city.People.Step(.1f);
                Check(person.Car==Residents.Parking(home,0),"Pedestrian leaves the car behind");
                atWork|=person.Site==shop && person.Purpose==Errand.Work;
                atPark|=person.Task=="Visiting the park"; homeAgain|=atPark && person.Site==home;
            }
            Check(atWork && atPark && homeAgain,"Walk across the path to a shift, visit a park, and return");
            int baseline=budget.OperatingExpenses;
            budget.Funding.Change(Department.Electricity,-2); graph.Rebuild(roads,zones);
            Check(zones.Utilities.Power.Capacity==80 && budget.OperatingExpenses==baseline-17,"Half power funding reduces output and charges");
            budget.Funding.Change(Department.Emergency,-2); budget.Funding.Change(Department.Schools,2);
            Check(city.Safety.Radius==18 && city.Education.FundedSeats(BuildTool.Elementary)==15,"Funded coverage and seats");
            Check(!budget.Demolish(2,roads,zones) && budget.Demolish(plant,roads,zones),"Clear the building before its street");
            Check(budget.Funding.Base(Department.Electricity,0)==0 && zones.Count(BuildTool.Power)==0,"Demolition removes upkeep and capacity");
            Check(budget.Demolish(2,roads,zones),"Clear empty road");
            var restored=city.Capture(default,48).Restore();
            restored.Budget.Undo(t=>restored.Roads.RestoreDemolition(restored.Zoning));
            restored.Budget.Undo(t=>restored.Zoning.RestoreDemolition(restored.Roads));
            Check(restored.Roads.Segments.Count==3 && restored.Zoning.Count(BuildTool.Power)==1 &&
                restored.Budget.Funding.Charge(Department.Electricity,0)==18 && restored.Zoning.Walkways.Paths.Count==1,"Undo demolition after loading restores original order and service billing");
            var homes=new List<BuildingLot>();
            BuildingLot Site(BuildTool use,float x)
            {
                var lot=new BuildingLot(Vector3.right*x,Vector3.right,Vector3.forward,2); lot.Mark(use,0); lot.Grow(10); lot.Supply=Supply.All; homes.Add(lot); return lot;
            }
            var res=Site(BuildTool.Residential,0); Site(BuildTool.Park,3);
            var economy=new CityBudget(); economy.Assess(homes);
            int startValue=res.Value.Assessed;
            economy.Advance(90,homes,new StreetRoutes());
            Check(res.Level==2 && res.Value.DevelopmentBonus==12 && res.Value.Assessed>startValue,"Three consecutive good months improve property");
            economy.Advance(150,homes,new StreetRoutes());
            Check(res.Level==3 && res.Value.DevelopmentBonus==25 && economy.Quality.Average>=80,"Five additional months at high happiness unlock level three");
            int happy=res.Happiness; Site(BuildTool.Airport,4); Site(BuildTool.Industrial,7); economy.Assess(homes);
            Check(res.Noise>=60 && res.Happiness<happy && res.Value.NoisePenalty>0 && economy.Quality.NoisyHomes==1,"Noise and emissions affect nearby household wellbeing");
            Debug.Log("PEDESTRIAN COMMUTES, PARK VISITS, NEIGHBORHOOD PROGRESSION, SERVICE FUNDING AND TARGETED DEMOLITION VERIFIED");
        }
    }
}
#endif
