#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class TradeChecks
    {
        [MenuItem("City Foundry/Tests/Check goods production and trade")]
        public static void Run()
        {
            void Check(bool condition, string reason) { if (!condition) throw new Exception(reason); }
            var roads = new RoadNetwork();
            var zoning = new LotZoning();
            var routes = new StreetRoutes();
            var trade = new CityTrade();
            var west = new Vector2Int(-10, 0);
            var east = new Vector2Int(8, 0);
            roads.Place(west, east);
            roads.Place(east, new Vector2Int(18, 0));
            roads.Place(new Vector2Int(18, 0), new Vector2Int(19, 5));
            roads.Place(new Vector2Int(19, 5), new Vector2Int(19, 12));
            zoning.Survey(roads);
            BuildingLot Add(BuildTool use)
            {
                var lot = zoning.Available.First(candidate => candidate.Accepts(use));
                Check(zoning.Mark(lot, use, 0), "Zone " + use);
                return lot;
            }
            void Refresh()
            {
                zoning.Grow(20);
                routes.Rebuild(roads, zoning);
            }
            var shop = Add(BuildTool.Commercial);
            var factory = Add(BuildTool.Industrial);
            Add(BuildTool.Power);
            Add(BuildTool.Water);
            Add(BuildTool.Sewage);
            Refresh();
            Check(shop.Supply == Supply.All && factory.Supply == Supply.All, "Waterfront works supply the industrial district");
            Check(!factory.InterstateFreight && routes.RoundTrip(shop, factory), "Isolated two-way neighborhood");
            trade.Settle(1, 10000, zoning.Marked, routes);
            Check(shop.FreightIdle && factory.FreightIdle && trade.ImportCost == 0, "Isolated shortages");
            roads.Place(Interstate.Gate, west, RoadType.OneWay);
            Refresh();
            Check(!factory.InterstateFreight, "Freight needs a return route");
            roads.Undo();
            roads.Place(Interstate.Gate, west);
            Refresh();
            Check(factory.InterstateFreight && shop.InterstateFreight, "Interstate freight access");
            Check(trade.Settle(2, 100, zoning.Marked, routes) == -48 && trade.ImportCost == 90 && trade.ExportIncome == 42 &&
                trade.Local[(int)Cargo.Goods] == 1 && !shop.FreightIdle && !factory.FreightIdle, "Import raw materials and use manufactured goods locally");
            var shops = new[] { shop };
            Check(trade.Settle(3, 69, shops, routes) == 0 && shop.FreightIdle, "Cash limits imports");
            Check(trade.Settle(4, 70, shops, routes) == -70 && !shop.FreightIdle && trade.Imported[(int)Cargo.Goods] == 1, "Shop can import finished goods directly");
            foreach (var tool in CityTrade.IndustryTools.Skip(1)) Add(tool);
            Refresh();
            var budget = new CityBudget();
            budget.Assess(zoning.Marked);
            int tax = budget.MonthlyTax;
            long cash = budget.Cash;
            budget.Advance(29, zoning.Marked, routes);
            budget.Advance(0, zoning.Marked, routes);
            Check(budget.Cash == cash && budget.Trade.Month == 0, "No early or paused settlement");
            budget.Advance(1, zoning.Marked, routes);
            var ledger = budget.Trade;
            Check(ledger.ImportCost == 0 && ledger.ExportIncome == 11*38+42 && ledger.Made.Take(4).All(n => n == 3)
                && ledger.Made[4] == 2 && ledger.Local.Sum() == 2, "All four extractors, local inputs and surplus exports");
            Check(budget.LastNet == tax + ledger.ExportIncome && budget.Cash == cash + budget.LastNet, "Trade cash settles exactly once");
            budget.Advance(60, zoning.Marked, routes);
            Check(budget.Month == 4 && budget.Trade.Month == 3 && budget.Cash == cash + 3*budget.LastNet, "Multiple month boundaries");
            roads.Undo();
            Refresh();
            for (int month = 4; month <= 20; month++) trade.Settle(month, 0, zoning.Marked, routes);
            Check(trade.ImportCost == 0 && trade.ExportIncome == 0 && !shop.FreightIdle && trade.Stored.Sum() > 0 &&
                zoning.Marked.All(lot => lot.FreightStock <= 12), "Disconnected local trade and bounded storage");
            factory.Supply = Supply.Power;
            shop.Incident = Incident.Fire;
            trade.Settle(21, 900, zoning.Marked, routes);
            budget.Assess(zoning.Marked);
            Check(shop.FreightIdle && factory.FreightIdle && trade.Made[4] == 0 && budget.Revenue(BuildTool.Commercial) == 0,
                "Closed sites cannot sell or manufacture");
            Debug.Log("LOCAL PRODUCTION, INTERSTATE FREIGHT AND TRADE BUDGET VERIFIED");
        }
    }
}
#endif
