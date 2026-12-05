using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class CitySanitation
    {
        public const int CycleSeconds = 10, DumpStorage = 360, DumpIntake = 24, BurnRate = 32, UnlockSize = 24;
        internal MunicipalFleet Fleet;
        internal void RecordPickup(BuildingLot site,int bins) { if (CityBudget.IsZone(site.Use)) Collected+=bins; }
        internal CityFunding Funding=new();
        public int Waiting { get; private set; }
        public int Stored { get; private set; }
        public int Capacity { get; private set; }
        public int Burned { get; private set; }
        public int Collected { get; private set; }
        public int ActiveBurners { get; private set; }
        double elapsed;
        int firstPickup;

        public static bool IsFacility(BuildTool use) => use == BuildTool.Landfill || use == BuildTool.Incinerator;
        public static bool IsView(BuildTool tool) => tool == BuildTool.Sanitation || IsFacility(tool);
        static int Output(BuildTool use) => use switch {
            BuildTool.Apartments => 4, BuildTool.ShoppingCenter => 6, BuildTool.Residential => 1, BuildTool.Commercial or BuildTool.Office => 2, BuildTool.OfficeTower => 5, BuildTool.Industrial or BuildTool.Mine or BuildTool.OilField => 3, BuildTool.Farm or BuildTool.Logging => 1, _ => 0
        };
        public static bool Online(BuildingLot lot) => lot.Completed && lot.StreetDistrict != 0 &&
            (lot.Use == BuildTool.Landfill || (lot.Use == BuildTool.Incinerator && (lot.Supply & Supply.Power) != 0));

        public void Refresh(IReadOnlyList<BuildingLot> lots)
        {
            Waiting = Stored = Capacity = ActiveBurners = 0;
            foreach (var lot in lots)
            {
                if (!lot.Completed) continue;
                if (lot.Use == BuildTool.Landfill) { Stored += lot.Trash; Capacity += DumpStorage; }
                else if (lot.Use == BuildTool.Incinerator && Online(lot)) ActiveBurners++;
                else if (CityBudget.IsZone(lot.Use)) Waiting += lot.Trash;
            }
        }

        public bool Advance(float seconds, IReadOnlyList<BuildingLot> lots)
        {
            elapsed += seconds;
            if (elapsed < CycleSeconds) return false;
            do
            {
                elapsed -= CycleSeconds;
                Collect(lots);
            } while (elapsed >= CycleSeconds);
            Refresh(lots);
            return true;
        }

        void Collect(IReadOnlyList<BuildingLot> lots)
        {
            Burned = Collected = 0;
            foreach (var lot in lots)
                if (lot.Completed)
                {
                    int bins=Output(lot.Use);
                    if ((lot.Policies & LocalPolicy.Recycling)!=0)
                    {
                        bins+=lot.RecyclingRemainder;
                        lot.RecyclingRemainder=bins%2;
                        bins/=2;
                    }
                    lot.Trash+=bins;
                }
            if (lots.Count == 0) return;
            if (Fleet!=null)
            {
                foreach (var facility in lots)
                {
                    if (facility.Use!=BuildTool.Incinerator || !Online(facility)) continue;
                    int bins=Mathf.Min(facility.Trash,Funding.Capacity(Department.Sanitation,BurnRate));
                    facility.Trash-=bins; Burned+=bins;
                }
                return;
            }
            // Burn incoming waste first. Spare furnace capacity can reclaim space at a connected dump.
            CollectAt(BuildTool.Incinerator, lots);
            CollectAt(BuildTool.Landfill, lots);
            firstPickup = (firstPickup + 1) % lots.Count;
        }

        void CollectAt(BuildTool use, IReadOnlyList<BuildingLot> lots)
        {
            foreach (var facility in lots)
            {
                if (facility.Use != use || !Online(facility)) continue;
                bool burns = use == BuildTool.Incinerator;
                int free = burns ? Funding.Capacity(Department.Sanitation,BurnRate) : Mathf.Min(Funding.Capacity(Department.Sanitation,DumpIntake), DumpStorage - facility.Trash);
                for (int i = 0; i < lots.Count && free > 0; i++)
                {
                    var lot = lots[(firstPickup+i) % lots.Count];
                    if (lot.StreetDistrict != facility.StreetDistrict || !CityBudget.IsZone(lot.Use)) continue;
                    int bins = Mathf.Min(free, lot.Trash);
                    lot.Trash -= bins;
                    free -= bins;
                    Collected += bins;
                    if (burns) Burned += bins;
                    else facility.Trash += bins;
                }
                if (!burns || free == 0) continue;
                foreach (var dump in lots)
                {
                    if (dump.Use != BuildTool.Landfill || dump.StreetDistrict != facility.StreetDistrict) continue;
                    int bins = Mathf.Min(free, dump.Trash);
                    dump.Trash -= bins;
                    Burned += bins;
                    free -= bins;
                    if (free == 0) break;
                }
            }
        }

        public static void ReturnStoredWaste(BuildingLot dump, IReadOnlyList<BuildingLot> lots)
        {
            if (dump.Use != BuildTool.Landfill || dump.Trash == 0) return;
            var producers = new List<BuildingLot>();
            foreach (var lot in lots)
                if (lot.Completed && CityBudget.IsZone(lot.Use) && lot.StreetDistrict == dump.StreetDistrict) producers.Add(lot);
            for (int i = 0; i < producers.Count; i++)
                producers[i].Trash += dump.Trash / producers.Count + (i < dump.Trash % producers.Count ? 1 : 0);
        }

        public static string Describe(BuildingLot lot,int burnRate=BurnRate)
        {
            if (lot == null || !lot.Zoned) return "Hover over a property to inspect its garbage.";
            if (!lot.Completed) return "Under construction";
            if (lot.Use == BuildTool.Landfill)
                return $"Landfill · {lot.Trash}/{DumpStorage} bins · " + (lot.Trash == DumpStorage ? "Full" : Online(lot) ? "Collecting" : "Needs road access");
            if (lot.Use == BuildTool.Incinerator)
                return Online(lot) ? $"Incinerator online · {burnRate} bins per collection" : "Incinerator offline · needs road access and electricity";
            return CityBudget.IsZone(lot.Use) ? $"{lot.Trash} bins waiting · {Output(lot.Use)} base bins per collection{((lot.Policies & LocalPolicy.Recycling)!=0 ? " · Recycling" : "")}" : "No garbage pickup at this site";
        }
    }
}
