using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class CityTraffic
    {
        sealed class Vehicle
        {
            public MapMesh Model;
            public Transform Body;
            public List<Vector3> Path;
            public readonly List<float> Limits = new();
            public int Next;
            public bool Local, North, Outer;
            public Vector3 Position, Heading;
            public float Speed,VisitWait;
            public BuildingLot Attraction;
            public int VisitIndex,Party;
        }

        internal const int VehiclesPerHighwayLane=15, VisitingCars=7, HighwayLanes=4;
        readonly StreetRoutes streets=new();
        readonly CityRail rail;
        public StreetRoutes Streets => streets;
        readonly List<Vehicle> vehicles=new();
        int serial;
        static readonly int[] Paint={0xe6c58b,0x739aaf,0xf0e7d4,0xb76852,0x708c80,0x8794a3};

        public CityTraffic(Transform root, Material material, RoadNetwork roads, LotZoning zoning,CityTourism tourism=null)
        {
            Tourism=tourism;
            rail=zoning.Rail; lanes.Crossings=rail.Crossings; rail.Crossings.Rebuild(roads,rail);
            streets.Rebuild(roads,zoning);
            for(int lane=0;lane<HighwayLanes;lane++)
            for(int i=0;i<VehiclesPerHighwayLane;i++)
            {
                var car=Create(root,material,vehicles.Count);
                car.North=lane<2; car.Outer=lane%2==0;
                Through(car);
                car.Position=Vector3.Lerp(car.Path[0],car.Path[1],(i+.16f+lane*.18f)/VehiclesPerHighwayLane);
                Pose(car); vehicles.Add(car);
            }
            for(int i=0;i<VisitingCars;i++)
            {
                var car=Create(root,material,i+1);
                car.Local=true; car.North=i%2==0; car.Outer=true;
                CityTrip(car);
                // Seed arriving vehicles across the approach on the first frame.
                car.Position=Interstate.Lane(car.North,(car.North?-1:1)*(34+i*48));
                Pose(car); vehicles.Add(car);
            }
        }

        static Vehicle Create(Transform root,Material mat,int style)
        {
            var holder=new GameObject(style%6==0 ? "Delivery van" : "Car").transform;
            holder.SetParent(root,false);
            var mesh=new MapMesh(holder,"Body",mat);
            bool van=style%6==0;
            float length=van ? 1.38f : 1.02f;
            Color paint=Tint(Paint[style%Paint.Length]);
            Box(mesh,.46f,-length,length,.09f,.52f,paint);
            Box(mesh,.39f,van ? -length+.10f : -.63f,.45f,.52f,van ? 1.0f : .78f,van ? paint : Tint(0x62767a));
            Box(mesh,.32f,-.39f,.22f,.78f,.80f,paint);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 light=new(side*.31f,.45f,length+.007f);
                mesh.Quad(light,light+Vector3.right*.12f,light+Vector3.right*.12f+Vector3.up*.09f,light+Vector3.up*.09f,Tint(0xffefba));
            }
            mesh.Apply();
            return new Vehicle{Model=mesh,Body=holder};
        }

        static void Box(MapMesh m,float x,float front,float back,float y,float h,Color c)
        {
            Vector3 a=new(-x,h,front), b=new(x,h,front), d=new(-x,h,back), e=new(x,h,back);
            Vector3 drop=Vector3.down*(h-y);
            m.Quad(a,b,e,d,c); m.Quad(a,b,b+drop,a+drop,c*.86f); m.Quad(b,e,e+drop,b+drop,c*.78f);
            m.Quad(e,d,d+drop,e+drop,c*.89f); m.Quad(d,a,a+drop,d+drop,c*.82f);
        }

        static void Through(Vehicle car)
        {
            int sign=car.North?1:-1;
            car.Limits.Clear();
            car.Path=new(){Interstate.Lane(car.North,-sign*Interstate.Extent,car.Outer),Interstate.Lane(car.North,sign*Interstate.Extent,car.Outer)};
            car.Next=1; car.Position=car.Path[0]; car.Speed=14;
        }

        void CityTrip(Vehicle car)
        {
            var arrival = new List<Vector3>();
            var departure = new List<Vector3>();
            int trip = serial++;
            car.VisitWait=0; car.VisitIndex=-1;
            bool advertised=Events?.Promote(trip)==true;
            car.Attraction=Tourism!=null && (advertised || trip%3==0) ? streets.TouristTrip(trip/3,arrival,departure,advertised?Events.Venue:null) : null;
            if (car.Attraction==null && !streets.Trip(trip, arrival, departure)) { Through(car); return; }
            var route = new List<Vector3>();
            car.Limits.Clear();
            void Add(Vector3 point, float speed)
            {
                route.Add(point);
                car.Limits.Add(speed);
            }


            int sign = car.North ? 1 : -1;
            Add(Interstate.Lane(car.North, -sign * Interstate.Extent), 14);
            var approach = Interstate.Ramp(car.North, true);
            for (int i = 0; i < approach.Length; i++) Add(approach[i], i == 0 ? 14 : 5.4f);
            var arterial = Interstate.Arterial(!car.North);
            var centers = new List<Vector3>(arterial);
            centers.AddRange(arrival.GetRange(1, arrival.Count - 1));
            streets.AddLanes(centers,trip,Add);
            if (car.Attraction!=null)
            {
                car.VisitIndex=route.Count; car.Party=1+trip/3%4;
                Add(car.Attraction.VisitorParking,2.2f);
            }
            System.Array.Reverse(arterial);
            for (int i = 1; i < arterial.Length; i++) departure.Add(arterial[i]);
            streets.AddLanes(departure,trip,Add);
            var exit = Interstate.Ramp(car.North, false);
            for (int i = exit.Length - 1; i >= 0; i--) Add(exit[i], 5.4f);
            Add(Interstate.Lane(car.North, sign * Interstate.Extent), 14);
            car.Path = route; car.Next = 1; car.Position = route[0]; car.Speed = 14;
        }

        public void NetworkChanged(RoadNetwork roads,LotZoning zoning,bool removed=false)
        {
            rail.Crossings.Rebuild(roads,rail);
            streets.Rebuild(roads,zoning);
            foreach(var car in vehicles)
            {
                if(!car.Local) continue;
                if(car.Next == 1)
                {
                    Vector3 position = car.Position;
                    float speed = car.Speed;
                    CityTrip(car);
                    car.Position = position;
                    car.Speed = speed;
                }
                else if(removed) CityTrip(car);
                Pose(car);
            }
        }

        public CityTourism Tourism {get;set;}
        public CityEvents Events;
        public MunicipalFleet Services;
        public CityBuses Buses { get; set; }
        public CityHarbor Harbor;
        public CityAviation Aviation;
        readonly LaneTraffic lanes = new();
        public int WeatherSpeed { set=>lanes.WeatherSpeed=value; }
        public CitySignals Signals { set=>lanes.Signals=value; }

        public void Step(float dt, Residents residents)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / .1f));
            for (int i=0; i<steps; i++)
            {
                if (lanes.Signals!=null) lanes.Signals.Time+=dt/steps;
                lanes.Clear();
                foreach (var car in vehicles) if (car.VisitWait<=0) lanes.Add(car.Position,car.Heading,car.Speed);
                foreach (var person in residents.People)
                {
                    if (person.Mode==Motion.Driving && person.Traveling) lanes.Add(person.Car,person.CarFacing,person.MovingSpeed);
                    else if ((person.Mode==Motion.Walking || person.Mode==Motion.Cycling) && person.Traveling) lanes.AddWalker(person.Person);
                }
                foreach (var platform in rail.Region.AllPlatforms)
                    if (platform.tour!=null) lanes.AddWalker(platform.tour.Position);
                Services?.AddTraffic(lanes);
                Buses?.AddTraffic(lanes);
                if (Harbor?.Data.tour!=null) lanes.AddWalker(Harbor.Data.tour.Position);
                if (Aviation!=null)
                    foreach (var field in Aviation.Data.fields)
                        if (field.tour!=null) lanes.AddWalker(field.tour.Position);
                rail.Crossings.Update(rail,lanes,dt/steps);
                rail.Advance(dt/steps,true);
                MoveVehicles(dt/steps);
                Harbor?.Advance(dt/steps);
                Buses?.Step(dt/steps,lanes);
                Services?.Step(dt/steps,lanes);
                residents.Step(dt/steps,lanes);
            }
        }

        public void Sample(TrafficSurvey sample,RoadNetwork roads,Residents residents)
        {
            sample.Begin(roads.Segments.Count);
            foreach (var car in vehicles)
                if (car.Local && car.VisitWait<=0 && car.Limits.Count>0) sample.Record(roads,car.Position,car.Speed,car.Limits[car.Next]);
            foreach (var r in residents.People)
                if (r.OnRoad) sample.Record(roads,r.Car,r.MovingSpeed,r.Steps[r.Next].Speed);
            if (Buses!=null)
                foreach (var line in Buses.Lines)
                    if (line.Active && !line.Metro && line.Dwell<=0) sample.Record(roads,line.Position,line.Speed,line.Legs[line.Stop][line.Next].Speed);
            if (Services!=null)
                foreach (var u in Services.Units)
                    if (u.Phase!=CrewPhase.Working) sample.Record(roads,u.Position,u.Speed,u.Path[u.Next].Speed);
            sample.Finish();
        }

        void MoveVehicles(float dt)
        {
            foreach(var car in vehicles)
            {
                if (car.VisitWait>0) { car.VisitWait=Mathf.Max(0,car.VisitWait-dt); continue; }
                float speed=car.Limits.Count > 0 ? car.Limits[car.Next] : 14f;
                speed=lanes.Limit(car.Position,car.Heading,speed);
                car.Speed=Mathf.MoveTowards(car.Speed,speed,dt*(speed<car.Speed ? 30 : 5));
                float remaining=car.Speed*dt;
                while(remaining>0)
                {
                    Vector3 offset=car.Path[car.Next]-car.Position;
                    float distance=offset.magnitude;
                    if (distance>.0001f)
                    {
                        float allowed=lanes.CrossingStep(car.Position,offset/distance,remaining);
                        if (allowed<remaining) { remaining=allowed; car.Speed=Mathf.Min(car.Speed,allowed/dt); }
                    }
                    if(distance>remaining) { car.Position+=offset*(remaining/distance); break; }
                    remaining-=distance; car.Position=car.Path[car.Next++];
                    if (car.Attraction!=null && car.Next-1==car.VisitIndex)
                    {
                        Tourism.Visit(car.Attraction,car.Party); Events?.Admit(car.Attraction,car.Party); car.Attraction=null;
                        car.VisitWait=3; car.Speed=0; break;
                    }
                    if(car.Next<car.Path.Count) continue;
                    if(car.Local) CityTrip(car); else Through(car);
                    break;
                }
                Pose(car);
            }
        }

        static void Pose(Vehicle car)
        {
            Vector3 next=car.Path[car.Next]-car.Position;
            if(next.sqrMagnitude>.00001f) car.Heading=next.normalized;
            car.Body.SetPositionAndRotation(car.Position,Quaternion.LookRotation(car.Heading,Vector3.up));
        }

        public void Dispose() { foreach(var car in vehicles) car.Model.Dispose(); }
    }
}
