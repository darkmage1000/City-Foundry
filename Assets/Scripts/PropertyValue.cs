using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal readonly struct PropertyValue
    {
        public const float ParkRadius = 24, IndustryRadius = 20;
        public readonly int Base, ParkBonus, SchoolBonus, IndustryPenalty, ServicePenalty, TrashPenalty;
        public int Percent => 100 + ParkBonus + SchoolBonus - IndustryPenalty - ServicePenalty - TrashPenalty;
        public int Assessed => Mathf.RoundToInt(Base * Percent / 100f);

        PropertyValue(int basis, int park, int school, int industry, int services, int trash)
        {
            Base = basis;
            ParkBonus = park;
            SchoolBonus = school;
            IndustryPenalty = industry;
            ServicePenalty = services;
            TrashPenalty = trash;
        }

        static float Influence(Vector3 point, List<Vector3> sources, float radius)
        {
            float nearestSquared = radius * radius;
            foreach (var source in sources)
                nearestSquared = Mathf.Min(nearestSquared, (source - point).sqrMagnitude);
            return 1 - Mathf.Sqrt(nearestSquared) / radius;
        }

        public static PropertyValue Calculate(BuildingLot lot, List<Vector3> parks, List<Vector3> factories)
        {
            bool industrial = CityTrade.IsIndustry(lot.Use);
            int basis = lot.Use switch {
                BuildTool.OfficeTower => 14400, BuildTool.Office => 4800, BuildTool.Industrial => 4000,
                _ when CityTrade.IsSource(lot.Use) => 1800 + CityBudget.UnitPrice(lot.Use), BuildTool.Commercial => 2500, _ => 1200
            };
            int park = Mathf.RoundToInt(Influence(lot.Center, parks, ParkRadius) * (industrial ? 10 : 30));
            int industry = industrial ? 0 : Mathf.RoundToInt(Influence(lot.Center, factories, IndustryRadius)
                * (lot.Use == BuildTool.Residential ? 30 : 15));
            int services = 0;
            if ((lot.Supply & Supply.Power) == 0) services += 8;
            if ((lot.Supply & Supply.Water) == 0) services += 8;
            if ((lot.Supply & Supply.Sewage) == 0) services += 8;
            return new PropertyValue(basis, park, lot.Campus != null ? 10 : 0, industry, services, Mathf.Clamp(lot.Trash - 2, 0, 20));
        }
    }
}
