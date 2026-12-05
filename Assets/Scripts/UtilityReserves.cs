using System;
using System.Collections.Generic;

namespace CityFoundry
{
    internal enum ReserveMode { Automatic, ChargeOnly, DischargeOnly }
    internal static class UtilityReserve
    {
        public static bool IsStore(BuildTool use)=>use==BuildTool.Battery || use==BuildTool.WaterTower;
        public static int Capacity(BuildTool use)=>use==BuildTool.Battery?720:960;
        public static int Transfer(BuildTool use)=>use==BuildTool.Battery?24:32;
        public static string Name(BuildTool use)=>use==BuildTool.Battery?"Battery station":"Water tower";
        public static string Status(BuildingLot s)=>s.StorageFlow>0?$"Charging +{s.StorageFlow}/s":s.StorageFlow<0?$"Supplying {-s.StorageFlow}/s":
            s.Reserve==0?"Empty":s.Reserve==Capacity(s.Use)?"Full":"Standing by";
    }
    internal sealed partial class CityServices
    {
        internal double ReserveClock;
        readonly List<BuildingLot> stores=new();
        IReadOnlyList<BuildingLot> networkLots;
        Dictionary<BuildingLot,int> powerMap,pipeMap;
        public IReadOnlyList<BuildingLot> Stores=>stores;
        int Rate(BuildingLot s)=>Funding.Capacity(s.Use==BuildTool.Battery?Department.Electricity:Department.Water,UtilityReserve.Transfer(s.Use));
        int Available(BuildingLot s)=>s.StorageMode==ReserveMode.ChargeOnly?0:Math.Min(Rate(s),s.Reserve);
        int Intake(BuildingLot s)=>s.StorageMode==ReserveMode.DischargeOnly?0:Math.Min(Rate(s),UtilityReserve.Capacity(s.Use)-s.Reserve);
        void RegisterStore(BuildingLot s,District power,District pipes)
        {
            bool battery=s.Use==BuildTool.Battery;
            var meter=battery?power.Power:pipes.Water; var group=battery?power.Batteries:pipes.Towers;
            group.Add(s); stores.Add(s); s.StorageFlow=0;
            s.Supply=battery?Supply.Power:Supply.Water;
            meter.Capacity+=Available(s);
        }
        void PlanStorage(List<BuildingLot> group,Meter meter)
        {
            if (group.Count==0) return;
            int generation=meter.Capacity;
            foreach (var s in group) generation-=Available(s);
            int shortage=Math.Max(0,meter.Served-generation);
            int excess=Math.Max(0,generation-meter.Demand);
            foreach (var s in group)
            {
                if (shortage>0) { int draw=Math.Min(Available(s),shortage); shortage-=draw; s.StorageFlow=-draw; }
                else { int charge=Math.Min(Intake(s),excess); excess-=charge; s.StorageFlow=charge; }
            }
        }
        public void RefreshCapacity()
        {
            if (networkLots!=null) Recalculate(networkLots,powerMap,pipeMap);
        }
        // A utility tick is one city second. Repeated surveys only forecast flow. They never create stored units.
        public bool AdvanceReserves(float dt)
        {
            if (dt<=0 || stores.Count==0) return false;
            ReserveClock+=dt; bool capacityChanged=false;
            while (ReserveClock>=1)
            {
                ReserveClock-=1; bool changed=false;
                foreach (var s in stores)
                {
                    int before=Available(s),intake=Intake(s);
                    if (s.Use==BuildTool.WaterTower)
                    {
                        if (s.StorageFlow>0) s.StoredContaminant+=s.StorageFlow*s.RefillPollution;
                        else if (s.StorageFlow<0 && s.Reserve>0) s.StoredContaminant*=((double)s.Reserve+s.StorageFlow)/s.Reserve;
                    }
                    s.Reserve=Math.Clamp(s.Reserve+s.StorageFlow,0,UtilityReserve.Capacity(s.Use));
                    changed|=before!=Available(s) || intake!=Intake(s);
                }
                if (changed) { Recalculate(networkLots,powerMap,pipeMap); capacityChanged=true; }
            }
            return capacityChanged;
        }
    }
}
