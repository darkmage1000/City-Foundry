using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        bool reviewStatement;
        public int LedgerBack;
        static readonly int[] Alerts={0,1000,5000,10000};
        void DrawCashSummary(Rect r,CityBudget budget)
        {
            float x=r.x+289,y=r.y+3;
            Fill(new Rect(x,y,214,218),Ink,7);
            Caption(new Rect(x+12,y+8,189,22),"BASE CASH FLOW",small);
            Caption(new Rect(x+12,y+31,189,34),CityBudget.Money(budget.ProjectedNet),title);
            long income=budget.MonthlyTax, expenses=budget.OperatingExpenses+budget.MonthlyPrincipal+budget.MonthlyInterest;
            float scale=188f/System.Math.Max(1,System.Math.Max(income,expenses));
            Caption(new Rect(x+12,y+71,191,22),"Taxes    "+CityBudget.Money(income),body);
            Fill(new Rect(x+12,y+96,188,7),Slate,3); Fill(new Rect(x+12,y+96,income*scale,7),Mint,3);
            Caption(new Rect(x+12,y+110,191,22),"Costs & debt    "+CityBudget.Money(expenses),body);
            Fill(new Rect(x+12,y+135,188,7),Slate,3); Fill(new Rect(x+12,y+135,expenses*scale,7),Tint(0xffab75),3);
            var low=budget.Ledger.threshold;
            Caption(new Rect(x+12,y+153,190,22),"Low cash pause    "+(low>0?CityBudget.Money(low):"Off"),body);
            if (ToolButton(new Rect(x+10,y+180,194,29),"Set reserve alert",false)) reviewStatement=true;
        }
        PlanningAction DrawLedger(float x,float y,CityBudget budget)
        {
            var book=budget.Ledger;
            float left=x+22;
            var history=book.past;
            if (history.Count>0)
            {
                LedgerBack=Mathf.Clamp(LedgerBack,0,history.Count-1);
                var report=history[history.Count-1-LedgerBack];
                if (LedgerBack<history.Count-1 && ToolButton(new Rect(left,y+91,89,28),"Earlier",false)) LedgerBack++;
                Caption(new Rect(left+101,y+91,156,28),"Month "+report.number,navActive);
                if (LedgerBack>0 && ToolButton(new Rect(left+225,y+91,84,28),"Later",false)) LedgerBack--;
                Caption(new Rect(left+319,y+91,461,28),$"Opening    {CityBudget.Money(report.opening)}      /      Closing    {CityBudget.Money(report.closing)}",darkText);
                long high=System.Math.Max(1,System.Math.Max(report.Income,report.Costs));
                void Column(float start,string label,long total,Color color)
                {
                    Fill(new Rect(start,y+130,386,38),Ink,6);
                    Caption(new Rect(start+11,y+133,363,28),label+"     "+CityBudget.Money(total),nav);
                    Fill(new Rect(start+8,y+163,370f*total/high,4),color,2);
                }
                Column(left,"Money in",report.Income,Mint);
                Column(left+396,"Money out",report.Costs,Tint(0xffaf78));
                void Row(int i,string label,long incoming,string cost,long outgoing)
                {
                    float top=y+174+i*23;
                    if (i%2==0) Fill(new Rect(left,top,782,23),Mist,4);
                    Caption(new Rect(left+10,top,212,23),label,darkText);
                    Caption(new Rect(left+223,top,157,23),CityBudget.Money(incoming),navActive);
                    Caption(new Rect(left+406,top,200,23),cost,darkText);
                    Caption(new Rect(left+610,top,161,23),CityBudget.Money(outgoing),navActive);
                }
                Row(0,"Tax receipts",report.tax,"Operations",report.operations);
                Row(1,"Fares",report.fares,"Construction",report.construction);
                Row(2,"Visits & events",report.admissions,"Event bookings",report.bookings);
                Row(3,"Exports",report.exports,"Imports",report.imports);
                Row(4,"Loans received",report.borrowed,"Principal repaid",report.principal);
                Row(5,"Grants",report.grants,"Loan interest",report.interest);
                Row(6,"Refunds",report.refunds,"Flood cleanup",report.cleanup);
                Caption(new Rect(left,y+343,771,26),$"Cash change    {CityBudget.Money(report.Change)}     /     Includes purchases and financing. Last 12 months kept.",navActive);
            }
            else
            {
                Caption(new Rect(left,y+101,772,36),"First statement at month-end",darkNumber);
                Caption(new Rect(left,y+151,772,28),"Your statement will show receipts, purchases, trade, debt, cleanup and grants.",darkText);
                var current=book.current;
                Caption(new Rect(left,y+204,772,28),"Opening cash    "+CityBudget.Money(current.opening)+"     /     Construction    "+CityBudget.Money(current.construction)+"     /     Current cash    "+CityBudget.Money(budget.Cash),navActive);
                Caption(new Rect(left,y+250,772,32),$"At current rates, taxes cover {CityBudget.Money(budget.MonthlyTax)} per month. Base net is {CityBudget.Money(budget.ProjectedNet)}.",darkText);
                Caption(new Rect(left,y+293,780,35),"Fares, visitors, trade and storm costs settle separately.",subtle);
            }
            Fill(new Rect(left,y+374,781,1),Tint(0xc6d3e0));
            Caption(new Rect(left,y+388,203,33),"Pause when cash falls to",navActive);
            for (int i=0;i<Alerts.Length;i++)
            {
                int n=Alerts[i];
                if (ToolButton(new Rect(left+212+i*144,y+388,137,32),n==0?"Off":CityBudget.Money(n),book.threshold==n)) book.Limit(n,budget.Cash);
            }
            Caption(new Rect(left,y+427,780,26),"Pauses once on crossing the threshold. The alert resets when cash rises above it again.",subtle);
            return PlanningAction.None;
        }
    }
}
