using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class CityTraffic
    {
        [Serializable] internal sealed class Fleet
        {
            public int serial;
            public State[] cars;
            public void Validate(int lotCount)
            {
                if (cars==null || cars.Length!=HighwayLanes*VehiclesPerHighwayLane+VisitingCars) throw new ArgumentException("Invalid highway fleet");
                foreach (var c in cars)
                {
                    if (c.path==null || c.next<0 || c.next>=c.path.Length || c.limits==null ||
                        (c.limits.Length>0 && c.limits.Length!=c.path.Length) || c.attraction>=lotCount)
                        throw new ArgumentException("Invalid vehicle journey");
                }
            }
        }
        [Serializable] internal sealed class State
        {
            public Vector3 position,heading;
            public Vector3[] path;
            public float[] limits;
            public int next,attraction,visit,party;
            public float speed,wait;
            public bool local,north,outer;
        }
        internal Fleet Save(Dictionary<BuildingLot,int> ids)=>new() {
            serial=serial,cars=vehicles.Select(v=>new State {
                position=v.Position,heading=v.Heading,path=v.Path.ToArray(),limits=v.Limits.ToArray(),next=v.Next,
                attraction=v.Attraction!=null && ids.TryGetValue(v.Attraction,out int index)?index:-1,
                visit=v.VisitIndex,party=v.Party,speed=v.Speed,wait=v.VisitWait,local=v.Local,north=v.North,outer=v.Outer }).ToArray()
        };
        internal void Restore(Fleet saved,IReadOnlyList<BuildingLot> lots)
        {
            serial=saved.serial;
            for (int i=0;i<vehicles.Count;i++)
            {
                var s=saved.cars[i]; var v=vehicles[i];
                v.Position=s.position; v.Heading=s.heading; v.Path=s.path.ToList(); v.Limits.Clear(); v.Limits.AddRange(s.limits);
                v.Next=s.next; v.Attraction=s.attraction<0 ? null : lots[s.attraction]; v.VisitIndex=s.visit; v.Party=s.party;
                v.Speed=s.speed; v.VisitWait=s.wait; v.Local=s.local; v.North=s.north; v.Outer=s.outer;
                Pose(v);
            }
        }
    }
}
