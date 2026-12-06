using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class CityHarbor
    {
        public const int Fare=2, Seats=12, LandingFee=5;
        public static bool NewPier(BuildTool use)=>use>=BuildTool.FerryPier && use<=BuildTool.CruisePier;
        public static bool IsPier(BuildTool use)=>NewPier(use) || use==BuildTool.Dock;
        public static string Name(BuildTool use)=>use switch { BuildTool.CruisePier=>"Cruise terminal",BuildTool.CargoPier=>"Cargo pier",_=>"Ferry pier" };
        public static Vector3 Door(BuildingLot lot)=>lot.Point(-lot.HalfWidth,0);
        public static BuildingLot Site(BuildTool use,Vector2Int cell)
        {
            var point=RoadNetwork.World(cell);
            float bank=CoastalMap.Coast(point.z);
            float halfDepth=use==BuildTool.FerryPier?2.5f:use==BuildTool.CargoPier?4.5f:5.5f;
            if (Mathf.Abs(point.x-bank)>9 || Mathf.Abs(point.z)+halfDepth>RoadNetwork.MaxZ*RoadNetwork.Spacing) return null;
            return new BuildingLot(new Vector3(bank+1,0,point.z),Vector3.right,Vector3.forward,
                use==BuildTool.FerryPier?4.5f:use==BuildTool.CargoPier?7.5f:9,true,halfDepth:halfDepth);
        }

        [Serializable] internal sealed class Port : FreightTerminal
        {
            public Vector2Int cell;
            public BuildTool kind;
            [NonSerialized] public BuildingLot site;
            [NonSerialized] public bool connected;
            public override int ExportCapacity=>16;
            public Vector3 Entrance=>Door(site);
            public Vector3 Berth=>new(Mathf.Max(site.Center.x+site.HalfWidth+3,CoastalMap.Coast(site.Center.z)+11),0,site.Center.z);
        }
        internal enum Phase { Idle, Sailing, Moored, Leaving }
        [Serializable] internal sealed class Vessel
        {
            public Phase phase;
            public Vector3 position,heading=Vector3.forward;
            public Vector3[] path;
            public int next;
            public Vector2Int target;
            public float dwell;
            public bool north;
            public void Sail(Phase mode,params Vector3[] points) { path=points; next=0; phase=mode; }
            public bool Move(float distance)
            {
                while (next<path.Length)
                {
                    var delta=path[next]-position;
                    float length=delta.magnitude;
                    if (length>.001f) heading=delta/length;
                    if (length>distance) { position+=heading*distance; return false; }
                    position=path[next++]; distance-=length;
                }
                return true;
            }
        }
        [Serializable] internal sealed class State
        {
            public List<Port> ports=new();
            public Vessel ferry=new(),freighter=new(),liner=new();
            public int boardings,completed,fares,imports,exports,guests,admissions,calls;
            public int[] pending=new int[5],manifest=new int[5];
            public SightseeingTrip tour;
        }
        public State Data { get; private set; }=new();
        readonly CityBudget budget;
        readonly List<TransitRide> tickets=new();
        readonly List<Port> ferries=new(),cargo=new(),cruises=new();
        StreetRoutes streets;
        LevelCrossings crossings;
        public CityHarbor(CityBudget budget) { this.budget=budget; }
        public State Save()=>JsonUtility.FromJson<State>(JsonUtility.ToJson(Data));
        public void Restore(State saved)
        {
            if (saved?.pending?.Length==5 && saved.manifest?.Length==5)
                Data=JsonUtility.FromJson<State>(JsonUtility.ToJson(saved));
        }
        public Port Get(Vector2Int cell)
        {
            foreach (var p in Data.ports) if (p.cell==cell) return p;
            return null;
        }
        public bool Serves(Vector2Int cell)=>ferries.Exists(p=>p.cell==cell);
        public void Bind(LotZoning zoning,StreetRoutes routes)
        {
            streets=routes; crossings=zoning.Rail.Crossings;
            foreach (var p in Data.ports) p.site=null;
            foreach (var site in zoning.Marked)
            {
                if (!site.Completed || !IsPier(site.Use)) continue;
                var key=RoadNetwork.Snap(site.Center);
                var kind=site.Use==BuildTool.Dock?BuildTool.FerryPier:site.Use;
                var p=Data.ports.Find(item=>item.cell==key && item.kind==kind);
                if (p==null) { p=new Port {cell=key,kind=kind}; Data.ports.Add(p); }
                p.site=site;
                p.connected=kind==BuildTool.CargoPier?routes.Feet.PierRoads.ContainsKey(key):routes.Feet.PierWalks.ContainsKey(key);
            }
            Data.ports.RemoveAll(p=>p.site==null);
            Data.ports.Sort((a,b)=>a.cell.y.CompareTo(b.cell.y));
            ferries.Clear(); cargo.Clear(); cruises.Clear();
            foreach (var p in Data.ports)
                if (p.connected) (p.kind==BuildTool.CargoPier?cargo:p.kind==BuildTool.CruisePier?cruises:ferries).Add(p);
            for (int i=tickets.Count-1;i>=0;i--)
                if (!Serves(tickets[i].Board) || !Serves(tickets[i].Alight)) Cancel(tickets[i]);
            if (Data.tour!=null)
            {
                var port=Get(Data.liner.target); var old=Data.tour;
                Data.tour=port?.connected==true && CityTourism.Attraction(old.use)?
                    routes.Feet.Excursion(port.Entrance,0,old.venue,old.use):null;
                Data.tour?.Resume(old);
            }
        }
        public TransitRide Find(BuildingLot from,BuildingLot to,StreetRoutes routes)
        {
            if (ferries.Count<2 || to==null) return null;
            TransitRide best=null; float least=float.MaxValue;
            foreach (var a in ferries)
            {
                if (Vector3.Distance(from.StreetAddress,a.Entrance)>38) continue;
                var walk=routes.Feet.Path(from.StreetAddress,a.Entrance,false,38);
                if (walk==null) continue;
                foreach (var b in ferries)
                {
                    if (a==b || Vector3.Distance(to.StreetAddress,b.Entrance)>38) continue;
                    var exit=routes.Feet.Path(b.Entrance,to.StreetAddress,false,38);
                    if (exit==null) continue;
                    float cost=CityBuses.WalkLength(walk)+CityBuses.WalkLength(exit);
                    if (cost>=least) continue;
                    least=cost; best=new TransitRide {Ferry=this,Board=a.cell,Alight=b.cell,Approach=walk,Exit=exit,
                        Free=(from.Policies&LocalPolicy.FreeFares)!=0};
                }
            }
            return best;
        }
        public void Register(TransitRide ride)=>tickets.Add(ride);
        public void Cancel(TransitRide ride) { tickets.Remove(ride); ride.Stage=RideStage.Cancelled; }
        void Exchange(Vector2Int stop)
        {
            int aboard=0;
            for (int i=tickets.Count-1;i>=0;i--)
            {
                var ride=tickets[i];
                if (ride.Stage!=RideStage.Riding) continue;
                if (ride.Alight!=stop) { aboard++; continue; }
                ride.Stage=RideStage.Exit; tickets.RemoveAt(i); Data.completed++;
            }
            foreach (var ride in tickets)
            {
                if (aboard>=Seats) break;
                if (ride.Board!=stop || ride.Stage!=RideStage.Waiting) continue;
                ride.Stage=RideStage.Riding; aboard++; Data.boardings++;
                if (!ride.Free) { budget.CollectFare(Fare); Data.fares+=Fare; }
            }
        }
        public Port Transfer(BuildingLot lot,StreetRoutes graph,Cargo item,bool export)
        {
            foreach (var p in cargo)
                if ((export?p.WaitingCargo<p.ExportCapacity:p.Stock(item)>0) && graph.RoundTrip(graph.Feet.PierRoads[p.cell],lot.StreetAddress)) return p;
            return null;
        }
        public int SettleExports(int item) { int n=Data.pending[item]; Data.pending[item]=0; return n; }
        void Unload(Port p)
        {
            p.Adjust(p.order,Math.Min(6,12-p.Stock(p.order)));
            p.goods=Math.Min(12,p.goods+6);
            for (int i=0;i<5;i++) { Data.manifest[i]+=p.outbound[i]; p.outbound[i]=0; }
        }
        static Port Next(List<Port> stops,Vector2Int last)
        {
            foreach (var p in stops) if (p.cell.y>last.y) return p;
            return stops[0];
        }
        static Vector3 Channel(float lane,float z)=>new(lane,0,z);
        static void Approach(Vessel ship,Port p,float lane)
        {
            ship.target=p.cell;
            float direction=ship.position.z<=p.Berth.z?1:-1;
            var approach=p.Berth-Vector3.forward*(direction*6);
            ship.Sail(Phase.Sailing,Channel(lane,ship.position.z),Channel(lane,approach.z),approach,p.Berth);
        }
        void Ferry(float dt)
        {
            var ship=Data.ferry;
            if (ferries.Count<2) { ship.phase=Phase.Idle; return; }
            var p=Get(ship.target);
            if (ship.phase==Phase.Idle)
            {
                p=ferries[0]; ship.target=p.cell; ship.position=p.Berth; ship.phase=Phase.Moored; ship.dwell=2;
            }
            if (p==null || !p.connected || p.kind!=BuildTool.FerryPier) { Approach(ship,Next(ferries,ship.target),101); return; }
            if (ship.phase==Phase.Moored)
            {
                Exchange(p.cell); ship.dwell-=dt;
                if (ship.dwell<=0) Approach(ship,Next(ferries,p.cell),101);
            }
            else if (ship.Move(dt*7)) { ship.phase=Phase.Moored; ship.dwell=2; Exchange(p.cell); }
        }
        void Ocean(float dt,Vessel ship,List<Port> stops,bool freight)
        {
            float lane=freight?117:134;
            if (ship.phase==Phase.Leaving)
            {
                if (!ship.Move(dt*9)) return;
                if (freight)
                    for (int i=0;i<5;i++) { Data.exports+=Data.manifest[i]; Data.pending[i]+=Data.manifest[i]; Data.manifest[i]=0; }
                ship.phase=Phase.Idle; ship.north=!ship.north; return;
            }
            if (ship.phase==Phase.Idle)
            {
                if (stops.Count==0) return;
                ship.position=Channel(lane,ship.north?285:-285);
                Approach(ship,Next(stops,ship.target),lane); return;
            }
            var p=Get(ship.target);
            if (p?.connected==true && stops.Contains(p))
            {
                if (ship.phase==Phase.Sailing)
                {
                    if (!ship.Move(dt*9)) return;
                    ship.phase=Phase.Moored; ship.dwell=freight?5:10;
                    if (freight) Unload(p);
                    else
                    {
                        Data.tour=streets.Feet.Excursion(p.Entrance,Data.calls++);
                        Data.guests+=16; budget.Tourism.pendingGuests+=16; budget.Tourism.totalGuests+=16;
                        budget.Tourism.pendingIncome+=16*LandingFee;
                    }
                    return;
                }
                if (!freight && Data.tour!=null)
                {
                    if (!Data.tour.Advance(dt,16,budget,ref Data.admissions,crossings)) return;
                    Data.tour=null;
                }
                ship.dwell-=dt;
                if (ship.dwell>0) return;
            }
            if (!freight) Data.tour=null;
            ship.Sail(Phase.Leaving,Channel(lane,ship.position.z),Channel(lane,ship.north?-285:285));
        }
        public void Advance(float dt)
        {
            if (dt<=0) return;
            Ferry(dt); Ocean(dt,Data.freighter,cargo,true); Ocean(dt,Data.liner,cruises,false);
        }
    }
}
