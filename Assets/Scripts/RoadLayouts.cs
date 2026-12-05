using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal enum LayoutShape { Curve, Grid, Roundabout }

    internal sealed class RoadLayout
    {
        public readonly List<Road> Segments=new();
        public LayoutShape Shape;
        public Vector2Int Center;
        public int Radius;
        public int Cost {get;private set;}
        public int Upkeep {get;private set;}
        public string Issue {get;private set;}
        public static readonly string[] Names={"Bend","Block grid","Roundabout"};
        static readonly int[] RingRadii={2,3,5},BlockSteps={5,7,10};
        public static int RadiusFor(int size)=>RingRadii[size];
        public static int BlockSize(int size)=>BlockSteps[size];
        internal static List<Vector2Int> Ring(Vector2Int c,int r)
        {
            int h=Mathf.RoundToInt(r*.7f);
            return new(){c+new Vector2Int(0,-r),c+new Vector2Int(h,-h),c+new Vector2Int(r,0),c+new Vector2Int(h,h),
                c+new Vector2Int(0,r),c+new Vector2Int(-h,h),c+new Vector2Int(-r,0),c+new Vector2Int(-h,-h),c+new Vector2Int(0,-r)};
        }
        void Join(List<Vector2Int> points,RoadType type)
        {
            for (int i=1;i<points.Count;i++) if (points[i]!=points[i-1]) Segments.Add(new Road(points[i-1],points[i],type));
        }
        public static RoadLayout Make(LayoutShape shape,Vector2Int a,Vector2Int b,Vector2Int handle,int size,RoadType type,RoadNetwork roads,LotZoning lots)
        {
            var plan=new RoadLayout {Shape=shape,Center=a};
            if (shape==LayoutShape.Roundabout)
            {
                plan.Radius=RadiusFor(size);
                plan.Join(Ring(a,plan.Radius),RoadType.OneWay);
                var island=RoadNetwork.Island(a,plan.Radius);
                if (lots.Rail.Blocks(island) || lots.Walkways.Blocks(island) || lots.Marked.Any(l=>island.Conflicts(l)) || roads.Segments.Any(r=>island.Blocks(r)))
                    plan.Issue="The center island needs clear land";
            }
            else if (shape==LayoutShape.Grid)
            {
                int width=Mathf.Abs(b.x-a.x),height=Mathf.Abs(b.y-a.y);
                if (width<4 || height<4) { plan.Issue="A block needs at least 4 grid cells on each side"; return plan; }
                int columns=Mathf.Max(1,Mathf.RoundToInt(width/(float)BlockSize(size)));
                int rows=Mathf.Max(1,Mathf.RoundToInt(height/(float)BlockSize(size)));
                for (int i=0;i<=columns;i++)
                {
                    int x=Mathf.RoundToInt(Mathf.Lerp(a.x,b.x,(float)i/columns));
                    plan.GridStreet(new(x,a.y),new(x,b.y),type,roads);
                }
                for (int i=0;i<=rows;i++)
                {
                    int z=Mathf.RoundToInt(Mathf.Lerp(a.y,b.y,(float)i/rows));
                    plan.GridStreet(new(a.x,z),new(b.x,z),type,roads);
                }
            }
            else
            {
                if (a==b || a==handle || b==handle) { plan.Issue="Choose three distinct points for a bend"; return plan; }
                Vector2 p=a,c=handle,q=b;
                if (Vector2.Dot((c-p).normalized,(q-c).normalized)<-.965f) { plan.Issue="Widen the bend to leave room for traffic"; return plan; }
                var points=new List<Vector2Int>{a};
                int steps=Mathf.Clamp(Mathf.CeilToInt((Vector2.Distance(p,c)+Vector2.Distance(c,q))/2.3f),2,32);
                for (int i=1;i<=steps;i++)
                {
                    float t=(float)i/steps;
                    var next=Vector2Int.RoundToInt(Vector2.Lerp(Vector2.Lerp(p,c,t),Vector2.Lerp(c,q,t),t));
                    if (next==points[^1]) continue;
                    if (points.Count>=2)
                    {
                        var before=points[^1]-points[^2]; var after=next-points[^1];
                        if (before.x*after.y==before.y*after.x && Vector2.Dot(before,after)>0) points.RemoveAt(points.Count-1);
                    }
                    if (points.Contains(next)) { plan.Issue="Widen the bend to avoid doubling back"; return plan; }
                    points.Add(next);
                }
                plan.Join(points,type);
            }
            foreach (var r in plan.Segments)
            {
                plan.Cost+=CityBudget.QuoteSpan(BuildTool.Road,r.Length,r.Type);
                plan.Upkeep+=CityBudget.RoadUpkeep(r);
                if (plan.Issue!=null) continue;
                if (!roads.CanPlace(r.Start,r.End,r.Type)) plan.Issue="Layout needs clear pavement on owned, dry land";
                else if (lots.BlocksRoad(r) || lots.Walkways.Conflicts(r) || lots.Rail.BlocksRoad(r)) plan.Issue="Layout conflicts with a building, driveway, path or track";
            }
            if (plan.Segments.Count==0) plan.Issue="These streets are already built";
            return plan;
        }
        // Grids can extend an existing neighborhood. Skip occupied portions of each straight line.
        void GridStreet(Vector2Int start,Vector2Int end,RoadType type,RoadNetwork roads)
        {
            var delta=end-start; int distance=Math.Max(Math.Abs(delta.x),Math.Abs(delta.y));
            var step=new Vector2Int(Math.Sign(delta.x),Math.Sign(delta.y));
            Vector2Int? run=null;
            for (int i=0;i<=distance;i++)
            {
                var here=start+step*i; bool occupied=i==distance;
                if (!occupied)
                {
                    Vector2 half=(Vector2)here+(Vector2)step*.5f;
                    foreach (var r in roads.Segments)
                    {
                        var axis=r.End-r.Start;
                        if (axis.x*step.y!=axis.y*step.x) continue;
                        var offset=half-(Vector2)r.Start;
                        if (Mathf.Abs(axis.x*offset.y-axis.y*offset.x)>.01f) continue;
                        float along=Vector2.Dot(offset,axis);
                        if (along>=0 && along<=axis.sqrMagnitude) { occupied=true; break; }
                    }
                }
                if (!occupied) { run??=here; continue; }
                if (run.HasValue) { Segments.Add(new Road(run.Value,here,type)); run=null; }
            }
        }
    }
    internal sealed partial class RoadNetwork
    {
        [Serializable] internal struct LayoutRecord { public int count,radius; public Vector2Int center; }
        readonly Stack<LayoutRecord> layouts=new();
        readonly List<BuildingLot> islands=new();
        public IReadOnlyList<BuildingLot> Islands=>islands;
        internal static BuildingLot Island(Vector2Int center,int radius)
        {
            float side=Mathf.Max(.7f,radius*Spacing*.61f-1.4f);
            return new BuildingLot(World(center),Vector3.right,Vector3.forward,side,halfDepth:side);
        }
        internal void RefreshIslands()
        {
            islands.Clear();
            foreach (var layout in layouts)
            {
                if (layout.radius==0) continue;
                var points=RoadLayout.Ring(layout.center,layout.radius); bool intact=true;
                for (int i=1;i<points.Count && intact;i++)
                    intact=segments.Exists(r=>(r.Start==points[i-1] && r.End==points[i]) || (r.End==points[i-1] && r.Start==points[i]));
                if (intact) islands.Add(Island(layout.center,layout.radius));
            }
        }
        internal bool BuildLayout(RoadLayout layout)
        {
            if (layout.Issue!=null || layout.Segments.Count==0) return false;
            int placed=0;
            foreach (var r in layout.Segments)
            {
                if (Place(r.Start,r.End,r.Type)) { placed++; continue; }
                while (placed-->0) Undo();
                return false;
            }
            layouts.Push(new LayoutRecord {count=placed,radius=layout.Radius,center=layout.Center});
            RefreshIslands(); return true;
        }
        internal void UndoLayout()
        {
            var record=layouts.Pop(); for (int i=0;i<record.count;i++) Undo(); RefreshIslands();
        }
        internal void SaveLayouts(CitySave s)=>s.layouts=layouts.Reverse().ToArray();
        internal void RestoreLayouts(LayoutRecord[] records)
        {
            foreach (var r in records??Array.Empty<LayoutRecord>())
            {
                if (r.count<1 || r.count>500 || r.radius<0 || r.radius>5) throw new ArgumentException("Invalid road layout");
                layouts.Push(r);
            }
            RefreshIslands();
        }
    }
    internal sealed partial class CityBudget
    {
        internal bool BuildLayout(RoadLayout plan,RoadNetwork roads)=>plan.Issue==null &&
            Purchase(BuildTool.Layout,plan.Cost,plan.Upkeep,()=>roads.BuildLayout(plan));
    }
}
