using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum CrewPhase { Outbound, Working, Returning }

    // A unit owns its job and its load until it reaches home. The dispatch desk, save files,
    // road traffic and property inspectors all read these same units.
    internal sealed partial class MunicipalFleet
    {
        internal sealed class Unit
        {
            public int Id, Load, Capacity;
            public BuildingLot Home, From, To;
            public Incident Call;
            public bool Exercise;
            public CrewPhase Phase;
            public Vector3 Position, Heading=Vector3.forward;
            public float Speed, WorkLeft, Age;
            public int Next;
            public List<JourneyStep> Path=new();
            public bool Waste=>CitySanitation.IsFacility(Home.Use);
            public string Job=>Phase==CrewPhase.Returning ? "Returning to base" : Waste
                ? (To.Use==BuildTool.Landfill ? "Hauling landfill waste" : Phase==CrewPhase.Working ? "Loading bins" : "Collecting bins")
                : Exercise ? (Phase==CrewPhase.Working ? "Practicing on site" : "Driving to drill") : Phase==CrewPhase.Working ? "On scene" : "Responding";
        }

        readonly List<Unit> units=new();
        public IReadOnlyList<Unit> Units=>units;
        readonly CitySafety safety;
        readonly CitySanitation waste;
        readonly List<BuildingLot> calls=new();
        readonly HashSet<BuildingLot> emptying=new();
        StreetRoutes streets;
        IReadOnlyList<BuildingLot> lots;
        int serial;
        float dispatchIn;
        public int Exercises {get;private set;}
        public int Resolved {get;private set;}
        public int LoadsDelivered {get;private set;}
        public int BinsDelivered {get;private set;}
        public float ResponseTotal {get;private set;}
        public int Arrivals {get;private set;}
        public int LateArrivals {get;private set;}
        public bool Changed {get;private set;}
        public bool TakeChanges() { bool result=Changed; Changed=false; return result; }
        public MunicipalFleet(CitySafety safety,CitySanitation waste) { this.safety=safety; this.waste=waste; }
        public bool Emptying(BuildingLot site)=>emptying.Contains(site);
        public void ToggleEmpty(BuildingLot site)
        {
            if (site.Use!=BuildTool.Landfill) return;
            if (!emptying.Remove(site)) emptying.Add(site);
            dispatchIn=0;
        }
        public static string Name(BuildTool use)=>use switch {
            BuildTool.Firehouse=>"Fire engine", BuildTool.Police=>"Patrol car", BuildTool.Clinic=>"Ambulance",
            BuildTool.Cemetery=>"Hearse", BuildTool.Incinerator=>"Recovery truck", _=>"Refuse truck" };
        public static int Color(BuildTool use)=>use switch {
            BuildTool.Firehouse=>0xc54e3c, BuildTool.Police=>0x486a9b, BuildTool.Clinic=>0xe1a454,
            BuildTool.Cemetery=>0x796780, BuildTool.Incinerator=>0x65919c, _=>0x518963 };
        public bool Connected(BuildingLot a,BuildingLot b)=>streets!=null && streets.RoundTrip(a,b);
        public int Assigned(BuildingLot site)
        {
            int count=0; foreach (var u in units) if (u.Home==site) count++;
            return count;
        }
        public int Bays(BuildingLot site)=>CitySanitation.IsFacility(site.Use)
            ? (waste.Funding.Rate(Department.Sanitation)<100 ? 1 : waste.Funding.Rate(Department.Sanitation)>100 ? 3 : 2) : 1;
        public Unit Responding(BuildingLot site)=>units.Find(u=>!u.Waste && !u.Exercise && u.To==site && u.Call==site.Incident && u.Phase!=CrewPhase.Returning);
        public static Vector3 Curb(BuildingLot site)
        {
            var side=site.Center-site.StreetAddress; side.y=0;
            return site.StreetAddress+side.normalized*1.45f+Vector3.up*.16f;
        }
        static bool Online(BuildingLot site)=>CitySanitation.IsFacility(site.Use) ? CitySanitation.Online(site) : CitySafety.Online(site);
        public void Bind(StreetRoutes graph,IReadOnlyList<BuildingLot> sites,bool pathsChanged=true)
        {
            streets=graph; lots=sites;
            var available=new HashSet<BuildingLot>(sites);
            emptying.RemoveWhere(s=>!available.Contains(s));
            for (int i=units.Count-1;i>=0;i--)
            {
                var u=units[i];
                if (!available.Contains(u.Home) || !available.Contains(u.From) || !available.Contains(u.To) ||
                    !Online(u.Home) || !Connected(u.From,u.To) || !Connected(u.Home,u.To))
                { Recall(u,available.Contains(u.Home)); units.RemoveAt(i); continue; }
                if (pathsChanged && u.Phase!=CrewPhase.Working) Plan(u,u.From,u.To,true);
            }
            foreach (var site in sites)
                if (site.Responder!=null && Responding(site)==null) site.Responder=null;
        }
        void Recall(Unit u,bool homeExists)
        {
            if (u.To.Responder==u.Home) u.To.Responder=null;
            if (u.Load>0)
            {
                // When the street or depot is demolished, put cargo back into the city's waste stock.
                if (homeExists) u.Home.Trash+=u.Load;
                else
                {
                    foreach (var site in lots)
                        if (site.Completed && CityBudget.IsZone(site.Use)) { site.Trash+=u.Load; break; }
                }
            }
            Changed=true;
        }

        bool Plan(Unit u,BuildingLot from,BuildingLot to,bool keepProgress=false)
        {
            var centers=streets.LocalPath(from,to);
            if (centers==null) return false;
            u.From=from; u.To=to;
            var path=new List<JourneyStep>();
            streets.AddLanes(centers,0,(p,s)=>path.Add(new JourneyStep(p,Motion.Driving,Mathf.Min(u.Waste?6.8f:9f,s))));
            path.Add(new JourneyStep(Curb(to),Motion.Driving,3.2f));
            if (!keepProgress) { u.Position=Curb(from); u.Next=0; }
            else
            {
                Vector3 a=Curb(from),nearest=a;
                float best=float.MaxValue;
                for (int i=0;i<path.Count;i++)
                {
                    var b=path[i].Point; var d=b-a;
                    var p=a+d*Mathf.Clamp01(Vector3.Dot(u.Position-a,d)/Mathf.Max(.000001f,d.sqrMagnitude));
                    float distance=(p-u.Position).sqrMagnitude;
                    if (distance<best) { best=distance; u.Next=i; nearest=p; }
                    a=b;
                }
                u.Position=nearest;
            }
            u.Path=path; return true;
        }
        void Send(BuildingLot home,BuildingLot to,int capacity=0,bool exercise=false)
        {
            var u=new Unit {Id=++serial,Home=home,Call=to.Incident,Capacity=capacity,Exercise=exercise};
            if (!Plan(u,home,to)) return;
            if (!u.Waste && !exercise) to.Responder=home;
            units.Add(u);
        }
        public string Practice(BuildingLot station)
        {
            if (!CitySafety.IsStation(station.Use) || !Online(station)) return "This station needs street access and operating utilities.";
            if (Assigned(station)>0) return "The crew is on duty. Try again when it returns.";
            BuildingLot best=null; float farthest=0;
            foreach (var site in lots)
            {
                if (!site.Completed || !CityBudget.IsZone(site.Use) || site.Incident!=Incident.None) continue;
                float distance=Vector3.Distance(station.Center,site.Center);
                if (distance<=farthest || distance>safety.Radius || !Connected(station,site)) continue;
                best=site; farthest=distance;
            }
            if (best==null) return "No reachable, incident-free properties within this station's coverage.";
            Send(station,best,exercise:true);
            return null;
        }
        int Reserved(BuildingLot home)
        {
            int space=0;
            foreach (var u in units) if (u.Home==home) space+=u.Phase==CrewPhase.Returning ? u.Load : u.Capacity;
            return space;
        }
        BuildingLot Pickup(BuildingLot home,BuildingLot from,Unit self=null)
        {
            BuildingLot best=null; float score=float.MinValue;
            foreach (var site in lots)
            {
                bool transfer=site.Use==BuildTool.Landfill && home.Use==BuildTool.Incinerator;
                if (!site.Completed || site.Trash==0 || site.StreetDistrict!=home.StreetDistrict ||
                    (!transfer && !CityBudget.IsZone(site.Use))) continue;
                bool claimed=false;
                foreach (var u in units)
                    if (u!=self && u.Waste && u.Phase!=CrewPhase.Returning && u.To==site) { claimed=true; break; }
                if (claimed) continue;
                float distance=Vector3.Distance(from.Center,site.Center);
                float priority=transfer ? (Emptying(site)?200:-30) : Mathf.Min(60,site.Trash*2);
                float value=priority-distance*.16f;
                if (value<=score || !Connected(from,site) || !Connected(home,site)) continue;
                best=site; score=value;
            }
            return best;
        }
        void Dispatch()
        {
            calls.Clear();
            foreach (var site in lots)
                if (site.Incident!=Incident.None && site.Incident!=Incident.Repairs && site.Responder==null) calls.Add(site);
            calls.Sort((a,b)=>a.IncidentTick.CompareTo(b.IncidentTick));
            foreach (var call in calls)
            {
                BuildingLot best=null; float fastest=float.MaxValue;
                foreach (var station in lots)
                {
                    if (station.Use!=CitySafety.Needed(call.Incident) || !Online(station) || Assigned(station)!=0 ||
                        !CitySafety.HasCover(call,station.Use) || (station.Center-call.Center).sqrMagnitude>safety.Radius*safety.Radius ||
                        !Connected(station,call)) continue;
                    float time=streets.TravelTime(station,call);
                    if (time<fastest) { fastest=time; best=station; }
                }
                if (best!=null) Send(best,call);
            }
            foreach (var site in lots)
            {
                if (!CitySanitation.IsFacility(site.Use) || !Online(site) || Emptying(site)) continue;
                int bays=Bays(site);
                for (int i=Assigned(site);i<bays;i++)
                {
                    int capacity=waste.Funding.Capacity(Department.Sanitation,site.Use==BuildTool.Landfill?16:20);
                    int free=(site.Use==BuildTool.Landfill ? CitySanitation.DumpStorage : CitySanitation.BurnRate*3)-site.Trash-Reserved(site);
                    capacity=Mathf.Min(capacity,free); if (capacity<=0) break;
                    var target=Pickup(site,site);
                    if (target==null) break;
                    Send(site,target,capacity);
                }
            }
        }
        void Return(Unit u)
        {
            var at=u.To; u.Phase=CrewPhase.Returning;
            Plan(u,at,u.Home);
        }
        void FinishWork(Unit u)
        {
            if (!u.Waste)
            {
                if (u.Exercise) Exercises++;
                else if (u.To.Incident==u.Call && u.To.Responder==u.Home)
                { safety.SetIncident(u.To,Incident.None); Resolved++; Changed=true; }
                Return(u); return;
            }
            int bins=Mathf.Min(u.Capacity-u.Load,u.To.Trash);
            u.To.Trash-=bins; u.Load+=bins; waste.RecordPickup(u.To,bins); Changed|=bins!=0;
            var next=u.Load<u.Capacity && !Emptying(u.Home) ? Pickup(u.Home,u.To,u) : null;
            if (next==null) { Return(u); return; }
            u.Phase=CrewPhase.Outbound; Plan(u,u.To,next);
        }
        public void AddTraffic(LaneTraffic lanes)
        {
            foreach (var u in units) if (u.Phase!=CrewPhase.Working) lanes.Add(u.Position,u.Heading,u.Speed);
        }
        public void Step(float dt,LaneTraffic lanes)
        {
            if (dt<=0 || streets==null) return;
            dispatchIn-=dt;
            if (dispatchIn<=0) { Dispatch(); dispatchIn=1; }
            for (int i=units.Count-1;i>=0;i--)
            {
                var u=units[i]; u.Age+=dt;
                if (u.Phase==CrewPhase.Working)
                {
                    u.WorkLeft-=dt; if (u.WorkLeft<=0) FinishWork(u);
                    continue;
                }
                var step=u.Path[u.Next]; var delta=step.Point-u.Position;
                if (delta.sqrMagnitude>.00001f) u.Heading=delta.normalized;
                float limit=lanes==null ? step.Speed : lanes.Limit(u.Position,u.Heading,step.Speed);
                u.Speed=Mathf.MoveTowards(u.Speed,limit,dt*(limit<u.Speed ? 32:7));
                float movement=lanes?.CrossingStep(u.Position,u.Heading,u.Speed*dt)??u.Speed*dt;
                u.Speed=Mathf.Min(u.Speed,movement/dt);
                u.Position=Vector3.MoveTowards(u.Position,step.Point,movement);
                if ((u.Position-step.Point).sqrMagnitude>.00001f || ++u.Next<u.Path.Count) continue;
                u.Speed=0;
                if (u.Phase==CrewPhase.Returning)
                {
                    if (u.Waste && u.Load>0) { u.Home.Trash+=u.Load; BinsDelivered+=u.Load; LoadsDelivered++; Changed=true; }
                    units.RemoveAt(i); continue;
                }
                u.Phase=CrewPhase.Working;
                u.WorkLeft=u.Waste ? .85f : 3f*100/safety.Funding.OutputPercent(Department.Emergency);
                if (!u.Waste && !u.Exercise)
                {
                    if (u.To.Incident==u.Call && u.To.Responder==u.Home) { ResponseTotal+=u.Age; Arrivals++; }
                    else { LateArrivals++; Return(u); }
                }
            }
        }
    }
}
