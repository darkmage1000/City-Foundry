using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class LevelCrossings
    {
        internal sealed class Gate
        {
            public Vector3 center,road,rail;
            public float width,stop,railClearance,arm,warningTime,release;
            public bool oneWay,requested,busy;
            public int waiting,tracks,closures;
            public double queuedSeconds;
            public float closureTime,longest;
            public Gate installation;
            public bool Closed=>requested || release>0 || arm>.001f;
            public Vector3 Side=>Vector3.Cross(Vector3.up,road);
            public bool InRoad(Vector3 position)
            {
                var d=position-center;
                return Mathf.Abs(d.y)<1.6f && Mathf.Abs(Vector3.Dot(d,Side))<=width+.55f;
            }
            public bool Inside(Vector3 position)=>InRoad(position) && Mathf.Abs(Vector3.Dot(position-center,road))<stop-.12f;
            public float Approach(Vector3 position,Vector3 heading)
            {
                float dot=Vector3.Dot(heading,road);
                if (Mathf.Abs(dot)<.65f || !InRoad(position)) return float.PositiveInfinity;
                float gap=(Vector3.Dot(center-position,road)*Mathf.Sign(dot)-stop)/Mathf.Abs(dot);
                return gap>=-.04f && gap<18?Mathf.Max(0,gap):float.PositiveInfinity;
            }
        }
        [Serializable] internal struct State
        {
            public Vector3 center,road,rail;
            public float arm,warning,release,closureTime,longest;
            public int closures; public double queuedSeconds;
        }
        public State[] Save()
        {
            var result=new State[gates.Count];
            for (int i=0;i<gates.Count;i++)
            {
                var g=gates[i];
                result[i]=new State {center=g.center,road=g.road,rail=g.rail,arm=g.arm,warning=g.warningTime,release=g.release,closureTime=g.closureTime,longest=g.longest,closures=g.closures,queuedSeconds=g.queuedSeconds};
            }
            return result;
        }
        public void Restore(State[] states,double time,double delay)
        {
            Time=time; QueuedSeconds=Math.Max(0,delay);
            if (states==null) return;
            foreach (var s in states)
            {
                var g=gates.Find(v=>(v.center-s.center).sqrMagnitude<.002f && Mathf.Abs(Vector3.Dot(v.road,s.road))>.9999f && Mathf.Abs(Vector3.Dot(v.rail,s.rail))>.9999f);
                if (g==null) continue;
                g.closures=Math.Max(0,s.closures); g.queuedSeconds=Math.Max(0,s.queuedSeconds);
                g.closureTime=Mathf.Max(0,s.closureTime); g.longest=Mathf.Max(g.closureTime,s.longest);
                g.arm=Mathf.Clamp01(s.arm); g.warningTime=Mathf.Max(0,s.warning); g.release=Mathf.Clamp(s.release,0,.65f);
            }
            ClosedCount=0; foreach (var g in gates) if (g.Closed) ClosedCount++;
        }
        readonly List<Gate> gates=new();
        readonly List<Road> roadLayout=new(),trackLayout=new();
        bool built;
        static bool SameLayout(IReadOnlyList<Road> a,IReadOnlyList<Road> b)
        {
            if (a.Count!=b.Count) return false;
            for (int i=0;i<a.Count;i++)
                if (a[i].Start!=b[i].Start || a[i].End!=b[i].End || a[i].Type!=b[i].Type) return false;
            return true;
        }
        readonly Dictionary<(bool alongX,int line),List<Gate>> byRail=new();
        readonly Dictionary<Vector2Int,List<Gate>> byStreet=new();
        readonly List<(Gate gate,object train)> imminent=new();
        readonly HashSet<object> held=new();
        public IReadOnlyList<Gate> Gates=>gates;
        public bool Holding(object train)=>held.Contains(train);
        public double QueuedSeconds { get; private set; }
        public int ClosedCount { get; private set; }
        public double Time { get; private set; }
        internal const float Notice=3.4f;
        static float Cross(Vector3 a,Vector3 b)=>a.x*b.z-a.z*b.x;
        static Vector2Int Bin(Vector3 p)=>new(Mathf.FloorToInt(p.x/16),Mathf.FloorToInt(p.z/16));
        static (bool,int) RailKey(Vector3 a,Vector3 d)=>Mathf.Abs(d.x)>Mathf.Abs(d.z)?
            (true,Mathf.RoundToInt(a.z*100)):(false,Mathf.RoundToInt(a.x*100));

        public void Rebuild(RoadNetwork roads,CityRail network)
        {
            if (built && SameLayout(roads.Segments,roadLayout) && SameLayout(network.Tracks,trackLayout))
            {
                Update(network,null,0);
                return;
            }
            built=true; roadLayout.Clear(); roadLayout.AddRange(roads.Segments);
            trackLayout.Clear(); trackLayout.AddRange(network.Tracks);
            var previous=new List<Gate>(gates);
            var sensors=new List<Gate>();
            gates.Clear(); byRail.Clear(); byStreet.Clear();
            void Intersect(Vector3 a,Vector3 b,float width,bool oneWay,Road track)
            {
                var c=RoadNetwork.World(track.Start); var d=RoadNetwork.World(track.End)-c;
                var r=b-a; float denom=Cross(r,d);
                if (Mathf.Abs(denom)<.001f) return;
                float t=Cross(c-a,d)/denom,u=Cross(c-a,r)/denom;
                if (t<-.0001f || t>1.0001f || u<-.0001f || u>1.0001f) return;
                var center=a+r*t; center.y=0;
                var road=r.normalized; var rail=d.normalized;
                bool Match(Gate g)=>(g.center-center).sqrMagnitude<.002f && Mathf.Abs(Vector3.Dot(road,g.road))>.9999f && Mathf.Abs(Vector3.Dot(rail,g.rail))>.9999f;
                var existing=sensors.Find(Match);
                if (existing!=null && existing.width>=width) return;
                var gate=existing??new Gate();
                gate.center=center; gate.road=road; gate.rail=rail; gate.width=width; gate.oneWay=oneWay;
                float sine=Mathf.Abs(Cross(road,rail)),cosine=Mathf.Abs(Vector3.Dot(road,rail));
                // Leave room for the nose of a bus and the far rail, including on a skew crossing.
                gate.stop=(1.15f+width*cosine)/sine+2.35f;
                gate.railClearance=(width+.85f)/sine;
                if (existing==null) sensors.Add(gate);
            }
            void Register(Road span)
            {
                foreach (var road in roads.Segments)
                    Intersect(RoadNetwork.World(road.Start),RoadNetwork.World(road.End),road.Profile.Pavement/2,road.Profile.OneWay,span);
                // Only the level eastern approach crosses the regional track. The freeway bridge is elevated.
                var approach=Interstate.Arterial(false);
                Intersect(approach[0],approach[1],1.83f,false,span);
            }
            foreach (var span in RegionalRail.MainLine) Register(span);
            foreach (var span in network.Tracks) Register(span);
            // Close parallel tracks behind one pair of outer gates. This prevents a car
            // from queuing between two tracks while trains approach from different directions.
            foreach (var sensor in sensors)
            {
                var key=RailKey(sensor.center,sensor.rail);
                if (!byRail.TryGetValue(key,out var line)) byRail[key]=line=new();
                line.Add(sensor);
                if (sensor.installation!=null) continue;
                var members=new List<Gate> {sensor};
                float min=-sensor.stop,max=sensor.stop,width=sensor.width;
                for (int i=0;i<members.Count;i++)
                {
                    var current=members[i];
                    foreach (var other in sensors)
                    {
                        if (other.installation!=null || members.Contains(other) || Mathf.Abs(Vector3.Dot(current.road,other.road))<.9999f) continue;
                        var delta=other.center-current.center;
                        if (Mathf.Abs(Vector3.Dot(delta,current.Side))>.05f ||
                            Mathf.Abs(Vector3.Dot(delta,current.road))>current.stop+other.stop+.25f) continue;
                        members.Add(other);
                        float at=Vector3.Dot(other.center-sensor.center,sensor.road);
                        min=Mathf.Min(min,at-other.stop); max=Mathf.Max(max,at+other.stop); width=Mathf.Max(width,other.width);
                    }
                }
                var middle=sensor.center+sensor.road*((min+max)*.5f);
                var installation=previous.Find(v=>(v.center-middle).sqrMagnitude<.002f && Mathf.Abs(Vector3.Dot(v.road,sensor.road))>.9999f)??new Gate();
                installation.center=middle; installation.road=sensor.road; installation.rail=sensor.rail;
                installation.stop=(max-min)*.5f; installation.width=width; installation.oneWay=sensor.oneWay; installation.tracks=members.Count;
                foreach (var m in members) m.installation=installation;
                gates.Add(installation);
            }
            foreach (var g in gates)
            {
                var reach=g.road*(g.stop+19);
                var pad=g.width+1;
                var lo=Bin(Vector3.Min(g.center-reach,g.center+reach)-new Vector3(pad,0,pad));
                var hi=Bin(Vector3.Max(g.center-reach,g.center+reach)+new Vector3(pad,0,pad));
                for (int x=lo.x;x<=hi.x;x++) for (int z=lo.y;z<=hi.y;z++)
                {
                    var bin=new Vector2Int(x,z);
                    if (!byStreet.TryGetValue(bin,out var group)) byStreet[bin]=group=new();
                    group.Add(g);
                }
            }
            Update(network,null,0);
        }

        // Check only the track actually swept by a consist, including the rear wagon and upcoming bends.
        public void Trace(object train,Vector3 a,Vector3 b,bool nearTrain)
        {
            var d=b-a; float length=d.magnitude;
            if (length<.0001f || !byRail.TryGetValue(RailKey(a,d),out var gatesOnTrack)) return;
            var along=d/length;
            foreach (var g in gatesOnTrack)
            {
                float at=Vector3.Dot(g.center-a,along);
                if (at< -g.railClearance || at>length+g.railClearance) continue;
                var shared=g.installation;
                shared.requested=true;
                if (nearTrain) imminent.Add((shared,train));
            }
        }
        public void Update(CityRail rail,LaneTraffic traffic,float dt)
        {
            Time+=dt; ClosedCount=0; held.Clear(); imminent.Clear();
            foreach (var g in gates) g.requested=false;
            if (gates.Count==0) return;
            rail.Region.ScanCrossings(this,dt);
            foreach (var train in rail.Trains) train.ScanCrossings(this,rail.Freight?.Aboard(train)!=null,rail.Passengers?.Dwell??1f,dt);
            foreach (var g in gates)
            {
                if (g.requested) { g.warningTime+=dt; g.release=.65f; }
                else g.release=Mathf.Max(0,g.release-dt);
                if (!g.requested && g.release==0) g.warningTime=0;
                bool lower=g.warningTime>=.55f;
                g.arm=Mathf.MoveTowards(g.arm,lower?1:0,dt/1.05f);
                if (traffic!=null || !g.Closed) { g.busy=false; g.waiting=0; }
                if (g.Closed)
                {
                    ClosedCount++;
                    traffic?.Survey(g);
                    if (dt>0)
                    {
                        if (g.closureTime==0) g.closures++;
                        g.closureTime+=dt; g.longest=Mathf.Max(g.longest,g.closureTime);
                        double delay=g.waiting*dt; g.queuedSeconds+=delay; QueuedSeconds+=delay;
                    }
                }
                else g.closureTime=0;
            }
            foreach (var entry in imminent)
                if (entry.gate.arm<.999f || entry.gate.busy) held.Add(entry.train);
        }
        public float StopDistance(Vector3 position,Vector3 heading,LaneTraffic traffic=null)
        {
            if ((ClosedCount==0 && traffic==null) || !byStreet.TryGetValue(Bin(position),out var nearby)) return float.PositiveInfinity;
            float stop=float.PositiveInfinity;
            foreach (var g in nearby)
            {
                float gap=g.Approach(position,heading);
                if (gap<stop && (g.Closed || traffic?.ExitBlocked(g,position,heading)==true)) stop=gap;
            }
            return stop;
        }
    }

    internal sealed partial class RegionalRail
    {
        internal void ScanCrossings(LevelCrossings crossings,float dt)
        {
            float back=exchanged?1.65f:8.85f,nose=exchanged?8.85f:1.65f;
            void Scan(float ahead,bool imminent)
            {
                float lo=Mathf.Max(0,distance-back), hi=Mathf.Min(ends[^1],distance+ahead);
                int found=ends.BinarySearch(lo);
                int i=Mathf.Max(1,found>=0?found+1:~found);
                for (;i<ends.Count && ends[i-1]<hi;i++)
                {
                    var a=RoadNetwork.World(itinerary[i-1]); var along=(RoadNetwork.World(itinerary[i])-a).normalized;
                    crossings.Trace(this,a+along*(Mathf.Max(lo,ends[i-1])-ends[i-1]),a+along*(Mathf.Min(hi,ends[i])-ends[i-1]),imminent);
                }
            }
            float Ahead(float seconds)
            {
                float movement=Speed*Mathf.Max(0,seconds-dwell);
                if (!exchanged && destination!=null && distance+movement>=callDistance)
                {
                    float toPlatform=callDistance-distance;
                    return toPlatform+8.85f+Mathf.Max(0,movement-toPlatform-3*Speed);
                }
                return nose+movement;
            }
            Scan(Ahead(LevelCrossings.Notice),false);
            Scan(Ahead(dt),true);
        }
    }

    internal sealed partial class RailShuttle
    {
        internal void ScanCrossings(LevelCrossings crossings,bool wagon,float stationWait,float dt)
        {
            const float speed=5,spacing=RoadNetwork.Spacing;
            float origin=index*spacing+traveled;
            void Scan(float ahead,bool imminent)
            {
                float lo=origin-(wagon?4.9f:1.6f), hi=origin+1.6f+ahead;
                int count=route.Count-1;
                for (int n=Mathf.FloorToInt(lo/spacing);n*spacing<hi;n++)
                {
                    int i=(n%count+count)%count;
                    var a=RoadNetwork.World(route[i]); var axis=(RoadNetwork.World(route[i+1])-a).normalized;
                    crossings.Trace(this,a+axis*Mathf.Max(0,lo-n*spacing),a+axis*Mathf.Min(spacing,hi-n*spacing),imminent);
                }
            }
            float Ahead(float seconds)
            {
                float time=Mathf.Max(0,seconds-dwell),distance=0,remaining=spacing-traveled;
                int i=index;
                while (time>0)
                {
                    float move=Mathf.Min(time*speed,remaining); distance+=move;
                    if (move<remaining) break;
                    time-=remaining/speed; i=(i+1)%(route.Count-1);
                    if (stops.Contains(route[i])) time-=stationWait;
                    remaining=spacing;
                }
                return distance;
            }
            Scan(Ahead(LevelCrossings.Notice),false);
            Scan(Ahead(dt),true);
        }
    }
}