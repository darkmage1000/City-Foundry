using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public int PlatformIndex,TrainIndex;
        PlanningAction DrawRailDesk(float x,float y)
        {
            var rail=Operations.Zoning.Rail; var transit=Operations.RailPeople; var buses=Operations.Buses; float left=x+22;
            GUI.Label(new Rect(left,y+100,510,30),"Passenger services",darkNumber);
            if (ToolButton(new Rect(x+615,y+103,188,30),"Bus lines",false)) return PlanningAction.Transit;
            GUI.Label(new Rect(left,y+146,787,26),$"Platforms  {rail.Stations.Count}    ·    Local shuttles  {rail.Trains.Count}    ·    Local boardings  {transit.Boardings}    ·    Completed trips  {transit.Completions}",darkText);
            void Fare(float at,string label,int current,System.Action<int> set)
            {
                GUI.Label(new Rect(at,y+194,157,25),label,darkText);
                if (ToolButton(new Rect(at,y+224,44,30),"−",false)) set(Mathf.Max(0,current-1));
                GUI.Label(new Rect(at+58,y+229,78,25),current==0?"Free":CityBudget.Money(current),darkText);
                if (ToolButton(new Rect(at+132,y+224,44,30),"+",false)) set(Mathf.Min(8,current+1));
            }
            Fare(left,"Bus fare",buses.TicketPrice,n=>buses.TicketPrice=n);
            Fare(x+241,"Rail fare",transit.TicketPrice,n=>transit.TicketPrice=n);
            GUI.Label(new Rect(x+465,y+197,330,56),"Free-fare districts cover both modes. Fares enter the treasury at month-end.",darkText);
            if (rail.Trains.Count>0)
            {
                TrainIndex=Mathf.Clamp(TrainIndex,0,rail.Trains.Count-1); var train=rail.Trains[TrainIndex];
                GUI.Label(new Rect(left,y+286,786,26),$"Shuttle {TrainIndex+1}   ·   {transit.Occupancy(train,RideStage.Riding)}/{transit.Capacity} aboard    ·    {transit.Occupancy(train,RideStage.Waiting)} waiting",darkText);
                if (rail.Trains.Count>1 && ToolButton(new Rect(x+617,y+278,186,30),"Next shuttle",false)) TrainIndex=(TrainIndex+1)%rail.Trains.Count;
            }
            else GUI.Label(new Rect(left,y+284,780,26),"Connect two platforms to open a local commuter shuttle.",darkText);
            GUI.Label(new Rect(left,y+323,783,25),"Platforms connect to a clear sidewalk or footpath within 18 m. Residents walk up to 28 m per end.",darkText);
            GUI.Label(new Rect(left,y+352,782,22),$"Each shuttle costs $45/month at standard funding. Transit funding sets seats and station wait time.",darkSmall);
            if (ToolButton(new Rect(left,y+389,224,32),"Open railway map",false)) return PlanningAction.RailMap;
            GUI.Label(new Rect(x+260,y+382,557,24),$"Regional line   ·   Stops  {rail.Region.Connected}   ·   Visitors  {rail.Region.Arrived} in / {rail.Region.Departed} out",darkText);
            GUI.Label(new Rect(x+260,y+405,557,24),$"{rail.Region.Delivered} crates delivered   ·   {rail.Region.Collected} crates shipped",darkSmall);
            return PlanningAction.None;
        }
        PlanningAction DrawRailBar(Rect b)
        {
            var rail=Operations.Zoning.Rail;
            if (rail.Trains.Count>0 && ToolButton(new Rect(b.x+9,b.y+7,165,29),"Locate shuttle",false)) return PlanningAction.LocateTrain;
            if (rail.Stations.Count>0 && ToolButton(new Rect(b.x+180,b.y+7,171,29),"Next platform",false)) return PlanningAction.NextPlatform;
            string label="No stations built";
            if (rail.Stations.Count>0)
            {
                int index=PlatformIndex%rail.Stations.Count;
                var cell=rail.Stations[index]; var regional=rail.Region;
                bool linked=false; foreach (var p in regional.Platforms) if (p.cell==cell) {linked=true; break;}
                string access=!linked?"Local tracks only":regional.Feet?.FreightEntrances.ContainsKey(cell)==true?"Regional visitors + freight":
                    regional.Feet?.Platforms.ContainsKey(cell)==true?"Regional visitors":"Regional · needs street access";
                label=$"Platform {index+1}   ·   {access}";
            }
            GUI.Label(new Rect(b.x+362,b.y+11,316,23),label,body);
            GUI.Label(new Rect(b.x+12,b.y+39,776,24),"Gold   Track    ·    Green   Pedestrian entrance    ·    Rust   Needs a sidewalk or footpath",body);
            return PlanningAction.None;
        }
    }
}
