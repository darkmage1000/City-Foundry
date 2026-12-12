using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    [Serializable] internal sealed class CashMonth
    {
        public int number;
        public long opening,closing,tax,fares,admissions,exports,grants,borrowed,refunds;
        public long operations,interest,principal,imports,construction,cleanup,bookings;
        public long Income=>tax+fares+admissions+exports+grants+borrowed+refunds;
        public long Costs=>operations+interest+principal+imports+construction+cleanup+bookings;
        public long Change=>Income-Costs;
    }

    [Serializable] internal sealed class CityLedger
    {
        public List<CashMonth> past=new();
        public CashMonth current=new() {number=1,opening=50000};
        public int threshold;
        public bool armed;
        public double taxShare,interestShare;
        public CityLedger Copy()=>JsonUtility.FromJson<CityLedger>(JsonUtility.ToJson(this));
        public void Limit(int minimum,long cash)
        {
            threshold=minimum; armed=cash>minimum;
        }
        // Crossing the threshold pauses once. A recovery arms the next alert.
        public bool ShouldPause(long cash)
        {
            if (threshold<=0) return false;
            if (cash>threshold) { armed=true; return false; }
            if (!armed) return false;
            armed=false; return true;
        }
        public void Accrue(CityBudget b,double fraction)
        {
            taxShare+=b.MonthlyTax*fraction;
            interestShare+=b.MonthlyInterest*fraction;
        }
        public void Close(CityBudget b,long operatingNet,int principal,bool settledTrade)
        {
            var m=current;
            m.number=b.Month;
            m.tax=(long)Math.Round(taxShare);
            m.interest=(long)Math.Round(interestShare);
            // Use the actual rounded accrual. Mid-month changes to rates and
            // service funding then reconcile to the exact amount withdrawn.
            // Half-unit ties can otherwise report negative upkeep in a debt-only month.
            if (m.tax-m.interest<operatingNet) m.tax=m.interest+operatingNet;
            m.operations=m.tax-m.interest-operatingNet;
            m.fares=b.LastFares;
            m.admissions=b.Tourism.lastIncome+b.Events.LastReceipts;
            m.principal+=principal;
            if (settledTrade)
            {
                m.exports=b.Trade.ExportIncome; m.imports=b.Trade.ImportCost;
                m.cleanup=b.Flood.LastBill;
            }
            m.closing=b.Cash;
            past.Add(m); if (past.Count>12) past.RemoveAt(0);
            taxShare=interestShare=0;
            current=new CashMonth {number=b.Month+1,opening=b.Cash};
        }
    }
    internal sealed partial class CityBudget
    {
        public CityLedger Ledger=new();
        void ReturnFee(int amount)
        {
            Cash+=amount;
            Ledger.current.refunds+=amount;
        }
        public void MatchGrant(int amount)
        {
            Cash+=amount;
            Ledger.current.grants+=amount;
        }
    }
}
