#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class HarborChecks
    {
        static void Check(bool ok,string message) { if (!ok) throw new Exception("Harbor: "+message); }
        static CitySave.World Reload(CitySave.World w)=>JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(w.Capture(default,30))).Restore();
        [MenuItem("City Foundry/Tests/Check waterfront transportation")]
        public static void Run()
        {
            var w=new CitySave.World(); var z=w.Zoning; var roads=w.Roads; var h=w.Harbor;
            Check(roads.Place(new(14,-14),new(14,-2)) && roads.Place(new(16,2),new(16,14)),"two disconnected waterfront streets");
            z.Survey(roads);
            Check(z.ProjectSite(BuildTool.CruisePier,Vector2Int.zero,roads)==null && z.ProjectSite(BuildTool.CargoPier,new(18,25),roads)==null,"inland and unowned sites refused");
            BuildingLot Pier(BuildTool kind,int row)
            {
                var key=RoadNetwork.Snap(new Vector3(CoastalMap.Coast(row*4),0,row*4));
                var site=z.ProjectSite(kind,key,roads);
                Check(site!=null && w.Budget.Purchase(kind,CityBudget.UnitPrice(kind),()=>z.MarkField(site,kind,0,roads)),"build "+kind);
                Check(z.ProjectSite(kind,key,roads)==null,"occupied quay refused");
                return z.Marked.Last();
            }
            var south=Pier(BuildTool.FerryPier,-10); Pier(BuildTool.FerryPier,10);
            var cargo=Pier(BuildTool.CargoPier,-5); Pier(BuildTool.CruisePier,5);
            BuildingLot Lot(BuildTool kind,int x,int row)
            {
                var pt=new Vector3(x,0,row*4);
                var site=z.Available.Where(l=>l.Accepts(kind) && l.Center.x<x && Mathf.Sign(l.Center.z)==Mathf.Sign(row))
                    .OrderBy(l=>(pt-l.Center).sqrMagnitude).First();
                Check(z.Mark(site,kind,0),"zone "+kind); return site;
            }
            var home=Lot(BuildTool.Residential,56,-10); var shop=Lot(BuildTool.Commercial,64,10);
            var warehouse=Lot(BuildTool.Warehouse,56,-5); var park=Lot(BuildTool.Garden,64,5);
            z.Grow(20); var g=new StreetRoutes(); g.Rebuild(roads,z); h.Bind(z,g);
            Check(h.Data.ports.Count==4 && h.Data.ports.All(p=>p.connected),"every pier has an entrance");
            var port=h.Get(RoadNetwork.Snap(cargo.Center)); port.order=Cargo.Ore;
            warehouse.Supply=Supply.All; warehouse.BuyReserve=true; warehouse.WarehouseCargo=Cargo.Ore;
            var trade=w.Budget.Trade;
            trade.Settle(1,1000,z.Marked,g); Check(warehouse.FreightStock==0,"stock requires an actual delivery");
            w.People.Buses=w.Buses; w.People.Refresh(z,roads,g,false);
            var person=w.People.People.Single();
            Check(!g.RoundTrip(home,shop) && person.Work==shop,"ferry connects home and work");
            bool rideSaved=false,worked=false,returned=false,visitSaved=false;
            for (int i=0;i<9000 && !(returned && visitSaved && h.Data.admissions>0);i++)
            {
                h.Advance(.05f); w.People.Step(.05f);
                if (!rideSaved && person.Ticket?.Stage==RideStage.Riding)
                {
                    var restored=Reload(w); var passenger=restored.People.People.Single();
                    Check(passenger.Ticket?.Ferry==restored.Harbor && passenger.Ticket.Stage==RideStage.Riding && restored.Budget.PendingFares==CityHarbor.Fare,"save an aboard resident and fare");
                    rideSaved=true;
                }
                if (!visitSaved && h.Data.tour?.stage==SightseeingTrip.Stage.AtVenue)
                {
                    var restored=Reload(w); var income=restored.Budget.Tourism.pendingIncome;
                    Check(restored.Harbor.Data.tour?.stage==SightseeingTrip.Stage.AtVenue,"restore shore excursion");
                    restored.Harbor.Advance(.2f);
                    Check(restored.Budget.Tourism.pendingIncome==income,"restoring does not repeat admissions");
                    visitSaved=true;
                }
                worked|=person.Site==shop && person.Purpose==Errand.Work;
                returned|=worked && person.Site==home && person.CarSite==home;
            }
            Check(rideSaved && returned && h.Data.completed>=2,"round trip commute");
            Check(visitSaved && park.Visitors>=16 && h.Data.admissions>=64 && w.Budget.Tourism.pendingIncome==h.Data.guests*5+h.Data.admissions,"cruise landing and actual garden admissions");
            var position=h.Data.freighter.position; h.Advance(0); Check(position==h.Data.freighter.position,"pause freezes ships");
            trade.Settle(2,180,z.Marked,g);
            Check(!warehouse.InterstateFreight && warehouse.FreightStock==2 && trade.ImportCost==180 && h.Data.imports==2,"buy delivered ore up to available cash");
            warehouse.WarehouseMode=WarehouseMode.Liquidate; trade.Settle(3,0,z.Marked,g);
            Check(port.WaitingCargo==2 && trade.ExportIncome==0,"warehouse stages unpaid exports");
            for (int i=0;i<3000 && h.Data.manifest[(int)Cargo.Ore]==0;i++) h.Advance(.1f);
            Check(h.Data.manifest[(int)Cargo.Ore]==2 && h.Data.exports==0,"freighter collects exports");
            var copy=Reload(w); var hc=copy.Harbor;
            for (int i=0;i<3000 && hc.Data.exports==0;i++) hc.Advance(.1f);
            Check(hc.Data.exports==2 && hc.SettleExports((int)Cargo.Ore)==2 && hc.SettleExports((int)Cargo.Ore)==0,"saved manifest settles once on reaching outside waters");
            for (int i=0;i<3000 && h.Data.exports==0;i++) h.Advance(.1f);
            trade.Settle(4,0,z.Marked,g); Check(trade.ExportIncome==76,"sea exports enter city trade accounts");
            var ticket=h.Find(home,shop,g); h.Register(ticket);
            z.Demolish(south,roads); g.Rebuild(roads,z); h.Bind(z,g); h.Advance(.1f);
            Check(ticket.Stage==RideStage.Cancelled && h.Data.ferry.phase==CityHarbor.Phase.Idle,"pier removal cancels ferry service");
            z.RestoreDemolition(roads); g.Rebuild(roads,z); h.Bind(z,g); Check(h.Find(home,shop,g)!=null,"rebuilt pier reconnects");
            var old=new CitySave.World().Capture(default,30); old.harbor=null;
            Check(old.Restore().Harbor.Data.ports.Count==0,"older cities start without ports");
            var example=ExampleTown.Harbor();
            Check(example.Harbor.Data.ports.Count==4 && example.Harbor.Data.ports.All(p=>p.connected),"Gull Harbor terminals");
            Check(example.Zoning.Marked.Where(l=>CityBudget.IsZone(l.Use)).All(l=>l.Supply==Supply.All),"Gull Harbor utilities");
            var townStreets=new StreetRoutes(); townStreets.Rebuild(example.Roads,example.Zoning); example.Harbor.Bind(example.Zoning,townStreets);
            for (int month=1;month<=5;month++)
            {
                for (int tick=0;tick<300;tick++) { example.Harbor.Advance(.1f); example.People.Step(.1f); }
                example.Budget.Trade.Settle(month,10000,example.Zoning.Marked,townStreets);
            }
            var demo=example.Harbor.Data;
            Check(demo.boardings>0 && demo.imports>0 && demo.exports>0 && demo.admissions>0,"example demonstrates ferries, imports, exports and tourism");
            Debug.Log("HARBOR VERIFIED: placement, ferry commute, paid sea trade, cruise visits, pause, demolition and save/load.");
        }
    }
}
#endif
