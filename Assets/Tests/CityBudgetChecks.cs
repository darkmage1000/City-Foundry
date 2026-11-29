#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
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
            Check(price == 480 && BuyRoad() && budget.Cash == 49520 && budget.Upkeep == 5, "Road quote and charge");
            Check(!BuyRoad() && budget.Cash == 49520 && budget.Upkeep == 5, "Rejected duplicate is free");
            Check(!budget.Purchase(BuildTool.Power, 50000, () => throw new Exception("Placed while broke")), "Block overspend");
            budget.Undo(tool => Check(tool == BuildTool.Road && roads.Undo(), "Undo road"));
            Check(!budget.CanUndo && budget.Cash == 50000 && budget.Upkeep == 0, "Exact refund");
            Check(CityBudget.QuoteSpan(BuildTool.Trench, 2.02f) == 25 && CityBudget.QuoteSpan(BuildTool.Line, 10) == 80,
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
            Check(budget.MonthlyTax == 0 && budget.Cash == 48920, "Unfinished buildings pay no tax");
            foreach (var lot in lots) lot.Grow(10);
            lots[2].Supply = Supply.Power;
            budget.Assess(lots);
            Check(budget.MonthlyTax == 370, "Service eligibility");
            budget.Advance(15);
            lots[2].Supply = Supply.All;
            budget.Assess(lots);
            budget.ChangeRate(BuildTool.Commercial, 2);
            Check(budget.MonthlyTax == 820 && budget.BuildTimeFactor(BuildTool.Commercial) > 1, "Sector rate change");
            Check(budget.Purchase(BuildTool.Power, CityBudget.UnitPrice(BuildTool.Power), () => true), "Construct plant");
            budget.Advance(15);
            Check(budget.LastNet == 578 && budget.Cash == 45998 && budget.Month == 2, "Prorated month-end settlement");
            budget.Advance(60);
            Check(budget.Month == 4 && budget.Cash == 47568 && budget.LastNet == 785, "Consecutive monthly settlements");
            budget.Advance(15);
            budget.Undo(tool => Check(tool == BuildTool.Power, "Undo plant"));
            budget.Advance(15);
            Check(budget.LastNet == 802 && budget.Cash == 51870 && budget.Upkeep == 0, "Keep only accrued upkeep");
            budget.ChangeRate(BuildTool.Residential, 999);
            budget.ChangeRate(BuildTool.Industrial, -999);
            Check(budget.Rate(BuildTool.Residential) == 20 && budget.Revenue(BuildTool.Industrial) == 0, "Tax limits");

            var empty = new CityBudget();
            Check(empty.Purchase(BuildTool.Road, 50000, () => true), "Allow exact-balance purchase");
            empty.Advance(30);
            Check(empty.Cash == -500 && !empty.Purchase(BuildTool.Residential, CityBudget.UnitPrice(BuildTool.Residential), () => true), "Operating deficit");
            CheckStarterTown();
            Debug.Log("CITY BUDGET VERIFIED");
        }

        static void CheckStarterTown()
        {
            var budget = new CityBudget();
            var roads = new RoadNetwork();
            var zoning = new LotZoning();
            roads.Place(Interstate.Gate, Interstate.StarterEnd, starterGrant:true);
            var start = Interstate.StarterEnd;
            foreach (var end in new[] { new Vector2Int(18,0), new Vector2Int(19,5), new Vector2Int(19,12) })
            {
                int cost = CityBudget.QuoteSpan(BuildTool.Road,new Road(start,end).Length);
                if (!budget.Purchase(BuildTool.Road,cost,() => roads.Place(start,end)))
                    throw new Exception("Build starter route to the shoreline");
                start = end;
            }
            zoning.Survey(roads);
            void Buy(BuildTool tool)
            {
                var lot = zoning.Available.First(site => site.Accepts(tool));
                if (!budget.Purchase(tool,CityBudget.UnitPrice(tool),() => zoning.Mark(lot,tool,0)))
                    throw new Exception("Build starter town " + tool);
            }
            Buy(BuildTool.Water); Buy(BuildTool.Sewage); Buy(BuildTool.Power); Buy(BuildTool.Landfill);
            for (int i = 0; i < 4; i++) Buy(BuildTool.Residential);
            Buy(BuildTool.Commercial); Buy(BuildTool.Industrial);
            if (budget.Cash != 35050 || budget.Upkeep != 135)
                throw new Exception("Starter town should cost $14,950 plus $135 per month");
            zoning.Grow(20);
            var routes = new StreetRoutes();
            routes.Rebuild(roads,zoning);
            if (zoning.Marked.Any(lot => CityBudget.IsZone(lot.Use) && lot.Supply != Supply.All))
                throw new Exception("Starter lots need all three utilities");
            budget.Assess(zoning.Marked);
            budget.Advance(CityBudget.MonthSeconds,zoning.Marked,routes);
            if (budget.LastNet <= 0 || budget.Debt != 0) throw new Exception("Starter town must cover its first full month");
        }
    }
}
#endif
