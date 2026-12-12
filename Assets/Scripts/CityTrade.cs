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
        internal NaturalResources Resources;
        internal RegionalRail Regional;
        internal CityHarbor Harbor;
        internal CityAviation Aviation;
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
            public readonly List<BuildingLot> Sources = new(), Factories = new(), Shops = new(), Warehouses=new();
            public Market(BuildingLot first) { First = first; }
        }

        public long Settle(int month, long funds, IReadOnlyList<BuildingLot> lots, StreetRoutes streets)
        {
            Month = month;
            if (Resources!=null) Resources.Weather=CoastalWeather.At(month);
            foreach (var counts in new[] { Made, Local, Imported, Exported, Stored }) Array.Clear(counts, 0, counts.Length);
            ImportCost = ExportIncome = 0;
            IdleSources = IdleFactories = IdleShops = 0;
            for (int i=0;i<Exported.Length;i++)
            {
                Exported[i]=(Regional?.SettleExports(i)??0)+(Harbor?.SettleExports(i)??0)+(Aviation?.SettleExports(i)??0);
                ExportIncome+=(long)Exported[i]*SellPrice[i];
            }
            var markets = new List<Market>();
            Market interstate = null;
            foreach (var lot in lots)
            {
                if (!lot.Completed || (!IsIndustry(lot.Use) && !UrbanDensity.IsRetail(lot.Use) && lot.Use!=BuildTool.Warehouse)) continue;
                lot.FreightIdle = false;
                if ((lot.Use==BuildTool.Warehouse ? !Warehousing.Online(lot) : lot.Supply!=Supply.All) || lot.Incident != Incident.None || lot.StreetDistrict == 0)
                {
                    RecordIdle(lot);
                    Stored[(int)(lot.Use==BuildTool.Warehouse?lot.WarehouseCargo:Output(lot.Use))] += lot.FreightStock;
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
                    int amount=Resources?.Harvest(lot,StorageCapacity-lot.FreightStock)??Math.Min(3,StorageCapacity-lot.FreightStock);
                    if (amount==0) RecordIdle(lot);
                    else Produce(lot,amount);
                }
                else if (lot.Use==BuildTool.Warehouse) market.Warehouses.Add(lot);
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
                    bool fed = TakeLocal(rawStock) || TakeStored(market,false) || TerminalInput(factory,streets,funds);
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
                        if (TakeLocal(finishedStock) || TakeStored(market,true) || TerminalImport(shop,Cargo.Goods,streets,funds) || (market.First.InterstateFreight && Import(Cargo.Goods,funds))) continue;
                        RecordIdle(shop); break;
                    }
                }
                StoreSurplus(market,funds,streets);
                CloseStock(market.Sources, market.First.InterstateFreight,streets);
                CloseStock(market.Factories, market.First.InterstateFreight,streets);
            }
            return ExportIncome - ImportCost;
        }

        bool TerminalInput(BuildingLot factory,StreetRoutes streets,long funds)
        {
            for (int i=0;i<(int)Cargo.Goods;i++)
                if (TerminalImport(factory,(Cargo)i,streets,funds)) return true;
            return false;
        }
        bool TerminalImport(BuildingLot customer,Cargo item,StreetRoutes streets,long funds)
        {
            FreightTerminal platform=(FreightTerminal)Regional?.Transfer(customer,streets,item,false) ?? (FreightTerminal)Harbor?.Transfer(customer,streets,item,false) ?? Aviation?.Transfer(customer,streets,item,false);
            if (platform==null || !Import(item,funds)) return false;
            platform.Adjust(item,-1);
            if (platform is CityHarbor.Port) Harbor.Data.imports++;
            if (platform is CityAviation.Terminal airport) airport.imports++;
            return true;
        }
        bool TakeStored(Market market,bool finished)
        {
            foreach (var site in market.Warehouses)
            {
                if (site.FreightStock==0 || site.WarehouseMode==WarehouseMode.Ship || (site.WarehouseCargo==Cargo.Goods)!=finished) continue;
                site.FreightStock--; Local[(int)site.WarehouseCargo]++; return true;
            }
            return false;
        }
        void StoreSurplus(Market market,long funds,StreetRoutes streets)
        {
            foreach (var site in market.Warehouses)
            {
                int item=(int)site.WarehouseCargo;
                if (site.WarehouseMode==WarehouseMode.Liquidate)
                    ShipSurplus(site,site.WarehouseCargo,market.First.InterstateFreight,streets);
                else
                {
                    int limit=site.WarehouseMode==WarehouseMode.Buffer?Warehousing.Capacity/2:Warehousing.Capacity;
                    int free=Math.Min(Warehousing.Space(site),limit-site.FreightStock);
                    var producers=site.WarehouseCargo==Cargo.Goods?market.Factories:market.Sources;
                    foreach (var producer in producers)
                    {
                        if (free<=0) break;
                        if (Output(producer.Use)!=site.WarehouseCargo) continue;
                        int count=Math.Min(free,producer.FreightStock);
                        producer.FreightStock-=count; site.FreightStock+=count; free-=count;
                    }
                    if (site.BuyReserve)
                    {
                        for (int i=0;i<Math.Min(4,free);i++)
                        {
                            if (!TerminalImport(site,site.WarehouseCargo,streets,funds) &&
                                !(market.First.InterstateFreight && Import(site.WarehouseCargo,funds))) break;
                            site.FreightStock++;
                        }
                    }
                }
                Stored[item]+=site.FreightStock;
            }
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

        void ShipSurplus(BuildingLot lot,Cargo cargo,bool export,StreetRoutes streets)
        {
            int item=(int)cargo;
            while (lot.FreightStock>0)
            {
                FreightTerminal platform=(FreightTerminal)Regional?.Transfer(lot,streets,cargo,true) ?? (FreightTerminal)Harbor?.Transfer(lot,streets,cargo,true) ?? Aviation?.Transfer(lot,streets,cargo,true);
                if (platform==null) break;
                int load=Math.Min(lot.FreightStock,platform.ExportCapacity-platform.WaitingCargo);
                platform.outbound[item]+=load; lot.FreightStock-=load;
            }
            if (export)
            {
                Exported[item] += lot.FreightStock;
                ExportIncome += (long)lot.FreightStock * SellPrice[item];
                lot.FreightStock = 0;
            }
        }

        void CloseStock(List<BuildingLot> producers, bool export,StreetRoutes streets)
        {
            foreach (var lot in producers)
            {
                int item = (int)Output(lot.Use);
                ShipSurplus(lot,(Cargo)item,export,streets);
                Stored[item] += lot.FreightStock;
            }
        }
    }
}
