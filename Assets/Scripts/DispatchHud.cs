using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public CitySave.World Operations;
        readonly List<BuildingLot> depots=new();
        public BuildingLot Depot {get;private set;}
        bool showDepots;
        int dispatchPage,crewId;
        public bool CameraFollow=true;
        public void Track(MunicipalFleet.Unit u) { crewId=u.Id; CameraFollow=true; }
        public MunicipalFleet.Unit TrackedCrew()
        {
            foreach (var u in Operations.Fleet.Units) if (u.Id==crewId) return u;
            return null;
        }
        static string DepotName(BuildTool use)=>CitySafety.IsStation(use)?CitySafety.Name(use):use.ToString();
        static string LotName(BuildTool use)=>use switch {
            BuildTool.ShoppingCenter=>"Shopping center",BuildTool.OfficeTower=>"Office tower",BuildTool.OilField=>"Oil field",
            BuildTool.Residential=>"House",BuildTool.Commercial=>"Shop",BuildTool.Industrial=>"Factory",_=>use.ToString() };
        PlanningAction DrawDispatch(float x,float y)
        {
            var fleet=Operations.Fleet; var units=fleet.Units;
            depots.Clear();
            foreach (var site in Operations.Zoning.Marked)
                if (site.Completed && (CitySafety.IsStation(site.Use) || CitySanitation.IsFacility(site.Use))) depots.Add(site);
            GUI.Label(new Rect(x+21,y+99,474,28),"Municipal dispatch",darkNumber);
            if (ToolButton(new Rect(x+617,y+100,188,27),Operations.Clock.Paused?"Resume simulation":"Pause simulation",false)) return PlanningAction.PlayPause;
            string response=fleet.Arrivals==0?"—":$"{fleet.ResponseTotal/fleet.Arrivals:0.0}s";
            GUI.Label(new Rect(x+22,y+136,785,23),$"{units.Count} units out    ·    {Operations.Safety.Active} active incidents    ·    {fleet.Resolved} cleared    ·    {fleet.LateArrivals} late    ·    {response} average response",darkText);
            if (ToolButton(new Rect(x+20,y+171,145,29),"Active units",!showDepots) && showDepots)
            { showDepots=false; dispatchPage=0; PlanMessage=""; }
            if (ToolButton(new Rect(x+171,y+171,150,29),"Stations & depots",showDepots) && !showDepots)
            { showDepots=true; dispatchPage=0; PlanMessage=""; }
            if (ToolButton(new Rect(x+330,y+171,183,29),"Service coverage",false)) return PlanningAction.Coverage;
            int count=showDepots?depots.Count:units.Count, pages=Mathf.Max(1,(count+4)/5);
            dispatchPage=Mathf.Clamp(dispatchPage,0,pages-1);
            if (pages>1)
            {
                if (ToolButton(new Rect(x+576,y+171,62,28),"Prev",false)) dispatchPage=(dispatchPage+pages-1)%pages;
                GUI.Label(new Rect(x+649,y+175,71,22),$"{dispatchPage+1} / {pages}",darkText);
                if (ToolButton(new Rect(x+735,y+171,70,28),"Next",false)) dispatchPage=(dispatchPage+1)%pages;
            }
            for (int row=0;row<5 && dispatchPage*5+row<count;row++)
            {
                int i=dispatchPage*5+row;
                var u=showDepots?null:units[i]; var site=showDepots?depots[i]:u.Home;
                float top=y+210+row*34;
                Box(new Rect(x+21,top,784,30),showDepots && site==Depot?Mint:row%2==0?Tint(0xe5eadd):Paper);
                Box(new Rect(x+21,top,5,30),Tint(MunicipalFleet.Color(site.Use)));
                string name=showDepots?DepotName(site.Use):$"{MunicipalFleet.Name(site.Use)}  {u.Id:D2}";
                GUI.Label(new Rect(x+35,top+4,205,23),name,darkText);
                if (showDepots)
                {
                    bool online=CitySafety.IsStation(site.Use)?CitySafety.Online(site):CitySanitation.Online(site);
                    string state=!online?"Offline":fleet.Emptying(site)?"Emptying":"In service";
                    GUI.Label(new Rect(x+238,top+4,449,23),$"{state}    ·    {fleet.Assigned(site)}/{fleet.Bays(site)} units out"+(CitySanitation.IsFacility(site.Use)?$"    ·    {site.Trash} bins on site":""),darkText);
                    if (ToolButton(new Rect(x+684,top+2,114,26),"Manage",Depot==site)) { Depot=site; PlanMessage=""; }
                }
                else
                {
                    GUI.Label(new Rect(x+235,top+4,221,24),u.Job,darkText);
                    GUI.Label(new Rect(x+465,top+4,203,24),u.Waste?$"{u.Load}/{u.Capacity} bins aboard":u.Exercise?"Training exercise":CitySafety.Label(u.Call),darkText);
                    if (ToolButton(new Rect(x+684,top+2,114,26),"Track",false)) { Track(u); return PlanningAction.FollowCrew; }
                }
            }
            if (count==0)
            {
                GUI.Label(new Rect(x+35,y+224,754,45),showDepots?"Build a fire station, police station, clinic, cemetery or waste facility on a street.":"Crews are at their stations. A call or a garbage pickup sends them out.",darkText);
                if (!showDepots) GUI.Label(new Rect(x+35,y+255,754,40),"Select Stations & depots to send an available emergency crew on a practice run.",darkText);
            }
            if (showDepots && Depot!=null && depots.Contains(Depot))
            {
                if (Depot.Use==BuildTool.Landfill)
                {
                    if (ToolButton(new Rect(x+20,y+386,218,31),fleet.Emptying(Depot)?"Resume collection":"Empty landfill",false)) return PlanningAction.EmptyDump;
                    GUI.Label(new Rect(x+254,y+392,550,24),"Recovery trucks haul stockpiles to a connected incinerator.",darkSmall);
                }
                else if (CitySafety.IsStation(Depot.Use))
                {
                    if (ToolButton(new Rect(x+20,y+386,218,31),"Dispatch practice run",false)) return PlanningAction.Practice;
                    GUI.Label(new Rect(x+252,y+392,553,23),PlanMessage.Length>0?PlanMessage:"A drill sends the crew to a nearby property and back.",darkSmall);
                }
                else GUI.Label(new Rect(x+22,y+386,777,27),"Recovery trucks pick up refuse and landfill stock. The furnace burns delivered bins each cycle.",darkSmall);
            }
            else GUI.Label(new Rect(x+22,y+389,786,25),$"{Operations.Sanitation.Waiting} bins awaiting collection    ·    {fleet.BinsDelivered} delivered    ·    {fleet.LoadsDelivered} loads    ·    {fleet.Exercises} drills completed",darkText);
            return PlanningAction.None;
        }

        PlanningAction DrawTracker(Rect bar,CityClock clock)
        {
            var u=TrackedCrew();
            if (ToolButton(new Rect(bar.x+9,bar.y+7,150,29),clock.Paused?"Resume city":"Pause city",false)) return PlanningAction.PlayPause;
            if (u==null) GUI.Label(new Rect(bar.x+180,bar.y+12,495,23),"Unit returned to base.",body);
            else
            {
                if (ToolButton(new Rect(bar.x+166,bar.y+7,148,29),CameraFollow?"Following unit":"Follow unit",CameraFollow)) CameraFollow=!CameraFollow;
                GUI.Label(new Rect(bar.x+324,bar.y+12,363,22),$"{MunicipalFleet.Name(u.Home.Use)}  {u.Id:D2}    ·    {u.Job}",body);
            }
            string hint=u==null?"Return to dispatch to select another unit.":$"Destination   {LotName(u.To.Use)}    ·    Time on duty   {u.Age:0}s    ·    "+(u.Waste?$"Load   {u.Load}/{u.Capacity} bins":u.Exercise?"Training exercise":CitySafety.Label(u.Call));
            GUI.Label(new Rect(bar.x+12,bar.y+40,bar.width-25,22),hint,body);
            return PlanningAction.None;
        }
    }
}
