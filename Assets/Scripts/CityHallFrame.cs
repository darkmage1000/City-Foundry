using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        static readonly (string label,PlanningAction action,PlanningView page)[] Sections={
            ("Districts",PlanningAction.Districts,PlanningView.Districts),
            ("Transport",PlanningAction.Transit,PlanningView.Transit),
            ("Neighborhoods",PlanningAction.Environment,PlanningView.Environment),
            ("Dispatch",PlanningAction.Dispatch,PlanningView.Dispatch),
            ("Freight & trade",PlanningAction.Logistics,PlanningView.Logistics),
            ("Utilities",PlanningAction.Reserves,PlanningView.Reserves),
            ("Statistics",PlanningAction.Statistics,PlanningView.Statistics),
            ("Calendar",PlanningAction.Calendar,PlanningView.Calendar),
            ("City charter",PlanningAction.Charter,PlanningView.Charter),
            ("What if?",PlanningAction.Trial,PlanningView.Trial),
            ("City files",PlanningAction.Files,PlanningView.Files),
            ("Settings",PlanningAction.Settings,PlanningView.Settings),
            ("City council",PlanningAction.Council,PlanningView.Council)
        };
        PlanningView Section=>Planning switch {
            PlanningView.Airport or PlanningView.Harbor or PlanningView.StationOperations or PlanningView.RailDesk=>PlanningView.Transit,
            PlanningView.Diary or PlanningView.Register or PlanningView.PropertyCare or PlanningView.Street=>PlanningView.Environment,
            PlanningView.Views=>PlanningView.Settings,PlanningView.Atlas or PlanningView.Ledger=>PlanningView.Statistics,
            _=>Planning
        };
        string HallTitle=>Planning switch {
            PlanningView.Airport=>"Flight schedules",PlanningView.Harbor=>"Harbor & piers", PlanningView.StationOperations=>"Station operations",
            PlanningView.RailDesk=>"Rail & fares", PlanningView.Register=>"Property register", PlanningView.PropertyCare=>"Property care",
            PlanningView.Street=>"Street directory",PlanningView.Views=>"Camera & viewpoints",PlanningView.Find=>"Find tools & services",
            PlanningView.Transit=>"Public transport",PlanningView.Environment=>"Neighborhoods",PlanningView.Trial=>"What if?",
            PlanningView.Reserves=>"Utility reserves", PlanningView.Logistics=>"Freight & trade",PlanningView.Charter=>"City charter",
            PlanningView.Diary=>"Travel diary",PlanningView.Atlas=>"City atlas",PlanningView.Ledger=>"Treasury statement",PlanningView.Council=>"City council",PlanningView.Files=>"City files",_=>Planning.ToString()
        };
        PlanningAction DrawHallFrame(CityBudget budget,out float x,out float y)
        {
            Fill(new Rect(0,0,W,H),new Color(.02f,.08f,.16f,.61f));
            float left=(W-1030)/2,top=(H-548)/2;
            x=left+204; y=top+18;
            Fill(new Rect(left-5,top+5,1040,551),new Color(.04f,.08f,.15f,.32f),16);
            Fill(new Rect(left,top,1030,548),Ink,14);
            Fill(new Rect(x,top,826,548),Paper,13);
            Fill(new Rect(x,top,16,548),Paper);
            Caption(new Rect(left+21,top+13,170,32),"City hall",title);
            Caption(new Rect(left+22,top+46,170,19),Operations.Views.Name,muted);
            for (int i=0;i<Sections.Length;i++)
            {
                var item=Sections[i];
                bool current=Section==item.page;
                Rect row=new(left+11,top+73+36*i,182,33);
                if (current || row.Contains(Event.current.mousePosition)) Fill(row,current?Mint:Slate,6);
                string label=item.page==PlanningView.Trial ? TrialBadge:item.label;
                Caption(new Rect(row.x+13,row.y,153,34),label,current?navActive:nav);
                if ((item.page==PlanningView.Charter && Operations.Charter.Available>0) ||
                    (item.page==PlanningView.Trial && Trial.Active) || (item.page==PlanningView.Council && Operations.Council.Active)) Fill(new Rect(row.xMax-22,row.y+13,8,8),current?Ink:Tint(0xffc268),4);
                if (GUI.Button(row,GUIContent.none,GUIStyle.none)) return item.action;
            }
            Caption(new Rect(x+21,y,410,36),HallTitle,headline);
            Caption(new Rect(x+22,y+39,492,23),$"Month {budget.Month}    /    {Operations.Clock.TimeLabel}    /    {CityBudget.Money(budget.Cash)} available",subtle);
            if (ToolButton(new Rect(x+389,y+5,142,36),"Cash flow",Planning==PlanningView.Ledger)) return PlanningAction.Ledger;
            if (ToolButton(new Rect(x+539,y+5,167,36),"Find tools    Ctrl K",Planning==PlanningView.Find)) return PlanningAction.Find;
            if (ToolButton(new Rect(x+714,y+5,91,36),"Close",false)) return PlanningAction.Close;
            Fill(new Rect(x+22,y+76,782,1),Tint(0xc7d6e4));
            Fill(new Rect(x+22,y+470,782,1),Tint(0xc7d6e4));
            Caption(new Rect(x+22,y+483,555,30),Trial.Active?"TRIAL    /    Manual saves and autosaves are on hold":"Tab   Return to city      /      Esc   Back",subtle);
            if (ToolButton(new Rect(x+633,y+482,171,30),Operations.Clock.Paused?"Resume clock":"Pause   "+Operations.Clock.Speed+"×",!Operations.Clock.Paused))
                return PlanningAction.PlayPause;
            return PlanningAction.None;
        }
    }
}
