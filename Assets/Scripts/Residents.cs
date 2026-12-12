using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum Errand { Home, Work, Shop, Walk, Park }
    internal enum Motion { Inside, Walking, Driving, Waiting, Riding, Cycling }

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
        public int Unit { get; internal set; }
        public readonly string Name;
        public readonly BuildingLot Home;
        public BuildingLot Work, Site, Target, CarSite;
        public TransitRide Ticket;
        public Errand Purpose;
        public Motion Mode;
        public Vector3 Car, Person, CarFacing, Facing;
        public int Bay, SiteBay, Next, Routine;
        public float Wait, WalkTime, MovingSpeed;
        public TripNote Current;
        public readonly List<TripNote> Trips=new(5);
        public readonly List<JourneyStep> Steps = new();
        public bool Traveling => Ticket!=null || Next < Steps.Count;
        public bool OnRoad => Next<Steps.Count && Mode==Motion.Driving && Steps[Next].Speed>=3;
        public Vector3 Location => Mode == Motion.Driving ? Car : Person;
        public string Address => Home.AddressLabel==null ? (Home.Use==BuildTool.Apartments ? $"Apartment {Unit+1} · Block {100+Id-Unit}" : $"House {100+Id}") : (Home.Use==BuildTool.Apartments?$"Apt {Unit+1}, ":"")+Home.AddressLabel;
        public bool CarInGarage => (CarSite!=null && UrbanDensity.Garage(CarSite.Use)) || (CarSite==null && UrbanDensity.Garage(Site.Use) && (!Traveling || Next==0)) ||
            (Target!=null && UrbanDensity.Garage(Target.Use) && Next==Steps.Count-1 && Mode==Motion.Walking);
        public string Occupation => Work?.Use switch
        {
            BuildTool.Office => "Office coordinator", BuildTool.OfficeTower => "Project engineer",
            BuildTool.Farm => "Farmer", BuildTool.Logging => "Logger", BuildTool.Mine => "Miner", BuildTool.OilField => "Pump operator",
            BuildTool.ShoppingCenter or BuildTool.Commercial => "Shop clerk", BuildTool.Industrial => "Factory technician", _ => "Seeking work"
        };
        public string Task
        {
            get
            {
                if (Ticket!=null)
                {
                    if (Ticket.Stage==RideStage.Waiting) return "Waiting for "+Ticket.ServiceName;
                    if (Ticket.Stage==RideStage.Riding) return "Riding "+Ticket.ServiceName;
                    return Ticket.Ferry!=null?"Walking to the ferry pier":Ticket.Train!=null?"Walking to the rail station":Ticket.Line.Metro?"Walking to the metro":"Walking to the bus stop";
                }
                if (Mode==Motion.Cycling) return "Cycling "+(Purpose==Errand.Home?"home":Purpose==Errand.Work?"to work":Purpose==Errand.Park?"to the park":"to shop");
                if (Purpose==Errand.Park && Ticket==null) return Traveling ? "Heading to "+(Target!=null?Recreation.Name(Target.Use):"the park") : Site.Use==BuildTool.Park?"Visiting the park":"Visiting "+Recreation.Name(Site.Use);
                if (Traveling && CarSite!=null && Target!=null && Purpose!=Errand.Walk) return "Walking to "+(Purpose==Errand.Home ? "home" : Purpose==Errand.Work ? "work" : "the shop");
                if (Purpose == Errand.Walk) return "Walking around the neighborhood";
                if (Traveling)
                {
                    string where = Purpose == Errand.Home ? "home" : Purpose == Errand.Work ? "work" : "the shop";
                    if (Mode == Motion.Driving) return Purpose==Errand.Home ? "Driving home" : "Driving to " + where;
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
            Current=default; CityBuses.Abandon(Ticket); Ticket=null; CarSite=Home;
            Site=Home; Target=null; Steps.Clear(); Next=Bay=SiteBay=0;
            Purpose=Errand.Home; Mode=Motion.Inside;
            Car=Residents.Parking(Home,0); Person=Residents.Door(Home);
            CarFacing=Residents.ParkedHeading(Home); Facing=Home.Back; Wait=3+Id%7;
        }
    }

    internal sealed partial class Residents
    {
        readonly List<Resident> people = new();
        readonly Dictionary<BuildingLot,Resident> households = new();
        readonly Dictionary<BuildingLot,int> sites = new();
        readonly List<BuildingLot> jobs = new(), parks=new();
        readonly Dictionary<BuildingLot,Road> streetsByHome = new();
        public IReadOnlyList<Resident> People => people;
        public Resident Selected { get; private set; }
        int serial, siteSerial;
        StreetRoutes routes;
        public PassengerRail Rail;
        public CityHarbor Harbor;
        public int BikeTrips { get; private set; }
        public CityBuses Buses { get; set; }
        public bool Night { get; set; }

        public static bool SideDrive(BuildingLot lot) => lot.Use==BuildTool.Residential && lot.HalfWidth>=1.32f;
        public static float DriveSide(BuildingLot lot) => Vector3.Dot(lot.StreetAddress-lot.Center,lot.Along)<0 ? -1 : 1;
        public static Vector3 ParkedHeading(BuildingLot lot) => SideDrive(lot) ? -lot.Back : lot.Along;
        public static int Bays(BuildingLot lot) => lot.Use==BuildTool.ShoppingCenter ? 3 : lot.Use==BuildTool.Apartments ? 4 : Offices.IsOffice(lot.Use) ? Offices.Seats(lot.Use) :
            lot.Use == BuildTool.Residential || lot.HalfWidth < 1.35f ? 1 : 2;
        public static Vector3 Parking(BuildingLot lot,int bay)
        {
            if (UrbanDensity.Garage(lot.Use)) return lot.ModelPoint(-lot.HalfWidth*.46f,-1.82f,.18f);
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
            ? (Offices.IsOffice(r.Work.Use) ? Offices.Name(r.Work.Use)+" " : UrbanDensity.IsRetail(r.Work.Use) ? (r.Work.Use==BuildTool.ShoppingCenter ? "Shopping center " : "Market ") : CityTrade.SiteName(r.Work.Use)+" ") + id : "No workplace yet";

        public void Refresh(LotZoning zoning, RoadNetwork roads, StreetRoutes graph, bool removedRoad)
        {
            routes=graph;
            var current = new HashSet<BuildingLot>(zoning.Marked);
            var occupancy=new Dictionary<BuildingLot,int>();
            for (int i=people.Count-1; i>=0; i--)
            {
                var r=people[i];
                if (!current.Contains(r.Home) || r.Unit>=UrbanDensity.Homes(r.Home.Use))
                { CityBuses.Abandon(r.Ticket); if (r.Unit==0) households.Remove(r.Home); people.RemoveAt(i); if (Selected==r) Selected=null; continue; }
                occupancy.TryGetValue(r.Home,out int count); occupancy[r.Home]=count+1;
                if (!current.Contains(r.Site) || (r.Target!=null && !current.Contains(r.Target)) ||
                    (removedRoad && (r.Traveling || (r.Site!=r.Home && !CanCommute(r.Home,r.Site)))))
                    r.ResetHome();
            }
            jobs.Clear(); parks.Clear(); streetsByHome.Clear();
            foreach (var lot in zoning.Marked)
            {
                if (!lot.Completed) continue;
                if (Recreation.Park(lot.Use)) parks.Add(lot);
                if (UrbanDensity.IsRetail(lot.Use) || CityTrade.IsIndustry(lot.Use) || Offices.IsOffice(lot.Use))
                {
                    jobs.Add(lot);
                    if (!sites.ContainsKey(lot)) sites.Add(lot,++siteSerial);
                }
                if (!UrbanDensity.IsHome(lot.Use)) continue;
                occupancy.TryGetValue(lot,out int housed);
                for (int unit=housed;unit<UrbanDensity.Homes(lot.Use);unit++)
                {
                    var r=new Resident(++serial,lot) { Unit=unit };
                    people.Add(r);
                    if (unit==0) households.Add(lot,r);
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
                if (!sites.ContainsKey(r.Work) || !CanCommute(r.Home,r.Work)) r.Work=null;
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
                    int capacity=UrbanDensity.IsRetail(job.Use) ? UrbanDensity.Shops(job.Use) : Bays(job);
                    if (job.Employees>=capacity) continue;
                    float distance=(r.Home.Center-job.Center).sqrMagnitude;
                    if (distance>=best || !CanCommute(r.Home,job)) continue;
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
                    if ((r.CarSite==null && r.Target==site && r.Bay==i) || (r.CarSite==site && r.SiteBay==i) ||
                        (r.CarSite==null && r.Site==site && r.SiteBay==i && r.Next==0)) { used=true; break; }
                if (!used) return i;
            }
            return -1;
        }

        bool CanCommute(BuildingLot a,BuildingLot b)=>routes.RoundTrip(a,b) || routes.Walkable(a,b) || CycleRoute(a,b)!=null || (FindTransit(a,b,false)!=null && FindTransit(b,a,false)!=null);

        TransitRide FindTransit(BuildingLot from,BuildingLot to,bool reserve)
        {
            var bus=Buses?.FindRide(from,to,routes,false);
            var train=Rail?.Find(from,to,routes);
            bool chooseRail=train!=null && (bus==null || CityBuses.WalkLength(train.Approach)+CityBuses.WalkLength(train.Exit)
                +(train.Free?0:Rail.TicketPrice) <= CityBuses.WalkLength(bus.Approach)+CityBuses.WalkLength(bus.Exit)+(bus.Free?0:Buses.TicketPrice)+5f);
            var ride=chooseRail?train:bus;
            var ferry=Harbor?.Find(from,to,routes);
            if (ferry!=null && (ride==null || CityBuses.WalkLength(ferry.Approach)+CityBuses.WalkLength(ferry.Exit)+(ferry.Free?0:CityHarbor.Fare)
                <=CityBuses.WalkLength(ride.Approach)+CityBuses.WalkLength(ride.Exit)+(ride.Free?0:chooseRail?Rail.TicketPrice:Buses.TicketPrice))) ride=ferry;
            if (reserve && ride!=null)
            {
                if (ride.Ferry!=null) Harbor.Register(ride); else if (chooseRail) Rail.Register(ride); else ride.Line.Tickets.Add(ride);
            }
            return ride;
        }
        List<Vector3> CycleRoute(BuildingLot from,BuildingLot to)
        {
            if ((from.Center-to.Center).sqrMagnitude<64) return null;
            return routes.Feet.Path(from.StreetAddress,to.StreetAddress,false,125,true);
        }
        bool Drive(Resident r,BuildingLot to,Errand purpose)
        {
            if (to==null) return false;
            if (r.CarSite==r.Home)
            {
                var bike=CycleRoute(r.Site,to);
                // Some residents will trade a long ride for a train or bus.
                if (bike!=null && (r.Id%3==0 || CityBuses.WalkLength(bike)<24 || FindTransit(r.Site,to,false)==null))
                {
                    r.Target=to; r.Purpose=purpose; r.Next=0; r.Steps.Clear();
                    r.Mode=Motion.Cycling;
                    foreach (var p in bike) r.Steps.Add(new JourneyStep(p+Vector3.up*.05f,Motion.Cycling,5.1f));
                    r.Steps.Add(new JourneyStep(Door(to),Motion.Cycling,2.2f));
                    return true;
                }
                bool park=purpose==Errand.Park || Recreation.Park(r.Site.Use);
                var foot=routes.Feet.Path(r.Site.StreetAddress,to.StreetAddress,!park,65);
                if (foot!=null) { r.Target=to; r.Purpose=purpose; StartStreetWalk(r,foot,to); return true; }

            }
            if ((Buses!=null || Rail!=null || Harbor!=null) && r.CarSite==r.Home)
            {
                var ride=FindTransit(r.Site,to,true);
                if (ride!=null)
                {
                    r.Ticket=ride; r.Target=to; r.Purpose=purpose; r.Bay=0;
                    StartStreetWalk(r,ride.Approach,null);
                    return true;
                }
                if (r.Site!=r.CarSite)
                {
                    var foot=routes.Feet.Path(r.Site.StreetAddress,to.StreetAddress);
                    if (foot==null) return false;
                    r.Target=to; r.Purpose=purpose;
                    StartStreetWalk(r,foot,to);
                    return true;
                }
            }
            if (purpose==Errand.Park || !routes.RoundTrip(r.Site,to)) return false;
            int bay = to==r.Home ? 0 : FreeBay(to);
            if (bay<0) return false;
            var centers=routes.LocalPath(r.Site,to);
            r.CarSite=null;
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

        static void StartStreetWalk(Resident r,List<Vector3> centers,BuildingLot destination)
        {
            r.Steps.Clear(); r.Next=0; r.Mode=Motion.Walking;
            foreach (var p in centers) r.Steps.Add(new JourneyStep(p+Vector3.up*.05f,Motion.Walking,1.65f));
            if (destination!=null) r.Steps.Add(new JourneyStep(Door(destination),Motion.Walking,1.55f));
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
            if (Events?.Interested(r.Id)==true && Recreation.Park(Events.Venue.Use) && Drive(r,Events.Venue,Errand.Park)) return;
            if (Night) { r.Wait=4+r.Id%7; return; }
            int choice=r.Routine++%3;
            if (choice==0 && Drive(r,r.Work,Errand.Work)) return;
            if (choice!=2)
                for (int i=0; i<jobs.Count; i++)
                {
                    var shop=jobs[(i+r.Id)%jobs.Count];
                    if (UrbanDensity.IsRetail(shop.Use) && !shop.FreightIdle && Drive(r,shop,Errand.Shop)) return;
                }
            if (choice==2)
                for (int i=0;i<parks.Count;i++) if (Drive(r,parks[(r.Id+r.Routine+i)%parks.Count],Errand.Park)) return;
            Walk(r);
        }

        public CityEvents Events;
        public void Step(float seconds, LaneTraffic lanes=null)
        {
            foreach (var r in people)
            {
                float time=seconds;
                while (time>0)
                {
                    if (r.Traveling && r.Current.mode==null) r.Current.Start(r);
                    if (r.Ticket!=null)
                    {
                        var ride=r.Ticket;
                        if (ride.Stage==RideStage.Cancelled) { r.ResetHome(); break; }
                        if (ride.Stage==RideStage.Waiting) { r.Mode=Motion.Waiting; r.Current.Wait(time); break; }
                        if (ride.Stage==RideStage.Riding) { r.Mode=Motion.Riding; r.Person=ride.Position; r.Current.seconds+=time; break; }
                        if (ride.Stage==RideStage.Exit)
                        {
                            r.Person=ride.Arrival+Vector3.up*.18f;
                            StartStreetWalk(r,ride.Exit,r.Target);
                            r.Ticket=null;
                        }
                    }
                    if (!r.Traveling)
                    {
                        float wait=Mathf.Min(time,r.Wait);
                        time-=wait; r.Wait-=wait;
                        if (time<=0) break;
                        Depart(r);
                        if (!r.Traveling) continue;
                        r.Current.Start(r);
                    }
                    var step=r.Steps[r.Next];
                    r.Mode=step.Mode;
                    bool drives=step.Mode==Motion.Driving;
                    Vector3 current=drives ? r.Car : r.Person;
                    Vector3 delta=step.Point-current;
                    float distance=delta.magnitude;
                    Vector3 heading=distance>.0001f ? delta/distance : Vector3.zero;
                    float speed=step.Speed;
                    if (lanes!=null && distance>.001f)
                    {
                        if (r.OnRoad) speed=lanes.Limit(current,heading,speed);
                        speed=Mathf.Min(speed,lanes.CrossingStep(current,heading,speed*time,drives)/time);
                    }
                    if (drives && heading.sqrMagnitude>.5f) r.CarFacing=heading;
                    r.MovingSpeed=speed;
                    if (speed<=.001f) { r.Current.Wait(time); break; }
                    float used=Mathf.Min(time,distance/speed);
                    Vector3 p=distance<=speed*time ? step.Point : current+heading*(used*speed);
                    if (drives) r.Car=r.Person=p;
                    else { r.Person=p; r.WalkTime+=used; if (heading.sqrMagnitude>.5f) r.Facing=heading; }
                    time-=used; r.Current.seconds+=used;
                    if (Vector3.Distance(p,step.Point)>.0001f) break;
                    r.Next++;
                    if (r.Next==r.Steps.Count)
                    {
                        if (r.Ticket!=null)
                        {
                            r.Ticket.Stage=RideStage.Waiting; r.Mode=Motion.Waiting; r.Current.Wait(time); break;
                        }
                        if (r.Mode==Motion.Cycling) BikeTrips++;
                        r.Site=r.Target;
                        r.Current.arrival=r.Site.AddressLabel??PropertyRegister.Name(r.Site.Use);
                        if (r.Trips.Count==5) r.Trips.RemoveAt(4);
                        r.Trips.Insert(0,r.Current);
                        r.Current=default;
                        if (r.Purpose==Errand.Park && Recreation.Park(r.Site.Use)) { r.Site.LocalVisits++; r.Home.LeisureMonths=2; Events?.Admit(r.Site,1,r.Id); }
                        if (r.CarSite==null) r.CarSite=r.Site;
                        r.SiteBay=r.Bay; r.Target=null; r.Mode=Motion.Inside;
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
