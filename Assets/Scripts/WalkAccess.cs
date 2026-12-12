using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class FootRoutes
    {
        // Spread out from all destinations in one pass per category. Use the
        // same nodes as walkers, including path junctions and dead ends.
        public Dictionary<Vector2Int,(float distance,BuildingLot site)> Nearest(List<BuildingLot> goals)
        {
            var result=new Dictionary<Vector2Int,(float distance,BuildingLot site)>();
            var queue=new Queue<Vector2Int>();
            var queued=new HashSet<Vector2Int>();
            foreach (var lot in goals)
            {
                var key=Key(lot.StreetAddress);
                if (!graph.ContainsKey(key) || !queued.Add(key)) continue;
                result[key]=(0,lot);
                queue.Enqueue(key);
            }
            while (queue.Count>0)
            {
                var key=queue.Dequeue();
                queued.Remove(key);
                var step=result[key];
                foreach (var edge in graph[key])
                {
                    float distance=step.distance+Vector2Int.Distance(key,edge.Node)*.001f;
                    if (result.TryGetValue(edge.Node,out var prev) && prev.distance<=distance+.0001f) continue;
                    result[edge.Node]=(distance,step.site);
                    if (queued.Add(edge.Node)) queue.Enqueue(edge.Node);
                }
            }
            return result;
        }
        public static Vector2Int Entrance(BuildingLot lot)=>Key(lot.StreetAddress);
    }

    internal sealed class WalkAccess
    {
        internal sealed class Home
        {
            public BuildingLot Lot;
            public (float distance,BuildingLot site)[] Near=new (float,BuildingLot)[Names.Length];
        }
        public static readonly string[] Names={"Shops","Parks","Schools","Clinics","Offices"};
        public static readonly BuildTool[] Tools={BuildTool.Commercial,BuildTool.Park,BuildTool.Elementary,BuildTool.Clinic,BuildTool.Office};
        public readonly List<Home> Homes=new();
        public Home Selected;
        public int Category,Limit=40,Total,Served,Revision;
        public static int Group(BuildTool t)=>t switch {
            BuildTool.Clinic=>3,BuildTool.Playground or BuildTool.Park or BuildTool.Plaza or BuildTool.SportsCourt or BuildTool.Garden=>1,
            _ when CityEducation.IsSchool(t)=>2,_ when UrbanDensity.IsRetail(t)=>0,_ when Offices.IsOffice(t)=>4,_=>-1
        };
        public bool Within(Home home,int group)=>home.Near[group].site!=null && home.Near[group].distance<=Limit+.001f;
        public void Survey(LotZoning zoning,FootRoutes graph,int revision)
        {
            Revision=revision;
            var keep=Selected?.Lot;
            Homes.Clear(); Selected=null;
            var goals=new List<BuildingLot>[Names.Length];
            for (int i=0;i<Names.Length;i++) goals[i]=new();
            foreach (var lot in zoning.Marked)
            {
                if (!lot.Completed || lot.Remote) continue;
                if (UrbanDensity.IsHome(lot.Use))
                {
                    var home=new Home{Lot=lot};
                    Homes.Add(home);
                    if (lot==keep) Selected=home;
                }
                int group=Group(lot.Use);
                if (group>=0) goals[group].Add(lot);
            }
            for (int i=0;i<Names.Length;i++)
            {
                var sources=graph.Nearest(goals[i]);
                foreach (var home in Homes)
                    if (sources.TryGetValue(FootRoutes.Entrance(home.Lot),out var route)) home.Near[i]=route;
            }
            Tally();
            if (Selected==null && Homes.Count>0) { NextGap(); Selected??=Homes[0]; }
        }
        public void Tally()
        {
            Total=Served=0;
            foreach (var home in Homes)
            {
                int count=UrbanDensity.Homes(home.Lot.Use);
                Total+=count;
                if (Within(home,Category)) Served+=count;
            }
        }
        public void NextGap()
        {
            int current=Homes.IndexOf(Selected);
            for (int i=1;i<=Homes.Count;i++)
            {
                var home=Homes[(current+i)%Homes.Count];
                if (!Within(home,Category)) { Selected=home; return; }
            }
        }
    }

    internal sealed partial class CivicDrawing
    {
        public void WalkMap(WalkAccess data,FootRoutes graph)
        {
            overlay.Clear();
            foreach (var home in data.Homes)
                Outline(home.Lot,Tint(home==data.Selected?0xffffff:data.Within(home,data.Category)?0x009875:0xe94623));
            var origin=data.Selected;
            if (origin!=null)
            {
                var goal=origin.Near[data.Category].site;
                var start=origin.Lot.StreetAddress;
                var color=Tint(0xffcc38);
                var lift=Vector3.up*.34f;
                overlay.Disc(start+lift,.78f,color);
                if (goal!=null)
                {
                    var path=graph.Path(start,goal.StreetAddress);
                    if (path!=null)
                        for (int i=1;i<path.Count;i++)
                            if ((path[i]-path[i-1]).sqrMagnitude>.0001f) overlay.Strip(path[i-1]+lift,path[i]+lift,.44f,color);
                    overlay.Disc(goal.StreetAddress+lift,.78f,color);
                    Outline(goal,color);
                }
            }
            overlay.Apply();
        }
    }

    public sealed partial class RoadSandbox
    {
        void WalkSurvey()
        {
            hud.Access.Survey(zoning,traffic.Streets.Feet,budget.Quality.Revision);
            civic.WalkMap(hud.Access,traffic.Streets.Feet);
        }
        void WalkInput(Vector3? point)
        {
            var access=hud.Access;
            if (access.Revision!=budget.Quality.Revision) WalkSurvey();
            if (!point.HasValue || !Input.GetMouseButtonDown(0)) return;
            foreach (var home in access.Homes)
            {
                if (!home.Lot.Contains(point.Value,.5f)) continue;
                access.Selected=home;
                civic.WalkMap(access,traffic.Streets.Feet);
                return;
            }
        }
    }

    internal sealed partial class RoadHud
    {
        public readonly WalkAccess Access=new();
        static Rect AccessPanel=>new(20,78,278,337);
        PlanningAction WalkBar(Rect b)
        {
            var a=Access;
            var r=AccessPanel;
            Box(r,Ink);
            float left=r.x+13,y=r.y;
            Caption(new Rect(left,y+10,252,20),"HOUSEHOLDS IN WALKING RANGE",small);
            Caption(new Rect(left,y+31,250,33),$"{a.Served} of {a.Total}    /    {a.Limit} m",title);
            Fill(new Rect(left,y+71,250,6),Slate,3);
            if (a.Served>0) Fill(new Rect(left,y+71,250f*a.Served/a.Total,6),Mint,3);
            Caption(new Rect(left,y+84,250,22),"Green   In range       Red   Outside",body);
            Caption(new Rect(left,y+112,250,28),a.Selected==null?"Build a home to begin":a.Selected.Lot.AddressLabel,nav);
            for (int i=0;i<WalkAccess.Names.Length;i++)
            {
                var dest=a.Selected==null?default:a.Selected.Near[i];
                string detail=dest.site==null?"No route":$"{dest.distance:0.#} m";
                if (ToolButton(new Rect(left,y+146+31*i,250,27),WalkAccess.Names[i]+"      /      "+detail,a.Category==i))
                { a.Category=i; return PlanningAction.RefreshWalk; }
            }
            Caption(new Rect(left,y+303,251,24),"Street distance to completed sites",muted);
            int j=0;
            foreach (int distance in new[]{20,40,65})
            {
                if (ToolButton(new Rect(b.x+8+j*78,b.y+7,73,29),distance+" m",a.Limit==distance))
                { a.Limit=distance; return PlanningAction.RefreshWalk; }
                j++;
            }
            if (ToolButton(new Rect(b.x+247,b.y+7,136,29),a.Total>a.Served?"Next gap":"Locate home",false))
                return PlanningAction.WalkGap;
            if (ToolButton(new Rect(b.x+389,b.y+7,144,29),"Add footpath",false)) return PlanningAction.WalkLink;
            if (ToolButton(new Rect(b.x+539,b.y+7,151,29),"Add "+WalkAccess.Names[a.Category].ToLowerInvariant(),false)) return PlanningAction.WalkBuild;
            var site=a.Selected?.Near[a.Category].site;
            string help=site==null?"No connected destination. Add a site or a footpath.":"Yellow route to "+site.AddressLabel;
            Caption(new Rect(b.x+14,b.y+39,776,24),"Click a home to inspect it.    /    "+help,body);
            return PlanningAction.None;
        }
    }
}
