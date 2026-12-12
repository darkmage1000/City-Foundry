using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    public sealed partial class RoadSandbox
    {
        void AutoSaveAtMonthEnd(int month)
        {
            int interval=world.Views.autoEvery;
            if (hud.Trial.Active || interval<=0 || month%interval!=0) return;
            try { CityFiles.WriteAuto(CityFiles.Folder,Snapshot()); if (hud.Planning==PlanningView.Settings) hud.RefreshAutos(); }
            catch (Exception e) { Tell("Autosave failed. "+e.Message); }
        }
        void LoadAuto()
        {
            try
            {
                var data=CityFiles.ReadAuto(CityFiles.Folder,hud.AutoId,out bool backup);
                pendingCity=data.Restore(); pendingFocus=data.focus; pendingZoom=data.zoom;
                pendingYaw=data.hasAngles?data.yaw:14; pendingPitch=data.hasAngles?data.pitch:57; ReloadMap();
            }
            catch (Exception e) { pendingCity=null; hud.PlanMessage="Could not open autosave. "+e.Message; }
        }
    }
    internal sealed partial class RoadHud
    {
        readonly List<(string id,string label)> autos=new();
        int autoIndex;
        bool confirmAuto;
        public int ViewSlot;
        public string AutoId=>autos[autoIndex].id;
        public void RefreshAutos()
        {
            autos.Clear(); autoIndex=0; confirmAuto=false;
            try
            {
                var dir=CityFiles.Folder; if (!Directory.Exists(dir)) return;
                var seen=new HashSet<string>();
                foreach (var file in Directory.EnumerateFiles(dir,"Auto-*.json*").OrderByDescending(File.GetLastWriteTimeUtc))
                {
                    string name=Path.GetFileName(file);
                    if (!name.EndsWith(".json") && !name.EndsWith(".json.bak")) continue;
                    string id=name.Substring(5).Split('.')[0];
                    if (!Guid.TryParseExact(id,"N",out _) || !seen.Add(id)) continue;
                    try
                    {
                        var data=CityFiles.ReadAuto(dir,id,out bool backup);
                        autos.Add((id,$"{data.views?.Name??"Foundry Bay"}   ·   Month {data.finances.month}   ·   {data.citizens.Length} residents"+(backup?"   ·   backup":"")));
                    }
                    catch (Exception) { autos.Add((id,"Unreadable autosave")); }
                }
            }
            catch (Exception e) { PlanMessage="Could not list autosaves. "+e.Message; }
        }
        PlanningAction DrawSettings(float x,float y)
        {
            var views=Operations.Views; float left=x+22;
            Caption(new Rect(left,y+100,461,31),"City identity & recovery",darkNumber);
            if (ToolButton(new Rect(x+394,y+103,218,29),"Camera & viewpoints",false)) return PlanningAction.Views;
            if (ToolButton(new Rect(x+621,y+103,183,29),"Manual saves",false)) return PlanningAction.Files;
            if (ToolButton(new Rect(x+572,y+154,232,31),ReadingLens?"F8   Magnifier on":"F8   Enlarge on hover",ReadingLens)) ReadingLens=!ReadingLens;
            Caption(new Rect(left,y+159,164,25),"City name",darkText);
            views.name=InputField(new Rect(x+185,y+154,376,31),views.name??"",28);
            Caption(new Rect(left,y+213,163,25),"Autosave interval",darkText);
            int[] periods={0,1,3,6};
            for (int i=0;i<4;i++)
                if (ToolButton(new Rect(x+185+i*129,y+205,124,30),periods[i]==0?"Off":periods[i]==1?"Each month":periods[i]+" months",views.autoEvery==periods[i])) views.autoEvery=periods[i];
            if (ToolButton(new Rect(left,y+249,268,30),views.pauseAtCityHall?"Pause on entering City Hall: on":"Pause on entering City Hall: off",views.pauseAtCityHall)) views.pauseAtCityHall=!views.pauseAtCityHall;
            if (ToolButton(new Rect(x+305,y+249,239,30),CitySound.Label,CitySound.Level!=0)) CitySound.Cycle();
            if (ToolButton(new Rect(x+554,y+249,249,30),FocusMode?"F4   Restore full interface":"F4   Focus while building",FocusMode)) FocusMode=!FocusMode;
            Box(new Rect(left,y+292,781,1),MapMesh.Tint(0xc9d8e5));
            if (Trial.Active)
            {
                Caption(new Rect(left,y+313,715,27),"Saving and loading are on hold during your trial.",darkText);
                if (ToolButton(new Rect(left,y+355,240,32),"Review trial",true)) return PlanningAction.Trial;
                return PlanningAction.None;
            }
            if (autos.Count==0) Caption(new Rect(left,y+322,780,42),"Autosaves will appear here after an enabled city reaches its next save interval.",darkText);
            else
            {
                if (ToolButton(new Rect(left,y+309,66,29),"Prev",false)) { autoIndex=(autoIndex+autos.Count-1)%autos.Count; confirmAuto=false; }
                if (ToolButton(new Rect(x+732,y+309,72,29),"Next",false)) { autoIndex=(autoIndex+1)%autos.Count; confirmAuto=false; }
                Caption(new Rect(x+102,y+314,623,23),autos[autoIndex].label,darkText);
                if (ToolButton(new Rect(left,y+359,229,30),confirmAuto?"Confirm load":"Load this autosave",false))
                { if (confirmAuto) return PlanningAction.ResumeAuto; confirmAuto=true; }
                if (confirmAuto && ToolButton(new Rect(x+265,y+359,95,30),"Cancel",false)) confirmAuto=false;
                Caption(new Rect(left,y+402,780,23),confirmAuto?"Loading replaces unsaved changes in this session.":PlanMessage,darkSmall);
            }
            return PlanningAction.None;
        }
        PlanningAction DrawViews(float x,float y)
        {
            var views=Operations.Views; float left=x+21;
            Caption(new Rect(left,y+101,490,30),"Camera viewpoints",darkNumber);
            if (ToolButton(new Rect(x+410,y+102,195,29),"F6   Tour the city",false)) return PlanningAction.Tour;
            if (ToolButton(new Rect(x+614,y+102,190,29),"Enter photo mode",false)) return PlanningAction.PhotoMode;
            Caption(new Rect(left,y+151,778,26),"Save three viewpoints per city. Shift+F1–F3 stores a view and F1–F3 recalls it.",darkText);
            for (int i=0;i<3;i++)
            {
                float top=y+197+i*55; var place=views.places[i];
                Caption(new Rect(left,top+4,73,25),"F"+(i+1),darkText);
                place.name=InputField(new Rect(x+82,top,327,30),place.name??"",22); views.places[i]=place;
                if (ToolButton(new Rect(x+425,top,186,30),place.set?"Update viewpoint":"Store current view",false)) { ViewSlot=i; return PlanningAction.SaveView; }
                if (place.set && ToolButton(new Rect(x+623,top,180,30),"Go to view",false)) { ViewSlot=i; return PlanningAction.RecallView; }
            }
            if (ToolButton(new Rect(left,y+340,245,25),views.hideGrid?"Construction grid: hidden":"Construction grid: visible",!views.hideGrid)) views.hideGrid=!views.hideGrid;
            Caption(new Rect(x+282,y+343,525,22),"Photo mode hides the grid. Press L there to change lighting.",darkSmall);
            Caption(new Rect(left,y+372,783,23),"Comma / period rotate. Page Up / Down tilt. Home faces north. F10 hides the interface.",darkText);
            Caption(new Rect(left,y+395,782,28),PlanMessage.Length>0?PlanMessage:"F12 captures a clean PNG in the Photos folder beside your city saves.",darkSmall);
            return PlanningAction.None;
        }
    }
}
