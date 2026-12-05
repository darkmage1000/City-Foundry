using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        void DrawServiceBudget(Rect r,CityBudget budget)
        {
            float x=r.x+11;
            GUI.Label(new Rect(x,r.y,155,19),"DEPARTMENT",darkSmall);
            GUI.Label(new Rect(x+170,r.y,143,19),"FUNDING",darkSmall);
            GUI.Label(new Rect(x+326,r.y,83,19),"OUTPUT",darkSmall);
            GUI.Label(new Rect(x+411,r.y,87,19),"PER MONTH",darkSmall);
            for (int i=0;i<CityFunding.Names.Length;i++)
            {
                float y=r.y+23+i*27;
                var d=(Department)i;
                GUI.Label(new Rect(x,y,162,25),CityFunding.Names[i],darkText);
                if (ToolButton(new Rect(x+170,y,30,24),"−",false)) budget.Funding.Change(d,-1);
                GUI.Label(new Rect(x+206,y+1,61,23),budget.Funding.Rate(d)+"%",darkText);
                if (ToolButton(new Rect(x+265,y,30,24),"+",false)) budget.Funding.Change(d,1);
                string output=d==Department.Transit ? (4+(.08f*(100-budget.Funding.Rate(d)))).ToString("0")+"s wait" : budget.Funding.OutputPercent(d)+"%";
                GUI.Label(new Rect(x+326,y+1,80,23),output,darkText);
                GUI.Label(new Rect(x+411,y+1,79,23),CityBudget.Money(budget.Funding.Charge(d,budget.TransitUpkeep)),darkText);
            }
            GUI.Label(new Rect(x,r.y+191,487,22),"Funding changes capacity, coverage, school seats and bus layovers.",darkSmall);
            GUI.Label(new Rect(x,r.y+210,487,20),$"All operating expenses   {CityBudget.Money(budget.OperatingExpenses)}/month",darkText);
        }
    }
}
