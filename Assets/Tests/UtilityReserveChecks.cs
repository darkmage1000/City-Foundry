#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class UtilityReserveChecks
    {
        [MenuItem("City Foundry/Tests/Check utility reserves")]
        public static void Run()
        {
            void Check(bool yes,string why) { if (!yes) throw new Exception(why); }
            var manager=new CityServices(); var lots=new List<BuildingLot>(); var net=new Dictionary<BuildingLot,int>();
            BuildingLot Add(BuildTool use,int network=1)
            {
                var l=new BuildingLot(Vector3.right*lots.Count*4,Vector3.right,Vector3.forward,2);
                l.Mark(use,0); l.Grow(20); lots.Add(l); net[l]=network; return l;
            }
            var solar=Add(BuildTool.SolarArray); var battery=Add(BuildTool.Battery);
            var pump=Add(BuildTool.Water); var tower=Add(BuildTool.WaterTower); var house=Add(BuildTool.Residential);
            var isolated=Add(BuildTool.Battery,2); var isolatedHome=Add(BuildTool.Residential,2);
            void Survey()=>manager.Recalculate(lots,net,net);
            Survey(); Check(battery.Reserve==0 && tower.Reserve==0,"New stores start empty");
            manager.AdvanceReserves(0); Survey(); Check(battery.Reserve==0,"Paused surveys do not fill storage");
            manager.AdvanceReserves(10);
            Check(battery.Reserve==240 && tower.Reserve==320 && isolated.Reserve==0 && (isolatedHome.Supply&Supply.Power)==0,"Only connected surplus fills stores");
            manager.SolarOutput=0; Survey();
            Check(battery.StorageFlow==-2 && (house.Supply&Supply.Power)!=0,"Battery supplies the house and pump after sunset");
            net.Remove(pump); Survey(); int original=tower.Reserve;
            Check(tower.StorageFlow==-1 && (house.Supply&Supply.Water)!=0,"Gravity storage supplies water during pump outage");
            manager.AdvanceReserves(10); Check(tower.Reserve==original-10 && battery.Reserve==230,"Deliveries draw down the inventory once per second");
            battery.StorageMode=ReserveMode.ChargeOnly; Survey();
            Check((house.Supply&Supply.Power)==0 && battery.StorageFlow==0,"Held reserve is protected");
            battery.StorageMode=ReserveMode.Automatic; Survey(); manager.AdvanceReserves(1200);
            Check(battery.Reserve==0 && tower.Reserve==0 && (house.Supply&(Supply.Power|Supply.Water))==0,"Empty stores stop serving");
            var w=ExampleTown.Freight(); var store=w.Zoning.Utilities.Stores[0];
            w.Zoning.Utilities.AdvanceReserves(1.5f); store.StorageMode=ReserveMode.DischargeOnly;
            var restored=w.Capture(default,30).Restore(); var copy=restored.Zoning.Utilities.Stores[0];
            Check(copy.Reserve==store.Reserve && copy.StorageMode==store.StorageMode && Math.Abs(restored.Zoning.Utilities.ReserveClock-.5)<.001,"Stock, mode and partial tick persist");
            Debug.Log("NETWORK-SPECIFIC POWER AND WATER RESERVES, OUTAGES, POLICIES AND STORED BALANCES VERIFIED");
        }
    }
}
#endif
