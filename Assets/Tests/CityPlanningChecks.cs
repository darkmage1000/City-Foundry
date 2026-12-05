#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityPlanningChecks
    {
        static void Check(bool ok,string message) { if (!ok) throw new Exception(message); }

        [MenuItem("City Foundry/Tests/Check city hall, bus service and urban density")]
        public static void Run()
        {
            var roads=new RoadNetwork();
            var zoning=new LotZoning();
            var routes=new StreetRoutes();
            var budget=new CityBudget();
            var buses=new CityBuses(budget);
            var residents=new Residents { Buses=buses };
            var districts=budget.Districts;
            var west=new Vector2Int(-7,0); var east=new Vector2Int(7,0);
            Check(roads.Place(west,east),"Starter test street");
            zoning.Survey(roads);
            BuildingLot Add(BuildTool use,float near)
            {
                var lot=zoning.Available.OrderBy(l=>Mathf.Abs(l.Center.x-near)+Mathf.Abs(l.Center.z)).First();
                Check(zoning.Mark(lot,use,0),"Zone "+use); return lot;
            }
            var home=Add(BuildTool.Apartments,-18);
            var market=Add(BuildTool.ShoppingCenter,12);
            var factory=Add(BuildTool.Industrial,25);
            zoning.Grow(20);
            buses.Attach(routes);
            routes.Rebuild(roads,zoning); residents.Refresh(zoning,roads,routes,false);
            Check(residents.People.Count==4 && residents.People.Select(r=>r.Address).Distinct().Count()==4,"Four distinct apartments and residents");
            Check(market.Employees==3 && factory.Employees==1,"Three retail positions and a factory job");
            int id=districts.Create(), other=districts.Create();
            Check(districts.Rename(id,"Station Quarter"),"Name local district");
            Check(districts.Paint(home.Center,id,0,roads.Land),"Assign apartment block");
            districts.EndStroke();
            districts.Paint(home.Center,other,0,roads.Land); districts.EndStroke();
            Check(districts.Undo() && districts.At(home.Center)==id && districts.All[other].Cells==0,"Restore district boundary");
            Check(!districts.Paint(Vector3.one*300,other,0,roads.Land),"Unowned land excluded");
            districts.Paint(factory.Center,id,0,roads.Land); districts.EndStroke();
            districts.All[id].Policies=LocalPolicy.Recycling|LocalPolicy.WaterMeters|LocalPolicy.AirFilters|LocalPolicy.SmokeAlarms;
            budget.Assess(zoning.Marked);
            routes.Rebuild(roads,zoning);
            Check(zoning.Utilities.Power.Demand==13 && zoning.Utilities.Water.Demand==11,"Metered apartments and factory reduce water and sewer use");
            Check(districts.MonthlyCost==24 && districts.All[id].Homes==4,"Policy charges apply only to eligible buildings");
            Check(budget.Pollution.At(factory.Center,true)==45,"Industrial filters reduce full emissions");
            var trash=new CitySanitation(); trash.Advance(20,zoning.Marked);
            Check(home.Trash==4 && factory.Trash==3 && market.Trash==12,"Recycling halves waste across two cycles");
            var stops=new[]{CityBuses.Snap(roads,home.StreetAddress).Value,CityBuses.Snap(roads,market.StreetAddress).Value};
            Check(buses.Create(stops,roads,zoning,routes)==null && budget.BusUpkeep==60,"Create functional round-trip bus line");
            Check(buses.Create(new[]{stops[0],stops[0]},roads,zoning,routes)!=null,"Reject coincident stops");
            var line=buses.Lines[0];
            bool waited=false,rode=false,worked=false,returned=false;
            for (int i=0;i<2600;i++)
            {
                buses.Step(.1f); residents.Step(.1f);
                var p=residents.People.First(r=>r.Work==market);
                waited|=p.Mode==Motion.Waiting; rode|=p.Mode==Motion.Riding;
                worked|=rode && p.Site==market && p.Mode==Motion.Inside;
                returned|=worked && p.Site==home && p.Mode==Motion.Inside;
            }
            Check(waited && rode && worked && returned && line.Trips>0,"Residents walk, wait, ride, work and return home by transit");
            Check(budget.PendingFares==buses.Boardings*2 && budget.PendingFares>0,"Each boarding earns one fare");
            int fares=budget.PendingFares;
            budget.Advance(30);
            Check(budget.LastFares==fares && budget.PendingFares==0 && budget.Cash==50000-84+fares,"Settle policy costs, bus operation and fares once");
            districts.All[id].Policies|=LocalPolicy.FreeFares; districts.Assign(zoning.Marked);
            var free=buses.FindRide(home,market,routes);
            Check(free!=null && free.Free,"Free travel applies at trip origin");
            CityBuses.Abandon(free);
            buses.Toggle(line);
            Check(!line.Active && budget.BusUpkeep==0 && line.Riders==0 && line.Waiting==0,"Suspend service and release passengers");
            buses.Toggle(line);
            var survey=new TrafficSurvey();
            survey.Begin(1); survey.Record(roads,stops[0],2,8); survey.Record(roads,stops[1],6,8); survey.Finish();
            Check(survey.Flow==50 && survey.PeakSegment==0,"Measured mean street flow");
            var stats=new CityStatistics();
            for (int m=1;m<=25;m++) stats.Record(m,budget,residents,buses,survey);
            Check(stats.Months.Count==24 && stats.Months[0].Number==2 && stats.Months[23].Population==4,"Rolling population history");
            buses.Remove(line,routes);
            Check(routes.BusStops.Count==0 && budget.BusUpkeep==0,"Removed route releases its stops and operating cost");
            var clock=new CityClock();
            Check(clock.TimeLabel=="08:00" && clock.Darkness==0,"Start at daylight");
            clock.Play(1); clock.Advance(70);
            Check(clock.Night && clock.Darkness==1 && clock.TimeLabel=="22:00","Night cycle");
            clock.TogglePause(); clock.Advance(20);
            Check(clock.TimeLabel=="22:00","Night pauses with city time");
            Debug.Log("DISTRICTS, POLICIES, DENSITY, COMMUTER BUSES, FARES, TRAFFIC AND CITY HISTORY VERIFIED");
        }
    }
}
#endif
