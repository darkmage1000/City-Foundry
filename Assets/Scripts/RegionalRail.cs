using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    // The regional right-of-way is permanent. Only the branch east of the turnout is player-owned.
    internal sealed partial class RegionalRail
    {
        public static readonly Vector2Int Gate = new(RoadNetwork.MinX, 8);
        static readonly Vector2Int Junction = new(Gate.x - 1, Gate.y);
        static readonly Vector2Int North = new(Junction.x, RoadNetwork.MaxZ + 62);
        static readonly Vector2Int South = new(Junction.x, RoadNetwork.MinZ - 62);
        public static readonly Road[] MainLine = { new(South, North), new(Junction, Gate) };
        public const int FreightLimit = 8;
        const int Party = 6;
        const float Speed = 12;
        public enum Service { Mixed, Passenger, Freight }
        [Serializable] public sealed class Platform
        {
            public Vector2Int cell;
            public string name;
            public Service service;
            public int tourNumber,admissionIncome;
            public SightseeingTrip tour;
            public string Label=>string.IsNullOrWhiteSpace(name)?$"Station {cell.x}, {cell.y}":name;
            public int crops, goods, visitors;
            public Cargo order;
            public int[] otherInputs=new int[3];
            public int Stock(Cargo cargo)=>cargo==Cargo.Goods?goods:cargo==Cargo.Crops?crops:otherInputs[(int)cargo-1];
            public void Adjust(Cargo cargo,int amount)
            {
                if (cargo==Cargo.Goods) goods+=amount;
                else if (cargo==Cargo.Crops) crops+=amount;
                else otherInputs[(int)cargo-1]+=amount;
            }
            public int[] outbound = new int[5];
            public float visitTime;
            public int WaitingCargo => Total(outbound);
        }
        [Serializable] public sealed class Snapshot
        {
            public bool present, southbound, calling, exchanged;
            public Vector2Int stop;
            public int next, calls, arrived, departed, delivered, collected;
            public float distance, dwell;
            public Platform[] platforms;
            public int[] pendingExports;
        }
        public CityBudget Budget;
        public FootRoutes Feet { get; private set; }
        public IEnumerable<Platform> AllPlatforms=>storage.Values;
        public Platform At(Vector2Int cell)=>storage.TryGetValue(cell,out var platform)?platform:null;
        public bool Linked(Vector2Int cell)=>paths.ContainsKey(cell);
        public void Bind(FootRoutes feet,CityBudget budget)
        {
            Feet=feet; Budget=budget;
            foreach (var p in storage.Values)
            {
                var saved=p.tour;
                if (saved==null) continue;
                p.tour=feet.Excursion(p.cell,0,saved.venue,saved.use);
                p.tour?.Resume(saved);
                if (p.tour==null) p.visitTime=0;
            }
        }
        readonly Dictionary<Vector2Int,List<Vector2Int>> paths = new();
        readonly List<Platform> platforms = new();
        readonly Dictionary<Vector2Int,Platform> storage = new();
        readonly List<Vector2Int> itinerary = new();
        readonly List<float> ends = new();
        int[] pendingExports = new int[5];
        int next;
        bool southbound, exchanged;
        Platform destination;
        float distance, dwell, callDistance;
        public int Calls, Arrived, Departed, Delivered, Collected;
        public int Connected => platforms.Count;
        public IReadOnlyList<Platform> Platforms => platforms;
        public RegionalRail() { Schedule(null); }

        static int Total(int[] stock)
        {
            int total=0;
            foreach (int amount in stock) total+=amount;
            return total;
        }

        public void Reconnect(Dictionary<Vector2Int,Vector2Int> parents, IReadOnlyList<Vector2Int> stations)
        {
            paths.Clear();
            foreach (var stop in stations)
            {
                if (parents==null || !parents.ContainsKey(stop)) continue;
                var leg=new List<Vector2Int>();
                for (var p=stop;p!=Gate;p=parents[p]) leg.Add(p);
                leg.Reverse(); paths.Add(stop,leg);
            }
            var removed=new List<Vector2Int>(storage.Keys);
            platforms.Clear();
            foreach (var stop in stations)
            {
                removed.Remove(stop);
                if (!storage.TryGetValue(stop,out var p)) storage[stop]=p=new Platform {cell=stop};
                if (paths.ContainsKey(stop)) platforms.Add(p);
            }
            foreach (var cell in removed) storage.Remove(cell);
            if (destination!=null)
            {
                // Removing the active route withdraws this train. Edits elsewhere preserve its progress.
                if (!paths.TryGetValue(destination.cell,out var leg) || !SameBranch(leg))
                    Schedule(null);
                else next=(platforms.IndexOf(destination)+1)%platforms.Count;
            }
            else if (platforms.Count>0 && distance<ends[1])
            {
                // A through train can take a newly opened branch until it passes the turnout.
                float approach=distance;
                Dispatch();
                distance=approach;
            }
        }
        bool SameBranch(List<Vector2Int> leg)
        {
            if (itinerary.Count!=5+leg.Count*2) return false;
            for (int i=0;i<leg.Count;i++) if (itinerary[i+3]!=leg[i]) return false;
            return true;
        }
        void Add(Vector2Int p)
        {
            if (itinerary.Count>0 && itinerary[^1]==p) return;
            ends.Add(itinerary.Count==0 ? 0 : ends[^1]+Vector2Int.Distance(itinerary[^1],p)*RoadNetwork.Spacing);
            itinerary.Add(p);
        }
        void Schedule(Platform stop)
        {
            destination=stop; exchanged=false;
            distance=dwell=0; callDistance=-1;
            itinerary.Clear(); ends.Clear();
            Add(southbound?North:South); Add(Junction);
            if (stop!=null)
            {
                Add(Gate);
                var leg=paths[stop.cell]; foreach (var p in leg) Add(p);
                callDistance=ends[^1];
                for (int i=leg.Count-2;i>=0;i--) Add(leg[i]);
                Add(Gate); Add(Junction);
            }
            Add(southbound?South:North);
        }
        void Dispatch()
        {
            if (platforms.Count==0) { Schedule(null); return; }
            int index=next%platforms.Count;
            Schedule(platforms[index]); next=(index+1)%platforms.Count;
        }

        public void Pose(float behind,out Vector3 position,out Vector3 direction)
        {
            // On the return from a city terminus the coach at the rear leads the train out.
            float at=exchanged ? distance+behind : distance-behind;
            int i=ends.BinarySearch(at);
            i=Mathf.Clamp(i>=0?i+1:~i,1,ends.Count-1);
            var a=RoadNetwork.World(itinerary[i-1]);
            direction=(RoadNetwork.World(itinerary[i])-a).normalized;
            position=a+direction*(at-ends[i-1]);
        }
        internal void AdvanceVisitors(float step,LevelCrossings crossings=null)
        {
            foreach (var p in storage.Values)
            {
                if (p.tour==null) p.visitTime=Mathf.Max(0,p.visitTime-step);
                else if (p.tour.Advance(step,p.visitors,Budget,ref p.admissionIncome,crossings)) p.tour=null;
            }
        }
        public void Advance(float seconds,LevelCrossings crossings=null)
        {
            while (seconds>0)
            {
                bool stopping=destination!=null && !exchanged;
                float end=stopping?callDistance:ends[^1];
                bool waiting=dwell>0;
                float untilEvent=waiting?dwell:Mathf.Max(0,(end-distance)/Speed);
                bool reached=seconds>=untilEvent;
                float step=reached?untilEvent:seconds;
                AdvanceVisitors(step,crossings);
                seconds-=step;
                if (waiting) { dwell=reached?0:dwell-step; continue; }
                if (!reached) { distance=Mathf.Min(end,distance+step*Speed); break; }
                distance=end;
                if (stopping) { exchanged=true; Exchange(destination); dwell=3; }
                else { southbound=!southbound; Dispatch(); }
            }
        }
        void Exchange(Platform p)
        {
            Calls++;
            if (Feet==null) return;
            if (p.tour==null && p.visitTime<=0)
            {
                Departed+=p.visitors; p.visitors=0;
                if (p.service!=Service.Freight && Feet.Platforms.ContainsKey(p.cell))
                {
                    Arrived+=Party; p.visitors=Party;
                    p.tour=Feet.Excursion(p.cell,p.tourNumber);
                    if (p.tour==null) p.visitTime=18;
                    else p.tourNumber++;
                    if (Budget!=null) { Budget.Tourism.pendingGuests+=Party; Budget.Tourism.totalGuests+=Party; }
                }
            }
            if (!Feet.FreightEntrances.ContainsKey(p.cell)) return;
            if (p.service!=Service.Passenger)
            {
                int raw=Math.Min(4,FreightLimit-p.Stock(p.order)), goods=Math.Min(4,FreightLimit-p.goods);
                p.Adjust(p.order,raw); p.goods+=goods; Delivered+=raw+goods;
            }
            for (int i=0;i<p.outbound.Length;i++)
            {
                Collected+=p.outbound[i]; pendingExports[i]+=p.outbound[i]; p.outbound[i]=0;
            }
        }

        public Platform Transfer(BuildingLot customer,StreetRoutes streets,Cargo item,bool export)
        {
            foreach (var p in platforms)
            {
                if (export ? p.service==Service.Passenger || p.WaitingCargo>=FreightLimit : p.Stock(item)<=0) continue;
                if (!streets.Feet.FreightEntrances.TryGetValue(p.cell,out var curb)) continue;
                if (streets.RoundTrip(curb,customer.StreetAddress)) return p;
            }
            return null;
        }
        public int SettleExports(int item)
        {
            int count=pendingExports[item]; pendingExports[item]=0; return count;
        }
        public Snapshot Save() => new Snapshot { present=true,southbound=southbound,calling=destination!=null,
            stop=destination?.cell??default,next=next,distance=distance,dwell=dwell,exchanged=exchanged,calls=Calls,arrived=Arrived,
            departed=Departed,delivered=Delivered,collected=Collected,platforms=CopyPlatforms(),pendingExports=(int[])pendingExports.Clone() };
        Platform[] CopyPlatforms()
        {
            var copy=new List<Platform>(storage.Count);
            foreach (var p in storage.Values)
                copy.Add(new Platform {cell=p.cell,name=p.name,service=p.service,tourNumber=p.tourNumber,admissionIncome=p.admissionIncome,tour=p.tour?.Copy(),order=p.order,otherInputs=(int[])p.otherInputs.Clone(),crops=p.crops,goods=p.goods,visitors=p.visitors,visitTime=p.visitTime,outbound=(int[])p.outbound.Clone()});
            return copy.ToArray();
        }
        public void Restore(Snapshot s,IReadOnlyList<Vector2Int> stations)
        {
            if (s==null || !s.present) return;
            foreach (var saved in s.platforms??Array.Empty<Platform>())
            {
                bool exists=false; foreach (var cell in stations) if (cell==saved.cell) { exists=true; break; }
                if (!exists) continue;
                if (!storage.TryGetValue(saved.cell,out var p)) storage[saved.cell]=p=new Platform {cell=saved.cell};
                p.order=(uint)saved.order<4?saved.order:Cargo.Crops;
                if (saved.otherInputs?.Length==3)
                    for (int i=0;i<3;i++) p.otherInputs[i]=Mathf.Clamp(saved.otherInputs[i],0,FreightLimit);
                p.name=saved.name; p.service=(uint)saved.service<=2?saved.service:Service.Mixed;
                p.tourNumber=Math.Max(0,saved.tourNumber); p.admissionIncome=Math.Max(0,saved.admissionIncome); p.tour=saved.tour?.Copy();
                // JsonUtility may construct a default nested object for an absent optional trip.
                if (p.tour!=null && !CityTourism.Attraction(p.tour.use)) p.tour=null;
                p.crops=Mathf.Clamp(saved.crops,0,FreightLimit); p.goods=Mathf.Clamp(saved.goods,0,FreightLimit);
                p.visitors=Mathf.Clamp(saved.visitors,0,Party); p.visitTime=Mathf.Clamp(saved.visitTime,0,18);
                if (saved.outbound?.Length==5) p.outbound=(int[])saved.outbound.Clone();
            }
            if (s.pendingExports?.Length==5) pendingExports=(int[])s.pendingExports.Clone();
            southbound=s.southbound; next=Math.Max(0,s.next);
            Schedule(s.calling?platforms.Find(p=>p.cell==s.stop):null);
            exchanged=s.exchanged;
            distance=Mathf.Clamp(s.distance,0,ends[^1]); dwell=Mathf.Clamp(s.dwell,0,3);
            Calls=s.calls; Arrived=s.arrived; Departed=s.departed; Delivered=s.delivered; Collected=s.collected;
        }
    }
}
