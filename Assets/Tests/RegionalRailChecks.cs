#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class RegionalRailChecks
    {
        [MenuItem("City Foundry/Tests/Check outside railway")]
        public static void Run()
        {
            void Check(bool pass,string message) { if (!pass) throw new Exception(message); }
            var w=new CitySave.World(); var roads=w.Roads; var z=w.Zoning;
            var rail=z.Rail; var service=rail.Region; var streets=new StreetRoutes();
            var gate=RegionalRail.Gate; var stop=new Vector2Int(-16,gate.y); var junction=stop+Vector2Int.left*2;
            var startingCash=w.Budget.Cash;
            rail.Advance(10); service.Pose(0,out var moving,out _);
            rail.Advance(0); service.Pose(0,out var paused,out _);
            Check(moving==paused && service.Calls==0 && startingCash==w.Budget.Cash,"Free outside train respects pause");
            Check(rail.PlaceTrack(junction,stop,roads,z.Marked) && rail.PlaceStation(stop,roads,z.Marked),"Local branch and one platform");
            rail.Advance(180); Check(service.Connected==0 && service.Calls==0,"A disconnected stop receives no service");
            Check(rail.PlaceTrack(gate,junction,roads,z.Marked),"Starting parcel connects to the outside turnout");
            rail.Advance(180); Check(service.Calls>0 && service.Arrived==0 && service.Delivered==0,"No unloading at an inaccessible platform");
            Check(roads.Place(new(-23,4),new(-10,4)),"Freight access street");
            z.Survey(roads);
            var site=z.Available.Where(l=>l.Center.z<16).OrderBy(l=>(l.Center-RoadNetwork.World(stop)).sqrMagnitude).First();
            Check(z.Mark(site,BuildTool.Industrial,0),"Place a factory on the isolated street");
            z.Grow(20); streets.Rebuild(roads,z); w.RailPeople.Bind(rail,streets.Feet);
            Check(streets.Feet.FreightEntrances.ContainsKey(stop) && !site.InterstateFreight,"Regional rail-only freight market");
            for (int i=0;i<200 && service.Arrived==0;i++) rail.Advance(1);
            var stored=service.Platforms.Single();
            Check(stored.crops==4 && stored.goods==4 && stored.visitors==6 && w.Budget.Tourism.totalGuests==6,"Unload passengers and freight at the first call");
            site.Supply=Supply.All; var trade=w.Budget.Trade;
            trade.Settle(1,0,z.Marked,streets);
            Check(stored.crops==4 && trade.IdleFactories==1,"Unfunded customers cannot consume rail stock");
            trade.Settle(2,1000,z.Marked,streets);
            Check(trade.ImportCost==90 && trade.Imported[(int)Cargo.Crops]==1 && trade.Made[(int)Cargo.Goods]==2 &&
                stored.crops==3 && stored.WaitingCargo==2 && trade.ExportIncome==0,"Charge for rail input and stage the produced export");
            var save=w.Capture(RoadNetwork.World(stop),32);
            var restored=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(save)).Restore();
            var copy=restored.Zoning.Rail.Region;
            var dwellCalls=copy.Calls; restored.Zoning.Rail.Advance(.1f);
            Check(copy.Calls==dwellCalls && copy.Arrived==6 && copy.Platforms[0].WaitingCargo==2,"Loading at a stop cannot duplicate a passenger or crate");
            save.regionalRail=null; Check(save.Restore().Zoning.Rail.Region.Connected==1,"Earlier city files acquire the outside service");
            rail.Undo(BuildTool.Track); rail.Advance(180);
            Check(service.Connected==0 && service.Departed==0 && service.Collected==0,"Cutting the branch stops all exchanges");
            Check(rail.PlaceTrack(gate,junction,roads,z.Marked) && service.Platforms.Single().WaitingCargo==2,"Reconnect and retain platform cargo");
            rail.Advance(180);
            Check(service.Departed>=6 && service.Arrived-service.Departed==6 && service.Collected==2,"Outbound train returns visitors and picks up freight");
            trade.Settle(3,0,z.Marked,streets);
            Check(trade.Exported[(int)Cargo.Goods]==2 && trade.ExportIncome==84,"Regional export income settled after collection");
            trade.Settle(4,0,z.Marked,streets); Check(trade.ExportIncome==0,"Single export payment");
            Check(rail.PlaceStation(junction,roads,z.Marked),"Add a second regional stop");
            streets.Rebuild(roads,z); w.RailPeople.Bind(rail,streets.Feet);
            rail.Advance(400);
            Check(rail.Trains.Count==1 && service.Connected==2 && service.Platforms.All(p=>p.visitors==6),"Both regional stops and local shuttle operate together");
            Check(roads.Place(new(-12,-8),new(-6,-8)),"Street on a separate road network");
            z.Survey(roads);
            var localShop=z.Available.First(l=>l.FrontageRoad==0 && l.Center.z<16);
            Check(z.Mark(localShop,BuildTool.Commercial,0),"Shop with a drivable route to rail");
            var isolatedShop=z.Available.First(l=>l.FrontageRoad==1);
            Check(z.Mark(isolatedShop,BuildTool.Commercial,0),"Shop on a disconnected street");
            z.Grow(20); streets.Rebuild(roads,z); w.RailPeople.Bind(rail,streets.Feet);
            localShop.Supply=isolatedShop.Supply=Supply.All; site.Supply=0;
            trade.Settle(5,1000,z.Marked,streets);
            Check(trade.Imported[(int)Cargo.Goods]==1 && trade.ImportCost==70 && !localShop.FreightIdle &&
                isolatedShop.FreightIdle,"Finished goods reach only shops with a return route");
            Debug.Log("REGIONAL RAIL VERIFIED: through traffic, station access, visitors, import and export settlement, reconnection and saves");
        }
    }
}
#endif
