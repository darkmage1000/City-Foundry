#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CivicChecks
    {
        static void Check(bool ok,string reason) { if (!ok) throw new Exception("Civic checks: "+reason); }
        [MenuItem("City Foundry/Tests/Check metro and city planning tools")]
        public static void Run()
        {
            foreach (var audio in new[]{CitySound.Surf(),CitySound.Score()})
                Check(audio.Length>22050 && audio.Any(v=>v>.01f) && audio.All(v=>Mathf.Abs(v)<1),"non-silent audio within range");
            var w=new CitySave.World();
            var roads=w.Roads;
            var graph=new StreetRoutes();
            Check(roads.Place(new(-6,-3),new(6,-3)) && roads.Place(new(-6,3),new(6,3)),"test streets");
            w.Zoning.Survey(roads);
            var a=RoadNetwork.World(new Vector2Int(0,-3));
            var b=RoadNetwork.World(new Vector2Int(0,3));
            var stops=new[]{a,b};
            var lines=w.Buses;
            Check(lines.Create(stops,roads,w.Zoning,graph)!=null,"no surface connection");
            Check(lines.Create(stops,roads,w.Zoning,graph,true)==null,"underground connection");
            Check(w.Budget.Cash==50000-1600-12*Vector3.Distance(a,b) && w.Budget.BusUpkeep==180,"single bore and two stations");
            var metro=lines.Lines.Single();
            Check(metro.Seats==54 && metro.Legs.Count==2 && metro.Legs[0].Count==1,"metro capacity and alignment");
            lines.Step(2);
            Check(metro.Position!=a && metro.Speed==19,"metro running");
            lines.Toggle(metro);
            Check(w.Budget.BusUpkeep==0,"suspend costs");
            lines.Remove(metro,graph);
            w.Budget.BuildTunnel((int)w.Budget.Cash-1);
            Check(lines.Create(stops,roads,w.Zoning,graph,true)!=null && w.Budget.Cash==1 && lines.Lines.Count==0,"insufficient cash");
            w=ExampleTown.Create();
            lines=w.Buses;
            var circuit=lines.Lines[0].Stops.ToArray();
            graph=new StreetRoutes();
            lines.Remove(lines.Lines[0],graph);
            Check(lines.Create(circuit,w.Roads,w.Zoning,graph,true)==null,"metro circular line");
            metro=lines.Lines.Single();
            w.People.Refresh(w.Zoning,w.Roads,graph,false);
            for (int i=0;i<2000 && (metro.Riders==0 || metro.Dwell>0);i++)
            {
                lines.Step(.1f); w.People.Step(.1f);
            }
            Check(metro.Riders>0 && w.Budget.PendingFares==lines.Boardings*2,"commuters and fare income");
            var save=w.Capture(Vector3.zero,35);
            var restored=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(save)).Restore();
            var copy=restored.Buses.Lines.Single();
            Check(copy.Metro && copy.Riders==metro.Riders && copy.Position==metro.Position && copy.Next==metro.Next,"in-flight restore");
            restored.Buses.Step(60);
            Check(copy.Trips>0 && copy.Riders==0,"finish saved trips");
            var trial=new CityTrial();
            trial.Begin(save,w);
            var baseline=trial.Before[0];
            w.Budget.Borrow();
            w.Views.name="Temporary";
            Check(!trial.CheckDeadline(w.Clock.Elapsed+29) && trial.CheckDeadline(w.Clock.Elapsed+30) &&
                !trial.CheckDeadline(w.Clock.Elapsed+31),"one-shot review");
            var original=trial.Original().Restore();
            Check(original.Budget.Cash==baseline && original.Views.name!="Temporary" && original.Buses.Lines[0].Riders==metro.Riders,"independent trial snapshot");
            trial.End();
            Check(!trial.Active,"end trial");
            var biking=ExampleTown.Create();
            var net=biking.Roads;
            for (int i=0;i<net.Segments.Count;i++)
                if (net.Segments[i].Profile.Sidewalks) Check(biking.Budget.CycleStreet(net,i,biking.Zoning),"paint cycle route");
            var bikeGraph=new StreetRoutes();
            biking.Buses.Attach(bikeGraph); bikeGraph.Rebuild(net,biking.Zoning);
            biking.People.Refresh(biking.Zoning,net,bikeGraph,false);
            for (int i=0;i<1000 && !biking.People.People.Any(p=>p.Mode==Motion.Cycling);i++)
                biking.People.Step(.1f);
            Check(biking.People.People.Any(p=>p.Mode==Motion.Cycling && p.CarSite==p.Home),"a bike leaves the car at home");
            var bicycle=biking.Capture(Vector3.zero,32).Restore();
            Check(bicycle.Roads.Segments.Any(s=>s.Cycle) && bicycle.People.People.Any(p=>p.Mode==Motion.Cycling),"cycling restored");
            for (int i=0;i<600;i++) bicycle.People.Step(.1f);
            Check(bicycle.People.BikeTrips>0,"cycling journey completed");
            var price=biking.Budget.Cash;
            int first=net.Segments.ToList().FindIndex(s=>s.Cycle);
            Check(biking.Budget.CycleStreet(net,first,biking.Zoning) && !net.Segments[first].Cycle,"remove cycle lane");
            biking.Budget.Undo(_=>net.UndoReplacement(biking.Zoning));
            Check(biking.Budget.Cash==price && net.Segments[first].Cycle,"undo cycle lane removal");
            Debug.Log("CYCLING VERIFIED: routes, parked cars, trips, snapshots and undo");
            var port=ExampleTown.Harbor();
            var defence=port.Budget.Flood;
            float reach=FloodProtection.Reach(6);
            int cost=defence.Estimate(port.Zoning.Marked,reach,out int exposed,out _);
            Check(cost>0 && exposed>0 && defence.Estimate(port.Zoning.Marked,0,out _,out _)==0,"coastal forecast");
            var drainSite=new Vector3(64,0,40);
            Check(defence.Site(drainSite,false,port.Roads,out var drain)==null && port.Budget.Protect(drain),"place storm drain");
            Check(defence.Estimate(port.Zoning.Marked,reach,out _,out int avoided)<cost && avoided>0,"storm drain effectiveness");
            Check(defence.Site(drainSite,false,port.Roads,out _)!=null,"no overlapping grates");
            var shore=new Vector3(Waterfront.BankX(-40),0,-40);
            Check(defence.Site(shore,true,port.Roads,out var wall)==null && port.Budget.Protect(wall),"seawall placement");
            Check(defence.Risk(shore-Vector3.right*5,reach)==0,"seawall shelters coast");
            int cleanup=defence.Settle(port.Zoning.Marked,6);
            Check(cleanup+defence.Prevented==cost,"cleanup accounting");
            var recovered=port.Capture(Vector3.zero,35).Restore().Budget;
            Check(recovered.Flood.Works.Count==2 && recovered.Flood.LastBill==cleanup,"defences restore");
            recovered.Undo(_=>recovered.Flood.Undo());
            Check(recovered.Flood.Works.Count==1 && defence.Works.Count==2,"seawall undo and independent saves");
            Debug.Log("FLOOD PROTECTION VERIFIED: exposure, drains, seawalls, restoration and cleanup");
            var town=ExampleTown.Create();
            var council=town.Council;
            Check(council.Sign(Petition.Employment,town) && !council.Sign(Petition.GreenSpace,town),"single pledge");
            var hold=town.Capture(Vector3.zero,30);
            town=hold.Restore(); council=town.Council;
            Check(council.Active && council.Served(town.People.People)==0,"pledge save and load");
            var jobs=town.People.People.First(p=>p.Work!=null).Work;
            foreach (var p in town.People.People) if (council.Signed(p)) p.Work=jobs;
            void Month() { town.Budget.Advance(30,town.Zoning.Marked,new StreetRoutes()); }
            Month();
            Check(council.Review(town)==null && council.Data.streak==1 && council.Review(town)==null,"one review per month");
            Month(); long balance=town.Budget.Cash;
            int match=CityCouncil.Reward(council.Goal);
            Check(council.Review(town)!=null && town.Budget.Cash==balance+match && !council.Active && council.Review(town)==null,"one payment");
            town=hold.Restore(); council=town.Council;
            for (int i=0;i<6;i++) { Month(); council.Review(town); }
            Check(!council.Active && council.Data.missed==1 && !council.Sign(Petition.Employment,town),"expiry and cooling period");
            Debug.Log("COUNCIL VERIFIED: original petitioners, review, award and expiry");
            var books=ExampleTown.Create();
            var bgt=books.Budget;
            bgt.Ledger.Limit(1000,bgt.Cash);
            Check(!bgt.Ledger.ShouldPause(1500) && bgt.Ledger.ShouldPause(1000) && !bgt.Ledger.ShouldPause(900) &&
                !bgt.Ledger.ShouldPause(1050) && bgt.Ledger.ShouldPause(990),"edge-triggered low cash alarm");
            bgt.Borrow(); bgt.CollectFare(11); bgt.MatchGrant(350);
            bgt.Advance(15.0,books.Zoning.Marked);
            books=books.Capture(Vector3.zero,32).Restore(); bgt=books.Budget;
            bgt.ChangeRate(BuildTool.Residential,1);
            bgt.Advance(15,books.Zoning.Marked);
            var statement=bgt.Ledger.past.Single();
            Check(statement.borrowed==5000 && statement.principal==500 && statement.grants==350 && statement.fares==11 && statement.opening==50000 && statement.opening+statement.Change==statement.closing && statement.closing==bgt.Cash,"reconciled statement");
            bgt.PayOffOldest();
            bgt.Advance(390,books.Zoning.Marked);
            Check(bgt.Ledger.past.Count==12 && bgt.Ledger.past.All(m=>m.opening+m.Change==m.closing),"rolling year history");
            Debug.Log("LEDGER VERIFIED: low cash, mixed receipts, borrowing, mid-month restore and reconciliation");
            var merge=new LaneTraffic();
            var carA=new Vector3(-31.501f,0,-1.4f);
            var carB=new Vector3(-31.166f,0,-.769f);
            var join=new Vector3(.735f,0,-.678f).normalized;
            merge.Add(carA,Vector3.right,0); merge.Add(carB,join,0);
            Check(merge.Limit(carA,Vector3.right,8)>0 || merge.Limit(carB,join,8)>0,"converging cars cannot mutually yield");
            merge.Clear(); merge.Add(Vector3.right*2,Vector3.right,0);
            Check(merge.Limit(Vector3.zero,Vector3.right,8)==0,"same lane queue still stops");
            var hub=ExampleTown.Meridian();
            var footTest=new StreetRoutes();
            footTest.Rebuild(hub.Roads,hub.Zoning);
            var access=new WalkAccess { Limit=20 };
            access.Survey(hub.Zoning,footTest.Feet,0);
            Check(access.Total==58 && access.Selected!=null && access.Served<58,"walking coverage by household");
            int shortWalk=access.Served;
            access.NextGap();
            Check(!access.Within(access.Selected,0),"locate long walk");
            access.Limit=65; access.Tally();
            Check(access.Served>shortWalk,"longer walking budget");
            foreach (var home in access.Homes)
            foreach (var destination in home.Near)
                Check(destination.site!=null && footTest.Feet.Path(home.Lot.StreetAddress,destination.site.StreetAddress)!=null,"routes to all five daily needs");
            access.Survey(hub.Zoning,new FootRoutes(),1);
            Check(access.Served==0 && access.Selected.Near.All(d=>d.site==null),"no street means no access");
            Debug.Log("WALKING VERIFIED: five destination types, distances, route tracing and disconnected sites");
            var pixels=CityAtlas.Survey(hub);
            Check(pixels.Contains((byte)6) && pixels.Contains((byte)9) && pixels.Contains((byte)12),"atlas zones and metro");
            hub.Statistics.Record(1,hub.Budget,hub.People,hub.Buses,new TrafficSurvey(),hub);
            var archive=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(hub.Capture(Vector3.zero,30))).Restore().Statistics.Months[0].atlas;
            Check(CityAtlas.Read(archive).SequenceEqual(pixels) && CityAtlas.Read("not a map")==null && CityAtlas.Read(null)==null,"city atlas round trip and legacy saves");
            Debug.Log("ATLAS VERIFIED: month map, land use, metro and save restoration in "+archive.Length+" characters");
            var grid=hub.Zoning.Utilities;
            Check(grid.Power.Served==grid.Power.Demand && grid.Sewage.Served==grid.Sewage.Demand && grid.Water.Served==grid.Water.Demand,"Meridian initial service coverage");
            var launch=hub.Capture(Vector3.zero,40).Restore();
            for (int tick=0;tick<1200;tick++) { launch.Buses.Step(.1f); launch.People.Step(.1f); }
            Debug.Log("MERIDIAN SERVICE TEST: "+launch.Buses.Lines[1].Boardings+" metro, "+launch.Buses.Lines[0].Boardings+" bus, "+launch.People.BikeTrips+" bike");
            Check(launch.Buses.Lines[1].Boardings>0 && launch.People.BikeTrips>0,"Meridian modal split");
            var diary=launch.Capture(Vector3.zero,40).Restore();
            Check(diary.People.People.Any(p=>p.Trips.Any(t=>t.mode=="Bike")) &&
                diary.People.People.Any(p=>p.Trips.Any(t=>t.mode=="Metro")) &&
                diary.People.People.All(p=>p.Trips.Count<=5 && p.Trips.All(t=>t.seconds>=t.waiting && t.seconds>0)),"bounded journey logs and wait times");
            Debug.Log("DIARY VERIFIED: bikes, metro, timing and save recovery");
            var air=hub.Aviation;
            var terminal=air.Data.fields.Single();
            Check(terminal.Connected && hub.Zoning.PeakSize>=32 && hub.Buses.Lines.Count==2,"Meridian transport");
            terminal.scheduled=CityAviation.Route.Freight;
            terminal.outbound[(int)Cargo.Goods]=3;
            air.Step(6);
            Check(terminal.arrivals==1 && terminal.guests==8 && terminal.Stock(Cargo.Crops)==3 && terminal.onboard[(int)Cargo.Goods]==3,"air arrival");
            var copyHub=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(hub.Capture(Vector3.zero,35))).Restore();
            air=copyHub.Aviation; terminal=air.Data.fields.Single();
            air.Step(16);
            Check(terminal.exports==3 && air.SettleExports(4)==3 && air.SettleExports(4)==0,"flown cargo paid exactly once");
            air.Step(16);
            Check(terminal.arrivals==2 && terminal.active==CityAviation.Route.Freight && terminal.guests==8 && terminal.Stock(Cargo.Crops)==12,"new route at next flight");
            Debug.Log("MERIDIAN AND AVIATION VERIFIED: "+hub.People.People.Count+" residents, "+hub.Budget.Cash+" cash, "+hub.Zoning.PeakSize+" lots");
            var finder=ToolFinder.Items;
            Check(finder.Count>85 && finder.Any(i=>i.Matches(new[]{"subway"}) && i.Action==PlanningAction.Metro) &&
                finder.Any(i=>i.Matches(new[]{"garbage","dump"}) && i.Tool==BuildTool.Landfill),"search by common words");
            Debug.Log("TRIAL AND TOOL DIRECTORY VERIFIED: "+finder.Count+" entries");
            Debug.Log("CIVIC VERIFIED: metro construction, operations, riders and persistence");
        }
    }
}
#endif
