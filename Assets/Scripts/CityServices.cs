using System;
using System.Collections.Generic;

namespace CityFoundry
{
    [Flags]
    internal enum Supply { None = 0, Power = 1, Water = 2, Sewage = 4, All = Power | Water | Sewage }

    internal sealed class CityServices
    {
        internal sealed class Meter
        {
            public int Capacity, Demand, Served;
            public float PeakLoad { get; private set; }
            public bool Allocate(int units)
            {
                Demand += units;
                if (Served + units > Capacity) return false;
                Served += units;
                return true;
            }
            public void Clear() { Capacity = Demand = Served = 0; PeakLoad = 0; }
            public void Add(Meter other)
            {
                Capacity += other.Capacity; Demand += other.Demand; Served += other.Served;
                if (other.Capacity>0) PeakLoad=Math.Max(PeakLoad,(float)other.Demand/other.Capacity);
            }
        }

        sealed class District
        {
            public readonly Meter Power = new(), Water = new(), Sewage = new();
        }

        public readonly Meter Power = new(), Water = new(), Sewage = new();
        public const int PlantCapacity = 160, WaterCapacity = 120, TreatmentCapacity = 120;
        internal CityFunding Funding=new();
        public int SolarOutput { get; set; }=40;
        public static bool IsFacility(BuildTool use) =>
            Renewables.Generator(use) || use == BuildTool.Water || use == BuildTool.Sewage;

        public static Supply Service(BuildTool use) => use switch
        {
            BuildTool.WindTurbine or BuildTool.SolarArray or BuildTool.Power => Supply.Power, BuildTool.Water => Supply.Water,
            BuildTool.Sewage => Supply.Sewage, _ => Supply.None
        };

        public static int Units(BuildTool use) => use switch {
            BuildTool.ShoppingCenter => 6, BuildTool.Apartments => 4, BuildTool.OfficeTower => 6, BuildTool.Industrial or BuildTool.Mine or BuildTool.OilField or BuildTool.College or BuildTool.Incinerator => 3,
            BuildTool.Commercial or BuildTool.Office or BuildTool.High => 2, _ => 1
        };

        public void Recalculate(IReadOnlyList<BuildingLot> lots, Dictionary<BuildingLot,int> power, Dictionary<BuildingLot,int> pipes)
        {
            Power.Clear(); Water.Clear(); Sewage.Clear();
            var districts = new Dictionary<int,District>();
            foreach (var lot in lots)
            {
                lot.Supply = Supply.None;
                if (!power.TryGetValue(lot, out int id)) continue;
                if (!districts.TryGetValue(id, out var district)) districts[id] = district = new();
                int pipeId = pipes[lot];
                if (!districts.ContainsKey(pipeId)) districts[pipeId] = new();
                if (Renewables.Generator(lot.Use))
                {
                    district.Power.Capacity += Funding.Capacity(Department.Electricity,Renewables.Capacity(lot,SolarOutput));
                    lot.Supply = Supply.Power;
                }
            }
            // Pumps and treatment works receive electricity before other buildings.
            foreach (var lot in lots)
            {
                if (lot.Use != BuildTool.Water && lot.Use != BuildTool.Sewage) continue;
                if (!power.TryGetValue(lot, out int id)) continue;
                var district = districts[id];
                if (!district.Power.Allocate(1)) continue;
                lot.Supply = Supply.Power | Service(lot.Use);
                if (lot.Use == BuildTool.Water) districts[pipes[lot]].Water.Capacity += Funding.Capacity(Department.Water,WaterCapacity);
                else districts[pipes[lot]].Sewage.Capacity += Funding.Capacity(Department.Water,TreatmentCapacity);
            }
            foreach (var lot in lots)
            {
                bool zone = CityBudget.IsZone(lot.Use);
                bool school = CityEducation.IsSchool(lot.Use);
                if ((!zone && !school && !CitySafety.IsStation(lot.Use) && lot.Use != BuildTool.Incinerator) || !power.TryGetValue(lot, out int id)) continue;
                Supply required = zone || school ? Supply.All : lot.Use == BuildTool.Incinerator ? Supply.Power : CitySafety.Required(lot.Use);
                int demand = Units(lot.Use);
                int waterDemand = zone && demand>1 && (lot.Policies & LocalPolicy.WaterMeters)!=0 ? demand-1 : demand;
                var district = districts[id];
                if ((required & Supply.Power) != 0 && district.Power.Allocate(demand)) lot.Supply |= Supply.Power;
                if ((required & Supply.Water) != 0 && districts[pipes[lot]].Water.Allocate(waterDemand)) lot.Supply |= Supply.Water;
                if ((required & Supply.Sewage) != 0 && districts[pipes[lot]].Sewage.Allocate(waterDemand)) lot.Supply |= Supply.Sewage;
            }
            foreach (var district in districts.Values)
            {
                Power.Add(district.Power); Water.Add(district.Water); Sewage.Add(district.Sewage);
            }
        }

        public static string Status(BuildingLot lot)
        {
            if (CitySanitation.IsFacility(lot.Use)) return CitySanitation.Describe(lot);
            if (CityProjects.IsProject(lot.Use)) return "Landmark open";
            if (lot.Use == BuildTool.Park) return "Public park open";
            if (IsFacility(lot.Use))
                return (lot.Supply & Supply.Power) == 0 ? "Offline · needs electricity" : "Online";
            if (lot.Supply == Supply.All) return "Fully serviced";
            var missing = Supply.All & ~lot.Supply;
            return $"Needs {missing.ToString().ToLowerInvariant()}";
        }
    }
}
