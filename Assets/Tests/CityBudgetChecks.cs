#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityBudgetChecks
    {
        [MenuItem("City Foundry/Tests/Check city budget")]
        public static void Run()
        {
            void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
            var budget = new CityBudget();
            var roads = new RoadNetwork();
            Vector2Int a = new(-15, 0), b = new(-12, 4);
            int price = CityBudget.QuoteSpan(BuildTool.Road, new Road(a, b).Length);
            bool BuyRoad() => budget.Purchase(BuildTool.Road, price, () => roads.Place(a, b));
            Check(price == 800 && BuyRoad() && budget.Cash == 49200 && budget.Upkeep == 8, "Road quote and charge");
            Check(!BuyRoad() && budget.Cash == 49200 && budget.Upkeep == 8, "Rejected duplicate is free");
            Check(!budget.Purchase(BuildTool.Power, 50000, () => throw new Exception("Placed while broke")), "Block overspend");
            budget.Undo(tool => Check(tool == BuildTool.Road && roads.Undo(), "Undo road"));
            Check(!budget.CanUndo && budget.Cash == 50000 && budget.Upkeep == 0, "Exact refund");
            Check(CityBudget.QuoteSpan(BuildTool.Trench, 2.02f) == 41 && CityBudget.QuoteSpan(BuildTool.Line, 10) == 120,
                "Utility link prices");

            var lots = new List<BuildingLot>();
            foreach (var sector in CityBudget.Sectors)
            {
                var lot = new BuildingLot(Vector3.right * lots.Count * 36, Vector3.right, Vector3.forward, 3);
                Check(budget.Purchase(sector, CityBudget.UnitPrice(sector), () => {
                    lot.Mark(sector, 0);
                    lots.Add(lot);
                    return true;
                }), "Land development");
                lot.Supply = Supply.All;
            }
            budget.Assess(lots);
            Check(budget.MonthlyTax == 0 && budget.Cash == 48200, "Unfinished buildings pay no tax");
            foreach (var lot in lots) lot.Grow(10);
            lots[2].Supply = Supply.Power;
            budget.Assess(lots);
            Check(budget.MonthlyTax == 370, "Service eligibility");
            budget.Advance(15);
            lots[2].Supply = Supply.All;
            budget.Assess(lots);
            budget.ChangeRate(BuildTool.Commercial, 2);
            Check(budget.MonthlyTax == 820 && budget.BuildTimeFactor(BuildTool.Commercial) > 1, "Sector rate change");
            Check(budget.Purchase(BuildTool.Power, 8000, () => true), "Construct plant");
            budget.Advance(15);
            Check(budget.LastNet == 555 && budget.Cash == 40755 && budget.Month == 2, "Prorated month-end settlement");
            budget.Advance(60);
            Check(budget.Month == 4 && budget.Cash == 42235 && budget.LastNet == 740, "Consecutive monthly settlements");
            budget.Advance(15);
            budget.Undo(tool => Check(tool == BuildTool.Power, "Undo plant"));
            budget.Advance(15);
            Check(budget.LastNet == 780 && budget.Cash == 51015 && budget.Upkeep == 0, "Keep only accrued upkeep");
            budget.ChangeRate(BuildTool.Residential, 999);
            budget.ChangeRate(BuildTool.Industrial, -999);
            Check(budget.Rate(BuildTool.Residential) == 20 && budget.Revenue(BuildTool.Industrial) == 0, "Tax limits");

            var empty = new CityBudget();
            Check(empty.Purchase(BuildTool.Road, 50000, () => true), "Allow exact-balance purchase");
            empty.Advance(30);
            Check(empty.Cash == -500 && !empty.Purchase(BuildTool.Residential, 300, () => true), "Operating deficit");
            Debug.Log("CITY BUDGET VERIFIED");
        }
    }
}
#endif
