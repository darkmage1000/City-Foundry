using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class CityTraffic
    {
        sealed class Vehicle
        {
            public MapMesh Model;
            public Transform Body;
            public List<Vector3> Path;
            public int Next;
            public bool Local, North, Outer;
            public Vector3 Position, Heading;
            public float Speed;
        }

        readonly StreetRoutes streets=new();
        readonly List<Vehicle> vehicles=new();
        int serial;
        static readonly int[] Paint={0xe6c58b,0x739aaf,0xf0e7d4,0xb76852,0x708c80,0x8794a3};

        public CityTraffic(Transform root, Material material, RoadNetwork roads, LotZoning zoning)
        {
            streets.Rebuild(roads,zoning);
            for(int lane=0;lane<4;lane++)
            for(int i=0;i<15;i++)
            {
                var car=Create(root,material,vehicles.Count);
                car.North=lane<2; car.Outer=lane%2==0;
                Through(car);
                car.Position=Vector3.Lerp(car.Path[0],car.Path[1],(i+.16f+lane*.18f)/15f);
                Pose(car); vehicles.Add(car);
            }
            for(int i=0;i<7;i++)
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
            car.Path=new(){Interstate.Lane(car.North,-sign*Interstate.Extent,car.Outer),Interstate.Lane(car.North,sign*Interstate.Extent,car.Outer)};
            car.Next=1; car.Position=car.Path[0]; car.Speed=14;
        }

        // Offset the two directions onto opposite sides of the arterial and city streets.
        static void AddLane(List<Vector3> route,List<Vector3> centers)
        {
            for(int i=0;i<centers.Count;i++)
            {
                Vector3 tangent=(centers[Mathf.Min(i+1,centers.Count-1)]-centers[Mathf.Max(0,i-1)]).normalized;
                route.Add(centers[i]+Vector3.Cross(Vector3.up,tangent).normalized*.72f);
            }
        }

        void CityTrip(Vehicle car)
        {
            List<Vector3> city=streets.Trip(serial++);
            if(city.Count<2) { Through(car); return; }
            int sign=car.North?1:-1;
            List<Vector3> route=new(){Interstate.Lane(car.North,-sign*Interstate.Extent)};
            route.AddRange(Interstate.Ramp(car.North,true));
            var centers=new List<Vector3>(Interstate.Arterial(!car.North));
            centers.AddRange(city.GetRange(1,city.Count-1));
            AddLane(route,centers);
            Vector3 end=centers[^1], direction=(end-centers[^2]).normalized;
            route.Add(end+direction*.72f);
            centers.Reverse(); AddLane(route,centers);
            var exit=Interstate.Ramp(car.North,false); System.Array.Reverse(exit); route.AddRange(exit);
            route.Add(Interstate.Lane(car.North,sign*Interstate.Extent));
            car.Path=route; car.Next=1; car.Position=route[0]; car.Speed=14;
        }

        public void NetworkChanged(RoadNetwork roads,LotZoning zoning,bool removed=false)
        {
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

        public void Step(float dt)
        {
            dt=Mathf.Min(dt,.1f);
            foreach(var car in vehicles)
            {
                float speed=car.Local && car.Next>1 && car.Next<car.Path.Count-1 ? 5.4f : 14f;
                foreach(var lead in vehicles)
                {
                    if(lead==car) continue;
                    Vector3 delta=lead.Position-car.Position;
                    if(delta.sqrMagnitude>20 || Vector3.Dot(car.Heading,lead.Heading)<.7f) continue;
                    float forward=Vector3.Dot(delta,car.Heading);
                    if(forward<=.01f || (delta-car.Heading*forward).sqrMagnitude>.52f) continue;
                    speed=Mathf.Min(speed,Mathf.Max(0,forward-2.65f)*3);
                }
                car.Speed=Mathf.MoveTowards(car.Speed,speed,dt*(speed<car.Speed ? 30 : 5));
                float remaining=car.Speed*dt;
                while(remaining>0)
                {
                    Vector3 offset=car.Path[car.Next]-car.Position;
                    float distance=offset.magnitude;
                    if(distance>remaining) { car.Position+=offset*(remaining/distance); break; }
                    remaining-=distance; car.Position=car.Path[car.Next++];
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
