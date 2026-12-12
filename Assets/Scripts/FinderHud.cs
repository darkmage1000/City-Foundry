using System;
using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public ToolFinder.Entry Result;
        static readonly string[] Groups=Enum.GetNames(typeof(ToolFinder.Page));
        string query="";
        int filter,first,highlight;
        bool focusQuery;
        readonly List<ToolFinder.Entry> results=new();
        public void StartFinder()
        {
            query=""; filter=0; focusQuery=true; FilterResults();
        }
        public void OpenLedger(ToolFinder.Shortcut section)
        {
            budgetPage=section switch {
                ToolFinder.Shortcut.Loans=>BudgetPage.Loans, ToolFinder.Shortcut.Trade=>BudgetPage.Trade,
                ToolFinder.Shortcut.Funding=>BudgetPage.Services, _=>BudgetPage.Taxes };
            BudgetOpen=true;
        }
        void FilterResults()
        {
            results.Clear(); first=highlight=0; PlanMessage="";
            var words=query.Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            foreach (var item in ToolFinder.Items)
                if ((filter==0 || (int)item.Group==filter) && item.Matches(words)) results.Add(item);
        }
        PlanningAction Choose(int index)
        {
            if (index<0 || index>=results.Count) return PlanningAction.None;
            Result=results[index];
            if (Result.Unlock>Operations.Zoning.PeakSize)
            { PlanMessage="Requires "+Result.Unlock+" completed lots at peak."; return PlanningAction.None; }
            if ((Result.Action==PlanningAction.Metro || Result.Action==PlanningAction.Stops) && Operations.Buses.Lines.Count>=CityBuses.MaxLines)
            { PlanMessage="All line slots are in use."; return PlanningAction.None; }
            GUI.FocusControl(null);
            return Result.Action!=PlanningAction.None ? Result.Action : PlanningAction.Launch;
        }
        PlanningAction DrawFinder(float x,float y)
        {
            var e=Event.current;
            void Move(int target)
            {
                if (results.Count==0) return;
                highlight=Mathf.Clamp(target,0,results.Count-1);
                first=highlight/8*8;
            }
            if (e.type==EventType.KeyDown)
            {
                if (e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter) { e.Use(); return Choose(highlight); }
                if (e.keyCode==KeyCode.DownArrow || e.keyCode==KeyCode.UpArrow)
                { Move(highlight+(e.keyCode==KeyCode.UpArrow?-1:1)); e.Use(); }
            }
            if (e.type==EventType.ScrollWheel) { Move(first+(e.delta.y>0?8:-8)); e.Use(); }
            GUI.SetNextControlName("Finder");
            var typed=InputField(new Rect(x+22,y+94,662,38),query,48);
            if (focusQuery && e.type==EventType.Repaint) { GUI.FocusControl("Finder"); focusQuery=false; }
            if (typed!=query) { query=typed; FilterResults(); }
            if (query=="") Caption(new Rect(x+37,y+94,615,38),"Type a tool, place or service…",subtle);
            if (ToolButton(new Rect(x+691,y+94,112,38),"Reset",false)) StartFinder();
            for (int i=0;i<Groups.Length;i++)
                if (ToolButton(new Rect(x+22+112*i,y+142,108,30),Groups[i],filter==i))
                { filter=i; focusQuery=true; FilterResults(); }
            if (results.Count==0)
            {
                Caption(new Rect(x+23,y+211,731,33),"No matching tools",darkNumber);
                Caption(new Rect(x+23,y+251,724,30),"Try a shorter search or reset the filters to browse all categories.",darkText);
            }
            for (int i=first;i<Mathf.Min(results.Count,first+8);i++)
            {
                var item=results[i];
                var r=new Rect(x+22+(i%2)*394,y+184+(i-first)/2*57,388,52);
                bool locked=item.Unlock>Operations.Zoning.PeakSize;
                Fill(r,r.Contains(e.mousePosition)?Tint(0xc3f3ec):highlight==i?Tint(0xd2eee9):Mist,7);
                Fill(new Rect(r.x+5,r.y+8,4,36),Tint(locked?0x8fa3b6:highlight==i?0x13836d:0x6994ae),2);
                Caption(new Rect(r.x+18,r.y+4,340,23),item.Name,navActive);
                Caption(new Rect(r.x+18,r.y+26,341,22),locked?$"Unlock at {item.Unlock} completed lots":item.Detail,subtle);
                Caption(new Rect(r.xMax-30,r.y+5,24,40),locked?"–":"›",darkNumber);
                if (GUI.Button(r,GUIContent.none,GUIStyle.none)) return Choose(i);
            }
            Caption(new Rect(x+22,y+420,510,31),PlanMessage!=""?PlanMessage:$"{results.Count} results     /     Up & down to select     /     Enter to open",subtle);
            if (first>0 && ToolButton(new Rect(x+538,y+421,88,30),"Previous",false)) Move(first-8);
            Caption(new Rect(x+632,y+420,70,31),results.Count==0?"":$"{first/8+1} / {(results.Count+7)/8}",buttonDark);
            if (first+8<results.Count && ToolButton(new Rect(x+710,y+421,92,30),"Next",false)) Move(first+8);
            return PlanningAction.None;
        }
    }
    public sealed partial class RoadSandbox
    {
        void LaunchResult()
        {
            var item=hud.Result;
            ChangePlan(PlanningView.Closed);
            if (item.Road.HasValue) { SetTool(BuildTool.Road); SelectRoad(item.Road.Value); }
            else if (item.Tool.HasValue)
            {
                var tool=item.Tool.Value;
                SetTool(tool);
                if (tool==BuildTool.ReplaceRoad) hud.RoadMenu=true;
                if (CityHarbor.NewPier(tool) || Waterfront.Required(tool) || tool==BuildTool.Dock) mapCamera.FocusAt(new Vector3(71,0,0));
            }
            else switch (item.Special)
            {
                case ToolFinder.Shortcut.Land: ToggleLand(); break;
                case ToolFinder.Shortcut.Demand: hud.ToggleDemand(demand); break;
                case ToolFinder.Shortcut.Photo: photoMode=true; Tell("L changes lighting   ·   F12 takes a photo   ·   F10 returns"); break;
                default: hud.OpenLedger(item.Special); break;
            }
        }
    }
}
