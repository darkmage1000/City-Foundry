using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    // Split streets at actual geometric intersections, even when two diagonal roads
    // cross between grid points. Only the component joined to the interchange can send trips.
    internal sealed class StreetRoutes
    {
        readonly Dictionary<Vector2Int,List<Vector2Int>> neighbors = new();
        readonly Dictionary<(Vector2Int, Vector2Int), RoadType> directions = new();
        readonly Dictionary<Vector2Int,Vector2Int> outbound = new(), inbound = new();
        readonly List<Vector2Int> reachable = new(), addresses = new();
        static Vector2Int Key(Vector3 p) => new(Mathf.RoundToInt(p.x*1000),Mathf.RoundToInt(p.z*1000));
        static Vector3 World(Vector2Int k) => new(k.x/1000f,.14f,k.y/1000f);
        static float Cross(Vector3 a,Vector3 b) => a.x*b.z-a.z*b.x;
        readonly Dictionary<Vector2Int, Dictionary<Vector2Int,Vector2Int>> localRoutes = new();
        static readonly Vector2Int Root = Key(RoadNetwork.World(Interstate.Gate));

        public void Rebuild(RoadNetwork roads, LotZoning zoning)
        {
            localRoutes.Clear(); neighbors.Clear(); directions.Clear(); outbound.Clear(); inbound.Clear(); reachable.Clear(); addresses.Clear();
            int count=roads.Segments.Count;
            var points=new List<Vector3>[count];
            var start=new Vector3[count];
            var diff=new Vector3[count];
            for(int i=0;i<count;i++)
            {
                Road road=roads.Segments[i];
                start[i]=RoadNetwork.World(road.Start);
                Vector3 end=RoadNetwork.World(road.End);
                diff[i]=end-start[i];
                points[i]=new List<Vector3>{start[i],end};
            }
            for(int i=0;i<count;i++)
            for(int j=i+1;j<count;j++)
            {
                Vector3 delta=start[j]-start[i];
                float denom=Cross(diff[i],diff[j]);
                if(Mathf.Abs(denom)<.0001f)
                {
                    if(Mathf.Abs(Cross(delta,diff[i]))>.001f) continue;
                    foreach(var p in new[]{start[i],start[i]+diff[i],start[j],start[j]+diff[j]})
                    {
                        float t=Vector3.Dot(p-start[i],diff[i])/diff[i].sqrMagnitude;
                        float u=Vector3.Dot(p-start[j],diff[j])/diff[j].sqrMagnitude;
                        if(t>=0 && t<=1 && u>=0 && u<=1) { points[i].Add(p); points[j].Add(p); }
                    }
                    continue;
                }
                float s=Cross(delta,diff[j])/denom, v=Cross(delta,diff[i])/denom;
                if(s<0 || s>1 || v<0 || v>1) continue;
                Vector3 crossing=start[i]+diff[i]*s;
                points[i].Add(crossing); points[j].Add(crossing);
            }
            var frontage = new Dictionary<BuildingLot,Vector2Int>();
            foreach(var lot in zoning.Marked)
            {
                lot.InterstateFreight = false;
                if(!lot.Completed || lot.Remote) continue;
                Vector3 curb=lot.StreetAddress;
                for(int i=0;i<count;i++)
                {
                    float t=Mathf.Clamp01(Vector3.Dot(curb-start[i],diff[i])/diff[i].sqrMagnitude);
                    Vector3 projection=start[i]+diff[i]*t;
                    if((projection-curb).sqrMagnitude>.001f) continue;
                    points[i].Add(projection); frontage[lot] = Key(projection); break;
                }
            }
            for(int i=0;i<count;i++)
            {
                var line=points[i];
                Vector3 direction=diff[i];
                line.Sort((a,b)=>Vector3.Dot(a,direction).CompareTo(Vector3.Dot(b,direction)));
                for(int j=1;j<line.Count;j++)
                {
                    var a=Key(line[j-1]); var b=Key(line[j]);
                    if(a==b) continue;
                    Link(a,b); Link(b,a);
                    Road road = roads.Segments[i];
                    directions[(a,b)] = road.Type;
                    if (!road.Profile.OneWay) directions[(b,a)] = road.Type;
                }
            }
            // Utilities may operate on a self-contained street network without an interstate link.
            var components = new Dictionary<Vector2Int,int>();
            var pending = new Queue<Vector2Int>();
            int id = 0;
            foreach (var seed in neighbors.Keys)
            {
                if (components.ContainsKey(seed)) continue;
                components[seed] = ++id;
                pending.Enqueue(seed);
                while (pending.Count > 0)
                {
                    foreach (var next in neighbors[pending.Dequeue()])
                    {
                        if (components.ContainsKey(next)) continue;
                        components[next] = id;
                        pending.Enqueue(next);
                    }
                }
            }
            var lotComponents = new Dictionary<BuildingLot,int>();
            foreach (var lot in zoning.Marked)
                lot.StreetDistrict = frontage.TryGetValue(lot, out var address) ? components[address] : 0;
            foreach (var entry in frontage) lotComponents[entry.Key] = components[entry.Value];
            foreach (var lot in zoning.Marked)
                if (lot.Completed && !lotComponents.ContainsKey(lot)) lotComponents[lot] = ++id;
            var roadDistricts = new int[count];
            for (int i=0; i<count; i++) roadDistricts[i] = components[Key(start[i])];
            var power = zoning.Links.Connect(BuildTool.Line,roads,roadDistricts,lotComponents,id);
            var pipes = zoning.Links.Connect(BuildTool.Trench,roads,roadDistricts,lotComponents,id);
            zoning.Utilities.Recalculate(zoning.Marked, power, pipes);
            foreach (var entry in frontage)
                if (entry.Key.Supply == Supply.All) addresses.Add(entry.Value);
            if(!neighbors.ContainsKey(Root)) return;
            FindRoutes(Root, outbound, false);
            FindRoutes(Root, inbound, true);
            foreach (var entry in frontage)
                entry.Key.InterstateFreight = outbound.ContainsKey(entry.Value) && inbound.ContainsKey(entry.Value);
            foreach (var node in outbound.Keys)
                if (node != Root && inbound.ContainsKey(node)) reachable.Add(node);
            addresses.RemoveAll(node => node == Root || !outbound.ContainsKey(node) || !inbound.ContainsKey(node));
        }

        // Relax travel times in each direction so visitors can legally return to the interchange.
        void FindRoutes(Vector2Int origin, Dictionary<Vector2Int, Vector2Int> previous, bool reverse)
        {
            var time = new Dictionary<Vector2Int, float> { [origin] = 0 };
            var queue = new Queue<Vector2Int>();
            var queued = new HashSet<Vector2Int> { origin };
            queue.Enqueue(origin);
            previous[origin] = origin;
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                queued.Remove(node);
                foreach (var next in neighbors[node])
                {
                    var edge = reverse ? (next, node) : (node, next);
                    if (!directions.TryGetValue(edge, out var type)) continue;
                    float arrival = time[node] + Vector3.Distance(World(node), World(next)) / RoadProfile.For(type).Speed;
                    if (time.TryGetValue(next, out float existing) && existing <= arrival + .0001f) continue;
                    previous[next] = node;
                    time[next] = arrival;
                    if (queued.Add(next)) queue.Enqueue(next);
                }
            }
        }

        Dictionary<Vector2Int,Vector2Int> From(Vector2Int origin)
        {
            if (localRoutes.TryGetValue(origin,out var tree)) return tree;
            if (localRoutes.Count >= 64) localRoutes.Clear();
            tree = new();
            if (neighbors.ContainsKey(origin)) FindRoutes(origin,tree,false);
            localRoutes[origin] = tree;
            return tree;
        }

        public bool RoundTrip(BuildingLot a, BuildingLot b) =>
            a.StreetDistrict != 0 && a.StreetDistrict == b.StreetDistrict &&
            From(Key(a.StreetAddress)).ContainsKey(Key(b.StreetAddress)) &&
            From(Key(b.StreetAddress)).ContainsKey(Key(a.StreetAddress));

        public List<Vector3> LocalPath(BuildingLot a, BuildingLot b)
        {
            var tree = From(Key(a.StreetAddress));
            var origin = Key(a.StreetAddress);
            var next = Key(b.StreetAddress);
            if (!tree.ContainsKey(next)) return null;
            var path = new List<Vector3>();
            while (next != origin) { path.Add(World(next)); next = tree[next]; }
            path.Add(World(origin));
            path.Reverse();
            return path;
        }

        public void AddLanes(List<Vector3> centers, int preference, System.Action<Vector3,float> add)
        {
            for (int i = 1; i < centers.Count; i++)
            {
                Vector3 a = centers[i-1], b = centers[i];
                Vector3 forward = (b-a).normalized;
                var profile = Profile(a,b);
                Vector3 side = Vector3.Cross(Vector3.up,forward).normalized * profile.LaneOffset(preference);
                float inset = Mathf.Min(1.7f,Vector3.Distance(a,b)*.2f);
                add(a+side+forward*inset,profile.Speed);
                add(b+side-forward*inset,profile.Speed);
            }
        }

        public RoadProfile Profile(Vector3 start, Vector3 end)
        {
            return RoadProfile.For(directions.TryGetValue((Key(start), Key(end)), out var type) ? type : RoadType.Street);
        }

        void Link(Vector2Int a,Vector2Int b)
        {
            if(!neighbors.TryGetValue(a,out var links)) neighbors[a]=links=new List<Vector2Int>();
            if(!links.Contains(b)) links.Add(b);
        }

        public bool Trip(int serial, List<Vector3> arrival, List<Vector3> departure)
        {
            var options = addresses.Count > 0 && serial % 4 != 0 ? addresses : reachable;
            if (options.Count == 0) return false;
            var destination = options[serial % options.Count];
            for (var node = destination; node != Root; node = outbound[node]) arrival.Add(World(node));
            arrival.Add(World(Root));
            arrival.Reverse();
            for (var node = destination; node != Root; node = inbound[node]) departure.Add(World(node));
            departure.Add(World(Root));
            return true;
        }
    }
}
