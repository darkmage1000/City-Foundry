using System;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    [Serializable]
    internal sealed class CitySave
    {
        public int version=1;
        public string savedUtc;
        public Vector3 focus;
        public float zoom,yaw,pitch;
        public bool hasAngles;
        public CityViews views;
        public double time;
        public int speed;
        public int[] parcels;
        public RoadData[] roads,tracks;
        public RoadNetwork.LayoutRecord[] layouts;
        public int[] zoneBatches;
        public LotZoning.Conversion[] conversions;
        public Vector2Int[] stations,signals;
        public TrainData[] trains;
        public RegionalRail.Snapshot regionalRail;
        public CityHarbor.State harbor;
        public CityAviation.Record aviation;
        public LevelCrossings.State[] crossings;
        public double crossingDelay;
        public CityCharter.Saved charter;
        public CityCouncil.Record council;
        public FloodProtection.Record flood;
        public CityEvents.Snapshot events;
        public RailFreight.Saved railFreight;
        public NaturalResources.Drawdown[] resources;
        public MunicipalFleet.Snapshot dispatch;
        public int arrivals,peakSize;
        public Replacement[] replacements,removedRoads;
        public RemovedLot[] removedLots;
        public Span[] lines,pipes,walkways;
        public Lot[] lots;
        public Finances finances;
        public District[] districts;
        public Cell[] cells;
        public Brush[] strokes;
        public ServiceState services;
        public Freight freight;
        public CityTourism tourism;
        public CityTraffic.Fleet vehicles;
        public bool hasVehicles;
        public bool hasTransitPricing;
        public int railTrips,railBoardings,busFare,railFare;
        public int bikeTrips,busSerial,boardings,personSerial,workSerial,previousBoardings;
        public int previousRail,previousCalls,previousBins,previousFreight;
        public Line[] routes;
        public Citizen[] citizens;
        public Workplace[] workplaces;
        public CityStatistics.Month[] history;
        public bool hasRailBaseline; public CityStatistics.RailwayReport railBaseline;
        public int[] demandHistory;
        public int demandTime;

        [Serializable] internal struct RoadData
        {
            public Vector2Int start,end; public RoadType type; public bool grant,trees,cycle; public string name; public int pace;
            public RoadData(Road r) { start=r.Start; end=r.End; type=r.Type; grant=r.StarterGrant; name=r.StreetName; pace=r.Pace; trees=r.Trees; cycle=r.Cycle; }
            public Road Road=>new(start,end,type,grant,name,pace,trees,cycle);
        }
        [Serializable] internal struct TrainData { public int index; public float distance,dwell; }
        [Serializable] internal struct RemovedLot { public int index; public Lot lot; }
        [Serializable] internal struct Replacement { public int index; public RoadData before; }
        [Serializable] internal struct Span
        {
            public Vector3 start,end;
            public Span(UtilitySpan s) { start=s.A; end=s.B; }
        }
        [Serializable] internal sealed class Lot
        {
            public Vector3 center,along,back,address,pathCenter;
            public bool remote,waterfront,hasPath,complete,freightIdle,preserved;
            public string propertyName;
            public int level,goodMonths,visitors,leisureMonths,localVisits,reserve;
            public ReserveMode storageMode;
            public double storedContaminant;
            public int frontage,trash,recycling,incidentTick,dispatchTick,nextRisk,responder,stock;
            public float width,depth,pathDepth,pathWidth,ready;
            public BuildTool use,school,diploma;
            public Cargo cargo;
            public WarehouseMode warehouseMode;
            public bool buyReserve;
            public Incident incident;
            public double attendance;
        }
        [Serializable] internal sealed class Finances
        {
            public CityLedger ledger;
            public long balance,net;
            public int upkeep,month,fares,lastFares;
            public double elapsed,accrued;
            public int[] rates,loans,funding;
            public Receipt[] receipts;
        }
        [Serializable] internal struct Receipt { public BuildTool use,account; public int price,upkeep; }
        [Serializable] internal struct District { public string name; public LocalPolicy policies; }
        [Serializable] internal struct Cell { public Vector2Int point; public int district; }
        [Serializable] internal struct Brush { public Cell[] cells; }
        [Serializable] internal sealed class ServiceState
        {
            public double schoolTime,schoolCredit,safetyTime,garbageTime,reserveTime;
            public int term,nextSchool,graduates,tick,deaths,pickup,collected,burned;
        }
        [Serializable] internal sealed class Freight
        {
            public int month,idleSources,idleFactories,idleShops;
            public long bought,sold;
            public int[] made,local,imports,exports,stored;
        }
        [Serializable] internal sealed class Line
        {
            public string name;
            public int color,stop,next,boardings,trips;
            public bool enabled,metro;
            public Vector3[] stops;
            public Vector3 position,heading;
            public float dwell,speed;
        }
        [Serializable] internal struct Step
        {
            public Vector3 point; public Motion mode; public float speed;
            public Step(JourneyStep s) { point=s.Point; mode=s.Mode; speed=s.Speed; }
        }
        [Serializable] internal sealed class Ticket
        {
            public bool railway,ferry;
            public int train;
            public Vector2Int board,alight;
            public int line,from,to; public bool free; public RideStage stage;
            public Vector3[] approach,exit;
        }
        [Serializable] internal sealed class Citizen
        {
            public int id,unit,home,work,site,target,carSite,bay,siteBay,next,routine;
            public Errand purpose; public Motion mode;
            public Vector3 car,person,carFacing,facing;
            public float wait,walkTime,speed;
            public TripNote journey;
            public TripNote[] trips;
            public Step[] steps;
            public bool hasTicket;
            public Ticket ticket;
        }
        [Serializable] internal struct Workplace { public int lot,id; }

        internal sealed class World
        {
            public readonly RoadNetwork Roads=new();
            public CityViews Views=new();
            public readonly CityCharter Charter=new();
            public readonly CityCouncil Council=new();
            public readonly CitySignals Signals=new();
            public readonly LotZoning Zoning=new();
            public readonly CityBudget Budget=new();
            public readonly CityClock Clock=new();
            public readonly CitySafety Safety=new();
            public readonly CitySanitation Sanitation=new();
            public readonly RailFreight RailCargo=new();
            public readonly PassengerRail RailPeople;
            public readonly CityHarbor Harbor;
            public readonly CityAviation Aviation;
            public readonly MunicipalFleet Fleet;
            public readonly CityEducation Education=new();
            public readonly Residents People=new();
            public readonly CityStatistics Statistics=new();
            public readonly CityDemand Demand=new();
            public readonly CityBuses Buses;
            public CityTraffic.Fleet SavedVehicles;
            public World()
            {
                Buses=new CityBuses(Budget);
                Aviation=Budget.Trade.Aviation=new CityAviation(Budget);
                Harbor=new CityHarbor(Budget); People.Harbor=Budget.Trade.Harbor=Harbor;
                RailPeople=new PassengerRail(Budget); People.Rail=RailPeople;
                Fleet=new MunicipalFleet(Safety,Sanitation);
                Budget.Trade.Resources=new NaturalResources();
                People.Events=Budget.Quality.Events=Budget.Events;
                Zoning.Utilities.Funding=Education.Funding=Safety.Funding=Sanitation.Funding=Budget.Funding;
            }
            public CitySave Capture(Vector3 focus,float zoom,CityTraffic traffic=null,float yaw=14,float pitch=57)
            {
                var data=new CitySave {savedUtc=DateTime.UtcNow.ToString("o"),focus=focus,zoom=zoom,yaw=yaw,pitch=pitch,hasAngles=true,views=JsonUtility.FromJson<CityViews>(JsonUtility.ToJson(Views)),time=Clock.Elapsed,speed=Clock.Speed,
                    finances=Budget.Save(),freight=Budget.Trade.Save(),tourism=Budget.Tourism.Copy(),services=new ServiceState(),signals=Signals.Save()};
                data.services.reserveTime=Zoning.Utilities.ReserveClock;
                Education.Save(data.services); Sanitation.Save(data.services); Safety.Save(data.services);
                var ids=Zoning.Marked.Select((lot,i)=>(lot,i)).ToDictionary(p=>p.lot,p=>p.i);
                data.hasTransitPricing=true; data.busFare=Buses.TicketPrice; data.railFare=RailPeople.TicketPrice;
                data.railTrips=RailPeople.Completions; data.railBoardings=RailPeople.Boardings;
                data.charter=Charter.Save(); data.council=Council.Save(); data.flood=Budget.Flood.Save(); data.harbor=Harbor.Save(); data.aviation=Aviation.Save();
                data.events=Budget.Events.Save(ids);
                data.railFreight=RailCargo.Save(Zoning.Rail,ids);
                data.resources=Budget.Trade.Resources.Save();
                data.dispatch=Fleet.Save(ids);
                data.vehicles=traffic?.Save(ids)??SavedVehicles; data.hasVehicles=data.vehicles!=null;
                Roads.SaveLayouts(data); Roads.Save(data); Zoning.Save(data,ids); Zoning.SaveOrders(data); Budget.Districts.Save(data);
                Buses.Save(data); People.Save(data,ids,Buses,Zoning.Rail); Statistics.Save(data); Demand.Save(data);
                return data;
            }
        }

        public World Restore()
        {
            if (version!=1 || finances==null || services==null || roads==null || lots==null ||
                time<0 || double.IsNaN(time) || double.IsInfinity(time) || parcels.Length>=CityLand.Count || routes.Length>CityBuses.MaxLines)
                throw new ArgumentException("Invalid city file");
            var w=new World();
            w.Budget.Trade.Resources.Restore(resources);
            w.Views=views??new CityViews(); w.Views.Normalize();
            w.Charter.Restore(charter); w.Council.Restore(council); w.Budget.Flood.Restore(flood);
            w.Clock.Restore(time,speed); w.Signals.Restore(signals); w.Signals.Time=time;
            if (hasVehicles) { vehicles.Validate(lots.Length); w.SavedVehicles=vehicles; }
            w.Roads.Land.Restore(parcels);
            w.Roads.Restore(roads,replacements,removedRoads);
            w.Roads.RestoreLayouts(layouts);
            w.Zoning.Restore(this,w.Roads); w.Zoning.RestoreOrders(this);
            w.Budget.Restore(finances); w.Budget.Trade.Restore(freight); w.Budget.Tourism=tourism?.Copy()??new CityTourism();
            w.Budget.Events.Restore(events,w.Budget.Month,w.Zoning.Marked);
            w.Budget.Districts.Restore(this);
            w.Budget.Districts.Assign(w.Zoning.Marked);
            w.Budget.Pollution.Weather=w.Zoning.Utilities.Weather=w.Budget.Trade.Resources.Weather=CoastalWeather.At(w.Budget.Month);
            w.Zoning.Utilities.SolarOutput=Renewables.Solar(w.Clock.Hour);
            var streets=new StreetRoutes();
            w.Buses.Restore(this,w.Roads,w.Zoning,streets);
            w.RailPeople.Bind(w.Zoning.Rail,streets.Feet);
            w.Aviation.Restore(aviation); w.Aviation.Bind(w.Zoning,streets);
            w.Harbor.Restore(harbor); w.Harbor.Bind(w.Zoning,streets);
            if (hasTransitPricing) { w.Buses.TicketPrice=Mathf.Clamp(busFare,0,8); w.RailPeople.TicketPrice=Mathf.Clamp(railFare,0,8); }
            w.RailPeople.Completions=railTrips; w.RailPeople.Boardings=railBoardings;
            w.People.Buses=w.Buses; w.People.Night=w.Clock.Night;
            w.People.Restore(this,w.Zoning,w.Roads,streets,w.Buses);
            w.Zoning.Utilities.ReserveClock=services.reserveTime;
            w.Education.Restore(services,w.Zoning.Marked);
            w.RailCargo.Restore(railFreight,w.Zoning.Rail,w.Zoning.Marked);
            w.Fleet.Restore(dispatch,streets,w.Zoning.Marked);
            w.Safety.Fleet=w.Sanitation.Fleet=w.Fleet;
            w.Safety.Restore(services,w.Zoning.Marked);
            w.Sanitation.Restore(services,w.Zoning.Marked);
            w.Budget.Quality.Bind(w.Roads,null);
            w.Budget.Assess(w.Zoning.Marked);
            w.Demand.Assess(w.Zoning,w.People); w.Demand.Restore(this);
            w.Statistics.Restore(this);
            return w;
        }
    }
}
