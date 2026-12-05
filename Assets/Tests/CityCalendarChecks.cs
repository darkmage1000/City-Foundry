#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityCalendarChecks
    {
        [MenuItem("City Foundry/Tests/Check weather and public events")]
        public static void Run()
        {
            void Check(bool yes,string why) { if (!yes) throw new Exception(why); }
            var w=ExampleTown.Create(); var lots=w.Zoning.Marked; var budget=w.Budget; var events=budget.Events;
            var streets=new StreetRoutes(); w.Buses.Attach(streets); streets.Rebuild(w.Roads,w.Zoning);
            var park=lots.Single(site=>site.Use==BuildTool.Park); var cash=budget.Cash;
            Check(budget.BookEvent(park,2,8)==null && budget.Cash==cash-Recreation.Fee(park.Use),"Venue booking fee");
            Check(budget.CancelEvent() && budget.Cash==cash,"Full refund before opening");
            Check(budget.BookEvent(park,2,8)==null && !events.Live,"Scheduled event");
            events.Admit(park,5); Check(events.Attended==0,"Admissions wait for opening");
            budget.Advance(30,lots,streets);
            Check(events.Live && !budget.CancelEvent(),"Venue opens on calendar");
            events.Admit(park,1,1024); events.Admit(park,1,1024); events.Admit(park,100);
            Check(events.Residents==1 && events.Attended==Recreation.Capacity(park.Use) && events.Pending==events.Attended*8,"Actual tickets, capacity and repeat attendance");
            var clone=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(w.Capture(default,40))).Restore();
            Check(clone.Budget.Events.Live && clone.Budget.Events.Attended==events.Attended && clone.Budget.Events.Venue!=park,"Reopen a live show");
            int earned=events.Pending; budget.Advance(30,lots,streets);
            Check(events.LastReceipts==earned && events.Pending==0,"Event receipts settle exactly once");
            budget.Advance(30,lots,streets);
            Check(events.History.Count==1 && events.History[0].takings==earned && events.Venue==null && events.LastReceipts==0,"Closed event statement");
            var utilities=w.Zoning.Utilities; utilities.Weather=CoastalWeather.At(1); streets.Rebuild(w.Roads,w.Zoning);
            int water=utilities.Water.Demand,power=utilities.Power.Demand;
            utilities.Weather=CoastalWeather.At(5); streets.Rebuild(w.Roads,w.Zoning);
            Check(utilities.Water.Demand>water && utilities.Power.Demand>power,"Summer heat increases household utility loads");
            var climate=budget.Trade.Resources; var soil=new Vector3(-32,0,-21);
            climate.Weather=CoastalWeather.At(1); int fair=climate.Yield(soil,Cargo.Crops);
            climate.Weather=CoastalWeather.At(5);
            Check(climate.Yield(soil,Cargo.Crops)<fair && utilities.SolarNow>utilities.SolarOutput,"Heat affects farm yield and solar energy");
            var lanes=new LaneTraffic { WeatherSpeed=CoastalWeather.At(11).Traffic };
            Check(lanes.Limit(Vector3.zero,Vector3.forward,10)<8,"Snow affects traffic");
            foreach (var type in Recreation.Tools)
            {
                Check(Recreation.Capacity(type)>0 && CityBudget.UnitPrice(type)>0 && CityTourism.Attraction(type),"Playable recreation site "+type);
                if (type==BuildTool.Park) continue;
                var site=w.Zoning.Available.First();
                Check(w.Zoning.Mark(site,type,0),"Zone "+type); w.Zoning.Grow(30);
            }
            streets.Rebuild(w.Roads,w.Zoning); budget.Assess(lots);
            var saved=w.Capture(Vector3.zero,30).Restore();
            Check(Recreation.Tools.All(t=>saved.Zoning.Count(t)>0) && saved.Budget.Events.History.Count==1,"New recreation types and history persist");
            Debug.Log("SEASONS, WEATHER IMPACTS, RECREATION, FESTIVAL BOOKINGS, TICKETS AND RECEIPTS VERIFIED");
        }
    }
}
#endif
