using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal readonly struct PropertyValue
    {
        public const float ParkRadius = 24;
        public readonly int Base, ParkBonus, SchoolBonus, IndustryPenalty, ServicePenalty, TrashPenalty, NoisePenalty, DevelopmentBonus;
        public int Percent => 100 + ParkBonus + SchoolBonus + DevelopmentBonus - IndustryPenalty - ServicePenalty - TrashPenalty - NoisePenalty;
        public int Assessed => Mathf.RoundToInt(Base * Percent / 100f);

        PropertyValue(int basis, int park, int school, int industry, int services, int trash, int noise, int development)
        {
            Base = basis;
            ParkBonus = park;
            SchoolBonus = school;
            IndustryPenalty = industry;
            ServicePenalty = services;
            TrashPenalty = trash; NoisePenalty=noise; DevelopmentBonus=development;
        }

        static float Influence(Vector3 point, List<Vector3> sources, float radius)
        {
            float nearestSquared = radius * radius;
            foreach (var source in sources)
                nearestSquared = Mathf.Min(nearestSquared, (source - point).sqrMagnitude);
            return 1 - Mathf.Sqrt(nearestSquared) / radius;
        }

        public static PropertyValue Calculate(BuildingLot lot, List<Vector3> parks)
        {
            bool industrial = CityTrade.IsIndustry(lot.Use);
            int basis = lot.Use switch {
                BuildTool.Apartments => 4800, BuildTool.ShoppingCenter => 7500, BuildTool.OfficeTower => 14400, BuildTool.Office => 4800, BuildTool.Industrial => 4000,
                _ when CityTrade.IsSource(lot.Use) => 1800 + CityBudget.UnitPrice(lot.Use), BuildTool.Commercial => 2500, _ => 1200
            };
            int park = Mathf.RoundToInt(Influence(lot.Center, parks, ParkRadius) * (industrial ? 10 : 30));
            int industry = industrial ? 0 : Mathf.RoundToInt(lot.Pollution * (UrbanDensity.IsHome(lot.Use) ? .30f : .15f));
            int services = 0;
            if ((lot.Supply & Supply.Power) == 0) services += 8;
            if ((lot.Supply & Supply.Water) == 0) services += 8;
            if ((lot.Supply & Supply.Sewage) == 0) services += 8;
            return new PropertyValue(basis, park, lot.Campus != null ? 10 : 0, industry, services, Mathf.Clamp(lot.Trash - 2, 0, 20),UrbanDensity.IsHome(lot.Use)?lot.Noise/8:0,CityQuality.Bonus(lot.Level));
        }
    }
}
