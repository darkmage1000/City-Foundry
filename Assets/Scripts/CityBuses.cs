using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum RideStage { Approach, Waiting, Riding, Exit, Cancelled }
    internal sealed class TransitRide
    {
        public CityBuses.Line Line;
        public PassengerRail Rail;
        public CityHarbor Ferry;
        public RailShuttle Train;
        public Vector2Int Board,Alight;
        public string ServiceName=>Ferry!=null ? "the ferry" : Train!=null ? "the train" : Line.Name;
        public Vector3 Position=>Ferry!=null ? Ferry.Data.ferry.position : Train!=null ? Train.Position : Line.Position;
        public Vector3 Arrival=>Ferry!=null ? Exit[0] : Train!=null ? RoadNetwork.World(Alight) : Line.Stops[To];
        public int From, To;
        public List<Vector3> Approach, Exit;
        public RideStage Stage;
        public bool Free;
    }

    internal sealed partial class CityBuses
    {
        public const int Capacity=12, MonthlyCost=60, Fare=2, MaxLines=6, MaxStops=12;
        public const float WalkRadius=22f;
        public const int MetroUpkeep=180;
        // A two-station shuttle reuses the same tunnel on its return trip.
        public static int TunnelPrice(IReadOnlyList<Vector3> stops)
        {
            float length=0;
            for (int i=1;i<stops.Count;i++) length+=Vector3.Distance(stops[i-1],stops[i]);
            if (stops.Count>2) length+=Vector3.Distance(stops[^1],stops[0]);
            return 800*stops.Count+Mathf.CeilToInt(length*12);
        }
        static readonly int[] MetroColors={0x6355c5,0x028d95,0xc54877,0x3464be,0xe98635,0x834793};
        public static readonly int[] Colors={0xe3a54f,0x499ab2,0xb675a6,0x57a772,0xc96954,0x9182bb};
        internal sealed class Line
        {
            public string Name;
            public int Color, Stop, Next, Boardings, Trips;
            public bool Enabled=true, Connected, Metro;
            public int Seats=>Metro ? 54 : Capacity;
            public int Upkeep=>Metro ? MetroUpkeep : MonthlyCost;
            public string Mode=>Metro ? "Metro" : "Bus";
            public bool Active=>Enabled && Connected;
            public readonly List<Vector3> Stops=new();
            public readonly List<List<JourneyStep>> Legs=new();
            public readonly List<TransitRide> Tickets=new();
            public Vector3 Position, Heading=Vector3.forward;
            public float Dwell=1, Speed;
            public int Riders { get; internal set; }
            public int Waiting { get { int count=0; foreach (var t in Tickets) if (t.Stage==RideStage.Waiting) count++; return count; } }
        }

        readonly List<Line> lines=new();
        readonly List<Vector3> graphStops=new();
        public IReadOnlyList<Line> Lines=>lines;
        public bool Contains(Line line)=>lines.Contains(line);
        public int TicketPrice=Fare;
        public int Boardings { get; private set; }
        int serial;
        readonly CityBudget budget;
        public CityBuses(CityBudget budget) { this.budget=budget; }

        public static Vector3? Snap(RoadNetwork roads,Vector3 point)
        {
            int id=roads.PickSegment(point);
            if (id<0 || !roads.Segments[id].Profile.Frontage) return null;
            Road road=roads.Segments[id];
            var a=RoadNetwork.World(road.Start); var b=RoadNetwork.World(road.End);
            var dir=(b-a).normalized;
            float distance=Mathf.Clamp(Mathf.Round(Vector3.Dot(point-a,dir)/2)*2,0,road.Length);
            return a+dir*distance;
        }

        static bool OnStreet(RoadNetwork roads, Vector3 stop)
        {
            foreach (var r in roads.Segments)
                if (r.Profile.Frontage && (new UtilitySpan(RoadNetwork.World(r.Start),RoadNetwork.World(r.End)).Closest(stop)-stop).sqrMagnitude<.00001f)
                    return true;
            return false;
        }
        void PrepareGraph(StreetRoutes routes,IReadOnlyList<Vector3> draft=null)
        {
            graphStops.Clear();
            foreach (var line in lines) graphStops.AddRange(line.Stops);
            if (draft!=null) graphStops.AddRange(draft);
            routes.BusStops=graphStops;
        }
        public void Attach(StreetRoutes routes)=>PrepareGraph(routes);

        public string Create(IReadOnlyList<Vector3> draft,RoadNetwork roads,LotZoning zoning,StreetRoutes routes,bool metro=false)
        {
            if (lines.Count>=MaxLines) return "All six line slots are in use.";
            if (draft.Count<2 || draft.Count>MaxStops) return "Choose between 2 and 12 distinct stops.";
            for (int i=0;i<draft.Count;i++)
            {
                if (!OnStreet(roads,draft[i])) return "Every stop needs a zoning street.";
                for (int j=0;j<i;j++) if ((draft[i]-draft[j]).sqrMagnitude<9) return "Space stops at least 3 m apart.";
            }
            int construction=metro ? TunnelPrice(draft) : 0;
            if (metro && budget.Cash<construction) return "Not enough cash for stations and tunnels.";
            PrepareGraph(routes,draft);
            routes.Rebuild(roads,zoning);
            var line=new Line { Metro=metro, Name=(metro?"Metro ":"Line ")+(serial+1), Color=metro?MetroColors[serial%MetroColors.Length]:Colors[serial%Colors.Length] };
            line.Stops.AddRange(draft);
            RebuildLine(line,roads,routes);
            if (!line.Connected)
            {
                PrepareGraph(routes); routes.Rebuild(roads,zoning);
                return "A bus needs a legal route between every stop and back to the first.";
            }
            if (metro) budget.BuildTunnel(construction);
            serial++; lines.Add(line);
            PrepareGraph(routes);
            UpdateCost();
            return null;
        }
        public void Rebuild(RoadNetwork roads,StreetRoutes routes)
        {
            foreach (var line in lines) RebuildLine(line,roads,routes);
            UpdateCost();
        }
        static void Cancel(Line line)
        {
            foreach (var t in line.Tickets) t.Stage=RideStage.Cancelled;
            line.Tickets.Clear(); line.Riders=0;
        }
        static void RebuildLine(Line line,RoadNetwork roads,StreetRoutes routes)
        {
            bool running=line.Connected;
            line.Legs.Clear();
            line.Connected=false;
            for (int i=0;i<line.Stops.Count;i++)
            {
                var a=line.Stops[i]; var b=line.Stops[(i+1)%line.Stops.Count];
                if (line.Metro)
                {
                    if (!OnStreet(roads,a)) { Cancel(line); return; }
                    line.Legs.Add(new List<JourneyStep>{new JourneyStep(b+Vector3.up*.14f,Motion.Driving,19f)});
                    continue;
                }
                var centers=routes.LocalPath(a,b);
                if (!OnStreet(roads,a) || centers==null || centers.Count<2) { Cancel(line); return; }
                var leg=new List<JourneyStep>();
                if (!running && i==0) line.Heading=(centers[1]-centers[0]).normalized;
                routes.AddLanes(centers,0,(p,s)=>leg.Add(new JourneyStep(p,Motion.Driving,Mathf.Min(s,8f))));
                leg.Add(new JourneyStep(b+Vector3.up*.14f,Motion.Driving,3));
                line.Legs.Add(leg);
            }
            line.Connected=true;
            if (!running)
            {
                line.Stop=0; line.Next=0; line.Dwell=1; line.Position=line.Stops[0]+Vector3.up*.14f;
            }
            else if (line.Dwell<=0)
            {
                var leg=line.Legs[line.Stop];
                float best=float.MaxValue;
                Vector3 a=line.Stops[line.Stop]+Vector3.up*.14f, closest=a;
                for (int i=0;i<leg.Count;i++)
                {
                    var b=leg[i].Point;
                    if ((a-b).sqrMagnitude>.00001f)
                    {
                        var p=new UtilitySpan(a,b).Closest(line.Position);
                        float distance=(p-line.Position).sqrMagnitude;
                        if (distance<best) { best=distance; line.Next=i; closest=p; }
                    }
                    a=b;
                }
                line.Position=closest;
            }
        }
        public void Toggle(Line line)
        {
            if (!lines.Contains(line)) return;
            line.Enabled=!line.Enabled;
            if (!line.Enabled) Cancel(line);
            UpdateCost();
        }
        public void Remove(Line line,StreetRoutes routes)
        {
            if (!lines.Remove(line)) return;
            Cancel(line); PrepareGraph(routes); UpdateCost();
        }
        void UpdateCost()
        {
            int active=0;
            foreach (var line in lines) if (line.Active) active+=line.Upkeep;
            budget.BusUpkeep=active;
        }

        internal static float WalkLength(List<Vector3> path)
        {
            if (path==null) return float.PositiveInfinity;
            float distance=0;
            for (int i=1;i<path.Count;i++) distance+=Vector3.Distance(path[i-1],path[i]);
            return distance;
        }
        public TransitRide FindRide(BuildingLot origin,BuildingLot destination,StreetRoutes routes,bool reserve=true)
        {
            if (destination==null || (origin.Center-destination.Center).sqrMagnitude<100) return null;
            float best=2*WalkRadius+1;
            TransitRide ride=null;
            foreach (var line in lines)
            {
                if (!line.Active) continue;
                for (int i=0;i<line.Stops.Count;i++)
                {
                    if ((origin.Center-line.Stops[i]).sqrMagnitude>WalkRadius*WalkRadius) continue;
                    var walk=routes.Feet.Path(origin.StreetAddress,line.Stops[i]);
                    float from=WalkLength(walk)+Vector3.Distance(origin.Center,origin.StreetAddress);
                    if (from>WalkRadius) continue;
                    for (int j=0;j<line.Stops.Count;j++)
                    {
                        if (i==j || (destination.Center-line.Stops[j]).sqrMagnitude>WalkRadius*WalkRadius) continue;
                        var exit=routes.Feet.Path(line.Stops[j],destination.StreetAddress);
                        float to=WalkLength(exit)+Vector3.Distance(destination.Center,destination.StreetAddress);
                        float score=from+to-(line.Metro?3f:0f);
                        if (to>WalkRadius || score>=best) continue;
                        best=score;
                        ride=new TransitRide { Line=line,From=i,To=j,Approach=walk,Exit=exit,
                            Free=(origin.Policies & LocalPolicy.FreeFares)!=0 };
                    }
                }
            }
            if (reserve && ride!=null) ride.Line.Tickets.Add(ride);
            return ride;
        }
        public static void Abandon(TransitRide ride)
        {
            if (ride==null) return;
            if (ride.Ferry!=null) { ride.Ferry.Cancel(ride); return; }
            if (ride.Rail!=null) { ride.Rail.Cancel(ride); return; }
            if (ride.Stage==RideStage.Riding) ride.Line.Riders--;
            ride.Line.Tickets.Remove(ride); ride.Stage=RideStage.Cancelled;
        }

        void Exchange(Line line)
        {
            for (int i=line.Tickets.Count-1;i>=0;i--)
            {
                var t=line.Tickets[i];
                if (t.Stage!=RideStage.Riding || t.To!=line.Stop) continue;
                t.Stage=RideStage.Exit; line.Riders--; line.Tickets.RemoveAt(i);
            }
            foreach (var t in line.Tickets)
            {
                if (line.Riders>=line.Seats) break;
                if (t.Stage!=RideStage.Waiting || t.From!=line.Stop) continue;
                t.Stage=RideStage.Riding; line.Riders++; line.Boardings++; Boardings++;
                if (!t.Free) budget.CollectFare(TicketPrice);
            }
        }
        public float TerminusWait=>Mathf.Max(0,(150-budget.Funding.Rate(Department.Transit))*.08f);
        public void AddTraffic(LaneTraffic lanes)
        {
            foreach (var line in lines) if (line.Active && !line.Metro) lanes.Add(line.Position,line.Heading,line.Speed);
        }
        public void Step(float seconds,LaneTraffic traffic=null)
        {
            foreach (var line in lines)
            {
                if (!line.Active) continue;
                float time=seconds;
                while (time>0)
                {
                    if (line.Dwell>0)
                    {
                        Exchange(line);
                        float wait=Mathf.Min(line.Dwell,time); line.Dwell-=wait; time-=wait;
                        if (time<=0) break;
                    }
                    var leg=line.Legs[line.Stop];
                    var step=leg[line.Next];
                    var delta=step.Point-line.Position;
                    float distance=delta.magnitude;
                    if (distance>.0001f) line.Heading=delta/distance;
                    float speed=line.Metro ? step.Speed : traffic?.Limit(line.Position,line.Heading,step.Speed)??step.Speed;
                    if (!line.Metro && traffic!=null) speed=Mathf.Min(speed,traffic.CrossingStep(line.Position,line.Heading,speed*time)/time);
                    line.Speed=speed;
                    if (speed<=.001f) break;
                    float used=Mathf.Min(time,distance/speed);
                    line.Position=Vector3.MoveTowards(line.Position,step.Point,used*speed);
                    time-=used;
                    if ((line.Position-step.Point).sqrMagnitude>.000001f) break;
                    if (++line.Next<leg.Count) continue;
                    line.Next=0; line.Stop=(line.Stop+1)%line.Stops.Count; line.Dwell=1.25f;
                    if (line.Stop==0)
                    {
                        line.Trips++;
                        line.Dwell+=TerminusWait;
                    }
                }
            }
        }
    }
}
