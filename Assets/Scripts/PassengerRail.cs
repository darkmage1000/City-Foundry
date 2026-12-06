using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class PassengerRail
    {
        public const float Catchment=28f;
        public const int Seats=20;
        readonly CityBudget budget;
        readonly List<TransitRide> tickets=new();
        CityRail rail;
        public int Capacity=>budget.Funding.Capacity(Department.Transit,Seats);
        public float Dwell=>100f/budget.Funding.OutputPercent(Department.Transit);
        public int Boardings,Completions,TicketPrice=3;
        public IReadOnlyList<TransitRide> Tickets=>tickets;
        public PassengerRail(CityBudget budget) { this.budget=budget; }
        public void Bind(CityRail network,FootRoutes feet)
        {
            network.Region.Feet=feet; network.Region.Budget=budget; budget.Trade.Regional=network.Region;
            rail=network; rail.Passengers=this; budget.RailUpkeep=rail.Trains.Count*45;
            for (int i=tickets.Count-1;i>=0;i--)
            {
                var t=tickets[i];
                if (!HasTrain(t.Train) || !feet.Platforms.ContainsKey(t.Board) || !feet.Platforms.ContainsKey(t.Alight)) Cancel(t);
            }
        }
        bool HasTrain(RailShuttle train)
        {
            foreach (var t in rail.Trains) if (t==train) return true;
            return false;
        }
        public void Register(TransitRide t)=>tickets.Add(t);
        public void Cancel(TransitRide t)
        {
            tickets.Remove(t); t.Stage=RideStage.Cancelled;
        }
        public int Occupancy(RailShuttle train,RideStage stage)
        {
            int count=0; foreach (var t in tickets) if (t.Train==train && t.Stage==stage) count++;
            return count;
        }
        public TransitRide Find(BuildingLot origin,BuildingLot destination,StreetRoutes graph)
        {
            if (rail==null || rail.Trains.Count==0 || destination==null ||
                (origin.Center-destination.Center).sqrMagnitude<100) return null;
            TransitRide best=null; float least=float.MaxValue;
            foreach (var train in rail.Trains)
            foreach (var from in graph.Feet.Platforms.Keys)
            {
                var a=RoadNetwork.World(from);
                if (!train.Serves(from) || Vector3.Distance(origin.Center,a)>Catchment) continue;
                var approach=graph.Feet.Path(origin.StreetAddress,a,false,Catchment);
                if (approach==null) continue;
                foreach (var to in graph.Feet.Platforms.Keys)
                {
                    if (from==to || !train.Serves(to)) continue;
                    var b=RoadNetwork.World(to);
                    if (Vector3.Distance(destination.Center,b)>Catchment) continue;
                    var exit=graph.Feet.Path(b,destination.StreetAddress,false,Catchment);
                    if (exit==null) continue;
                    float cost=CityBuses.WalkLength(approach)+CityBuses.WalkLength(exit)+Vector3.Distance(a,b)*.24f;
                    if (cost>=least) continue;
                    least=cost; best=new TransitRide {Rail=this,Train=train,Board=from,Alight=to,Approach=approach,Exit=exit,
                        Free=(origin.Policies&LocalPolicy.FreeFares)!=0};
                }
            }
            return best;
        }
        public void Exchange(RailShuttle train,Vector2Int station)
        {
            for (int i=tickets.Count-1;i>=0;i--)
            {
                var t=tickets[i]; if (t.Train!=train || t.Stage!=RideStage.Riding || t.Alight!=station) continue;
                t.Stage=RideStage.Exit; tickets.RemoveAt(i); Completions++;
            }
            int aboard=Occupancy(train,RideStage.Riding);
            foreach (var t in tickets)
            {
                if (aboard>=Capacity) break;
                if (t.Train!=train || t.Stage!=RideStage.Waiting || t.Board!=station) continue;
                t.Stage=RideStage.Riding; aboard++; Boardings++;
                if (!t.Free) budget.CollectFare(TicketPrice);
            }
        }
    }
}
