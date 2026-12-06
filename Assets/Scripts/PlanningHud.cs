using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal enum PlanningView { Closed, Districts, Transit, Statistics, Paint, Stops, Traffic, Files, Environment, Noise, Happiness, Levels, LineMap, Dispatch, FollowCrew, Logistics, Resources, Street, Calendar, RailDesk, RailMap, Reserves, WaterMap, Charter, Settings, Views, Register, PropertyMap, PropertyCare, Coverage, Plume, Ruler, StationOperations, Crossings, Harbor }
    internal enum PlanningAction { None, Close, Districts, Transit, Statistics, Paint, Stops, Traffic,
        AddDistrict, Policy, UndoPaint, UndoStop, OpenLine, ToggleLine, RemoveLine, FindTraffic, Files, Save, Load, NewCity, Environment, Noise, Happiness, Levels, ExampleTown, ShowLine, LocateBus, NextStop, Dispatch, FollowCrew, Practice, EmptyDump, PlayPause, Logistics, Resources, PlaceWarehouse, ZoneResource, FreightTown, LocateWarehouse, Street, UpdateStreet, ReverseStreet, SeeStreet, Calendar, BookEvent, CancelEvent, LocateEvent, RailDesk, RailMap, LocateTrain, NextPlatform, Reserves, ReservePolicy, FindReserve, WaterMap, Charter, ClaimGrant, FindEntry, Settings, Views, ResumeAuto, SaveView, RecallView, PhotoMode, PlantStreet, Register, PropertyMap, LocateProperty, PropertyCare, Coverage, NextGap, Plume, Ruler, ClearRuler, StationOperations, BeginBranch, CrossingTown, Crossings, NextCrossing, Harbor, PlacePier, LocatePier, HarborTown }

    internal sealed partial class RoadHud
    {
        public PlanningView Planning;
        public bool SnapRuler=true;
        public int DistrictId, LineIndex, StopIndex, BrushRadius=2;
        public bool Erase;
        public LocalPolicy SelectedPolicy;
        public string PlanMessage="";
        int statSeries, districtPage;
        int chartGroup;
        static readonly string[] ChartNames={"Population","Monthly net","Bus boardings","Traffic flow","Treasury","Tourist arrivals","Happiness","Employed residents","Educated residents","Tax projection","Operating costs","Net trade",
            "Rail boardings","Calls resolved","Bins delivered","Goods by rail","Stored electricity","Stored water","Homes exposed","Regional arrivals","Returning visitors","Incoming rail cargo","Outgoing rail cargo","Crossing delay (veh-s)"};
        bool confirmRemove;
        static Rect PlanButton=>new(LandButton.xMax+5,Treasury.y,132,31);
        static Rect PlanBar=>new((W-806)/2,H-87,806,70);
        static Rect PlanHead=>new(20,20,450,52);
        public bool QualityMap=>Planning==PlanningView.Noise || Planning==PlanningView.Happiness || Planning==PlanningView.Levels;
        public bool MapPlanning=>Planning==PlanningView.Crossings || Planning==PlanningView.Ruler || Planning==PlanningView.Plume || Planning==PlanningView.Coverage || Planning==PlanningView.PropertyMap || Planning==PlanningView.WaterMap || Planning==PlanningView.RailMap || Planning==PlanningView.Resources || Planning==PlanningView.FollowCrew || QualityMap || Planning==PlanningView.LineMap || Planning==PlanningView.Paint || Planning==PlanningView.Stops || Planning==PlanningView.Traffic;
        public bool PlanCovers(Vector3 screen)
        {
            if (!MapPlanning) return true;
            var p=new Vector2(screen.x/Scale,(Screen.height-screen.y)/Scale);
            return PlanBar.Contains(p) || PlanHead.Contains(p) || Compass.Contains(p);
        }
        public void SetPlanning(PlanningView view)
        {
            Planning=view; PlanMessage=""; confirmRemove=false; fileConfirm=PlanningAction.None;
        }
        public PlanningAction DrawPlanning(CityDistricts ds,CityBuses buses,CityStatistics stats,TrafficSurvey traffic,CityBudget budget,
            Residents residents,CityClock clock,int stopCount)
        {
            Init();
            var old=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            var result=MapPlanning ? DrawMapPlan(ds,buses,traffic,clock,stopCount) : DrawPlanBook(ds,buses,stats,traffic,budget,residents);
            GUI.matrix=old;
            return result;
        }

        PlanningAction DrawPlanBook(CityDistricts ds,CityBuses buses,CityStatistics stats,TrafficSurvey traffic,CityBudget budget,Residents people)
        {
            Box(new Rect(0,0,W,H),new Color(.06f,.13f,.13f,.62f));
            Rect panel=new((W-826)/2,(H-456)/2,826,456);
            float x=panel.x,y=panel.y;
            Box(new Rect(x+4,y+5,panel.width,panel.height),new Color(.05f,.12f,.11f,.40f));
            Box(panel,Paper);
            GUI.Label(new Rect(x+22,y+9,338,36),"City hall",darkNumber);
            if (ToolButton(new Rect(x+168,y+13,156,29),"City calendar",Planning==PlanningView.Calendar)) return PlanningAction.Calendar;
            GUI.Label(new Rect(x+478,y+14,246,24),$"{CityBudget.Money(budget.Cash)} treasury    ·    Month {budget.Month}",darkText);
            if (ToolButton(new Rect(x+730,y+14,74,28),"Close",false)) return PlanningAction.Close;
            if (ToolButton(new Rect(x+20,y+56,94,31),"Districts",Planning==PlanningView.Districts)) return PlanningAction.Districts;
            if (ToolButton(new Rect(x+118,y+56,88,31),"Transit",Planning==PlanningView.Transit || Planning==PlanningView.Harbor || Planning==PlanningView.RailDesk || Planning==PlanningView.StationOperations)) return PlanningAction.Transit;
            if (ToolButton(new Rect(x+210,y+56,93,31),"Statistics",Planning==PlanningView.Statistics)) return PlanningAction.Statistics;
            if (ToolButton(new Rect(x+664,y+56,142,31),"City files",Planning==PlanningView.Files)) return PlanningAction.Files;
            if (ToolButton(new Rect(x+307,y+56,128,31),"Neighborhoods",Planning==PlanningView.Environment)) return PlanningAction.Environment;
            if (ToolButton(new Rect(x+439,y+56,105,31),"Dispatch",Planning==PlanningView.Dispatch)) return PlanningAction.Dispatch;
            if (ToolButton(new Rect(x+548,y+56,112,31),"Freight",Planning==PlanningView.Logistics)) return PlanningAction.Logistics;
            if (ToolButton(new Rect(x+333,y+13,135,29),Operations.Charter.Available>0?$"Grants  ·  {Operations.Charter.Available}":"City charter",Planning==PlanningView.Charter)) return PlanningAction.Charter;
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
            GUI.Label(new Rect(x+22,y+99,230,20),$"DISTRICTS    {list.Count} / {CityDistricts.Limit}",darkSmall);
            for (int i=0;i<list.Count;i++)
            {
                Rect row=new(x+20,y+127+i*31,211,27);
                if (ToolButton(row,list[i].Name,DistrictId==i)) { DistrictId=i; GUI.FocusControl(null); }
                Box(new Rect(row.x,row.y,5,row.height),Tint(CityDistricts.Colors[i]));
            }
            if (list.Count<CityDistricts.Limit && ToolButton(new Rect(x+20,y+385,211,30),"+  New district",false)) return PlanningAction.AddDistrict;
            if (list.Count==0)
            {
                GUI.Label(new Rect(x+265,y+144,535,32),"Create a district to paint its boundaries and set local policies.",darkText);
                return PlanningAction.None;
            }
            DistrictId=Mathf.Clamp(DistrictId,0,list.Count-1);
            var d=list[DistrictId]; float left=x+255;
            GUI.SetNextControlName("district-name");
            string name=GUI.TextField(new Rect(left,y+112,296,29),d.Name,25);
            if (name!=d.Name) d.Name=name;
            if (ToolButton(new Rect(x+580,y+112,226,29),"Paint boundaries",false))
            {
                if (string.IsNullOrWhiteSpace(d.Name)) d.Name="District "+(DistrictId+1);
                return PlanningAction.Paint;
            }
            GUI.Label(new Rect(left,y+151,550,24),$"{d.Cells*16:N0} m²    ·    {d.Homes} homes    ·    {d.JobsFilled} filled jobs    ·    {d.Properties} properties",darkText);
            if (ToolButton(new Rect(left,y+178,130,26),"Services",districtPage==0)) districtPage=0;
            if (ToolButton(new Rect(left+135,y+178,149,26),"Households",districtPage==1)) districtPage=1;
            if (ToolButton(new Rect(left+289,y+178,131,26),"Accounts",districtPage==2)) districtPage=2;
            if (districtPage==2) { DrawDistrictAccounts(left,y+211,d); return PlanningAction.None; }
            int first=districtPage==0?0:5,end=districtPage==0?5:CityDistricts.Policies.Length;
            for (int i=first;i<end;i++)
            {
                var p=CityDistricts.Policies[i]; bool on=(d.Policies&p)!=0;
                float row=y+211+(i-first)*43;
                Box(new Rect(left,row-2,551,39),i%2==0?Tint(0xe7ebdf):Paper);
                GUI.Label(new Rect(left+7,row,202,18),CityDistricts.PolicyNames[i],darkText);
                GUI.Label(new Rect(left+7,row+17,394,17),CityDistricts.Effects[i],darkSmall);
                GUI.Label(new Rect(left+356,row+5,120,22),CityDistricts.Rate(p)>0 ? $"${CityDistricts.Rate(p)}/site" : "$0/site",darkText);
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
                Box(new Rect(x,top,550,25),i%2==0?Tint(0xe7ebdf):Paper);
                GUI.Label(new Rect(x+8,top+2,169,23),labels[i],darkText);
                GUI.Label(new Rect(x+182,top+2,208,23),rate+"% of "+CityBudget.Money(d.Taxable[i]),darkText);
                GUI.Label(new Rect(x+420,top+2,128,23),CityBudget.Money(tax),darkText);
            }
            GUI.Label(new Rect(x,y+92,552,23),$"Monthly tax {CityBudget.Money(total)}   ·   Policy costs {CityBudget.Money(d.MonthlyCost)}",darkText);
            GUI.Label(new Rect(x,y+124,552,23),$"{d.ServedHomes}/{d.Homes} homes fully serviced   ·   Household happiness {(d.Homes>0?d.HappinessSum/d.Homes:0)}%",darkText);
            GUI.Label(new Rect(x,y+153,552,23),$"{d.WaitingBins} bins waiting   ·   {d.Incidents} incidents or repairs   ·   {d.PendingProjects} building sites",darkText);
            GUI.Label(new Rect(x,y+188,552,25),"Figures cover properties inside the painted district.",darkSmall);
        }

        PlanningAction DrawTransit(float x,float y,CityBuses buses,CityBudget budget)
        {
            var lines=buses.Lines;
            if (ToolButton(new Rect(x+457,y+102,154,29),"Waterfront & piers",false)) return PlanningAction.Harbor;
            if (ToolButton(new Rect(x+617,y+102,186,29),"Rail services & fares",false)) return PlanningAction.RailDesk;
            GUI.Label(new Rect(x+22,y+103,230,21),$"BUS NETWORK    {lines.Count} / {CityBuses.MaxLines}",darkSmall);
            for (int i=0;i<lines.Count;i++)
            {
                Rect r=new(x+20,y+135+i*34,224,29);
                if (ToolButton(r,lines[i].Name,LineIndex==i)) { LineIndex=i; confirmRemove=false; }
                Box(new Rect(r.x,r.y,6,r.height),Tint(lines[i].Color));
            }
            if (lines.Count<CityBuses.MaxLines && ToolButton(new Rect(x+20,y+379,224,33),"+  Draw a bus line",false)) return PlanningAction.Stops;
            float left=x+268;
            GUI.Label(new Rect(left,y+105,188,28),$"Fares this month   {CityBudget.Money(budget.PendingFares)}",darkText);
            if (lines.Count==0)
            {
                GUI.Label(new Rect(left,y+159,513,24),"Place at least two stops on connected streets to open a loop.",darkText);
                GUI.Label(new Rect(left,y+190,516,24),$"One 12-seat bus costs $60/month at standard funding. Current fare is {CityBudget.Money(buses.TicketPrice)}.",darkText);
                return PlanningAction.None;
            }
            LineIndex=Mathf.Clamp(LineIndex,0,lines.Count-1);
            var line=lines[LineIndex];
            string state=!line.Enabled?"Suspended":line.Connected?"In service":"Broken road connection";
            line.Name=GUI.TextField(new Rect(left,y+148,276,30),line.Name,25);
            GUI.Label(new Rect(left+286,y+150,226,28),state,darkText);
            GUI.Label(new Rect(left,y+202,515,25),$"{line.Stops.Count} stops    ·    {line.Riders}/{CityBuses.Capacity} aboard    ·    {line.Waiting} waiting",darkText);
            GUI.Label(new Rect(left,y+237,515,24),$"{line.Boardings} boardings    ·    {line.Trips} completed circuits",darkText);
            if (ToolButton(new Rect(left,y+294,237,34),line.Enabled?"Suspend service":"Resume service",false)) return PlanningAction.ToggleLine;
            if (ToolButton(new Rect(left+248,y+294,252,34),confirmRemove?"Confirm removal":"Remove line",false))
            {
                if (confirmRemove) return PlanningAction.RemoveLine;
                confirmRemove=true;
            }
            if (ToolButton(new Rect(left,y+384,245,32),"Show line on map",false)) return PlanningAction.ShowLine;
            GUI.Label(new Rect(left,y+350,521,23),"Residents use stops within a 22 m walk at both ends of a trip.",darkText);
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
            int first=chartGroup switch {0=>0,1=>7,2=>12,_=>19};
            int end=chartGroup switch {0=>7,1=>12,2=>19,_=>ChartNames.Length};
            for (int i=first;i<end;i++)
                if (ToolButton(new Rect(x+20,y+132+(i-first)*27,183,24),ChartNames[i],statSeries==i)) statSeries=i;
            var months=stats.Months;
            Rect plot=new(x+224,y+120,580,189); Box(plot,Ink);
            double low=0,high=1;
            foreach (var m in months) { var v=StatValue(m,statSeries); low=System.Math.Min(low,v); high=System.Math.Max(high,v); }
            if (statSeries==3 || statSeries==6) high=100;
            GUI.Label(new Rect(plot.x+12,plot.y+5,551,22),$"{ChartNames[statSeries]}    ·    Last {months.Count} settled months",small);
            float y0=plot.yMax-24, height=plot.height-58;
            for (int g=0;g<=3;g++) Box(new Rect(plot.x+54,y0-g*height/3,plot.width-69,1),Tint(0x43625c));
            GUI.Label(new Rect(plot.x+5,plot.y+23,48,20),high.ToString("0"),small);
            GUI.Label(new Rect(plot.x+5,y0-13,49,20),low.ToString("0"),small);
            if (months.Count==0) GUI.Label(new Rect(plot.x+100,plot.center.y-12,390,27),"History begins at the first month-end settlement.",buttonLight);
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
                GUI.Label(new Rect(plot.x+12,plot.yMax-22,551,20),chartGroup==3 && !last.hasRailReport?$"Month {last.Number}   ·   No railway report recorded":$"Month {last.Number}   ·   {StatValue(last,statSeries):N0}{(statSeries==3 || statSeries==6?"%":"")}",small);
            }
            GUI.Label(new Rect(x+22,y+331,783,25),$"{people.People.Count} residents    ·    {traffic.Vehicles} vehicles on city streets    ·    {traffic.Flow}% traffic flow    ·    Last transit fares {CityBudget.Money(budget.LastFares)}",darkText);
            GUI.Label(new Rect(x+22,y+355,783,24),$"Tourism last month    ·    {budget.Tourism.lastGuests} visitors    ·    {CityBudget.Money(budget.Tourism.lastIncome)} admissions    ·    {budget.Tourism.totalGuests} visits to date",darkText);
            if (ToolButton(new Rect(x+22,y+382,246,33),"Inspect traffic on the map",false)) return PlanningAction.Traffic;
            if (ToolButton(new Rect(x+283,y+382,223,33),"Street directory",false)) return PlanningAction.Street;
            if (ToolButton(new Rect(x+521,y+382,281,33),"Survey distance & bearing",false)) return PlanningAction.Ruler;
            return PlanningAction.None;
        }
        PlanningAction DrawMapPlan(CityDistricts districts,CityBuses buses,TrafficSurvey traffic,CityClock clock,int stopCount)
        {
            Rect h=PlanHead,b=PlanBar;
            Box(h,Ink); Box(b,Ink); DrawCompass();
            string titleText=Planning==PlanningView.Crossings?"Railway level crossings":Planning==PlanningView.Ruler?"Map survey":Planning==PlanningView.Plume?"Pollution forecast":Planning==PlanningView.Coverage?"Service coverage":Planning==PlanningView.PropertyMap?"Land use & properties":Planning==PlanningView.WaterMap ? "Water quality" : Planning==PlanningView.RailMap ? "Passenger railway" : Planning==PlanningView.Resources ? "Natural resources" : Planning==PlanningView.FollowCrew ? "Dispatch tracker" : Planning==PlanningView.LineMap ? buses.Lines[LineIndex].Name : Planning==PlanningView.Paint ? districts.All[DistrictId].Name : Planning==PlanningView.Stops ? "New bus line" : QualityMap ? (Planning==PlanningView.Noise ? "Noise exposure" : Planning==PlanningView.Levels ? "Building levels" : "Neighborhood happiness") : "Traffic flow";
            GUI.Label(new Rect(h.x+12,h.y+7,h.width-140,32),titleText,title);
            GUI.Label(new Rect(h.xMax-125,h.y+10,118,27),clock.Paused?"City paused":clock.TimeLabel,body);
            if (ToolButton(new Rect(b.xMax-103,b.y+7,94,29),"Done",false))
                return Planning==PlanningView.Crossings?PlanningAction.StationOperations:Planning==PlanningView.Plume?PlanningAction.Calendar:Planning==PlanningView.Coverage?PlanningAction.Dispatch:Planning==PlanningView.PropertyMap?PlanningAction.Register:Planning==PlanningView.WaterMap?PlanningAction.Reserves:Planning==PlanningView.RailMap?PlanningAction.RailDesk:Planning==PlanningView.Resources?PlanningAction.Logistics:Planning==PlanningView.FollowCrew?PlanningAction.Dispatch:Planning==PlanningView.LineMap?PlanningAction.Transit:QualityMap?PlanningAction.Environment:Planning==PlanningView.Paint?PlanningAction.Districts:Planning==PlanningView.Stops?PlanningAction.Transit:PlanningAction.Statistics;
            string hint="";
            if (Planning==PlanningView.Paint)
            {
                if (ToolButton(new Rect(b.x+8,b.y+7,102,29),"Paint",!Erase)) Erase=false;
                if (ToolButton(new Rect(b.x+114,b.y+7,93,29),"Erase",Erase)) Erase=true;
                for (int i=0;i<3;i++) if (ToolButton(new Rect(b.x+224+i*70,b.y+7,65,29),new[]{"Fine","Block","Wide"}[i],BrushRadius==i*2)) BrushRadius=i*2;
                if (districts.CanUndo && ToolButton(new Rect(b.x+467,b.y+7,143,29),"Undo stroke",false)) return PlanningAction.UndoPaint;
                hint="Drag over owned land to paint. Borders can cross streets. Z undoes a brush stroke.";
            }
            else if (Planning==PlanningView.Stops)
            {
                GUI.Label(new Rect(b.x+12,b.y+9,150,24),$"{stopCount} / {CityBuses.MaxStops} stops",body);
                if (stopCount>0 && ToolButton(new Rect(b.x+170,b.y+7,134,29),"Undo last stop",false)) return PlanningAction.UndoStop;
                if (stopCount>=2 && ToolButton(new Rect(b.x+323,b.y+7,183,29),"Open loop   $60/mo",true)) return PlanningAction.OpenLine;
                hint=PlanMessage.Length>0?PlanMessage:"Click streets in order. The bus returns to the first stop along a legal route.";
            }
            else if (Planning==PlanningView.LineMap)
            {
                var line=buses.Lines[LineIndex];
                if (ToolButton(new Rect(b.x+9,b.y+7,145,29),"Locate bus",false)) return PlanningAction.LocateBus;
                if (ToolButton(new Rect(b.x+162,b.y+7,177,29),"Locate next stop",false)) return PlanningAction.NextStop;
                GUI.Label(new Rect(b.x+358,b.y+11,319,22),$"{line.Riders} aboard   ·   {line.Waiting} waiting",body);
                hint=$"Stop {StopIndex+1} of {line.Stops.Count}   ·   {line.Boardings} total boardings   ·   {line.Trips} complete loops";
            }
            else if (Planning==PlanningView.Ruler)
            {
                if (ToolButton(new Rect(b.x+8,b.y+7,153,29),SnapRuler?"Snap to grid: on":"Snap to grid: off",SnapRuler)) SnapRuler=!SnapRuler;
                if (ToolButton(new Rect(b.x+171,b.y+7,154,29),"Clear survey",false)) return PlanningAction.ClearRuler;
                GUI.Label(new Rect(b.x+339,b.y+9,342,25),"Click two points to measure.",body);
                hint=PlanMessage;
            }
            else if (Planning==PlanningView.Plume) return DrawForecastBar(b);
            else if (Planning==PlanningView.Coverage) return DrawCoverageBar(b);
            else if (Planning==PlanningView.PropertyMap)
            {
                GUI.Label(new Rect(b.x+12,b.y+9,675,24),PlanMessage,body);
                hint="Green   Housing     ·     Gold   Workplaces     ·     Blue   Civic sites     ·     Red   Needs attention";
            }
            else if (Planning==PlanningView.WaterMap)
            {
                GUI.Label(new Rect(b.x+12,b.y+9,671,23),PlanMessage,body);
                hint="Water flows north (+Z). Keep intakes upstream. Teal is clean, amber and brown indicate discharge.";
            }
            else if (Planning==PlanningView.Crossings) return DrawCrossingsBar(b);
            else if (Planning==PlanningView.RailMap) return DrawRailBar(b);
            else if (Planning==PlanningView.Resources) return DrawResourceBar(b);
            else if (Planning==PlanningView.FollowCrew) return DrawTracker(b,clock);
            else if (QualityMap)
            {
                GUI.Label(new Rect(b.x+12,b.y+8,655,24),PlanMessage,body);
                hint=Planning==PlanningView.Noise ? "Green   Quiet     ·     Amber   Noticeable     ·     Red   Loud" : Planning==PlanningView.Levels ? "Sand   Level 1     ·     Teal   Level 2     ·     Blue   Level 3" : "Red   Unhappy     ·     Amber   Mixed     ·     Green   Happy";
            }
            else
            {
                GUI.Label(new Rect(b.x+12,b.y+9,390,23),$"City flow   {traffic.Flow}%      ·      {traffic.Vehicles} vehicles observed",body);
                if (traffic.PeakSegment>=0 && ToolButton(new Rect(b.x+422,b.y+7,187,29),"Locate slowest street",false)) return PlanningAction.FindTraffic;
                hint="Green ≥75%   ·   Amber ≥40%   ·   Red <40%   ·   Gray empty.   "+PlanMessage;
            }
            GUI.Label(new Rect(b.x+12,b.y+39,b.width-26,23),hint,body);
            return PlanningAction.None;
        }
    }
}
