using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class CityClock
    {
        internal void Restore(double time,int speed) { Elapsed=time; Play(speed); Paused=true; }
    }
    internal sealed partial class CityLand
    {
        internal int[] Save()=>purchased.Reverse().ToArray();
        internal void Restore(int[] titles)
        {
            foreach (int id in titles)
            {
                if (!Available(id)) throw new ArgumentException("Unexpected land title");
                parcels[id].Owned=true; purchased.Push(id);
            }
        }
    }
    internal sealed partial class RoadNetwork
    {
        internal void Save(CitySave data)
        {
            data.parcels=Land.Save();
            data.roads=segments.Select(r=>new CitySave.RoadData(r)).ToArray();
            data.removedRoads=retired.Reverse().Select(p=>new CitySave.Replacement {index=p.index,before=new(p.road)}).ToArray();
            data.replacements=replacements.Reverse().Select(r=>new CitySave.Replacement {index=r.index,before=new(r.before)}).ToArray();
        }
        internal void Restore(CitySave.RoadData[] saved,CitySave.Replacement[] previous,CitySave.Replacement[] removed)
        {
            foreach (var segment in saved)
            {
                var r=segment.Road;
                if ((int)r.Type<0 || (int)r.Type>=RoadProfile.Count || r.Pace< -1 || r.Pace>1 || !FitsSurvey(r.Start,r.End,r.Type))
                    throw new ArgumentException("Invalid street");
                segments.Add(r); TotalLength+=r.Length;
            }
            foreach (var r in removed??Array.Empty<CitySave.Replacement>()) retired.Push((r.index,r.before.Road));
            foreach (var r in previous)
            {
                if (r.index<0 || r.index>=segments.Count+retired.Count) throw new ArgumentException("Invalid road change");
                replacements.Push((r.index,r.before.Road));
            }
        }
    }
    internal sealed partial class BuildingLot
    {
        internal CitySave.Lot Save(Dictionary<BuildingLot,int> ids)=>new() {
            center=Center,along=Along,back=Back,address=StreetAddress,remote=Remote,waterfront=WaterfrontFrontage,
            frontage=FrontageRoad,width=HalfWidth,depth=HalfDepth,hasPath=Path!=null,pathCenter=Path?.Center??default,
            pathWidth=Path?.HalfWidth??0,pathDepth=Path?.HalfDepth??0,use=Use,complete=Completed,ready=ReadyAt,
            propertyName=PropertyName,preserved=Preserved,storedContaminant=StoredContaminant,reserve=Reserve,storageMode=StorageMode,leisureMonths=LeisureMonths,localVisits=LocalVisits,cargo=WarehouseCargo,warehouseMode=WarehouseMode,buyReserve=BuyReserve,
            level=Level,goodMonths=GoodMonths,visitors=Visitors,trash=Trash,recycling=RecyclingRemainder,incident=Incident,incidentTick=IncidentTick,dispatchTick=DispatchTick,
            nextRisk=NextRiskTick,responder=Responder!=null && ids.TryGetValue(Responder,out int id)?id:-1,
            school=StudentLevel,diploma=Diploma,attendance=Attendance,stock=FreightStock,freightIdle=FreightIdle
        };
        internal static BuildingLot Restore(CitySave.Lot s)
        {
            if (s.width<=0 || s.depth<=0 || (int)s.use<1 || ((int)s.use>(int)BuildTool.SolarArray && s.use!=BuildTool.Warehouse && !Recreation.Park(s.use) && !UtilityReserve.IsStore(s.use) && s.use!=BuildTool.Reclamation && !CityHarbor.NewPier(s.use)))
                throw new ArgumentException("Invalid building");
            if (UtilityReserve.IsStore(s.use) && (s.reserve<0 || s.reserve>UtilityReserve.Capacity(s.use) || (uint)s.storageMode>2)) throw new ArgumentException("Invalid utility reserve");
            if (s.use==BuildTool.Warehouse && ((uint)s.cargo>4 || (uint)s.warehouseMode>3 || s.stock<0 || s.stock>Warehousing.Capacity)) throw new ArgumentException("Invalid warehouse");
            var path=s.hasPath ? new BuildingLot(s.pathCenter,s.along,s.back,s.pathWidth,halfDepth:s.pathDepth) : null;
            return new BuildingLot(s.center,s.along,s.back,s.width,s.remote,s.address,s.depth,path,s.waterfront,s.frontage) {
                PropertyName=s.propertyName,Preserved=s.preserved,StoredContaminant=s.storedContaminant,Reserve=s.reserve,StorageMode=s.storageMode,LeisureMonths=s.leisureMonths,LocalVisits=s.localVisits,WarehouseCargo=s.cargo,WarehouseMode=s.warehouseMode,BuyReserve=s.buyReserve,
                Level=Mathf.Clamp(s.level,1,3),GoodMonths=s.goodMonths,Visitors=s.visitors,Use=s.use,Completed=s.complete,ReadyAt=s.ready,Trash=s.trash,RecyclingRemainder=s.recycling,Incident=s.incident,
                IncidentTick=s.incidentTick,DispatchTick=s.dispatchTick,NextRiskTick=s.nextRisk,StudentLevel=s.school,
                Diploma=s.diploma,Attendance=s.attendance,FreightStock=s.stock,FreightIdle=s.freightIdle };
        }
    }
    internal sealed partial class LotZoning
    {
        internal void Save(CitySave data,Dictionary<BuildingLot,int> ids)
        {
            data.removedLots=retired.Reverse().Select(p=>new CitySave.RemovedLot {index=p.index,lot=p.lot.Save(ids)}).ToArray();
            data.lots=marked.Select(l=>l.Save(ids)).ToArray(); data.peakSize=PeakSize;
            data.walkways=Walkways.Paths.Select(s=>new CitySave.Span(s)).ToArray();
            data.lines=Links.Spans(BuildTool.Line).Select(s=>new CitySave.Span(s)).ToArray();
            data.pipes=Links.Spans(BuildTool.Trench).Select(s=>new CitySave.Span(s)).ToArray();
            Rail.Save(data);
        }
        internal void Restore(CitySave data,RoadNetwork roads)
        {
            foreach (var p in data.removedLots??Array.Empty<CitySave.RemovedLot>()) retired.Push((p.index,BuildingLot.Restore(p.lot)));
            foreach (var entry in data.lots)
            {
                var lot=BuildingLot.Restore(entry);
                marked.Add(lot);
                if (lot.Completed) { completed[(int)lot.Use]++; completedCount++; }
            }
            for (int i=0;i<marked.Count;i++)
                if (data.lots[i].responder>=0) marked[i].Responder=marked[data.lots[i].responder];
            foreach (var s in data.lines)
                if (!Links.Place(BuildTool.Line,s.start,s.end,roads.Land)) throw new ArgumentException("Invalid power line");
            foreach (var s in data.pipes)
                if (!Links.Place(BuildTool.Trench,s.start,s.end,roads.Land)) throw new ArgumentException("Invalid pipe");
            Rail.Restore(data,roads,marked);
            foreach (var s in data.walkways??Array.Empty<CitySave.Span>())
                if (!Walkways.Place(s.start,s.end,roads,this)) throw new ArgumentException("Invalid walking path");
            PeakSize=data.peakSize; Survey(roads);
        }
    }
    internal sealed partial class RailShuttle
    {
        internal CitySave.TrainData Save()=>new() {index=index,distance=traveled,dwell=dwell};
        internal void Restore(CitySave.TrainData s)
        {
            if (s.index<0 || s.index+1>=route.Count) throw new ArgumentException("Invalid rail journey");
            index=s.index; traveled=s.distance; dwell=s.dwell;
        }
    }
    internal sealed partial class CityRail
    {
        internal void Save(CitySave data)
        {
            data.regionalRail=Region.Save(); data.crossings=Crossings.Save(); data.crossingDelay=Crossings.QueuedSeconds;
            data.tracks=tracks.Select(r=>new CitySave.RoadData(r)).ToArray();
            data.stations=stations.ToArray(); data.trains=trains.Select(t=>t.Save()).ToArray(); data.arrivals=Arrivals;
        }
        internal void Restore(CitySave data,RoadNetwork roads,IReadOnlyList<BuildingLot> lots)
        {
            foreach (var r in data.tracks)
                if (!PlaceTrack(r.start,r.end,roads,lots)) throw new ArgumentException("Invalid track");
            foreach (var cell in data.stations)
                if (!PlaceStation(cell,roads,lots)) throw new ArgumentException("Invalid station");
            if (data.trains.Length!=trains.Count) throw new ArgumentException("Invalid rail network");
            for (int i=0;i<trains.Count;i++) trains[i].Restore(data.trains[i]);
            Arrivals=data.arrivals;
            Region.Restore(data.regionalRail,stations);
            Crossings.Rebuild(roads,this); Crossings.Restore(data.crossings,data.time,data.crossingDelay);
        }
    }
    internal sealed partial class CityDistricts
    {
        static CitySave.Cell[] SaveCells(IEnumerable<KeyValuePair<Vector2Int,int>> source)=>
            source.Select(p=>new CitySave.Cell {point=p.Key,district=p.Value}).ToArray();
        internal void Save(CitySave data)
        {
            data.districts=districts.Select(d=>new CitySave.District {name=d.Name,policies=d.Policies}).ToArray();
            data.cells=SaveCells(cells);
            data.strokes=history.Reverse().Select(h=>new CitySave.Brush {cells=SaveCells(h)}).ToArray();
        }
        internal void Restore(CitySave data)
        {
            if (data.districts.Length>Limit) throw new ArgumentException("Invalid district count");
            foreach (var d in data.districts) districts.Add(new District(d.name) { Policies=d.policies });
            foreach (var c in data.cells) Set(c.point,c.district);
            foreach (var s in data.strokes) history.Push(s.cells.ToDictionary(c=>c.point,c=>c.district));
        }
    }
}
