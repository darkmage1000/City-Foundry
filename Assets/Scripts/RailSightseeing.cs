using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class FootRoutes
    {
        // Store a separate entrance for each reachable side of a park or landmark.
        // Buildings themselves never become shortcuts in the walking network.
        readonly List<(BuildingLot site, Vector3 curb, Vector3 door)> sights=new();
        void ConnectSights(LotZoning zoning,RoadNetwork roads,List<Edge> edges)
        {
            foreach (var site in zoning.Marked)
            {
                if (!site.Completed || !CityTourism.Attraction(site.Use)) continue;
                foreach (var edge in edges)
                {
                    var curb=new UtilitySpan(edge.A,edge.B).Closest(site.Center);
                    var offset=curb-site.Center;
                    var door=site.Point(Mathf.Clamp(Vector3.Dot(offset,site.Along),-site.HalfWidth,site.HalfWidth),
                        Mathf.Clamp(Vector3.Dot(offset,site.Back),-site.HalfDepth,site.HalfDepth));
                    var delta=door-curb; float length=delta.magnitude;
                    if (length>12) continue;
                    var strip=new BuildingLot((door+curb)*.5f,delta.normalized,Vector3.Cross(Vector3.up,delta.normalized),length*.5f,halfDepth:.25f);
                    bool blocked=false;
                    foreach (var other in zoning.Marked)
                        if (other!=site && strip.Overlaps(other)) { blocked=true; break; }
                    if (!blocked)
                        foreach (var road in roads.Segments)
                            if (!road.Profile.Frontage && strip.Blocks(road)) { blocked=true; break; }
                    if (blocked) continue;
                    sights.Add((site,curb,door)); edge.Nodes.Add(curb);
                }
            }
        }

        public SightseeingTrip Excursion(Vector2Int station,int previous,Vector3? exact=null,BuildTool use=default)
        {
            if (!Platforms.ContainsKey(station)) return null;
            return Excursion(RoadNetwork.World(station),previous,exact,use);
        }
        public SightseeingTrip Excursion(Vector3 start,int previous,Vector3? exact=null,BuildTool use=default,BuildingLot origin=null)
        {
            // Choose in lot order, rotating destinations on consecutive arrivals. For a site
            // with multiple entrances use the shortest pedestrian route from this platform.
            var options=new List<SightseeingTrip>();
            SightseeingTrip best=null;
            BuildingLot group=null;
            foreach (var entry in sights)
            {
                if (entry.site==origin || entry.site.Incident!=Incident.None || (exact.HasValue && (entry.site.Center!=exact.Value || entry.site.Use!=use))) continue;
                if (group!=entry.site)
                {
                    if (best!=null) options.Add(best);
                    best=null; group=entry.site;
                }
                if ((entry.door-start).sqrMagnitude>SightseeingTrip.Radius*SightseeingTrip.Radius) continue;
                var walk=Path(start,entry.curb,false,SightseeingTrip.Radius);
                if (walk==null) continue;
                var door=entry.door; door.y=walk[^1].y;
                if ((door-walk[^1]).sqrMagnitude>.001f) walk.Add(door);
                var trip=new SightseeingTrip(entry.site,walk);
                if (trip.Length<=SightseeingTrip.Radius && (best==null || trip.Length<best.Length)) best=trip;
            }
            if (best!=null) options.Add(best);
            options.Sort((a,b)=>a.Length.CompareTo(b.Length));
            return options.Count==0?null:options[previous%options.Count];
        }
    }

    [Serializable] internal sealed class SightseeingTrip
    {
        public const float Radius=72;
        const float Pace=2.4f, Stay=6;
        public enum Stage { Outbound, AtVenue, Returning }
        public Vector3 venue;
        public BuildTool use;
        public Stage stage;
        public float fraction,remaining;
        [NonSerialized] BuildingLot site;
        [NonSerialized] List<Vector3> path;
        [NonSerialized] float[] ends;
        public float Length=>ends[^1];
        public string Name=>string.IsNullOrWhiteSpace(site?.PropertyName)?CityTourism.Name(use):site.PropertyName;

        public SightseeingTrip(BuildingLot destination,List<Vector3> walk)
        {
            site=destination; venue=site.Center; use=site.Use; path=walk;
            ends=new float[walk.Count];
            for (int i=1;i<ends.Length;i++) ends[i]=ends[i-1]+Vector3.Distance(walk[i-1],walk[i]);
        }
        public SightseeingTrip Copy()=>(SightseeingTrip)MemberwiseClone();
        public void Resume(SightseeingTrip saved)
        {
            stage=saved.stage; fraction=Mathf.Clamp01(saved.fraction); remaining=Mathf.Clamp(saved.remaining,0,Stay);
        }
        public Vector3 Position
        {
            get
            {
                float at=Length*fraction;
                int i=Array.BinarySearch(ends,at);
                if (i>=0) return path[i];
                i=~i;
                return Vector3.Lerp(path[i-1],path[i],Mathf.InverseLerp(ends[i-1],ends[i],at));
            }
        }
        float PermittedWalk(float from,float to,LevelCrossings crossings)
        {
            bool outward=to>from;
            float at=from;
            int found=Array.BinarySearch(ends,at);
            int i=found>=0?(outward?found+1:found):~found;
            while (i>0 && i<ends.Length && Mathf.Abs(to-at)>.0001f)
            {
                float next=outward?Mathf.Min(to,ends[i]):Mathf.Max(to,ends[i-1]);
                float segment=ends[i]-ends[i-1];
                if (segment>.0001f)
                {
                    var direction=(path[i]-path[i-1])/segment;
                    var position=path[i-1]+direction*(at-ends[i-1]);
                    float allowed=crossings.StopDistance(position,outward?direction:-direction);
                    if (allowed<Mathf.Abs(next-at)) return at+(outward?allowed:-allowed);
                }
                at=next; i+=outward?1:-1;
            }
            return to;
        }
        public bool Advance(float seconds,int party,CityBudget budget,ref int admissions,LevelCrossings crossings)
        {
            while (seconds>0)
            {
                if (stage==Stage.AtVenue)
                {
                    float rest=Mathf.Min(seconds,remaining); remaining-=rest; seconds-=rest;
                    if (remaining>0) return false;
                    stage=Stage.Returning;
                    continue;
                }
                bool returning=stage==Stage.Returning;
                float time=Length*(returning?fraction:1-fraction)/Pace;
                if (crossings!=null && crossings.ClosedCount>0 && Length>.001f)
                {
                    float from=Length*fraction;
                    float to=Mathf.Clamp(from+(returning?-1:1)*Pace*seconds,0,Length);
                    float permitted=PermittedWalk(from,to,crossings);
                    if (Mathf.Abs(to-permitted)>.0001f) { fraction=permitted/Length; return false; }
                }
                if (seconds<time)
                {
                    fraction=Mathf.Clamp01(fraction+(returning?-1:1)*seconds*Pace/Length);
                    return false;
                }
                seconds-=time; fraction=returning?0:1;
                if (returning) return true;
                stage=Stage.AtVenue; remaining=Stay;
                if (site.Incident==Incident.None && budget!=null)
                {
                    admissions+=budget.Tourism.Admit(site,party);
                    budget.Events.Admit(site,party);
                }
            }
            return false;
        }
    }
}