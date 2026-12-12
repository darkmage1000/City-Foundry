using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class CityBudget
    {
        public const int MonthSeconds = 30, MaxRate = 20;
        public long Cash { get; private set; } = 50000;
        public int Upkeep { get; private set; }
        public int Month { get; private set; } = 1;
        public long LastNet { get; private set; }
        public int SecondsLeft => (int)Math.Ceiling(MonthSeconds - elapsed);
        public bool CanUndo => purchases.Count > 0;

        public readonly CityDistricts Districts=new();
        public readonly CityFunding Funding=new();
        public CityTourism Tourism=new();
        internal void BuildTunnel(int amount)
        {
            if (amount<0 || amount>Cash) throw new InvalidOperationException("Invalid tunnel price");
            Cash-=amount; Ledger.current.construction+=amount;
        }
        public int BusUpkeep { get; set; }
        public int RailUpkeep {get;set;}
        public int TransitUpkeep=>BusUpkeep+RailUpkeep;
        public int PendingFares { get; private set; }
        public int LastFares { get; private set; }
        public void CollectFare(int fare) => PendingFares+=fare;
        public int OperatingExpenses => Upkeep + Districts.MonthlyCost + TransitUpkeep + Funding.Adjustment(TransitUpkeep);
        public readonly CityTrade Trade = new();
        readonly Stack<(BuildTool tool, int cost, int upkeep, BuildTool account)> purchases = new();
        readonly int[] rates = { 10, 10, 10 };
        readonly long[] taxBase = new long[3];
        public readonly CityPollution Pollution = new();
        public readonly CityQuality Quality=new();
        readonly List<Vector3> parks = new();
        readonly List<int> loanBalances = new();
        public const int LoanAmount = 5000, Installment = 500, InterestPercent = 1;
        public int CitySize { get; private set; }
        public int LoanLimit => LoanAmount * (1 + CitySize / 5);
        public int Debt { get; private set; }
        public bool CanBorrow => Debt + LoanAmount <= LoanLimit;
        public int Payoff => loanBalances.Count == 0 ? 0 : loanBalances[0];
        public int MonthlyInterest => Debt * InterestPercent / 100;
        public int MonthlyPrincipal => loanBalances.Count * Installment;
        public int ProjectedNet => MonthlyTax - OperatingExpenses - MonthlyInterest - MonthlyPrincipal;
        double elapsed, accrued;

        public static readonly BuildTool[] Sectors = { BuildTool.Residential, BuildTool.Commercial, BuildTool.Industrial };
        internal static int Sector(BuildTool tool) => (int)(UrbanDensity.IsHome(tool) ? BuildTool.Residential : UrbanDensity.IsRetail(tool) || Offices.IsOffice(tool) ? BuildTool.Commercial : CityTrade.IsSource(tool) ? BuildTool.Industrial : tool) - (int)BuildTool.Residential;
        public static bool IsZone(BuildTool tool) => (tool >= BuildTool.Residential && tool <= BuildTool.Industrial) || tool==BuildTool.Apartments || tool==BuildTool.ShoppingCenter || Offices.IsOffice(tool) || CityTrade.IsSource(tool);
        public static string Money(long amount) => (amount < 0 ? "-$" : "$") + Math.Abs(amount).ToString("N0", CultureInfo.InvariantCulture);

        public static int UnitPrice(BuildTool tool, RoadType road = RoadType.Street) => tool switch
        {
            BuildTool.Road => road switch
            {
                RoadType.Gravel => 10, RoadType.Alley => 15, RoadType.Street => 24, RoadType.OneWay => 45,
                RoadType.Collector => 75, RoadType.Boulevard => 100, RoadType.Arterial => 135, RoadType.Expressway => 160,
                _ => throw new ArgumentOutOfRangeException(nameof(road))
            },
            BuildTool.Reclamation=>4600, BuildTool.Battery=>1800, BuildTool.WaterTower=>1400,
            BuildTool.Playground=>650, BuildTool.SportsCourt=>1150, BuildTool.Plaza=>1600, BuildTool.Garden=>2100,
            BuildTool.Warehouse => 1350, BuildTool.Apartments => 750, BuildTool.ShoppingCenter => 1100,
            BuildTool.Residential => 180, BuildTool.Commercial => 350, BuildTool.Industrial => 550,
            BuildTool.WindTurbine => 950, BuildTool.SolarArray => 1450, BuildTool.Power => 3500, BuildTool.Water => 1750, BuildTool.Sewage => 2250,
            BuildTool.Farm => 650, BuildTool.Logging => 850, BuildTool.Mine => 1400, BuildTool.OilField => 2000,
            BuildTool.Office => 1400, BuildTool.OfficeTower => 4800,
            BuildTool.Landfill => 1500, BuildTool.Incinerator => 12000,
            BuildTool.Track => 30, BuildTool.RailStation => 1500,
            BuildTool.FerryPier=>1100,BuildTool.CargoPier=>3200,BuildTool.CruisePier=>4200,
            _ when CityProjects.IsProject(tool) => CityProjects.For(tool).Cost,
            BuildTool.Walkway => CityWalkways.Price, BuildTool.Line => 8, BuildTool.Trench => 12, BuildTool.Park => 1000,
            BuildTool.Firehouse => 4500, BuildTool.Police => 3500, BuildTool.Clinic => 4000, BuildTool.Cemetery => 2000,
            BuildTool.Elementary => 2500, BuildTool.Middle => 3500, BuildTool.High => 5000, BuildTool.College => 8000,
            _ => throw new ArgumentOutOfRangeException(nameof(tool))
        };

        public static int QuoteSpan(BuildTool tool, float metres, RoadType road = RoadType.Street) =>
            Mathf.CeilToInt(metres * UnitPrice(tool, road));

        public static int ReplacementCost(Road before, RoadType target)
        {
            if (before.Type == target) return 0;
            int oldCost = QuoteSpan(BuildTool.Road,before.Length,before.Type);
            int newCost = QuoteSpan(BuildTool.Road,before.Length,target);
            return Math.Max(0,newCost-oldCost) + (newCost+4)/5;
        }

        public static int Maintenance(int price) => (price+99)/100;

        internal static int RoadUpkeep(Road road)
        {
            int upkeep = Maintenance(QuoteSpan(BuildTool.Road,road.Length,road.Type));
            int grant = road.StarterGrant ? Maintenance(QuoteSpan(BuildTool.Road,road.Length,RoadType.Street)) : 0;
            return Math.Max(0,upkeep-grant)+(road.Trees?Maintenance(PlantingPrice(road)):0);
        }

        public bool ReplaceRoad(RoadNetwork roads, int index, RoadType type, LotZoning zoning)
        {
            if (index < 0 || index >= roads.Segments.Count) return false;
            Road before = roads.Segments[index];
            return Purchase(BuildTool.ReplaceRoad,ReplacementCost(before,type),
                RoadUpkeep(before.WithType(type))-RoadUpkeep(before),() => roads.Replace(index,type,zoning));
        }

        public bool Purchase(BuildTool tool, int price, Func<bool> place) =>
            Purchase(tool,price,tool == BuildTool.Land || IsZone(tool) ? 0 : Maintenance(price),place);

        bool Purchase(BuildTool tool, int price, int upkeep, Func<bool> place)
        {
            if (price <= 0 || price > Cash || !place()) return false;
            Cash -= price; Ledger.current.construction+=price;
            Upkeep += upkeep;
            Funding.Register(tool,upkeep);
            purchases.Push((tool, price, upkeep, tool));
            return true;
        }

        public void Undo(Action<BuildTool> remove)
        {
            if (!CanUndo) return;
            var purchase = purchases.Peek();
            remove(purchase.tool);
            purchases.Pop();
            Cash += purchase.cost; Ledger.current.refunds+=purchase.cost;
            Upkeep -= purchase.upkeep;
            Funding.Register(purchase.account,-purchase.upkeep);
        }

        internal static int TaxableAssessment(BuildingLot lot)
        {
            if (lot.Supply!=Supply.All || lot.Incident!=Incident.None || lot.FreightIdle) return 0;
            int value=lot.Value.Assessed;
            if (Offices.IsOffice(lot.Use)) return value*lot.Employees/Offices.Seats(lot.Use);
            if (UrbanDensity.IsHome(lot.Use) && (lot.Policies&LocalPolicy.HousingRelief)!=0) return value*4/5;
            return value;
        }

        public void Assess(IReadOnlyList<BuildingLot> lots)
        {
            Array.Clear(taxBase, 0, taxBase.Length);
            CitySize = 0;
            parks.Clear();
            Districts.Assign(lots);
            Pollution.Rebuild(lots);
            Quality.Survey(lots);
            float surge=FloodProtection.Reach(Month);
            foreach (var lot in lots)
            {
                if (!lot.Completed) continue;
                if (Recreation.Park(lot.Use)) parks.Add(lot.Center);
            }
            foreach (var lot in lots)
            {
                if (!lot.Completed || !IsZone(lot.Use)) continue;
                CitySize++;
                lot.Pollution = Pollution.At(lot.Center);
                lot.Noise=Quality.NoiseAt(lot.Center);
                lot.FloodLevel=Flood.Risk(lot.Center,surge);
                lot.Value = PropertyValue.Calculate(lot, parks);
                Quality.Evaluate(lot,Rate(lot.Use));
                taxBase[Sector(lot.Use)]+=TaxableAssessment(lot);
            }
            Districts.Summarize(lots);
            Quality.Finish();
        }

        public bool Borrow()
        {
            if (!CanBorrow) return false;
            loanBalances.Add(LoanAmount);
            Cash += LoanAmount; Ledger.current.borrowed+=LoanAmount;
            Debt += LoanAmount;
            return true;
        }

        public bool PayOffOldest()
        {
            int balance = Payoff;
            if (balance == 0 || Cash < balance) return false;
            Cash -= balance; Ledger.current.principal+=balance;
            Debt -= balance;
            loanBalances.RemoveAt(0);
            return true;
        }

        public int Rate(BuildTool tool) => rates[Sector(tool)];
        public void ChangeRate(BuildTool tool, int delta) =>
            rates[Sector(tool)] = Mathf.Clamp(Rate(tool) + delta, 0, MaxRate);
        public float BuildTimeFactor(BuildTool tool) => IsZone(tool) ? .5f + Rate(tool) * .05f : 1;
        public int Revenue(BuildTool tool)
        {
            int i = Sector(tool);
            return (int)((taxBase[i] * rates[i] + 50) / 100);
        }
        public int MonthlyTax => Revenue(BuildTool.Residential) + Revenue(BuildTool.Commercial) + Revenue(BuildTool.Industrial);

        // Accrue at the active rate during each interval. Carry sub-dollar rounding into the next month.
        public void Advance(double seconds, IReadOnlyList<BuildingLot> lots = null, StreetRoutes streets = null)
        {
            while (seconds > 0)
            {
                double step = Math.Min(seconds, MonthSeconds - elapsed);
                Ledger.Accrue(this,step/MonthSeconds);
                accrued += (MonthlyTax - OperatingExpenses - MonthlyInterest) * step / MonthSeconds;
                elapsed += step;
                seconds -= step;
                if (elapsed < MonthSeconds) break;
                LastNet = (long)Math.Round(accrued, MidpointRounding.AwayFromZero);
                accrued -= LastNet;
                long operatingNet=LastNet;
                int principal = MonthlyPrincipal;
                for (int i = loanBalances.Count - 1; i >= 0; i--)
                {
                    loanBalances[i] -= Installment;
                    if (loanBalances[i] == 0) loanBalances.RemoveAt(i);
                }
                Debt -= principal;
                LastFares=PendingFares; PendingFares=0;
                LastNet += LastFares+Tourism.Settle()+Events.Settle(Month+1)-principal;
                if (lots != null)
                {
                    LastNet-=Flood.Settle(lots,Month);
                    LastNet += Trade.Settle(Month, Cash + LastNet, lots, streets);
                    foreach (var lot in lots) if (lot.LeisureMonths>0) lot.LeisureMonths--;
                    Assess(lots);
                    if (CityQuality.Advance(lots)) Assess(lots);
                }
                Cash += LastNet;
                Ledger.Close(this,operatingNet,principal,lots!=null);
                elapsed = 0;
                Month++;
                if (lots!=null && FloodProtection.Reach(Month-1)!=FloodProtection.Reach(Month)) Assess(lots);
            }
        }
    }
}
