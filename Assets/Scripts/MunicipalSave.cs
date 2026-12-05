using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class MunicipalFleet
    {
        [Serializable] internal sealed class Snapshot
        {
            public int serial,resolved,arrivals,late,deliveries,bins,exercises;
            public float response,dispatchIn;
            public int[] emptying;
            public Mission[] missions;
        }
        [Serializable] internal sealed class Mission
        {
            public int id,home,from,to,next,capacity,load;
            public CrewPhase phase;
            public bool exercise;
            public Incident call;
            public Vector3 position,heading;
            public float speed,work,age;
        }
        internal Snapshot Save(Dictionary<BuildingLot,int> ids)
        {
            return new Snapshot { serial=serial,exercises=Exercises,resolved=Resolved,arrivals=Arrivals,late=LateArrivals,response=ResponseTotal,
                deliveries=LoadsDelivered,bins=BinsDelivered,dispatchIn=dispatchIn,
                emptying=emptying.Where(ids.ContainsKey).Select(l=>ids[l]).ToArray(),
                missions=units.Select(u=>new Mission {id=u.Id,home=ids[u.Home],from=ids[u.From],to=ids[u.To],
                    phase=u.Phase,exercise=u.Exercise,call=u.Call,next=u.Next,capacity=u.Capacity,load=u.Load,position=u.Position,
                    heading=u.Heading,speed=u.Speed,work=u.WorkLeft,age=u.Age}).ToArray() };
        }
        internal void Restore(Snapshot s,StreetRoutes graph,IReadOnlyList<BuildingLot> sites)
        {
            Bind(graph,sites);
            if (s==null) return;
            serial=s.serial; Exercises=s.exercises; Resolved=s.resolved; Arrivals=s.arrivals; LateArrivals=s.late; ResponseTotal=s.response;
            LoadsDelivered=s.deliveries; BinsDelivered=s.bins; dispatchIn=s.dispatchIn;
            foreach (int i in s.emptying??Array.Empty<int>())
                if (i>=0 && i<sites.Count && sites[i].Use==BuildTool.Landfill) emptying.Add(sites[i]);
            if (s.missions==null) return;
            var ids=new HashSet<int>();
            foreach (var m in s.missions)
            {
                bool Valid(int i)=>i>=0 && i<sites.Count;
                if (!Valid(m.home) || !Valid(m.from) || !Valid(m.to) || !ids.Add(m.id) || m.id<=0 || m.id>serial ||
                    m.load<0 || m.load>m.capacity || (uint)m.phase>(uint)CrewPhase.Returning)
                    throw new ArgumentException("Invalid municipal dispatch");
                var u=new Unit { Id=m.id,Home=sites[m.home],Capacity=m.capacity,Load=m.load,Call=m.call,Phase=m.phase,Exercise=m.exercise,
                    Heading=m.heading,Speed=m.speed,WorkLeft=m.work,Age=m.age };
                if ((!u.Waste && !CitySafety.IsStation(u.Home.Use)) || !Plan(u,sites[m.from],sites[m.to]))
                    throw new ArgumentException("Invalid municipal route");
                if (m.next<0 || (m.phase!=CrewPhase.Working && m.next>=u.Path.Count))
                    throw new ArgumentException("Invalid municipal route progress");
                u.Position=m.position; u.Next=m.next;
                if (!u.Waste && !u.Exercise && u.Phase!=CrewPhase.Returning && u.To.Incident==u.Call) u.To.Responder=u.Home;
                units.Add(u);
            }
        }
    }
}
