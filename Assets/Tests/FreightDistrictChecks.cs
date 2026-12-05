#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class FreightDistrictChecks
    {
        [MenuItem("City Foundry/Tests/Check resources and freight warehouses")]
        public static void Run()
        {
            void Check(bool ok,string why) { if (!ok) throw new Exception(why); }
            var deposits=new NaturalResources();
            Check(deposits.Yield(new(-32,0,-21),Cargo.Crops)>deposits.Yield(new(-120,0,-125),Cargo.Crops),"Fertile land increases production");
            var mine=new BuildingLot(new(-47,0,30),Vector3.right,Vector3.forward,2); mine.Mark(BuildTool.Mine,0);
            int original=deposits.Remaining(mine.Center,Cargo.Ore); Check(original>100,"Ore seam on the map");
            int removed=0;
            for (int i=0;i<700;i++) removed+=deposits.Harvest(mine,2);
            Check(removed==original && deposits.Yield(mine.Center,Cargo.Ore)==0,"Shared reserve is finite");
            var copied=new NaturalResources(); copied.Restore(deposits.Save());
            Check(copied.Remaining(mine.Center+Vector3.right*.1f,Cargo.Ore)==0,"Reserve survives rebuilding and saving");
            var w=ExampleTown.Freight(); var rail=w.Zoning.Rail; var freight=w.RailCargo;
            var source=w.Zoning.Marked.Single(s=>s.Use==BuildTool.Warehouse && s.WarehouseMode==WarehouseMode.Ship);
            var dest=w.Zoning.Marked.Single(s=>s.Use==BuildTool.Warehouse && s.WarehouseMode==WarehouseMode.Receive);
            Check(rail.Stations.Count==2 && rail.Trains.Count==1 && freight.Stop(source,out var a) && freight.Stop(dest,out var b) && a!=b,"Paired freight terminals");
            Check(!Warehousing.ChangeCargo(source,Cargo.Ore),"Cargo type locked by inventory");
            for (int i=0;i<1400 && freight.Count==0;i++) rail.Advance(.05f);
            Check(source.FreightStock==4 && source.OutgoingCargo==8 && dest.IncomingCargo==8 && dest.FreightStock==0,"Wagon loads and reserves receiving space");
            var snapshot=w.Capture(Vector3.zero,30); var other=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(snapshot)).Restore();
            Check(other.RailCargo.Count==1 && other.RailCargo.Shipments.Single().Count==8,"In-flight rail cargo persists");
            for (int i=0;i<1400 && freight.Count>0;i++) rail.Advance(.05f);
            Check(dest.FreightStock==8 && dest.IncomingCargo==0 && source.OutgoingCargo==0 && freight.Delivered[0]==8,"Actual arrival transfers stock");
            var oldSource=other.RailCargo.Shipments.Single().Source;
            other.Zoning.Rail.Undo(BuildTool.RailStation); other.RailCargo.Bind(other.Zoning.Rail,other.Zoning.Marked);
            Check(other.RailCargo.Count==0 && oldSource.FreightStock==12 && oldSource.OutgoingCargo==0,"Broken railway returns shipment without duplication");
            var streets=new StreetRoutes(); streets.Rebuild(w.Roads,w.Zoning);
            dest.WarehouseMode=WarehouseMode.Liquidate;
            w.Budget.Advance(CityBudget.MonthSeconds,w.Zoning.Marked,streets);
            Check(dest.FreightStock==0 && w.Budget.Trade.Exported[0]>=7 && w.Budget.Trade.ExportIncome>0,"Stored goods sell at settlement");
            Check(Warehousing.ChangeCargo(dest,Cargo.Ore),"Empty warehouse can change specialization");
            dest.BuyReserve=true; dest.WarehouseMode=WarehouseMode.Buffer;
            w.Budget.Advance(CityBudget.MonthSeconds,w.Zoning.Marked,streets);
            Check(dest.FreightStock==4 && w.Budget.Trade.Imported[(int)Cargo.Ore]>=4 && w.Budget.Trade.ImportCost>=360,"Optional reserve purchases are billed");
            Debug.Log("RESOURCE DEPLETION, WAREHOUSING, FREIGHT TRAINS, MANIFESTS AND STOCK SALES VERIFIED");
        }
    }
}
#endif
