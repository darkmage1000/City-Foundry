using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class CityRail
    {
        readonly List<Road> tracks = new();
        readonly List<BuildingLot> reservations = new();
        readonly List<Vector2Int> stations = new();
        readonly Dictionary<Vector2Int, List<Vector2Int>> graph = new();
        readonly List<RailShuttle> trains = new();
        public IReadOnlyList<Road> Tracks => tracks;
        public IReadOnlyList<Vector2Int> Stations => stations;
        public IReadOnlyList<RailShuttle> Trains => trains;
        public readonly RegionalRail Region = new();
        public readonly LevelCrossings Crossings = new();
        public RailFreight Freight;
        public PassengerRail Passengers;
        public int Arrivals { get; private set; }
        public static bool IsTool(BuildTool tool) => tool == BuildTool.Track || tool == BuildTool.RailStation;

        public static Vector2Int Align(Vector2Int start, Vector2Int cursor) =>
            Mathf.Abs(start.x - cursor.x) >= Mathf.Abs(start.y - cursor.y)
                ? new Vector2Int(cursor.x, start.y) : new Vector2Int(start.x, cursor.y);

        // Rail and zoning share the same reservation, including pedestrian access to back lots.
        static BuildingLot Corridor(Road span)
        {
            Vector3 a = RoadNetwork.World(span.Start), b = RoadNetwork.World(span.End);
            Vector3 along = (b - a).normalized;
            return new BuildingLot((a + b) / 2, along, Vector3.Cross(Vector3.up, along),
                span.Length / 2 + .1f, halfDepth: 1.05f);
        }

        static BuildingLot Platform(Vector2Int p) =>
            new(RoadNetwork.World(p), Vector3.right, Vector3.forward, 1.6f, halfDepth: 1.6f);

        public bool Blocks(BuildingLot lot)
        {
            foreach (var site in reservations) if (site.Conflicts(lot)) return true;
            return false;
        }

        public bool ClearsTree(Vector3 point)
        {
            foreach (var line in RegionalRail.MainLine)
                if ((new UtilitySpan(RoadNetwork.World(line.Start),RoadNetwork.World(line.End)).Closest(point)-point).sqrMagnitude<4) return true;
            foreach (var site in reservations) if (site.Contains(point, .9f)) return true;
            return false;
        }

        static int Side(Vector2Int a, Vector2Int b, Vector2Int p) =>
            (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        static bool RoadConflict(Road track, Road road)
        {
            // A street may cross the rails. Parallel pavement or a near miss cannot cover the ballast.
            if (!Corridor(track).Blocks(road)) return false;
            int a = Side(track.Start, track.End, road.Start), b = Side(track.Start, track.End, road.End);
            int c = Side(road.Start, road.End, track.Start), d = Side(road.Start, road.End, track.End);
            return (a == 0 && b == 0) || a * b > 0 || c * d > 0;
        }

        public bool BlocksRoad(Road road)
        {
            foreach (var track in tracks) if (RoadConflict(track, road)) return true;
            foreach (var station in stations) if (Platform(station).Blocks(road)) return true;
            return false;
        }

        public bool CanTrack(Vector2Int a, Vector2Int b, RoadNetwork roads, IReadOnlyList<BuildingLot> lots,CityWalkways paths=null)
        {
            if (a == b || Align(a,b) != b || !RoadNetwork.IsBuildable(a) || !RoadNetwork.IsBuildable(b)) return false;
            var span = new Road(a, b);
            var footprint = Corridor(span);
            if (paths?.Blocks(footprint)==true) return false;
            foreach (var island in roads.Islands) if (island.Conflicts(footprint)) return false;
            if (!roads.Land.CoversSpan(RoadNetwork.World(a),RoadNetwork.World(b)) || !roads.Land.AllowsFootprint(footprint)) return false;
            if (!Waterfront.DryStrip(RoadNetwork.World(a),RoadNetwork.World(b),footprint.HalfDepth)) return false;
            foreach (var lot in lots) if (footprint.Conflicts(lot)) return false;
            foreach (var road in roads.Segments) if (RoadConflict(span, road)) return false;
            Vector2Int step = Step(a, b);
            for (var p = a; p != b; p += step)
                if (graph.TryGetValue(p, out var neighbors) && neighbors.Contains(p + step)) return false;
            return true;
        }

        static Vector2Int Step(Vector2Int a, Vector2Int b) =>
            new(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));

        public bool PlaceTrack(Vector2Int a, Vector2Int b, RoadNetwork roads, IReadOnlyList<BuildingLot> lots)
        {
            if (!CanTrack(a,b,roads,lots)) return false;
            tracks.Add(new Road(a,b));
            Reconnect();
            return true;
        }

        public bool CanStation(Vector2Int cell, RoadNetwork roads, IReadOnlyList<BuildingLot> lots,CityWalkways paths=null)
        {
            if (!graph.ContainsKey(cell) || stations.Contains(cell)) return false;
            var site = Platform(cell);
            if (paths?.Blocks(site)==true) return false;
            if (!site.InsideSurvey() || !roads.Land.AllowsFootprint(site)) return false;
            foreach (var road in roads.Segments) if (site.Blocks(road)) return false;
            foreach (var lot in lots) if (site.Conflicts(lot)) return false;
            return true;
        }

        public bool PlaceStation(Vector2Int cell, RoadNetwork roads, IReadOnlyList<BuildingLot> lots)
        {
            if (!CanStation(cell,roads,lots)) return false;
            stations.Add(cell);
            Reconnect();
            return true;
        }

        public void Undo(BuildTool tool)
        {
            if (tool == BuildTool.Track) tracks.RemoveAt(tracks.Count - 1);
            else stations.RemoveAt(stations.Count - 1);
            Reconnect();
        }

        void Connect(Vector2Int from, Vector2Int to)
        {
            if (!graph.TryGetValue(from, out var next)) graph[from] = next = new();
            next.Add(to);
        }

        Dictionary<Vector2Int, Vector2Int> Explore(Vector2Int start)
        {
            var parent = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var next in graph[p])
                    if (parent.TryAdd(next, p)) queue.Enqueue(next);
            }
            return parent;
        }

        void Reconnect()
        {
            graph.Clear();
            reservations.Clear();
            foreach (var station in stations) reservations.Add(Platform(station));
            foreach (var span in tracks)
            {
                reservations.Add(Corridor(span));
                Vector2Int step = Step(span.Start, span.End);
                for (var p = span.Start; p != span.End; p += step)
                {
                    Connect(p, p + step);
                    Connect(p + step, p);
                }
            }
            Region.Reconnect(graph.ContainsKey(RegionalRail.Gate) ? Explore(RegionalRail.Gate) : null,stations);
            var previous = new List<RailShuttle>(trains);
            trains.Clear();
            var assigned = new HashSet<Vector2Int>();
            foreach (var start in stations)
            {
                if (assigned.Contains(start) || !graph.ContainsKey(start)) continue;
                var component = Explore(start);
                var stops = stations.FindAll(component.ContainsKey);
                assigned.UnionWith(stops);
                if (stops.Count < 2) continue;
                var route = new List<Vector2Int> { start };
                for (int i = 0; i < stops.Count; i++)
                {
                    var from = stops[i];
                    var parents = i == 0 ? component : Explore(from);
                    var leg = new List<Vector2Int>();
                    for (var p = stops[(i + 1) % stops.Count]; p != from; p = parents[p]) leg.Add(p);
                    leg.Reverse();
                    route.AddRange(leg);
                }
                var existing = previous.Find(train => train.Matches(route, stops));
                trains.Add(existing ?? new RailShuttle(route, stops));
            }
        }

        public void Advance(float seconds,bool obeyCrossings=false)
        {
            if (obeyCrossings && Crossings.Holding(Region)) Region.AdvanceVisitors(seconds,Crossings);
            else Region.Advance(seconds,obeyCrossings?Crossings:null);
            foreach (var train in trains)
                if (!obeyCrossings || !Crossings.Holding(train)) Arrivals+=train.Advance(seconds,Freight,Passengers);
        }
    }

    internal sealed partial class RailShuttle
    {
        readonly List<Vector2Int> route;
        readonly HashSet<Vector2Int> stops;
        int index;
        float traveled, dwell = 1;
        public Vector3 Direction => (RoadNetwork.World(route[index+1]) - RoadNetwork.World(route[index])).normalized;
        public Vector3 Position => RoadNetwork.World(route[index]) + Direction * traveled;
        int Previous=>(index+route.Count-2)%(route.Count-1);
        public Vector3 TrailingDirection(float distance)=>distance<=traveled ? Direction :
            (RoadNetwork.World(route[index])-RoadNetwork.World(route[Previous])).normalized;
        public Vector3 TrailingPosition(float distance)=>distance<=traveled ? Position-Direction*distance :
            RoadNetwork.World(route[index])-TrailingDirection(distance)*(distance-traveled);
        public RailShuttle(List<Vector2Int> route, List<Vector2Int> stops)
        {
            this.route = route;
            this.stops = new(stops);
        }

        public bool Matches(List<Vector2Int> candidate, List<Vector2Int> stations)
        {
            if (candidate.Count != route.Count || !stops.SetEquals(stations)) return false;
            for (int i = 0; i < route.Count; i++) if (candidate[i] != route[i]) return false;
            return true;
        }

        public bool Serves(Vector2Int station)=>stops.Contains(station);
        public int Advance(float seconds,RailFreight freight=null,PassengerRail passengers=null)
        {
            const float speed = 5;
            int arrivals = 0;
            while (seconds > 0)
            {
                if (dwell>0) passengers?.Exchange(this,route[index]);
                float rest = Mathf.Min(seconds, dwell);
                dwell -= rest;
                seconds -= rest;
                float timeToNext = (RoadNetwork.Spacing - traveled) / speed;
                if (seconds < timeToNext) { traveled += seconds * speed; break; }
                seconds -= timeToNext;
                traveled = 0;
                index++;
                if (stops.Contains(route[index])) { dwell = passengers?.Dwell??1; arrivals++; freight?.Arrive(this,route[index]); passengers?.Exchange(this,route[index]); }
                if (index == route.Count - 1) index = 0;
            }
            return arrivals;
        }
    }
}
