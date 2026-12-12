using System;
using System.Collections.Generic;
using System.Linq;

namespace CityFoundry
{
    internal sealed partial class CityBudget
    {
        internal CitySave.Finances Save()=>new() {
            ledger=Ledger.Copy(),balance=Cash,net=LastNet,upkeep=Upkeep,month=Month,elapsed=elapsed,accrued=accrued,
            fares=PendingFares,lastFares=LastFares,funding=Funding.Save(),rates=rates.ToArray(),loans=loanBalances.ToArray(),
            receipts=purchases.Reverse().Select(p=>new CitySave.Receipt {use=p.tool,account=p.account,price=p.cost,upkeep=p.upkeep}).ToArray()
        };
        internal void Restore(CitySave.Finances s)
        {
            if (s.month<1 || s.elapsed<0 || s.elapsed>=MonthSeconds || s.rates.Length!=rates.Length ||
                s.rates.Any(n=>n<0 || n>MaxRate) || s.loans.Any(n=>n<=0 || n>LoanAmount))
                throw new ArgumentException("Invalid city finances");
            Cash=s.balance; LastNet=s.net; Upkeep=s.upkeep; Month=s.month; elapsed=s.elapsed; accrued=s.accrued;
            if (s.ledger?.current!=null && s.ledger.past!=null) Ledger=s.ledger.Copy();
            else
            {
                Ledger=new CityLedger { current=new CashMonth {number=Month,opening=Cash} };
                // Earlier saves carry an accrued net without itemized tax shares.
                Ledger.taxShare=Math.Max(0,accrued);
            }
            PendingFares=s.fares; LastFares=s.lastFares; s.rates.CopyTo(rates,0);
            loanBalances.AddRange(s.loans); Debt=loanBalances.Sum();
            Funding.Restore(s.funding);
            foreach (var p in s.receipts) { var account=p.account==BuildTool.Road ? p.use : p.account; purchases.Push((p.use,p.price,p.upkeep,account)); Funding.Register(account,p.upkeep); }
        }
    }
    internal sealed partial class CityTrade
    {
        internal CitySave.Freight Save()=>new() {
            month=Month,idleSources=IdleSources,idleFactories=IdleFactories,idleShops=IdleShops,bought=ImportCost,
            sold=ExportIncome,made=Made.ToArray(),local=Local.ToArray(),imports=Imported.ToArray(),exports=Exported.ToArray(),stored=Stored.ToArray()
        };
        internal void Restore(CitySave.Freight s)
        {
            Month=s.month; IdleSources=s.idleSources; IdleFactories=s.idleFactories; IdleShops=s.idleShops;
            ImportCost=s.bought; ExportIncome=s.sold;
            s.made.CopyTo(Made,0); s.local.CopyTo(Local,0); s.imports.CopyTo(Imported,0); s.exports.CopyTo(Exported,0); s.stored.CopyTo(Stored,0);
        }
    }
    internal sealed partial class CitySafety
    {
        internal void Save(CitySave.ServiceState s) { s.safetyTime=remainder; s.tick=tick; s.deaths=Deaths; }
        internal void Restore(CitySave.ServiceState s,IReadOnlyList<BuildingLot> lots)
        {
            remainder=s.safetyTime; tick=s.tick; Deaths=s.deaths; Refresh(lots);
        }
    }
    internal sealed partial class CitySanitation
    {
        internal void Save(CitySave.ServiceState s) { s.garbageTime=elapsed; s.pickup=firstPickup; s.collected=Collected; s.burned=Burned; }
        internal void Restore(CitySave.ServiceState s,IReadOnlyList<BuildingLot> lots)
        {
            elapsed=s.garbageTime; firstPickup=s.pickup; Collected=s.collected; Burned=s.burned; Refresh(lots);
        }
    }
    internal sealed partial class CityEducation
    {
        internal void Save(CitySave.ServiceState s)
        {
            CreditAttendance();
            s.schoolTime=elapsed; s.schoolCredit=lastCredit; s.term=Term; s.nextSchool=nextLevel; s.graduates=Graduates;
        }
        internal void Restore(CitySave.ServiceState s,IReadOnlyList<BuildingLot> lots)
        {
            elapsed=s.schoolTime; lastCredit=s.schoolCredit; Term=s.term; nextLevel=s.nextSchool; Graduates=s.graduates; Enroll(lots);
        }
    }
    internal sealed partial class CityDemand
    {
        internal void Save(CitySave d)
        {
            d.demandTime=LastSample; d.demandHistory=new int[SampleCount*Count];
            for (int t=0;t<SampleCount;t++)
                for (int i=0;i<Count;i++) d.demandHistory[t*Count+i]=Past((Need)i,SampleCount-1-t);
        }
        internal void Restore(CitySave d)
        {
            if (d.demandHistory.Length>Samples*Count || d.demandHistory.Length%Count!=0) throw new ArgumentException("Invalid demand history");
            SampleCount=d.demandHistory.Length/Count; newest=SampleCount-1; LastSample=d.demandTime; Now=d.time;
            for (int t=0;t<SampleCount;t++)
                for (int i=0;i<Count;i++) history[t,i]=d.demandHistory[t*Count+i];
            Revision++;
        }
    }
    internal sealed partial class CityStatistics
    {
        internal void Save(CitySave s) { s.history=months.ToArray(); s.previousBoardings=lastBoardings; s.hasRailBaseline=true; s.railBaseline=previousRegional;
            s.previousRail=lastRail; s.previousCalls=lastCalls; s.previousBins=lastBins; s.previousFreight=lastFreight; }
        internal void Restore(CitySave s) { months.AddRange(s.history); lastBoardings=s.previousBoardings;
            previousRegional=s.hasRailBaseline?s.railBaseline:new RailwayReport {visitorsIn=s.regionalRail?.arrived??0,visitorsOut=s.regionalRail?.departed??0,
                incomingCargo=s.regionalRail?.delivered??0,outgoingCargo=s.regionalRail?.collected??0,queueSeconds=s.crossingDelay};
            lastRail=s.previousRail; lastCalls=s.previousCalls; lastBins=s.previousBins; lastFreight=s.previousFreight; }
    }
}
