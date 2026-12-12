using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public bool ShowWeather=true;
        public int LeadMonths=1,TicketPrice=8;
        public BuildingLot EventVenue;
        public BuildTool LeisureTool;
        readonly List<BuildingLot> venues=new();
        int venueIndex;
        public int ForecastOffset;
        public bool ForecastFull;
        bool eventHistory,parkOpen,confirmCancel;
        Action DrawLeisure(BuildTool tool)
        {
            var r=BusinessPalette; Box(r,Ink);
            for (int i=0;i<Recreation.Tools.Length;i++)
            {
                var use=Recreation.Tools[i]; string label=use==BuildTool.Garden?"Garden":use==BuildTool.Plaza?"Plaza":Recreation.Name(use);
                if (ToolButton(new Rect(r.x+6+i*105,r.y+5,101,29),label,tool==use)) { LeisureTool=use; return Action.Leisure; }
            }
            return ToolButton(new Rect(r.x+531,r.y+5,102,29),"Calendar",false)?Action.Calendar:Action.None;
        }
        PlanningAction DrawForecastBar(Rect b)
        {
            int month=Operations.Budget.Month;
            for (int i=0;i<4;i++)
                if (ToolButton(new Rect(b.x+8+i*94,b.y+7,89,29),i==0?"Now":"Month "+(month+i),ForecastOffset==i))
                { ForecastOffset=i; return PlanningAction.Plume; }
            if (ToolButton(new Rect(b.x+392,b.y+7,242,29),ForecastFull?"At full production":"At current output",ForecastFull))
            { ForecastFull=!ForecastFull; return PlanningAction.Plume; }
            Caption(new Rect(b.x+12,b.y+40,b.width-24,23),PlanMessage,body);
            return PlanningAction.None;
        }
        PlanningAction DrawCalendar(float x,float y)
        {
            var budget=Operations.Budget; var events=budget.Events; int month=budget.Month;
            float left=x+21;
            Caption(new Rect(left,y+96,409,31),$"{CoastalWeather.Season(month)}   ·   Month {month}",darkNumber);
            if (ToolButton(new Rect(x+347,y+99,222,28),"Storms & flood risk",false)) return PlanningAction.FloodMap;
            if (ToolButton(new Rect(x+578,y+99,227,28),ShowWeather?"Weather effects   On":"Weather effects   Off",ShowWeather)) ShowWeather=!ShowWeather;
            for (int i=0;i<4;i++)
            {
                var weather=CoastalWeather.At(month+i);
                string when=i==0?"Now":"Month "+(month+i);
                if (ToolButton(new Rect(left+i*197,y+137,192,34),$"{when}  ·  {weather.Name}  {weather.Degrees}°",ForecastOffset==i)) ForecastOffset=i;
            }
            var forecast=CoastalWeather.At(month+ForecastOffset);
            Caption(new Rect(left,y+179,784,22),forecast.Effect,darkText);
            Caption(new Rect(left,y+203,784,22),$"Solar {forecast.Solar}%    ·    Wind {forecast.Wind}%    ·    Drift {forecast.WindLabel}    ·    Crops {forecast.Crops}%    ·    Road speed {forecast.Traffic}% of normal",darkSmall);
            Box(new Rect(left,y+229,784,1),Tint(0xc9d8e5));
            if (ToolButton(new Rect(left,y+240,139,27),"City events",!eventHistory)) eventHistory=false;
            if (ToolButton(new Rect(x+165,y+240,139,27),"Past events",eventHistory)) eventHistory=true;
            if (ToolButton(new Rect(x+571,y+240,232,27),"Pollution forecast map",false)) return PlanningAction.Plume;
            if (eventHistory)
            {
                var past=events.History;
                if (past.Count==0) Caption(new Rect(left,y+292,781,30),"Completed events appear here with their attendance and ticket receipts.",darkText);
                for (int i=0;i<past.Count;i++)
                {
                    var p=past[i]; float top=y+281+i*26;
                    Caption(new Rect(left,top,271,23),p.name,darkText);
                    Caption(new Rect(x+296,top,508,23),$"M{p.start}–{p.end}   ·   {p.residents} locals + {p.visitors} visitors   ·   Net {CityBudget.Money(p.takings-p.fee)}",darkText);
                }
                return PlanningAction.None;
            }
            if (events.Venue!=null)
            {
                var site=events.Venue;
                Caption(new Rect(left,y+280,781,25),$"{Recreation.Program(site.Use)}    ·    {(events.Live?"Open now":"Booked")}    ·    Months {events.Start}–{events.End-1}",darkText);
                Caption(new Rect(left,y+311,781,24),$"{events.Residents} local admissions + {events.Visitors} visitor admissions    ·    {events.Attended}/{Recreation.Capacity(site.Use)} tickets    ·    {CityBudget.Money(events.Takings)} earned",darkText);
                if (ToolButton(new Rect(left,y+349,183,30),"Locate venue",false)) return PlanningAction.LocateEvent;
                if (!events.Live && ToolButton(new Rect(x+214,y+349,238,30),confirmCancel?"Confirm cancellation":"Cancel and refund fee",false))
                {
                    if (confirmCancel) { confirmCancel=false; return PlanningAction.CancelEvent; }
                    confirmCancel=true;
                }
                Caption(new Rect(left,y+397,785,22),events.Live?"Ticket receipts are deposited at month-end. Nearby homes hear event noise.":"The event opens when the city clock reaches its booked month.",darkSmall);
                return PlanningAction.None;
            }
            confirmCancel=false; venues.Clear();
            foreach (var site in Operations.Zoning.Marked) if (site.Completed && Recreation.Venue(site.Use)) venues.Add(site);
            if (venues.Count==0)
            {
                Caption(new Rect(left,y+291,776,47),"Build a park or a landmark to host the first city event. P opens the park palette.",darkText);
                return PlanningAction.None;
            }
            venueIndex=Mathf.Clamp(venueIndex,0,venues.Count-1); EventVenue=venues[venueIndex];
            if (ToolButton(new Rect(left,y+282,59,29),"Prev",false)) { venueIndex=(venueIndex+venues.Count-1)%venues.Count; PlanMessage=""; }
            if (ToolButton(new Rect(x+331,y+282,59,29),"Next",false)) { venueIndex=(venueIndex+1)%venues.Count; PlanMessage=""; }
            EventVenue=venues[venueIndex];
            Caption(new Rect(x+90,y+286,239,25),$"{Recreation.Name(EventVenue.Use)}   {venueIndex+1}/{venues.Count}",darkText);
            Caption(new Rect(x+410,y+285,395,26),$"{Recreation.Program(EventVenue.Use)}   ·   {Recreation.Capacity(EventVenue.Use)} tickets",darkText);
            Caption(new Rect(left,y+328,86,24),"Opens",darkSmall);
            for (int i=1;i<=3;i++) if (ToolButton(new Rect(x+90+(i-1)*91,y+320,87,29),"Month "+(month+i),LeadMonths==i)) LeadMonths=i;
            Caption(new Rect(x+410,y+328,78,23),"Admission",darkSmall);
            for (int i=0;i<3;i++) if (ToolButton(new Rect(x+488+i*76,y+320,71,29),i==0?"Free":"$"+(i*8),TicketPrice==i*8)) TicketPrice=i*8;
            if (ToolButton(new Rect(left,y+363,254,31),$"Book for {CityBudget.Money(Recreation.Fee(EventVenue.Use))}",false)) return PlanningAction.BookEvent;
            Caption(new Rect(x+293,y+369,511,24),"Runs for two months. Lower prices draw more visitors.",darkSmall);
            Caption(new Rect(left,y+404,780,23),PlanMessage.Length>0?PlanMessage:"Local residents can walk to parks. Interstate visitors need a road to the venue.",darkSmall);
            return PlanningAction.None;
        }
    }
}
