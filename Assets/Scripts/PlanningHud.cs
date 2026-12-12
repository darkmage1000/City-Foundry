using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal enum PlanningView { Closed, Districts, Transit, Statistics, Paint, Stops, Traffic, Files, Environment, Noise, Happiness, Levels, LineMap, Dispatch, FollowCrew, Logistics, Resources, Street, Calendar, RailDesk, RailMap, Reserves, WaterMap, Charter, Settings, Views, Register, PropertyMap, PropertyCare, Coverage, Plume, Ruler, StationOperations, Crossings, Harbor, Trial, Find, Council, BikeMap, FloodMap, Ledger, Airport, WalkMap, Atlas, Diary }
    internal enum PlanningAction { None, Close, Districts, Transit, Statistics, Paint, Stops, Metro, Traffic,
        AddDistrict, Policy, UndoPaint, UndoStop, OpenLine, ToggleLine, RemoveLine, FindTraffic, Files, Save, Load, NewCity, Environment, Noise, Happiness, Levels, ExampleTown, ShowLine, LocateBus, NextStop, Dispatch, FollowCrew, Practice, EmptyDump, PlayPause, Logistics, Resources, PlaceWarehouse, ZoneResource, FreightTown, LocateWarehouse, Street, UpdateStreet, ReverseStreet, SeeStreet, Calendar, BookEvent, CancelEvent, LocateEvent, RailDesk, RailMap, LocateTrain, NextPlatform, Reserves, ReservePolicy, FindReserve, WaterMap, Charter, ClaimGrant, FindEntry, Settings, Views, ResumeAuto, SaveView, RecallView, PhotoMode, PlantStreet, Register, PropertyMap, LocateProperty, PropertyCare, Coverage, NextGap, Plume, Ruler, ClearRuler, StationOperations, BeginBranch, CrossingTown, Crossings, NextCrossing, Harbor, PlacePier, LocatePier, HarborTown, Trial, BeginTrial, RestoreTrial, AcceptTrial, RunTrial, Find, Launch, Council, SignPetition, FindSigner, HelpSigner, BikeMap, FloodMap, RefreshFlood, Tour, Ledger, Airport, NewAirport, LocateAirport, RidePlane, Meridian, TitleMenu, WalkMap, RefreshWalk, WalkGap, WalkBuild, WalkLink, Atlas, AtlasJump, Diary, Join, ShowReader }

    internal sealed partial class RoadHud
    {
        public PlanningView Planning;
        public bool SnapRuler=true,RemoveLanes;
        public int DistrictId, LineIndex, StopIndex, BrushRadius=2;
        public bool Erase;
        public LocalPolicy SelectedPolicy;
        public string PlanMessage="";
        int statSeries, districtPage;
        int chartGroup;
        static readonly string[] ChartNames={"Population","Monthly net","Bus & metro rides","Traffic flow","Treasury","Tourist arrivals","Happiness","Employed residents","Educated residents","Tax projection","Operating costs","Net trade",
            "Rail boardings","Calls resolved","Bins delivered","Goods by rail","Stored electricity","Stored water","Homes exposed","Regional arrivals","Returning visitors","Incoming rail cargo","Outgoing rail cargo","Crossing delay (veh-s)"};
        bool confirmRemove;
        static Rect PlanButton=>new(LandButton.xMax+5,Treasury.y,132,31);
        static Rect PlanBar=>new((W-806)/2,H-87,806,70);
        static Rect PlanHead=>new(20,20,450,52);
        public bool QualityMap=>Planning==PlanningView.Noise || Planning==PlanningView.Happiness || Planning==PlanningView.Levels;
        public bool MapPlanning=>Planning==PlanningView.WalkMap || Planning==PlanningView.FloodMap || Planning==PlanningView.BikeMap || Planning==PlanningView.Crossings || Planning==PlanningView.Ruler || Planning==PlanningView.Plume || Planning==PlanningView.Coverage || Planning==PlanningView.PropertyMap || Planning==PlanningView.WaterMap || Planning==PlanningView.RailMap || Planning==PlanningView.Resources || Planning==PlanningView.FollowCrew || QualityMap || Planning==PlanningView.LineMap || Planning==PlanningView.Paint || Planning==PlanningView.Stops || Planning==PlanningView.Traffic;
        public bool PlanCovers(Vector3 screen)
        {
            if (!MapPlanning) return true;
            var p=new Vector2(screen.x/Scale,(Screen.height-screen.y)/Scale);
            return (Planning==PlanningView.WalkMap && AccessPanel.Contains(p)) || (Planning==PlanningView.FloodMap && FloodKey.Contains(p)) || PlanBar.Contains(p) || PlanHead.Contains(p) || Compass.Contains(p);
        }
        bool resetFocus;
        public void SetPlanning(PlanningView view)
        {
            resetFocus=true; Planning=view; confirmTrial=PlanningAction.None; PlanMessage=""; confirmRemove=false; fileConfirm=PlanningAction.None;
        }
        public PlanningAction DrawPlanning(CityDistricts ds,CityBuses buses,CityStatistics stats,TrafficSurvey traffic,CityBudget budget,
            Residents residents,CityClock clock,int stopCount)
        {
            Init();
            var old=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            if (resetFocus) { GUI.FocusControl(null); resetFocus=false; }
            var result=MapPlanning ? DrawMapPlan(ds,buses,traffic,clock,stopCount) : DrawPlanBook(ds,buses,stats,traffic,budget,residents);
            DrawExpanded();
            GUI.matrix=old;
            return result;
        }

        PlanningAction DrawPlanBook(CityDistricts ds,CityBuses buses,CityStatistics stats,TrafficSurvey traffic,CityBudget budget,Residents people)
        {
            var selection=DrawHallFrame(budget,out float x,out float y);
            if (selection!=PlanningAction.None) return selection;
            if (Planning==PlanningView.Diary) return DrawDiary(x,y);
            if (Planning==PlanningView.Atlas) return DrawAtlas(x,y);
            if (Planning==PlanningView.Council) return DrawCouncil(x,y);
            if (Planning==PlanningView.Find) return DrawFinder(x,y);
            if (Planning==PlanningView.Airport) return DrawAirport(x,y);
            if (Planning==PlanningView.Ledger) return DrawLedger(x,y,budget);
            if (Planning==PlanningView.Trial) return DrawTrial(x,y);
            if (Planning==PlanningView.Register) return DrawRegister(x,y);
            if (Planning==PlanningView.PropertyCare) return DrawPropertyCare(x,y);
            if (Planning==PlanningView.Settings) return DrawSettings(x,y);
            if (Planning==PlanningView.Views) return DrawViews(x,y);
            if (Planning==PlanningView.Charter) return DrawCharter(x,y);
            if (Planning==PlanningView.Reserves) return DrawReserves(x,y);
            if (Planning==PlanningView.StationOperations) return DrawStationOperations(x,y);
            if (Planning==PlanningView.Harbor) return DrawHarbor(x,y);
            if (Planning==PlanningView.RailDesk) return DrawRailDesk(x,y);
            if (Planning==PlanningView.Calendar) return DrawCalendar(x,y);
            if (Planning==PlanningView.Street) return DrawStreet(x,y,traffic);
            if (Planning==PlanningView.Logistics) return DrawLogistics(x,y);
            if (Planning==PlanningView.Dispatch) return DrawDispatch(x,y);
            if (Planning==PlanningView.Environment) return DrawEnvironment(x,y,budget.Quality);
            if (Planning==PlanningView.Files) return DrawFiles(x,y);
            if (Planning==PlanningView.Districts) return DrawDistricts(x,y,ds);
            if (Planning==PlanningView.Transit) return DrawTransit(x,y,buses,budget);
            return DrawStatistics(x,y,stats,traffic,budget,people);
        }

        PlanningAction DrawDistricts(float x,float y,CityDistricts districts)
        {
            var list=districts.All;
            Caption(new Rect(x+22,y+99,230,20),$"DISTRICTS    {list.Count} / {CityDistricts.Limit}",darkSmall);
            for (int i=0;i<list.Count;i++)
            {
                Rect row=new(x+20,y+127+i*31,211,27);
                if (ToolButton(row,list[i].Name,DistrictId==i)) { DistrictId=i; GUI.FocusControl(null); }
                Box(new Rect(row.x,row.y,5,row.height),Tint(CityDistricts.Colors[i]));
            }
            if (list.Count<CityDistricts.Limit && ToolButton(new Rect(x+20,y+385,211,30),"+  New district",false)) return PlanningAction.AddDistrict;
            if (list.Count==0)
            {
                Caption(new Rect(x+265,y+144,535,32),"Create a district to paint its boundaries and set local policies.",darkText);
                return PlanningAction.None;
            }
            DistrictId=Mathf.Clamp(DistrictId,0,list.Count-1);
            var d=list[DistrictId]; float left=x+255;
            GUI.SetNextControlName("district-name");
            string name=InputField(new Rect(left,y+112,296,29),d.Name,25);
            if (name!=d.Name) d.Name=name;
            if (ToolButton(new Rect(x+580,y+112,226,29),"Paint boundaries",false))
            {
                if (string.IsNullOrWhiteSpace(d.Name)) d.Name="District "+(DistrictId+1);
                return PlanningAction.Paint;
            }
            Caption(new Rect(left,y+151,550,24),$"{d.Cells*16:N0} m²    ·    {d.Homes} homes    ·    {d.JobsFilled} filled jobs    ·    {d.Properties} properties",darkText);
            if (ToolButton(new Rect(left,y+178,130,26),"Services",districtPage==0)) districtPage=0;
            if (ToolButton(new Rect(left+135,y+178,149,26),"Households",districtPage==1)) districtPage=1;
            if (ToolButton(new Rect(left+289,y+178,131,26),"Accounts",districtPage==2)) districtPage=2;
            if (districtPage==2) { DrawDistrictAccounts(left,y+211,d); return PlanningAction.None; }
            int first=districtPage==0?0:5,end=districtPage==0?5:CityDistricts.Policies.Length;
            for (int i=first;i<end;i++)
            {
                var p=CityDistricts.Policies[i]; bool on=(d.Policies&p)!=0;
                float row=y+211+(i-first)*43;
                Box(new Rect(left,row-2,551,39),i%2==0?Tint(0xe2ebf3):Paper);
                Caption(new Rect(left+7,row,202,18),CityDistricts.PolicyNames[i],darkText);
                Caption(new Rect(left+7,row+17,394,17),CityDistricts.Effects[i],darkSmall);
                Caption(new Rect(left+356,row+5,120,22),CityDistricts.Rate(p)>0 ? $"${CityDistricts.Rate(p)}/site" : "$0/site",darkText);
                if (ToolButton(new Rect(left+480,row+3,65,26),on?"On":"Off",on)) { SelectedPolicy=p; return PlanningAction.Policy; }
            }
            return PlanningAction.None;
        }

        void DrawDistrictAccounts(float x,float y,CityDistricts.District d)
        {
            long total=0;
            string[] labels={"Housing tax","Business tax","Industry tax"};
            for (int i=0;i<3;i++)
            {
                int rate=Operations.Budget.Rate(CityBudget.Sectors[i]);
                long tax=(d.Taxable[i]*rate+50)/100; total+=tax;
                float top=y+i*27;
                Box(new Rect(x,top,550,25),i%2==0?Tint(0xe2ebf3):Paper);
                Caption(new Rect(x+8,top+2,169,23),labels[i],darkText);
                Caption(new Rect(x+182,top+2,208,23),rate+"% of "+CityBudget.Money(d.Taxable[i]),darkText);
                Caption(new Rect(x+420,top+2,128,23),CityBudget.Money(tax),darkText);
            }
            Caption(new Rect(x,y+92,552,23),$"Monthly tax {CityBudget.Money(total)}   ·   Policy costs {CityBudget.Money(d.MonthlyCost)}",darkText);
            Caption(new Rect(x,y+124,552,23),$"{d.ServedHomes}/{d.Homes} homes fully serviced   ·   Household happiness {(d.Homes>0?d.HappinessSum/d.Homes:0)}%",darkText);
            Caption(new Rect(x,y+153,552,23),$"{d.WaitingBins} bins waiting   ·   {d.Incidents} incidents or repairs   ·   {d.PendingProjects} building sites",darkText);
            Caption(new Rect(x,y+188,552,25),"Figures cover properties inside the painted district.",darkSmall);
        }

        PlanningAction DrawTransit(float x,float y,CityBuses buses,CityBudget budget)
        {
            var lines=buses.Lines;
            if (ToolButton(new Rect(x+673,y+102,130,29),"Airports",false)) return PlanningAction.Airport;
            if (ToolButton(new Rect(x+393,y+102,138,29),"Harbor",false)) return PlanningAction.Harbor;
            if (ToolButton(new Rect(x+537,y+102,130,29),"Rail & fares",false)) return PlanningAction.RailDesk;
            Caption(new Rect(x+22,y+103,230,21),$"BUS & METRO    {lines.Count} / {CityBuses.MaxLines}",darkSmall);
            for (int i=0;i<lines.Count;i++)
            {
                Rect r=new(x+20,y+135+i*34,224,29);
                if (ToolButton(r,lines[i].Name,LineIndex==i)) { LineIndex=i; confirmRemove=false; }
                Box(new Rect(r.x,r.y,6,r.height),Tint(lines[i].Color));
            }
            if (lines.Count<CityBuses.MaxLines)
            {
                if (ToolButton(new Rect(x+20,y+354,224,34),"+  Bus loop",false)) return PlanningAction.Stops;
                if (ToolButton(new Rect(x+20,y+394,224,34),"+  Underground metro",true)) return PlanningAction.Metro;
            }
            if (ToolButton(new Rect(x+248,y+102,139,29),"Cycle network",false)) return PlanningAction.BikeMap;
            float left=x+268;
            Caption(new Rect(left,y+419,400,26),$"Fares this month   {CityBudget.Money(budget.PendingFares)}",darkText);
            if (lines.Count==0)
            {
                Caption(new Rect(left,y+159,513,24),"Place two or more stops on connected streets to start a bus loop.",darkText);
                Caption(new Rect(left,y+190,516,24),$"Buses use roads. 12 seats, $60 per month. Fare {CityBudget.Money(buses.TicketPrice)}.",darkText);
                Caption(new Rect(left,y+242,513,30),"Underground metro",darkNumber);
                Caption(new Rect(left,y+280,516,25),"Link separate streets with tunnels under blocks, rails and water.",darkText);
                Caption(new Rect(left,y+310,516,25),"$800 per station + $12 per metre. 54 seats, $180 per month.",darkText);
                Caption(new Rect(left,y+340,516,25),"Both modes share a fare and a 22 m walk to each stop.",darkText);
                return PlanningAction.None;
            }
            LineIndex=Mathf.Clamp(LineIndex,0,lines.Count-1);
            var line=lines[LineIndex];
            string state=!line.Enabled?"Suspended":line.Connected?"In service":"Broken road connection";
            line.Name=InputField(new Rect(left,y+148,276,30),line.Name,25);
            Caption(new Rect(left+286,y+150,226,28),state,darkText);
            Caption(new Rect(left,y+202,515,25),$"{line.Stops.Count} stops    ·    {line.Riders}/{line.Seats} aboard    ·    {line.Waiting} waiting",darkText);
            Caption(new Rect(left,y+262,515,24),$"{line.Mode}    ·    {CityBudget.Money(line.Upkeep)}/mo at 100% funding    ·    Fare {CityBudget.Money(buses.TicketPrice)}",darkText);
            Caption(new Rect(left,y+237,515,24),$"{line.Boardings} boardings    ·    {line.Trips} completed circuits",darkText);
            if (ToolButton(new Rect(left,y+294,237,34),line.Enabled?"Suspend service":"Resume service",false)) return PlanningAction.ToggleLine;
            if (ToolButton(new Rect(left+248,y+294,252,34),confirmRemove?"Confirm removal":"Remove line",false))
            {
                if (confirmRemove) return PlanningAction.RemoveLine;
                confirmRemove=true;
            }
            if (ToolButton(new Rect(left,y+384,245,32),"Show line on map",false)) return PlanningAction.ShowLine;
            Caption(new Rect(left,y+350,521,23),"Residents use stops within a 22 m walk at both ends of a trip.",darkText);
            return PlanningAction.None;
        }

        static double StatValue(CityStatistics.Month m,int series)=>series switch {
            0=>m.Population,1=>m.Net,2=>m.Trips,3=>m.Flow,5=>m.Visitors,6=>m.Happiness,7=>m.Employed,8=>m.Qualified,9=>m.Tax,10=>m.Expenses,11=>m.Trade,
            12=>m.RailTrips,13=>m.ResolvedCalls,14=>m.BinsDelivered,15=>m.FreightUnits,16=>m.StoredPower,17=>m.StoredWater,18=>m.ExposedHomes,19=>m.railway.visitorsIn,20=>m.railway.visitorsOut,21=>m.railway.incomingCargo,22=>m.railway.outgoingCargo,23=>m.railway.queueSeconds,_=>m.Cash };
        PlanningAction DrawStatistics(float x,float y,CityStatistics stats,TrafficSurvey traffic,CityBudget budget,Residents people)
        {
            if (ToolButton(new Rect(x+20,y+94,66,24),"City",chartGroup==0) && chartGroup!=0) { chartGroup=0; statSeries=0; }
            if (ToolButton(new Rect(x+91,y+94,91,24),"Economy",chartGroup==1) && chartGroup!=1) { chartGroup=1; statSeries=7; }
            if (ToolButton(new Rect(x+187,y+94,115,24),"Operations",chartGroup==2) && chartGroup!=2) { chartGroup=2; statSeries=12; }
            if (ToolButton(new Rect(x+308,y+94,96,24),"Railway",chartGroup==3) && chartGroup!=3) { chartGroup=3; statSeries=19; }
            if (ToolButton(new Rect(x+535,y+90,267,27),"F7   City atlas & map history",false)) return PlanningAction.Atlas;
            int first=chartGroup switch {0=>0,1=>7,2=>12,_=>19};
            int end=chartGroup switch {0=>7,1=>12,2=>19,_=>ChartNames.Length};
            for (int i=first;i<end;i++)
                if (ToolButton(new Rect(x+20,y+132+(i-first)*27,183,24),ChartNames[i],statSeries==i)) statSeries=i;
            var months=stats.Months;
            Rect plot=new(x+224,y+120,580,189); Box(plot,Ink);
            double low=0,high=1;
            foreach (var m in months) { var v=StatValue(m,statSeries); low=System.Math.Min(low,v); high=System.Math.Max(high,v); }
            if (statSeries==3 || statSeries==6) high=100;
            Caption(new Rect(plot.x+12,plot.y+5,551,22),ChartNames[statSeries]+(months.Count==0?"":months.Count==1?"    /    1 settled month":$"    /    Last {months.Count} settled months"),small);
            float y0=plot.yMax-24, height=plot.height-58;
            for (int g=0;g<=3;g++) Box(new Rect(plot.x+54,y0-g*height/3,plot.width-69,1),Tint(0x406886));
            Caption(new Rect(plot.x+5,plot.y+23,48,20),high.ToString("0"),small);
            Caption(new Rect(plot.x+5,y0-13,49,20),low.ToString("0"),small);
            if (months.Count==0) Caption(new Rect(plot.x+100,plot.center.y-12,390,27),"History begins at the first month-end settlement.",buttonLight);
            for (int i=0;i<months.Count;i++)
            {
                if (chartGroup==3 && !months[i].hasRailReport) continue;
                float width=(plot.width-73)/Mathf.Max(8,months.Count);
                float zero=y0-height*(float)(-low/(high-low));
                float tip=y0-height*(float)((StatValue(months[i],statSeries)-low)/(high-low));
                Box(new Rect(plot.x+57+i*width,Mathf.Min(zero,tip),width*.73f,Mathf.Max(2,Mathf.Abs(tip-zero))),tip>zero?Tint(0xe49b79):Mint);
            }
            if (months.Count>0)
            {
                // Point at a month to read its exact value without interrupting the clock.
                var mouse=Event.current.mousePosition;
                float column=(plot.width-73)/Mathf.Max(8,months.Count);
                int pointed=Mathf.FloorToInt((mouse.x-plot.x-57)/column);
                var last=plot.Contains(mouse) && pointed>=0 && pointed<months.Count ? months[pointed] : months[^1];
                Caption(new Rect(plot.x+12,plot.yMax-22,551,20),chartGroup==3 && !last.hasRailReport?$"Month {last.Number}   ·   No railway report recorded":$"Month {last.Number}   ·   {StatValue(last,statSeries):N0}{(statSeries==3 || statSeries==6?"%":"")}",small);
            }
            Caption(new Rect(x+22,y+331,783,25),$"{people.People.Count} residents    ·    {traffic.Vehicles} vehicles on city streets    ·    {traffic.Flow}% traffic flow    ·    Last transit fares {CityBudget.Money(budget.LastFares)}",darkText);
            Caption(new Rect(x+22,y+355,783,24),$"Tourism last month    ·    {budget.Tourism.lastGuests} visitors    ·    {CityBudget.Money(budget.Tourism.lastIncome)} admissions    ·    {budget.Tourism.totalGuests} visits to date",darkText);
            if (ToolButton(new Rect(x+22,y+382,246,33),"Inspect traffic on the map",false)) return PlanningAction.Traffic;
            if (ToolButton(new Rect(x+283,y+382,223,33),"Street directory",false)) return PlanningAction.Street;
            if (ToolButton(new Rect(x+521,y+382,281,33),"Survey distance & bearing",false)) return PlanningAction.Ruler;
            return PlanningAction.None;
        }
        PlanningAction DrawMapPlan(CityDistricts districts,CityBuses buses,TrafficSurvey traffic,CityClock clock,int stopCount)
        {
            if (Planning==PlanningView.Stops && DraftMetro) DrawTunnel(DraftRoute,null);
            if (Planning==PlanningView.LineMap && buses.Lines[LineIndex].Metro) DrawTunnel(buses.Lines[LineIndex].Stops,buses.Lines[LineIndex]);
            Rect h=PlanHead,b=PlanBar;
            Box(h,Ink); Box(b,Ink); DrawCompass();
            string titleText=Planning==PlanningView.WalkMap?"Walking access":Planning==PlanningView.FloodMap?"Coastal flood risk":Planning==PlanningView.BikeMap?"Cycle network":Planning==PlanningView.Crossings?"Railway level crossings":Planning==PlanningView.Ruler?"Map survey":Planning==PlanningView.Plume?"Pollution forecast":Planning==PlanningView.Coverage?"Service coverage":Planning==PlanningView.PropertyMap?"Land use & properties":Planning==PlanningView.WaterMap ? "Water quality" : Planning==PlanningView.RailMap ? "Passenger railway" : Planning==PlanningView.Resources ? "Natural resources" : Planning==PlanningView.FollowCrew ? "Dispatch tracker" : Planning==PlanningView.LineMap ? buses.Lines[LineIndex].Name : Planning==PlanningView.Paint ? districts.All[DistrictId].Name : Planning==PlanningView.Stops ? (DraftMetro?"Underground metro":"New bus line") : QualityMap ? (Planning==PlanningView.Noise ? "Noise exposure" : Planning==PlanningView.Levels ? "Building levels" : "Neighborhood happiness") : "Traffic flow";
            Caption(new Rect(h.x+12,h.y+7,h.width-140,32),titleText,title);
            Caption(new Rect(h.xMax-125,h.y+10,118,27),clock.Paused?"City paused":clock.TimeLabel,body);
            if (ToolButton(new Rect(b.xMax-103,b.y+7,94,29),"Done",false))
                return Planning==PlanningView.WalkMap?PlanningAction.Environment:Planning==PlanningView.FloodMap?PlanningAction.Calendar:Planning==PlanningView.BikeMap?PlanningAction.Transit:Planning==PlanningView.Crossings?PlanningAction.StationOperations:Planning==PlanningView.Plume?PlanningAction.Calendar:Planning==PlanningView.Coverage?PlanningAction.Dispatch:Planning==PlanningView.PropertyMap?PlanningAction.Register:Planning==PlanningView.WaterMap?PlanningAction.Reserves:Planning==PlanningView.RailMap?PlanningAction.RailDesk:Planning==PlanningView.Resources?PlanningAction.Logistics:Planning==PlanningView.FollowCrew?PlanningAction.Dispatch:Planning==PlanningView.LineMap?PlanningAction.Transit:QualityMap?PlanningAction.Environment:Planning==PlanningView.Paint?PlanningAction.Districts:Planning==PlanningView.Stops?PlanningAction.Transit:PlanningAction.Statistics;
            string hint="";
            if (Planning==PlanningView.WalkMap) return WalkBar(b);
            if (Planning==PlanningView.FloodMap) return FloodBar(b);
            if (Planning==PlanningView.BikeMap)
            {
                float metres=0;
                foreach (var road in Operations.Roads.Segments) if (road.Cycle) metres+=road.Length;
                int riders=0;
                foreach (var person in Operations.People.People) if (person.Mode==Motion.Cycling) riders++;
                Caption(new Rect(b.x+14,b.y+7,446,28),$"{metres:0} m of lanes    ·    {riders} cycling    ·    {Operations.People.BikeTrips} rides complete",body);
                if (ToolButton(new Rect(b.x+491,b.y+7,195,29),RemoveLanes?"Remove   $1/m":"Add lanes   $5/m",!RemoveLanes)) RemoveLanes=!RemoveLanes;
                hint=PlanMessage.Length>0?PlanMessage:"Click a street. Link homes and jobs with green lanes and shared paths. Bike trips can cover 125 m.";
            }
            else if (Planning==PlanningView.Paint)
            {
                if (ToolButton(new Rect(b.x+8,b.y+7,102,29),"Paint",!Erase)) Erase=false;
                if (ToolButton(new Rect(b.x+114,b.y+7,93,29),"Erase",Erase)) Erase=true;
                for (int i=0;i<3;i++) if (ToolButton(new Rect(b.x+224+i*70,b.y+7,65,29),new[]{"Fine","Block","Wide"}[i],BrushRadius==i*2)) BrushRadius=i*2;
                if (districts.CanUndo && ToolButton(new Rect(b.x+467,b.y+7,143,29),"Undo stroke",false)) return PlanningAction.UndoPaint;
                hint="Drag over owned land to paint. Borders can cross streets. Z undoes a brush stroke.";
            }
            else if (Planning==PlanningView.Stops)
            {
                Caption(new Rect(b.x+12,b.y+9,150,24),$"{stopCount} / {CityBuses.MaxStops} stops",body);
                if (stopCount>0 && ToolButton(new Rect(b.x+170,b.y+7,134,29),"Undo last stop",false)) return PlanningAction.UndoStop;
                if (DraftMetro)
                {
                    Caption(new Rect(b.x+317,b.y+8,170,26),$"Cash  {CityBudget.Money(Operations.Budget.Cash)}",body);
                    if (stopCount>=2 && ToolButton(new Rect(b.x+481,b.y+7,211,29),"Build   "+CityBudget.Money(CityBuses.TunnelPrice(DraftRoute)),true)) return PlanningAction.OpenLine;
                }
                else if (stopCount>=2 && ToolButton(new Rect(b.x+323,b.y+7,183,29),"Open loop   $60/mo",true)) return PlanningAction.OpenLine;
                hint=PlanMessage.Length>0?PlanMessage:DraftMetro?"Click streets to link stations. $800 each + $12/m   ·   $180/mo   ·   Two stops share one tunnel.":"Click streets in order. The bus returns to the first stop along a legal route.";
            }
            else if (Planning==PlanningView.LineMap)
            {
                var line=buses.Lines[LineIndex];
                if (ToolButton(new Rect(b.x+9,b.y+7,145,29),line.Metro?"Locate metro":"Locate bus",false)) return PlanningAction.LocateBus;
                if (ToolButton(new Rect(b.x+162,b.y+7,177,29),"Locate next stop",false)) return PlanningAction.NextStop;
                Caption(new Rect(b.x+358,b.y+11,319,22),$"{line.Riders} aboard   ·   {line.Waiting} waiting",body);
                hint=$"Stop {StopIndex+1} of {line.Stops.Count}   ·   {line.Boardings} total boardings   ·   {line.Trips} complete loops";
            }
            else if (Planning==PlanningView.Ruler)
            {
                if (ToolButton(new Rect(b.x+8,b.y+7,153,29),SnapRuler?"Snap to grid: on":"Snap to grid: off",SnapRuler)) SnapRuler=!SnapRuler;
                if (ToolButton(new Rect(b.x+171,b.y+7,154,29),"Clear survey",false)) return PlanningAction.ClearRuler;
                Caption(new Rect(b.x+339,b.y+9,342,25),"Click two points to measure.",body);
                hint=PlanMessage;
            }
            else if (Planning==PlanningView.Plume) return DrawForecastBar(b);
            else if (Planning==PlanningView.Coverage) return DrawCoverageBar(b);
            else if (Planning==PlanningView.PropertyMap)
            {
                Caption(new Rect(b.x+12,b.y+9,675,24),PlanMessage,body);
                hint="Green   Housing     ·     Gold   Workplaces     ·     Blue   Civic sites     ·     Red   Needs attention";
            }
            else if (Planning==PlanningView.WaterMap)
            {
                Caption(new Rect(b.x+12,b.y+9,671,23),PlanMessage,body);
                hint="Water flows north (+Z). Keep intakes upstream. Teal is clean, amber and brown indicate discharge.";
            }
            else if (Planning==PlanningView.Crossings) return DrawCrossingsBar(b);
            else if (Planning==PlanningView.RailMap) return DrawRailBar(b);
            else if (Planning==PlanningView.Resources) return DrawResourceBar(b);
            else if (Planning==PlanningView.FollowCrew) return DrawTracker(b,clock);
            else if (QualityMap)
            {
                Caption(new Rect(b.x+12,b.y+8,655,24),PlanMessage,body);
                hint=Planning==PlanningView.Noise ? "Green   Quiet     ·     Amber   Noticeable     ·     Red   Loud" : Planning==PlanningView.Levels ? "Sand   Level 1     ·     Teal   Level 2     ·     Blue   Level 3" : "Red   Unhappy     ·     Amber   Mixed     ·     Green   Happy";
            }
            else
            {
                Caption(new Rect(b.x+12,b.y+9,390,23),$"City flow   {traffic.Flow}%      ·      {traffic.Vehicles} vehicles observed",body);
                if (traffic.PeakSegment>=0 && ToolButton(new Rect(b.x+422,b.y+7,187,29),"Locate slowest street",false)) return PlanningAction.FindTraffic;
                hint="Green ≥75%   ·   Amber ≥40%   ·   Red <40%   ·   Gray empty.   "+PlanMessage;
            }
            Caption(new Rect(b.x+12,b.y+39,b.width-26,23),hint,body);
            return PlanningAction.None;
        }
    }
}
