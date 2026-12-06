#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class StationOperationsChecks
    {
        static void Check(bool value,string reason) { if (!value) throw new Exception(reason); }
        [MenuItem("City Foundry/Tests/Check station operations and tourism")]
        public static void Run()
        {
            var world=ExampleTown.Crossing(); var rail=world.Zoning.Rail; var service=rail.Region;
            var passenger=service.Platforms.Single(p=>p.service==RegionalRail.Service.Passenger);
            var freight=service.Platforms.Single(p=>p.service==RegionalRail.Service.Freight);
            var garden=world.Zoning.Marked.Single(s=>s.PropertyName=="Founders Gardens");
            var board=new RegionalRail.Call[3];
            Check(service.Forecast(board)==3 && board[0].stop==passenger && board[1].stop==freight && board[2].stop==passenger,"Scheduled calls rotate across the regional stations");
            world.Budget.Events.Schedule(garden,world.Budget.Month,8);
            float first=board[0].seconds; rail.Advance(0);
            service.Forecast(board); Check(Mathf.Abs(board[0].seconds-first)<.001f,"Arrival estimate respects pause");
            rail.Advance(first+.05f); service.Forecast(board);
            Check(board[0].atPlatform && passenger.visitors==6 && passenger.crops==0 && passenger.goods==0 && passenger.tour!=null,"Passenger station starts a sightseeing tour without unloading goods");
            Check(passenger.tour.Name==garden.PropertyName,"Travelers choose the nearby named garden: "+passenger.tour.Name);
            var position=passenger.tour.Position;
            rail.Advance(.5f); Check(Vector3.Distance(passenger.tour.Position,position)>.5f,"Visitors move along the walking network");
            CitySave.World Reload()=>JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(world.Capture(default,30))).Restore();
            var restored=Reload();
            var saved=restored.Zoning.Rail.Region.At(passenger.cell);
            Check(saved.name==passenger.name && saved.service==passenger.service && saved.tour!=null && Vector3.Distance(saved.tour.Position,passenger.tour.Position)<.05f,"Station configuration and tour restore mid-walk");
            for (int i=0;i<60 && passenger.tour.stage==SightseeingTrip.Stage.Outbound;i++) rail.Advance(.5f);
            Check(passenger.tour.stage==SightseeingTrip.Stage.AtVenue && garden.Visitors==6 && passenger.admissionIncome==24 &&
                world.Budget.Tourism.pendingIncome==24 && world.Budget.Tourism.totalGuests==6 && world.Budget.Events.Pending==48,"One admission per person at the destination");
            restored=Reload(); saved=restored.Zoning.Rail.Region.At(passenger.cell);
            restored.Zoning.Rail.Advance(2);
            Check(saved.admissionIncome==24 && restored.Budget.Tourism.pendingIncome==24 && restored.Budget.Events.Pending==48,"Reloading inside the venue never charges twice");
            passenger.service=RegionalRail.Service.Freight;
            for (int i=0;i<220 && service.Departed==0;i++) rail.Advance(1);
            Check(service.Departed==6 && passenger.visitors==0 && freight.visitors==0,"Former passengers can go home after switching a platform to freight");
            Check(freight.Stock(Cargo.Timber)>0 && freight.crops==0,"Timber contract supplies the freight platform");
            int timber=freight.Stock(Cargo.Timber); freight.order=Cargo.Ore;
            rail.Advance(200); Check(freight.Stock(Cargo.Ore)>0 && freight.Stock(Cargo.Timber)==timber,"Changing the order preserves earlier stock");
            var isolated=new CitySave.World(); var z=isolated.Zoning; var roads=isolated.Roads;
            var stop=new Vector2Int(-17,8);
            Check(z.Rail.PlaceTrack(RegionalRail.Gate,stop,roads,z.Marked) && z.Rail.PlaceStation(stop,roads,z.Marked),"Warehouse siding");
            roads.Place(new(-23,4),new(-11,4)); z.Survey(roads);
            var warehouse=z.Available.First(s=>s.Center.z<16 && s.Accepts(BuildTool.Warehouse));
            Check(z.Mark(warehouse,BuildTool.Warehouse,0),"Regional-only receiving warehouse"); z.Grow(20);
            var streets=new StreetRoutes(); streets.Rebuild(roads,z); isolated.RailPeople.Bind(z.Rail,streets.Feet);
            warehouse.Supply=Supply.All; warehouse.WarehouseCargo=Cargo.Ore; warehouse.BuyReserve=true;
            var terminal=z.Rail.Region.At(stop); terminal.service=RegionalRail.Service.Freight; terminal.order=Cargo.Ore;
            z.Rail.Advance(60); var trade=isolated.Budget.Trade;
            trade.Settle(1,180,z.Marked,streets);
            Check(warehouse.FreightStock==2 && trade.Imported[(int)Cargo.Ore]==2 && trade.ImportCost==180 && terminal.Stock(Cargo.Ore)==2,"Warehouse buys only funded units of its chosen resource by rail");
            warehouse.WarehouseMode=WarehouseMode.Liquidate; trade.Settle(2,0,z.Marked,streets);
            Check(warehouse.FreightStock==0 && terminal.WaitingCargo==2 && trade.ExportIncome==0,"Rail-only warehouse stages its liquidation for pickup");
            z.Rail.Advance(100); trade.Settle(3,0,z.Marked,streets);
            Check(trade.Exported[(int)Cargo.Ore]==2 && trade.ExportIncome==76,"Pay warehouse export revenue after collection");
            Debug.Log("STATION OPERATIONS VERIFIED: service roles, timetables, walking tourists, admissions, cargo contracts and warehouses");
        }
    }
}
#endif