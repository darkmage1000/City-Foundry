using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class CityBudget
    {
        public const int MonthSeconds = 30, MaxRate = 20;
        public long Cash { get; private set; } = 50000;
        public int Upkeep { get; private set; }
        public int Month { get; private set; } = 1;
        public long LastNet { get; private set; }
        public int SecondsLeft => (int)Math.Ceiling(MonthSeconds - elapsed);
        public bool CanUndo => purchases.Count > 0;

        readonly Stack<(BuildTool tool, int cost, int upkeep)> purchases = new();
        readonly int[] rates = { 10, 10, 10 };
        readonly int[] taxable = new int[3];
        readonly int[] assessment = { 1200, 2500, 4000 };
        double elapsed, accrued;

        public static readonly BuildTool[] Sectors = { BuildTool.Residential, BuildTool.Commercial, BuildTool.Industrial };
        static int Sector(BuildTool tool) => (int)tool - (int)BuildTool.Residential;
        static bool IsZone(BuildTool tool) => tool >= BuildTool.Residential && tool <= BuildTool.Industrial;
        public static string Money(long amount) => (amount < 0 ? "-$" : "$") + Math.Abs(amount).ToString("N0", CultureInfo.InvariantCulture);

        public static int UnitPrice(BuildTool tool, RoadType road = RoadType.Street) => tool switch
        {
            BuildTool.Road => road switch
            {
                RoadType.Gravel => 10, RoadType.Alley => 15, RoadType.Street => 40, RoadType.OneWay => 45,
                RoadType.Collector => 75, RoadType.Boulevard => 100, RoadType.Arterial => 135, RoadType.Expressway => 160,
                _ => throw new ArgumentOutOfRangeException(nameof(road))
            },
            BuildTool.Residential => 300, BuildTool.Commercial => 600, BuildTool.Industrial => 900,
            BuildTool.Power => 8000, BuildTool.Water => 4000, BuildTool.Sewage => 5000,
            BuildTool.Line => 12, BuildTool.Trench => 20,
            _ => throw new ArgumentOutOfRangeException(nameof(tool))
        };

        public static int QuoteSpan(BuildTool tool, float metres, RoadType road = RoadType.Street) =>
            Mathf.CeilToInt(metres * UnitPrice(tool, road));

        public bool Purchase(BuildTool tool, int price, Func<bool> place)
        {
            if (price <= 0 || price > Cash || !place()) return false;
            int upkeep = IsZone(tool) ? 0 : (price + 99) / 100;
            Cash -= price;
            Upkeep += upkeep;
            purchases.Push((tool, price, upkeep));
            return true;
        }

        public void Undo(Action<BuildTool> remove)
        {
            if (!CanUndo) return;
            var purchase = purchases.Peek();
            remove(purchase.tool);
            purchases.Pop();
            Cash += purchase.cost;
            Upkeep -= purchase.upkeep;
        }

        public void Assess(IReadOnlyList<BuildingLot> lots)
        {
            Array.Clear(taxable, 0, taxable.Length);
            foreach (var lot in lots)
                if (IsZone(lot.Use) && lot.Completed && lot.Supply == Supply.All) taxable[Sector(lot.Use)]++;
        }

        public int Rate(BuildTool tool) => rates[Sector(tool)];
        public void ChangeRate(BuildTool tool, int delta) =>
            rates[Sector(tool)] = Mathf.Clamp(Rate(tool) + delta, 0, MaxRate);
        public float BuildTimeFactor(BuildTool tool) => IsZone(tool) ? .5f + Rate(tool) * .05f : 1;
        public int Revenue(BuildTool tool)
        {
            int i = Sector(tool);
            return taxable[i] * assessment[i] * rates[i] / 100;
        }
        public int MonthlyTax => Revenue(BuildTool.Residential) + Revenue(BuildTool.Commercial) + Revenue(BuildTool.Industrial);

        // Accrue at the active rate during each interval. Carry sub-dollar rounding into the next month.
        public void Advance(double seconds)
        {
            while (seconds > 0)
            {
                double step = Math.Min(seconds, MonthSeconds - elapsed);
                accrued += (MonthlyTax - Upkeep) * step / MonthSeconds;
                elapsed += step;
                seconds -= step;
                if (elapsed < MonthSeconds) break;
                LastNet = (long)Math.Round(accrued, MidpointRounding.AwayFromZero);
                Cash += LastNet;
                accrued -= LastNet;
                elapsed = 0;
                Month++;
            }
        }
    }
}
