using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    // Split streets at actual geometric intersections, even when two diagonal roads
    // cross between grid points. Only the component joined to the interchange can send trips.
    internal sealed class StreetRoutes
    {
        readonly Dictionary<Vector2Int,List<Vector2Int>> neighbors = new();
        readonly Dictionary<Vector2Int,Vector2Int> parent = new();
        readonly List<Vector2Int> reachable = new(), addresses = new();
        static Vector2Int Key(Vector3 p) => new(Mathf.RoundToInt(p.x*1000),Mathf.RoundToInt(p.z*1000));
        static Vector3 World(Vector2Int k) => new(k.x/1000f,.14f,k.y/1000f);
        static float Cross(Vector3 a,Vector3 b) => a.x*b.z-a.z*b.x;
        static readonly Vector2Int Root = Key(RoadNetwork.World(Interstate.Gate));

        public void Rebuild(RoadNetwork roads, LotZoning zoning)
        {
            neighbors.Clear(); parent.Clear(); reachable.Clear(); addresses.Clear();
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
                if(!lot.Completed || lot.Remote) continue;
                Vector3 curb=lot.Center-lot.Back*(BuildingLot.HalfDepth+RoadNetwork.ShoulderRadius+.25f);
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
            var queue=new Queue<Vector2Int>();
            queue.Enqueue(Root); parent[Root]=Root;
            while(queue.Count>0)
            {
                var node=queue.Dequeue();
                foreach(var next in neighbors[node])
                {
                    if(parent.ContainsKey(next)) continue;
                    parent[next]=node; queue.Enqueue(next); reachable.Add(next);
                }
            }
            addresses.RemoveAll(node=>node==Root || !parent.ContainsKey(node));
        }

        void Link(Vector2Int a,Vector2Int b)
        {
            if(!neighbors.TryGetValue(a,out var links)) neighbors[a]=links=new List<Vector2Int>();
            if(!links.Contains(b)) links.Add(b);
        }

        public List<Vector3> Trip(int serial)
        {
            var options=addresses.Count>0 && serial%4!=0 ? addresses : reachable;
            var path=new List<Vector3>();
            if(options.Count==0) return path;
            var node=options[serial%options.Count];
            while(node!=Root) { path.Add(World(node)); node=parent[node]; }
            path.Add(World(Root)); path.Reverse(); return path;
        }
    }
}
