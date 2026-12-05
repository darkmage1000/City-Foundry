#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityFileChecks
    {
        static void Check(bool ok,string message) { if (!ok) throw new Exception(message); }

        [MenuItem("City Foundry/Tests/Check city saves and renewable power")]
        public static void Run()
        {
            var city=new CitySave.World();
            var roads=city.Roads; var zones=city.Zoning; var budget=city.Budget;
            var graph=new StreetRoutes();
            roads.Place(Interstate.Gate,Interstate.StarterEnd,starterGrant:true);
            Check(roads.Place(new(-7,0),new(7,0)),"Survey test neighborhood");
            Check(roads.Land.Buy(1,budget),"Acquire northern parcel");
            zones.Survey(roads);
            BuildingLot Add(BuildTool use,float x)
            {
                var lot=zones.Available.OrderBy(l=>Mathf.Abs(l.Center.x-x)+Mathf.Abs(l.Center.z)).First();
                Check(budget.Purchase(use,CityBudget.UnitPrice(use),()=>zones.Mark(lot,use,0)),"Purchase "+use);
                return lot;
            }
            var home=Add(BuildTool.Apartments,-19); var shops=Add(BuildTool.ShoppingCenter,13);
            var turbine=Add(BuildTool.WindTurbine,2); var solar=Add(BuildTool.SolarArray,24);
            zones.Grow(15);
            Check(Renewables.Wind(new(65,0,0))>Renewables.Wind(new(-65,0,0)),"Coastal wind resource");
            zones.Utilities.SolarOutput=Renewables.Solar(12); graph.Rebuild(roads,zones);
            Check(zones.Utilities.Power.Capacity==80+Renewables.Wind(turbine.Center),"Midday generation");
            zones.Utilities.SolarOutput=Renewables.Solar(0); graph.Rebuild(roads,zones);
            Check(zones.Utilities.Power.Capacity==Renewables.Wind(turbine.Center),"Night power relies on other generators");
            int id=budget.Districts.Create();
            budget.Districts.Paint(home.Center,id,1,roads.Land); budget.Districts.EndStroke();
            budget.Districts.All[id].Policies=LocalPolicy.WaterMeters;
            budget.Assess(zones.Marked);
            city.People.Buses=city.Buses;
            city.People.Refresh(zones,roads,graph,false);
            var stops=new[]{CityBuses.Snap(roads,home.StreetAddress).Value,CityBuses.Snap(roads,shops.StreetAddress).Value};
            Check(city.Buses.Create(stops,roads,zones,graph)==null,"Open bus route");
            city.Education.Enroll(zones.Marked);
            city.Clock.Play(1);
            budget.Borrow(); budget.ChangeRate(BuildTool.Commercial,2);
            for (int i=0;i<1600;i++)
            {
                city.Buses.Step(.1f); city.People.Step(.1f); city.Clock.Advance(.1f); budget.Advance(.1f);
                if (city.People.People.Any(p=>p.Mode==Motion.Riding)) break;
            }
            var rider=city.People.People.First(p=>p.Mode==Motion.Riding);
            city.Demand.Assess(zones,city.People); city.Demand.Sample(city.Clock.Elapsed);
            city.Statistics.Record(1,budget,city.People,city.Buses,new TrafficSurvey());
            city.Sanitation.Advance(10,zones.Marked);
            var save=city.Capture(new(13,0,7),37);
            string folder=Path.Combine(Path.GetTempPath(),"CityFoundry-Check-"+Guid.NewGuid().ToString("N"));
            try
            {
                CityFiles.Write(folder,1,save);
                var read=CityFiles.Read(folder,1,out bool backup); var copy=read.Restore();
                Check(!backup && read.zoom==37 && copy.Clock.Paused,"Load paused with saved camera");
                Check(copy.Clock.Elapsed==city.Clock.Elapsed && copy.Budget.Cash==budget.Cash &&
                    copy.Budget.Debt==budget.Debt && copy.Budget.Rate(BuildTool.Commercial)==12,"Clock, treasury, debt and taxes round-trip");
                Check(copy.Budget.PendingFares==budget.PendingFares && copy.Roads.Land.OwnedCount==2 && copy.Budget.CanUndo,"Pending income, parcels and purchase history");
                var restored=copy.People.People.Single(r=>r.Id==rider.Id);
                Check(restored.Ticket.Stage==RideStage.Riding && restored.Name==rider.Name && restored.Person==rider.Person,"Restore resident on the moving bus");
                Check(copy.Buses.Lines[0].Riders==city.Buses.Lines[0].Riders && copy.Budget.BusUpkeep==60,"Restore ridership and service");
                for (int i=0;i<450;i++) { copy.Buses.Step(.1f); copy.People.Step(.1f); }
                Check(copy.Buses.Lines[0].Trips>0,"Loaded route continues circulating");
                Check(copy.Demand.SampleCount==city.Demand.SampleCount && copy.Statistics.Months[0].Population==4,"Preserve demand and statistics history");
                Check(copy.Zoning.Marked[0].Trash==home.Trash && copy.Budget.Districts.At(home.Center)==id && copy.Budget.Districts.CanUndo,"Preserve collection and district history");
                long before=copy.Budget.Cash;
                copy.Budget.Undo(_=>copy.Zoning.UndoLastLot(copy.Roads));
                Check(copy.Budget.Cash==before+1450 && copy.Zoning.Count(BuildTool.SolarArray)==0,"Undo a pre-save purchase");
                CityFiles.Write(folder,1,save);
                File.WriteAllText(Path.Combine(folder,"City-1.json"),"broken");
                var recovered=CityFiles.Read(folder,1,out backup).Restore();
                Check(backup && recovered.Budget.Cash==budget.Cash,"Recover prior save after corruption");
                Debug.Log("CITY FILES, LIVE RIDERS, BALANCES, UNDO, BACKUP RECOVERY AND RENEWABLE POWER VERIFIED");
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    foreach (var file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
            }
        }
    }
}
#endif
