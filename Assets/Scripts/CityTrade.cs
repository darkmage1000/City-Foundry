using System;
using System.Collections.Generic;

namespace CityFoundry
{
    internal enum Cargo { Crops, Timber, Ore, Crude, Goods }

    internal sealed partial class CityTrade
    {
        public static readonly BuildTool[] IndustryTools = { BuildTool.Industrial, BuildTool.Farm, BuildTool.Logging, BuildTool.Mine, BuildTool.OilField };
        public static readonly string[] IndustryNames = { "Factory", "Farm", "Logging camp", "Mine", "Oil field" };
        public static readonly string[] CargoNames = { "Crops", "Timber", "Ore", "Crude oil", "Finished goods" };
        const int StorageCapacity = 12;
        static readonly int[] BuyPrice = { 90, 90, 90, 90, 70 };
        static readonly int[] SellPrice = { 38, 38, 38, 38, 42 };
        public readonly int[] Made = new int[5], Local = new int[5], Imported = new int[5], Exported = new int[5], Stored = new int[5];
        public long ImportCost { get; private set; }
        public long ExportIncome { get; private set; }
        public int IdleSources { get; private set; }
        public int IdleFactories { get; private set; }
        public int IdleShops { get; private set; }
        public int Month { get; private set; }
        public static bool IsSource(BuildTool tool) => tool >= BuildTool.Farm && tool <= BuildTool.OilField;
        public static bool IsIndustry(BuildTool tool) => tool == BuildTool.Industrial || IsSource(tool);
        public static string SiteName(BuildTool tool) => IndustryNames[IsSource(tool) ? 1+(int)tool-(int)BuildTool.Farm : 0];
        public static Cargo Output(BuildTool tool) => IsSource(tool) ? (Cargo)((int)tool-(int)BuildTool.Farm) : Cargo.Goods;

        // All members can reach one another and return by road, even on one-way networks.
        sealed class Market
        {
            public readonly BuildingLot First;
            public readonly List<BuildingLot> Sources = new(), Factories = new(), Shops = new();
            public Market(BuildingLot first) { First = first; }
        }

        public long Settle(int month, long funds, IReadOnlyList<BuildingLot> lots, StreetRoutes streets)
        {
            Month = month;
            foreach (var counts in new[] { Made, Local, Imported, Exported, Stored }) Array.Clear(counts, 0, counts.Length);
            ImportCost = ExportIncome = 0;
            IdleSources = IdleFactories = IdleShops = 0;
            var markets = new List<Market>();
            Market interstate = null;
            foreach (var lot in lots)
            {
                if (!lot.Completed || (!IsIndustry(lot.Use) && !UrbanDensity.IsRetail(lot.Use))) continue;
                lot.FreightIdle = false;
                if (lot.Supply != Supply.All || lot.Incident != Incident.None || lot.StreetDistrict == 0)
                {
                    RecordIdle(lot);
                    Stored[(int)Output(lot.Use)] += lot.FreightStock;
                    continue;
                }
                Market market = lot.InterstateFreight ? interstate : markets.Find(m =>
                    !m.First.InterstateFreight && streets.RoundTrip(m.First, lot));
                if (market == null)
                {
                    market = new Market(lot);
                    markets.Add(market);
                    if (lot.InterstateFreight) interstate = market;
                }
                if (IsSource(lot.Use))
                {
                    market.Sources.Add(lot);
                    if (lot.FreightStock == StorageCapacity) RecordIdle(lot);
                    else Produce(lot, 3);
                }
                else if (lot.Use == BuildTool.Industrial) market.Factories.Add(lot);
                else market.Shops.Add(lot);
            }
            foreach (var market in markets)
            {
                var rawStock = AvailableStock(market.Sources);
                foreach (var factory in market.Factories)
                {
                    // Reserve enough space for a complete batch before buying its input.
                    if (factory.FreightStock + 2 > StorageCapacity)
                    {
                        RecordIdle(factory);
                        continue;
                    }
                    bool fed = TakeLocal(rawStock);
                    if (!fed && market.First.InterstateFreight)
                        fed = Import((Cargo)((month - 1 + factory.Style) % 4), funds);
                    if (fed) Produce(factory, 2);
                    else RecordIdle(factory);
                }
                var finishedStock = AvailableStock(market.Factories);
                foreach (var shop in market.Shops)
                {
                    for (int unit=0;unit<UrbanDensity.Shops(shop.Use);unit++)
                    {
                        if (TakeLocal(finishedStock) || (market.First.InterstateFreight && Import(Cargo.Goods,funds))) continue;
                        RecordIdle(shop); break;
                    }
                }
                CloseStock(market.Sources, market.First.InterstateFreight);
                CloseStock(market.Factories, market.First.InterstateFreight);
            }
            return ExportIncome - ImportCost;
        }

        void RecordIdle(BuildingLot lot)
        {
            lot.FreightIdle = true;
            if (IsSource(lot.Use)) IdleSources++;
            if (lot.Use == BuildTool.Industrial) IdleFactories++;
            if (UrbanDensity.IsRetail(lot.Use)) IdleShops++;
        }

        void Produce(BuildingLot lot, int amount)
        {
            amount = Math.Min(amount, StorageCapacity - lot.FreightStock);
            Made[(int)Output(lot.Use)] += amount;
            lot.FreightStock += amount;
        }

        static Queue<BuildingLot> AvailableStock(List<BuildingLot> producers)
        {
            var stock = new Queue<BuildingLot>();
            foreach (var site in producers)
                if (site.FreightStock > 0) stock.Enqueue(site);
            return stock;
        }

        bool TakeLocal(Queue<BuildingLot> stock)
        {
            if (stock.Count == 0) return false;
            var producer = stock.Dequeue();
            producer.FreightStock--;
            Local[(int)Output(producer.Use)]++;
            if (producer.FreightStock > 0) stock.Enqueue(producer);
            return true;
        }

        bool Import(Cargo cargo, long funds)
        {
            int item = (int)cargo;
            if (BuyPrice[item] > funds - ImportCost) return false;
            ImportCost += BuyPrice[item];
            Imported[item]++;
            return true;
        }

        void CloseStock(List<BuildingLot> producers, bool export)
        {
            foreach (var lot in producers)
            {
                int item = (int)Output(lot.Use);
                if (export)
                {
                    Exported[item] += lot.FreightStock;
                    ExportIncome += (long)lot.FreightStock * SellPrice[item];
                    lot.FreightStock = 0;
                }
                Stored[item] += lot.FreightStock;
            }
        }
    }
}
