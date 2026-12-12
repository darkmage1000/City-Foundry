using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class CityBuses
    {
        internal void Save(CitySave data)
        {
            data.busSerial=serial; data.boardings=Boardings;
            data.routes=lines.Select(l=>new CitySave.Line {
                name=l.Name,color=l.Color,stop=l.Stop,next=l.Next,boardings=l.Boardings,trips=l.Trips,
                enabled=l.Enabled,metro=l.Metro,stops=l.Stops.ToArray(),position=l.Position,heading=l.Heading,dwell=l.Dwell,speed=l.Speed }).ToArray();
        }
        internal void Restore(CitySave data,RoadNetwork roads,LotZoning zoning,StreetRoutes streets)
        {
            serial=data.busSerial; Boardings=data.boardings;
            foreach (var saved in data.routes)
            {
                if (saved.stops.Length<2 || saved.stops.Length>MaxStops) throw new ArgumentException("Invalid bus stops");
                var line=new Line {Name=saved.name,Metro=saved.metro,Color=saved.color,Enabled=saved.enabled,Boardings=saved.boardings,Trips=saved.trips};
                line.Stops.AddRange(saved.stops); lines.Add(line);
            }
            PrepareGraph(streets); streets.Rebuild(roads,zoning); Rebuild(roads,streets);
            for (int i=0;i<lines.Count;i++)
            {
                var l=lines[i]; var saved=data.routes[i];
                if (!l.Connected) continue;
                if (saved.stop<0 || saved.stop>=l.Stops.Count) throw new ArgumentException("Invalid bus position");
                l.Stop=saved.stop; l.Next=Mathf.Clamp(saved.next,0,l.Legs[l.Stop].Count-1);
                l.Position=saved.position; l.Heading=saved.heading; l.Dwell=saved.dwell; l.Speed=saved.speed;
            }
        }
    }
    internal sealed partial class Residents
    {
        internal void Save(CitySave data,Dictionary<BuildingLot,int> ids,CityBuses buses,CityRail rail)
        {
            data.bikeTrips=BikeTrips; data.personSerial=serial; data.workSerial=siteSerial;
            data.workplaces=sites.Select(p=>new CitySave.Workplace {lot=ids[p.Key],id=p.Value}).ToArray();
            int Lot(BuildingLot lot)=>lot!=null && ids.TryGetValue(lot,out int id) ? id : -1;
            var trainIds=rail.Trains.ToList();
            var lineIds=buses.Lines.Select((line,i)=>(line,i)).ToDictionary(p=>p.line,p=>p.i);
            data.citizens=new CitySave.Citizen[people.Count];
            for (int i=0;i<people.Count;i++)
            {
                var p=people[i];
                var c=data.citizens[i]=new CitySave.Citizen {
                    journey=p.Current,trips=p.Trips.ToArray(),
                    id=p.Id,unit=p.Unit,home=Lot(p.Home),work=Lot(p.Work),site=Lot(p.Site),target=Lot(p.Target),carSite=Lot(p.CarSite),
                    bay=p.Bay,siteBay=p.SiteBay,next=p.Next,routine=p.Routine,purpose=p.Purpose,mode=p.Mode,
                    car=p.Car,person=p.Person,carFacing=p.CarFacing,facing=p.Facing,wait=p.Wait,walkTime=p.WalkTime,
                    speed=p.MovingSpeed,steps=p.Steps.Select(s=>new CitySave.Step(s)).ToArray(),hasTicket=p.Ticket!=null };
                if (!c.hasTicket) continue;
                var t=p.Ticket;
                c.ticket=new CitySave.Ticket {ferry=t.Ferry!=null,railway=t.Train!=null,train=t.Train==null?-1:trainIds.IndexOf(t.Train),board=t.Board,alight=t.Alight,
                    line=t.Line!=null && lineIds.TryGetValue(t.Line,out int line)?line:-1,from=t.From,to=t.To,free=t.Free,
                    stage=t.Stage,approach=t.Approach.ToArray(),exit=t.Exit.ToArray()};
            }
        }
        internal void Restore(CitySave data,LotZoning zoning,RoadNetwork roads,StreetRoutes graph,CityBuses buses)
        {
            BikeTrips=data.bikeTrips; serial=data.personSerial; siteSerial=data.workSerial;
            BuildingLot Lot(int id)=>id<0 ? null : zoning.Marked[id];
            foreach (var site in data.workplaces) sites.Add(Lot(site.lot),site.id);
            foreach (var c in data.citizens)
            {
                var home=Lot(c.home);
                if (home==null || !UrbanDensity.IsHome(home.Use) || c.next<0 || c.next>c.steps.Length)
                    throw new ArgumentException("Invalid resident");
                var p=new Resident(c.id,home) {
                    Unit=c.unit,Work=Lot(c.work),Site=Lot(c.site),Target=Lot(c.target),CarSite=Lot(c.carSite),Bay=c.bay,
                    SiteBay=c.siteBay,Next=c.next,Routine=c.routine,Purpose=c.purpose,Mode=c.mode,Car=c.car,Person=c.person,
                    CarFacing=c.carFacing,Facing=c.facing,Wait=c.wait,WalkTime=c.walkTime,MovingSpeed=c.speed };
                p.Current=c.journey;
                if (c.trips!=null) p.Trips.AddRange(c.trips.Take(5));
                foreach (var step in c.steps) p.Steps.Add(new JourneyStep(step.point,step.mode,step.speed));
                if (c.hasTicket)
                {
                    var t=c.ticket;
                    var line=t.line<0 ? null : buses.Lines[t.line];
                    if (t.ferry)
                    {
                        if (!Harbor.Serves(t.board) || !Harbor.Serves(t.alight) || t.stage==RideStage.Cancelled) p.ResetHome();
                        else
                        {
                            p.Ticket=new TransitRide {Ferry=Harbor,Board=t.board,Alight=t.alight,Free=t.free,Stage=t.stage,Approach=t.approach.ToList(),Exit=t.exit.ToList()};
                            if (t.stage!=RideStage.Exit) Harbor.Register(p.Ticket);
                        }
                    }
                    else if (t.railway)
                    {
                        if ((uint)t.train>=zoning.Rail.Trains.Count || t.stage==RideStage.Cancelled) p.ResetHome();
                        else
                        {
                            var train=zoning.Rail.Trains[t.train];
                            if (!train.Serves(t.board) || !train.Serves(t.alight)) throw new ArgumentException("Invalid rail ticket");
                            p.Ticket=new TransitRide {Train=train,Rail=Rail,Board=t.board,Alight=t.alight,Free=t.free,Stage=t.stage,Approach=t.approach.ToList(),Exit=t.exit.ToList()};
                            if (t.stage!=RideStage.Exit) Rail.Register(p.Ticket);
                        }
                    }
                    else if (line==null || !line.Active || t.stage==RideStage.Cancelled) p.ResetHome();
                    else
                    {
                        p.Ticket=new TransitRide {Line=line,From=t.from,To=t.to,Free=t.free,Stage=t.stage,Approach=t.approach.ToList(),Exit=t.exit.ToList()};
                        if (t.stage!=RideStage.Exit) line.Tickets.Add(p.Ticket);
                        if (t.stage==RideStage.Riding) line.Riders++;
                    }
                }
                people.Add(p);
                if (p.Unit==0) households.Add(home,p);
            }
            Refresh(zoning,roads,graph,false);
        }
    }
}
