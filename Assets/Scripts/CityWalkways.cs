using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class CityWalkways
    {
        readonly List<UtilitySpan> paths=new();
        readonly List<BuildingLot> reservations=new();
        public IReadOnlyList<UtilitySpan> Paths=>paths;
        public const int Price=8;
        static BuildingLot Corridor(Vector3 a,Vector3 b)
        {
            var along=(b-a).normalized;
            return new BuildingLot((a+b)*.5f,along,Vector3.Cross(Vector3.up,along),Vector3.Distance(a,b)*.5f,halfDepth:.47f);
        }
        public bool Blocks(BuildingLot lot)
        {
            foreach (var strip in reservations) if (strip.Overlaps(lot)) return true;
            return false;
        }
        public bool ClearsTree(Vector3 point)
        {
            foreach (var strip in reservations) if (strip.Contains(point,.5f)) return true;
            return false;
        }
        public bool Conflicts(Road road)
        {
            var dir=(RoadNetwork.World(road.End)-RoadNetwork.World(road.Start)).normalized;
            foreach (var strip in reservations)
                if (strip.Blocks(road) && (!road.Profile.Frontage || Mathf.Abs(Vector3.Dot(strip.Along,dir))>.998f)) return true;
            return false;
        }
        public Vector3 Snap(Vector3 point,RoadNetwork roads)
        {
            point.y=0;
            var snapped=new Vector3(Mathf.Round(point.x/2)*2,0,Mathf.Round(point.z/2)*2);
            float best=2.2f*2.2f;
            void Consider(Vector3 p)
            {
                float d=(point-p).sqrMagnitude;
                if (d<=best) {best=d; snapped=p;}
            }
            foreach (var road in roads.Segments)
                if (road.Profile.Frontage) Consider(new UtilitySpan(RoadNetwork.World(road.Start),RoadNetwork.World(road.End)).Closest(point));
            foreach (var path in paths) { Consider(path.Closest(point)); if ((path.A-point).sqrMagnitude<1) return path.A; if ((path.B-point).sqrMagnitude<1) return path.B; }
            return snapped;
        }
        public string Issue(Vector3 a,Vector3 b,RoadNetwork roads,LotZoning zones)
        {
            if ((a-b).sqrMagnitude<2.25f) return "Choose two points at least 1.5 m apart";
            var strip=Corridor(a,b);
            if (!strip.InsideSurvey() || !roads.Land.AllowsFootprint(strip) || !roads.Land.CoversSpan(a,b) || !Waterfront.DryStrip(a,b,.47f))
                return "Paths need owned, dry land";
            foreach (var lot in zones.Marked) if (strip.Overlaps(lot)) return "A building occupies this route";
            if (zones.Rail.Blocks(strip)) return "Choose a route clear of the railway";
            bool Overlaps(Vector3 start,Vector3 end)
            {
                var axis=(b-a).normalized;
                if (Vector3.Cross(axis,(end-start).normalized).sqrMagnitude>.0001f || Vector3.Cross(start-a,axis).sqrMagnitude>.90f) return false;
                float x=Vector3.Dot(start-a,axis), y=Vector3.Dot(end-a,axis);
                return Mathf.Min(Vector3.Distance(a,b),Mathf.Max(x,y))-Mathf.Max(0,Mathf.Min(x,y))>.7f;
            }
            foreach (var path in paths) if (Overlaps(path.A,path.B)) return "An existing path follows this route";
            foreach (var road in roads.Segments)
            {
                var start=RoadNetwork.World(road.Start); var end=RoadNetwork.World(road.End);
                if ((strip.Blocks(road) && Mathf.Abs(Vector3.Dot(strip.Along,(end-start).normalized))>.998f) || Overlaps(start,end)) return "The road already provides this route";
                if (!road.Profile.Frontage && strip.Blocks(road)) return "Paths cannot cross an expressway";
            }
            return null;
        }
        public bool Place(Vector3 a,Vector3 b,RoadNetwork roads,LotZoning zones)
        {
            if (Issue(a,b,roads,zones)!=null) return false;
            paths.Add(new UtilitySpan(a,b)); reservations.Add(Corridor(a,b)); return true;
        }
        public void Undo() { paths.RemoveAt(paths.Count-1); reservations.RemoveAt(reservations.Count-1); }
    }

    internal sealed partial class FootRoutes
    {
        readonly struct Link
        {
            public readonly Vector2Int Node; public readonly Vector3 Offset; public readonly bool Path,Cycle;
            public Link(Vector2Int node,Vector3 offset,bool path,bool cycle=false) {Node=node;Offset=offset;Path=path;Cycle=cycle;}
        }
        sealed class Edge
        {
            public Vector3 A,B,Side; public bool Path;
            public List<Vector3> Nodes; public int RoadIndex=-1;
        }
        readonly Dictionary<Vector2Int,List<Link>> graph=new();
        readonly Dictionary<Vector2Int,Dictionary<Vector2Int,Link>> cache=new();
        readonly Dictionary<Vector2Int,Dictionary<Vector2Int,Link>> cycleCache=new();
        bool hasPaths,hasCycles;
        static Vector2Int Key(Vector3 p)=>new(Mathf.RoundToInt(p.x*1000),Mathf.RoundToInt(p.z*1000));
        static Vector3 Point(Vector2Int k)=>new(k.x*.001f,.16f,k.y*.001f);
        static float Cross(Vector3 a,Vector3 b)=>a.x*b.z-a.z*b.x;
        void Add(Vector2Int a,Vector2Int b,Vector3 side,bool path,bool cycle=false)
        {
            if (!graph.TryGetValue(a,out var list)) graph[a]=list=new List<Link>();
            list.Add(new Link(b,side,path,cycle));
        }
        public readonly Dictionary<Vector2Int,UtilitySpan> Platforms=new();
        public readonly Dictionary<Vector2Int,Vector3> FreightEntrances=new();
        public readonly Dictionary<Vector2Int,UtilitySpan> PierWalks=new();
        public readonly Dictionary<Vector2Int,Vector3> PierRoads=new();
        public void Rebuild(RoadNetwork roads,CityWalkways paths,List<Vector3>[] streetPoints,LotZoning zoning=null)
        {
            graph.Clear(); cache.Clear(); cycleCache.Clear(); hasCycles=false; hasPaths=paths.Paths.Count>0;
            var edges=new List<Edge>();
            for (int i=0;i<roads.Segments.Count;i++)
            {
                var r=roads.Segments[i]; if (!r.Profile.Frontage) continue;
                var a=RoadNetwork.World(r.Start); var b=RoadNetwork.World(r.End);
                edges.Add(new Edge {A=a,B=b,RoadIndex=i,Side=Vector3.Cross(Vector3.up,(b-a).normalized)*(r.Profile.Pavement/2+.15f),Nodes=new List<Vector3>(streetPoints[i])});
            }
            foreach (var span in paths.Paths)
            {
                var edge=new Edge {A=span.A,B=span.B,Path=true,Nodes=new List<Vector3>{span.A,span.B}};
                var d=edge.B-edge.A;
                foreach (var other in edges)
                {
                    var f=other.B-other.A; var delta=other.A-edge.A; float cross=Cross(d,f);
                    if (Mathf.Abs(cross)<.00001f)
                    {
                        var line=new UtilitySpan(other.A,other.B);
                        foreach (var p in new[]{edge.A,edge.B,other.A,other.B})
                            if ((line.Closest(p)-p).sqrMagnitude<.00001f && (span.Closest(p)-p).sqrMagnitude<.00001f) { other.Nodes.Add(p); edge.Nodes.Add(p); }
                        continue;
                    }
                    float t=Cross(delta,f)/cross,u=Cross(delta,d)/cross;
                    if (t<-.00001f || t>1.00001f || u<-.00001f || u>1.00001f) continue;
                    var p2=edge.A+d*Mathf.Clamp01(t); edge.Nodes.Add(p2); other.Nodes.Add(p2);
                }
                edges.Add(edge);
            }
            Platforms.Clear(); FreightEntrances.Clear(); PierWalks.Clear(); PierRoads.Clear();
            sights.Clear();
            if (zoning!=null)
            {
                ConnectSights(zoning,roads,edges);
                ConnectPlatforms(zoning,roads,edges,streetPoints);
            }
            foreach (var e in edges)
            {
                var axis=e.B-e.A;
                e.Nodes.Sort((p,q)=>Vector3.Dot(p-e.A,axis).CompareTo(Vector3.Dot(q-e.A,axis)));
                for (int i=1;i<e.Nodes.Count;i++)
                {
                    var a=Key(e.Nodes[i-1]); var b=Key(e.Nodes[i]); if (a==b) continue;
                    bool cycle=e.RoadIndex>=0 && roads.Segments[e.RoadIndex].Cycle;
                    hasCycles|=cycle;
                    Add(a,b,e.Side,e.Path,cycle); Add(b,a,e.Side,e.Path,cycle);
                }
            }
        }
        void ConnectPlatforms(LotZoning zoning,RoadNetwork roads,List<Edge> edges,List<Vector3>[] streetPoints)
        {
            var links=new List<Edge>();
            void Connect(Vector2Int station,Vector3 platform,BuildingLot pier,Dictionary<Vector2Int,UtilitySpan> walks,Dictionary<Vector2Int,Vector3> curbs)
            {
                Edge winner=null; Vector3 entrance=default;
                float nearest=18f, roadDistance=18f; int freightRoad=-1; Vector3 freightCurb=default;
                foreach (var edge in edges)
                {
                    var line=new UtilitySpan(edge.A,edge.B); var direction=(edge.B-edge.A).normalized;
                    var basePoint=line.Closest(platform);
                    for (int offset=-2;offset<=2;offset++)
                    {
                        var p=line.Closest(basePoint+direction*(offset*3.1f)); var axis=platform-p;
                        float length=axis.magnitude; if ((length>=nearest && (edge.RoadIndex<0 || length>=roadDistance)) || length<.1f) continue;
                        var strip=new BuildingLot((platform+p)*.5f,axis.normalized,Vector3.Cross(Vector3.up,axis.normalized),length*.5f,halfDepth:.26f);
                        bool blocked=false;
                        foreach (var site in zoning.Marked) if (site!=pier && strip.Overlaps(site)) { blocked=true; break; }
                        if (blocked) continue;
                        foreach (var road in roads.Segments) if (!road.Profile.Frontage && strip.Blocks(road)) { blocked=true; break; }
                        if (blocked) continue;
                        if (edge.RoadIndex>=0 && length<roadDistance)
                        { roadDistance=length; freightRoad=edge.RoadIndex; freightCurb=p; }
                        if (length<nearest) { nearest=length; entrance=p; winner=edge; }
                    }
                }
                if (freightRoad>=0)
                {
                    curbs[station]=freightCurb;
                    streetPoints[freightRoad].Add(freightCurb);
                }
                if (winner==null) return;
                winner.Nodes.Add(entrance); walks[station]=new UtilitySpan(entrance,platform);
                links.Add(new Edge {A=entrance,B=platform,Nodes=new List<Vector3>{entrance,platform}});
            }
            foreach (var station in zoning.Rail.Stations) Connect(station,RoadNetwork.World(station),null,Platforms,FreightEntrances);
            foreach (var pier in zoning.Marked)
                if (pier.Completed && CityHarbor.IsPier(pier.Use)) Connect(RoadNetwork.Snap(pier.Center),CityHarbor.Door(pier),pier,PierWalks,PierRoads);
            edges.AddRange(links);
        }
        Dictionary<Vector2Int,Link> From(Vector2Int start,bool cycling=false)
        {
            var cache=cycling ? cycleCache : this.cache;
            if (cache.TryGetValue(start,out var parents)) return parents;
            if (cache.Count>=64) cache.Clear();
            cache[start]=parents=new();
            if (!graph.ContainsKey(start)) return parents;
            var dist=new Dictionary<Vector2Int,float> {[start]=0};
            var queue=new Queue<Vector2Int>(); var enqueued=new HashSet<Vector2Int>(); queue.Enqueue(start);
            parents[start]=new Link(start,Vector3.zero,false);
            while (queue.Count>0)
            {
                var node=queue.Dequeue(); enqueued.Remove(node);
                foreach (var next in graph[node])
                {
                    if (cycling && !next.Cycle && !next.Path) continue;
                    float cost=dist[node]+Vector2Int.Distance(node,next.Node)*.001f;
                    if (dist.TryGetValue(next.Node,out float old) && old<=cost+.0001f) continue;
                    dist[next.Node]=cost; parents[next.Node]=new Link(node,next.Offset,next.Path,next.Cycle);
                    if (enqueued.Add(next.Node)) queue.Enqueue(next.Node);
                }
            }
            return parents;
        }
        public List<Vector3> Path(Vector3 a,Vector3 b,bool requireWalkway=false,float maxLength=float.PositiveInfinity,bool cycling=false)
        {
            if (cycling && !hasCycles) return null;
            if (requireWalkway && !hasPaths) return null;
            var start=Key(a); var node=Key(b); var tree=From(start,cycling);
            if (!tree.ContainsKey(node)) return null;
            bool used=false,usedCycle=false; float distance=0;
            var points=new List<Vector3>{Point(node)};
            void AddPoint(Vector3 p)
            {
                float d=Vector3.Distance(points[^1],p);
                if (d>.01f) { distance+=d; points.Add(p); }
            }
            while (node!=start)
            {
                var link=tree[node]; used|=link.Path; usedCycle|=link.Cycle;
                AddPoint(Point(node)+link.Offset); AddPoint(Point(link.Node)+link.Offset);
                node=link.Node;
            }
            AddPoint(Point(start));
            if ((cycling && !usedCycle) || (requireWalkway && !used) || distance>maxLength) return null;
            points.Reverse(); return points;
        }
    }
}
