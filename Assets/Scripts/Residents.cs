using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum Errand { Home, Work, Shop, Walk }
    internal enum Motion { Inside, Walking, Driving }

    internal readonly struct JourneyStep
    {
        public readonly Vector3 Point;
        public readonly Motion Mode;
        public readonly float Speed;
        public JourneyStep(Vector3 point, Motion mode, float speed) { Point=point; Mode=mode; Speed=speed; }
    }

    internal sealed class Resident
    {
        static readonly string[] First = { "Avery","Elena","Miles","Nora","Theo","Maya","Sam","Iris","Leo","Zoe","Owen","Jules","Ana","Eli","Rose","Max" };
        static readonly string[] Last = { "Rivera","Chen","Brooks","Patel","Bennett","Mensah","Kim","Reyes","Park","Ellis","Silva","Ali","Vega","Shah","Evans","Reed","Rossi" };
        public readonly int Id;
        public readonly string Name;
        public readonly BuildingLot Home;
        public BuildingLot Work, Site, Target;
        public Errand Purpose;
        public Motion Mode;
        public Vector3 Car, Person, CarFacing, Facing;
        public int Bay, SiteBay, Next, Routine;
        public float Wait, WalkTime;
        public readonly List<JourneyStep> Steps = new();
        public bool Traveling => Next < Steps.Count;
        public bool OnRoad => Traveling && Mode==Motion.Driving && Steps[Next].Speed>=3;
        public Vector3 Location => Mode == Motion.Driving ? Car : Person;
        public string Address => $"House {100 + Id}";
        public bool CarInGarage => (Offices.IsOffice(Site.Use) && (!Traveling || Next==0)) ||
            (Target!=null && Offices.IsOffice(Target.Use) && Next==Steps.Count-1 && Mode==Motion.Walking);
        public string Occupation => Work?.Use switch
        {
            BuildTool.Office => "Office coordinator", BuildTool.OfficeTower => "Project engineer",
            BuildTool.Farm => "Farmer", BuildTool.Logging => "Logger", BuildTool.Mine => "Miner", BuildTool.OilField => "Pump operator",
            BuildTool.Commercial => "Shop clerk", BuildTool.Industrial => "Factory technician", _ => "Seeking work"
        };
        public string Task
        {
            get
            {
                if (Purpose == Errand.Walk) return "Walking around the neighborhood";
                if (Traveling)
                {
                    string where = Purpose == Errand.Home ? "home" : Purpose == Errand.Work ? "work" : "the shop";
                    if (Mode == Motion.Driving) return "Driving to " + where;
                    return Next == 0 ? "Walking to the car" : "Walking from the car";
                }
                return Purpose == Errand.Work ? "Working a shift" : Purpose == Errand.Shop ? "Shopping" : "At home";
            }
        }
        public Resident(int id, BuildingLot home)
        {
            Id=id; Home=home;
            Name=First[(id-1)%First.Length]+" "+Last[((id-1)*7+(id-1)/First.Length)%Last.Length];
            ResetHome();
        }
        public void ResetHome()
        {
            Site=Home; Target=null; Steps.Clear(); Next=Bay=SiteBay=0;
            Purpose=Errand.Home; Mode=Motion.Inside;
            Car=Residents.Parking(Home,0); Person=Residents.Door(Home);
            CarFacing=Residents.ParkedHeading(Home); Facing=Home.Back; Wait=3+Id%7;
        }
    }

    internal sealed class Residents
    {
        readonly List<Resident> people = new();
        readonly Dictionary<BuildingLot,Resident> households = new();
        readonly Dictionary<BuildingLot,int> sites = new();
        readonly List<BuildingLot> jobs = new();
        readonly Dictionary<BuildingLot,Road> streetsByHome = new();
        public IReadOnlyList<Resident> People => people;
        public Resident Selected { get; private set; }
        int serial, siteSerial;
        StreetRoutes routes;

        public static bool SideDrive(BuildingLot lot) => lot.Use==BuildTool.Residential && lot.HalfWidth>=1.32f;
        public static float DriveSide(BuildingLot lot) => Vector3.Dot(lot.StreetAddress-lot.Center,lot.Along)<0 ? -1 : 1;
        public static Vector3 ParkedHeading(BuildingLot lot) => SideDrive(lot) ? -lot.Back : lot.Along;
        public static int Bays(BuildingLot lot) => Offices.IsOffice(lot.Use) ? Offices.Seats(lot.Use) :
            lot.Use == BuildTool.Residential || lot.HalfWidth < 1.35f ? 1 : 2;
        public static Vector3 Parking(BuildingLot lot,int bay)
        {
            if (Offices.IsOffice(lot.Use)) return lot.ModelPoint(-lot.HalfWidth*.46f,-1.82f,.18f);
            if (SideDrive(lot)) return lot.Point(DriveSide(lot)*(lot.HalfWidth-.37f),-.33f,.18f);
            float x = Bays(lot)==1 ? 0 : (bay==0 ? -.5f : .5f)*lot.HalfWidth;
            return lot.Point(x,-lot.HalfDepth+.43f,.18f);
        }
        public static Vector3 Door(BuildingLot lot) => lot.Point(SideDrive(lot) ? -DriveSide(lot)*.4f : 0,-lot.HalfDepth+.96f,.17f);
        static Vector3 Apron(BuildingLot lot,Vector3 parking) => SideDrive(lot)
            ? lot.Point(DriveSide(lot)*(lot.HalfWidth-.37f),-lot.HalfDepth+.38f,.18f) : parking;
        static Vector3 Access(BuildingLot lot, Vector3 stall) =>
            lot.StreetAddress + lot.Back*Vector3.Dot(stall-lot.StreetAddress,lot.Back) + Vector3.up*.18f;

        public string Workplace(Resident r) => r.Work != null && sites.TryGetValue(r.Work,out int id)
            ? (Offices.IsOffice(r.Work.Use) ? Offices.Name(r.Work.Use)+" " : r.Work.Use == BuildTool.Commercial ? "Market " : CityTrade.SiteName(r.Work.Use)+" ") + id : "No workplace yet";

        public void Refresh(LotZoning zoning, RoadNetwork roads, StreetRoutes graph, bool removedRoad)
        {
            routes=graph;
            var current = new HashSet<BuildingLot>(zoning.Marked);
            for (int i=people.Count-1; i>=0; i--)
            {
                var r=people[i];
                if (!current.Contains(r.Home)) { households.Remove(r.Home); people.RemoveAt(i); if (Selected==r) Selected=null; continue; }
                if (!current.Contains(r.Site) || (r.Target!=null && !current.Contains(r.Target)) ||
                    (removedRoad && (r.Traveling || (r.Site!=r.Home && !routes.RoundTrip(r.Home,r.Site)))))
                    r.ResetHome();
            }
            jobs.Clear(); streetsByHome.Clear();
            foreach (var lot in zoning.Marked)
            {
                if (!lot.Completed) continue;
                if (lot.Use == BuildTool.Commercial || CityTrade.IsIndustry(lot.Use) || Offices.IsOffice(lot.Use))
                {
                    jobs.Add(lot);
                    if (!sites.ContainsKey(lot)) sites.Add(lot,++siteSerial);
                }
                if (lot.Use != BuildTool.Residential) continue;
                if (!households.ContainsKey(lot))
                {
                    var r=new Resident(++serial,lot);
                    people.Add(r); households.Add(lot,r);
                }
                foreach (var road in roads.Segments)
                {
                    var span=new UtilitySpan(RoadNetwork.World(road.Start),RoadNetwork.World(road.End));
                    if ((span.Closest(lot.StreetAddress)-lot.StreetAddress).sqrMagnitude < .0002f) { streetsByHome[lot]=road; break; }
                }
            }
            var expired = new List<BuildingLot>();
            foreach (var lot in sites.Keys) if (!current.Contains(lot)) expired.Add(lot);
            foreach (var lot in expired) sites.Remove(lot);
            AssignJobs();
        }

        public void AssignJobs()
        {
            foreach (var job in jobs) job.Employees=0;
            foreach (var r in people)
            {
                if (r.Work==null) continue;
                if (!sites.ContainsKey(r.Work) || !routes.RoundTrip(r.Home,r.Work)) r.Work=null;
                else r.Work.Employees++;
            }
            // Fill specialist openings first so jobs freed by promotions are available in this pass.
            for (int tier=2; tier>=0; tier--)
            foreach (var r in people)
            {
                if ((r.Work!=null && Offices.Tier(r.Work.Use)>=tier) || Offices.Qualification(r.Home)<tier) continue;
                BuildingLot offer=null;
                float best=float.PositiveInfinity;
                foreach (var job in jobs)
                {
                    if (Offices.Tier(job.Use)!=tier) continue;
                    int capacity=job.Use==BuildTool.Commercial ? 1 : Bays(job);
                    if (job.Employees>=capacity) continue;
                    float distance=(r.Home.Center-job.Center).sqrMagnitude;
                    if (distance>=best || !routes.RoundTrip(r.Home,job)) continue;
                    best=distance; offer=job;
                }
                if (offer==null) continue;
                if (r.Work!=null) r.Work.Employees--;
                r.Work=offer; offer.Employees++;
            }
        }

        int FreeBay(BuildingLot site)
        {
            for (int i=0; i<Bays(site); i++)
            {
                bool used=false;
                foreach (var r in people)
                    if ((r.Target==site && r.Bay==i) || (r.Site==site && r.SiteBay==i && (!r.Traveling || r.Next==0))) { used=true; break; }
                if (!used) return i;
            }
            return -1;
        }

        bool Drive(Resident r,BuildingLot to,Errand purpose)
        {
            if (to==null || !routes.RoundTrip(r.Site,to)) return false;
            int bay = to==r.Home ? 0 : FreeBay(to);
            if (bay<0) return false;
            var centers=routes.LocalPath(r.Site,to);
            r.Steps.Clear(); r.Next=0; r.Target=to; r.Bay=bay; r.Purpose=purpose;
            void Car(Vector3 p,float speed) => r.Steps.Add(new JourneyStep(p,Motion.Driving,speed));
            r.Steps.Add(new JourneyStep(r.Car,Motion.Walking,1.45f));
            Vector3 exit = Apron(r.Site,r.Car);
            if (SideDrive(r.Site)) Car(exit,1.4f);
            Car(Access(r.Site,exit),1.6f);
            Car(r.Site.StreetAddress+Vector3.up*.18f,1.8f);
            routes.AddLanes(centers,r.Id,Car);
            Car(to.StreetAddress+Vector3.up*.18f,1.8f);
            Vector3 stall=Parking(to,bay);
            Vector3 entry = Apron(to,stall);
            Car(Access(to,entry),1.8f);
            if (SideDrive(to)) Car(entry,1.4f);
            Car(stall,1.4f);
            r.Steps.Add(new JourneyStep(Door(to),Motion.Walking,1.45f));
            r.Mode=Motion.Walking;
            return true;
        }

        void Walk(Resident r)
        {
            if (!streetsByHome.TryGetValue(r.Home,out var road)) { r.Wait=5; return; }
            var lot=r.Home;
            Vector3 start=RoadNetwork.World(road.Start), end=RoadNetwork.World(road.End);
            Vector3 axis=(end-start).normalized;
            float address=Vector3.Dot(lot.StreetAddress-start,axis);
            float finish=address+(address < road.Length/2 ? 1 : -1)*(4+r.Id%5);
            Vector3 offset=lot.Back*(road.Profile.Pavement/2+road.Profile.Verge*.55f)+Vector3.up*.17f;
            Vector3 curb=lot.StreetAddress+offset;
            Vector3 turn=start+axis*Mathf.Clamp(finish,0,road.Length)+offset;
            Vector3 access=Access(lot,Door(lot));
            r.Steps.Clear(); r.Next=0; r.Target=lot; r.Purpose=Errand.Walk; r.Mode=Motion.Walking;
            foreach (var p in new[]{access,curb,turn,curb,access,Door(lot)}) r.Steps.Add(new JourneyStep(p,Motion.Walking,1.3f));
        }

        void Depart(Resident r)
        {
            if (r.Site!=r.Home)
            {
                if (!Drive(r,r.Home,Errand.Home)) r.ResetHome();
                return;
            }
            int choice=r.Routine++%3;
            if (choice==0 && Drive(r,r.Work,Errand.Work)) return;
            if (choice!=2)
                for (int i=0; i<jobs.Count; i++)
                {
                    var shop=jobs[(i+r.Id)%jobs.Count];
                    if (shop.Use==BuildTool.Commercial && !shop.FreightIdle && Drive(r,shop,Errand.Shop)) return;
                }
            Walk(r);
        }

        public void Step(float seconds, LaneTraffic lanes=null)
        {
            foreach (var r in people)
            {
                float time=seconds;
                while (time>0)
                {
                    if (!r.Traveling)
                    {
                        float wait=Mathf.Min(time,r.Wait);
                        time-=wait; r.Wait-=wait;
                        if (time<=0) break;
                        Depart(r);
                        if (!r.Traveling) continue;
                    }
                    var step=r.Steps[r.Next];
                    r.Mode=step.Mode;
                    bool drives=step.Mode==Motion.Driving;
                    Vector3 current=drives ? r.Car : r.Person;
                    Vector3 delta=step.Point-current;
                    float distance=delta.magnitude;
                    Vector3 heading=distance>.0001f ? delta/distance : Vector3.zero;
                    float speed=step.Speed;
                    if (lanes!=null && r.OnRoad && distance>.001f)
                        speed=lanes.Limit(current,heading,speed);
                    if (speed<=.001f) break;
                    float used=Mathf.Min(time,distance/speed);
                    Vector3 p=distance<=speed*time ? step.Point : current+heading*(used*speed);
                    if (drives) { r.Car=r.Person=p; if (heading.sqrMagnitude>.5f) r.CarFacing=heading; }
                    else { r.Person=p; r.WalkTime+=used; if (heading.sqrMagnitude>.5f) r.Facing=heading; }
                    time-=used;
                    if (Vector3.Distance(p,step.Point)>.0001f) break;
                    r.Next++;
                    if (r.Next==r.Steps.Count)
                    {
                        r.Site=r.Target; r.SiteBay=r.Bay; r.Target=null; r.Mode=Motion.Inside;
                        r.CarFacing=ParkedHeading(r.Site);
                        if (r.Purpose==Errand.Walk) r.Purpose=Errand.Home;
                        r.Wait=(r.Purpose==Errand.Work ? 13 : r.Purpose==Errand.Shop ? 7 : 5)+r.Id%5;
                    }
                }
            }
        }

        public void Select(Resident resident) => Selected=resident;
        public Resident AtHome(BuildingLot lot) => lot!=null && households.TryGetValue(lot,out var r) ? r : null;
        public void NextResident()
        {
            if (people.Count!=0) Selected=people[(people.IndexOf(Selected)+1)%people.Count];
        }
    }
}
