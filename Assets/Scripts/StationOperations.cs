using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RegionalRail
    {
        public struct Call
        {
            public Platform stop;
            public float seconds;
            public bool atPlatform,southbound;
        }
        public int Forecast(Call[] board)
        {
            if (board.Length==0 || platforms.Count==0) return 0;
            int row=0;
            if (destination!=null && (!exchanged || dwell>0))
            {
                board[row++]=new Call {stop=destination,seconds=exchanged?0:(callDistance-distance)/Speed,
                    atPlatform=exchanged,southbound=southbound};
            }
            float elapsed=(ends[^1]-distance)/Speed+dwell+(destination!=null && !exchanged?3:0);
            bool south=!southbound;
            for (int index=next%platforms.Count;row<board.Length;index=(index+1)%platforms.Count)
            {
                var stop=platforms[index];
                float branch=(Mathf.Abs(Gate.x-Junction.x)+paths[stop.cell].Count)*RoadNetwork.Spacing;
                float approach=Mathf.Abs((south?North:South).y-Junction.y)*RoadNetwork.Spacing;
                board[row++]=new Call {stop=stop,seconds=elapsed+(approach+branch)/Speed,southbound=south};
                elapsed+=(MainLine[0].Length+branch*2)/Speed+3;
                south=!south;
            }
            return row;
        }
    }

    internal sealed partial class RoadHud
    {
        public int CrossingIndex;
        PlanningAction DrawCrossingsBar(Rect b)
        {
            var system=Operations.Zoning.Rail.Crossings; var gates=system.Gates;
            if (gates.Count==0) { GUI.Label(new Rect(b.x+12,b.y+14,620,28),"No road and rail crossings",body); return PlanningAction.None; }
            int index=CrossingIndex%gates.Count;
            var g=gates[index];
            string status=!g.Closed?"Road open":g.arm>=.999f?"Barriers down":g.warningTime==0?"Barriers rising":g.arm<=.001f?"Warning lights":"Barriers lowering";
            GUI.Label(new Rect(b.x+12,b.y+9,188,27),$"{index+1}/{gates.Count}   ·   {status}",body);
            if (ToolButton(new Rect(b.x+200,b.y+7,139,30),"Most delayed",false))
            {
                int busiest=0;
                for (int i=1;i<gates.Count;i++) if (gates[i].queuedSeconds>gates[busiest].queuedSeconds) busiest=i;
                CrossingIndex=busiest; return PlanningAction.Crossings;
            }
            if (ToolButton(new Rect(b.x+345,b.y+7,176,30),"Next crossing",false)) return PlanningAction.NextCrossing;
            if (ToolButton(new Rect(b.x+531,b.y+7,145,30),Operations.Clock.Paused?"Run city":"Pause city",false)) return PlanningAction.PlayPause;
            GUI.Label(new Rect(b.x+12,b.y+42,772,23),$"Tracks  {g.tracks}    ·    Vehicles waiting  {g.waiting}    ·    Closures  {g.closures}    ·    Longest  {g.longest:0}s    ·    Total wait  {g.queuedSeconds:0} vehicle-seconds",body);
            return PlanningAction.None;
        }
        readonly RegionalRail.Call[] arrivals=new RegionalRail.Call[3];
        static string ArrivalTime(float seconds)
        {
            int rounded=Mathf.Max(1,Mathf.CeilToInt(seconds));
            return $"{rounded/60}:{rounded%60:00}";
        }
        PlanningAction DrawStationOperations(float x,float y)
        {
            var rail=Operations.Zoning.Rail; var network=rail.Region;
            float left=x+22,right=x+442;
            GUI.Label(new Rect(left,y+100,385,32),"Regional station operations",darkNumber);
            if (ToolButton(new Rect(x+615,y+101,187,30),"Local rail & fares",false)) return PlanningAction.RailDesk;
            if (rail.Stations.Count==0)
            {
                GUI.Label(new Rect(left,y+153,780,27),"The regional train passes the western turnout in both directions.",darkText);
                GUI.Label(new Rect(left,y+192,780,52),"Extend track from the turnout and build a station. A nearby street lets passengers walk into town and businesses collect cargo.",darkText);
                if (ToolButton(new Rect(left,y+265,248,34),"Start track at the turnout",false)) return PlanningAction.BeginBranch;
                return PlanningAction.None;
            }
            PlatformIndex=Mathf.Clamp(PlatformIndex,0,rail.Stations.Count-1);
            if (ToolButton(new Rect(left,y+147,32,28),"‹",false)) PlatformIndex=(PlatformIndex+rail.Stations.Count-1)%rail.Stations.Count;
            if (ToolButton(new Rect(left+353,y+147,32,28),"›",false)) PlatformIndex=(PlatformIndex+1)%rail.Stations.Count;
            var p=network.At(rail.Stations[PlatformIndex]);
            GUI.Label(new Rect(left+44,y+151,301,24),$"Platform {PlatformIndex+1} of {rail.Stations.Count}   ·   {(network.Linked(p.cell)?"Regional connection":"Local track only")}",darkText);
            GUI.Label(new Rect(left,y+190,65,24),"Name",darkText);
            p.name=GUI.TextField(new Rect(left+68,y+185,317,29),p.name??"",28);
            for (int mode=0;mode<3;mode++)
            {
                var service=(RegionalRail.Service)mode;
                if (ToolButton(new Rect(left+mode*130,y+225,124,28),service.ToString(),p.service==service)) p.service=service;
            }
            bool freight=network.Feet?.FreightEntrances.ContainsKey(p.cell)==true, walk=network.Feet?.Platforms.ContainsKey(p.cell)==true;
            GUI.Label(new Rect(left,y+262,409,24),$"Walking access  {(walk?"Open":"Missing")}      Freight road  {(freight?"Open":"Missing")}",darkText);
            if (p.service!=RegionalRail.Service.Passenger)
            {
                GUI.Label(new Rect(left,y+298,99,24),"Order by rail",darkText);
                if (ToolButton(new Rect(left+102,y+292,282,30),CityTrade.CargoNames[(int)p.order]+"  ›",false))
                    p.order=(Cargo)(((int)p.order+1)%4);
                GUI.Label(new Rect(left,y+327,399,23),$"In store   Crops {p.crops}   Timber {p.Stock(Cargo.Timber)}   Ore {p.Stock(Cargo.Ore)}   Oil {p.Stock(Cargo.Crude)}",darkSmall);
                GUI.Label(new Rect(left,y+350,398,22),$"Finished goods {p.goods}    ·    Exports awaiting pickup {p.WaitingCargo}",darkSmall);
            }
            else GUI.Label(new Rect(left,y+294,389,55),"Passenger service brings visitors to reachable parks and landmarks within a 72 m walk.",darkText);
            if (ToolButton(new Rect(left,y+397,187,31),"Locate platform",false)) return PlanningAction.RailMap;
            if (ToolButton(new Rect(left+197,y+397,187,31),"Start a new branch",false)) return PlanningAction.BeginBranch;

            GUI.Label(new Rect(right,y+149,355,25),"Next regional arrivals",darkText);
            int count=network.Forecast(arrivals);
            if (count==0) GUI.Label(new Rect(right,y+184,355,56),"Connect a city platform to the western turnout for scheduled calls.",darkText);
            for (int i=0;i<count;i++)
            {
                var call=arrivals[i]; float top=y+184+i*34;
                GUI.Label(new Rect(right,top,220,25),call.stop.Label,darkText);
                GUI.Label(new Rect(right+224,top,57,25),call.southbound?"From N":"From S",darkSmall);
                GUI.Label(new Rect(right+283,top,79,25),call.atPlatform?"At stop":ArrivalTime(call.seconds),darkText);
            }
            GUI.Label(new Rect(right,y+289,358,22),Operations.Clock.Paused?"City clock paused":Operations.Zoning.Rail.Crossings.Holding(network)?"Train waiting for a level crossing":"Estimated travel time at 1× speed",darkSmall);
            string activity=p.visitors==0?"No visitors here":p.tour==null?(p.visitTime>0?"Visiting the station area":"Waiting for the return train"):
                p.tour.stage==SightseeingTrip.Stage.Outbound?"Walking to "+p.tour.Name:p.tour.stage==SightseeingTrip.Stage.AtVenue?"Visiting "+p.tour.Name:"Returning from "+p.tour.Name;
            GUI.Label(new Rect(right,y+328,353,26),$"Visitors here  {p.visitors}",darkText);
            if (p.visitors>0) GUI.Label(new Rect(right,y+355,355,42),activity,darkText);
            GUI.Label(new Rect(right,y+401,355,24),$"Attraction admissions earned   {CityBudget.Money(p.admissionIncome)}",darkSmall);
            return PlanningAction.None;
        }
    }
}