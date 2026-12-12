using System;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal static partial class ExampleTown
    {
        public static CitySave.World Harbor()
        {
            var w=new CitySave.World(); w.Views.name="Gull Harbor";
            var roads=w.Roads; var z=w.Zoning; var budget=w.Budget;
            void Buy(BuildTool use,int price,Func<bool> place)
            {
                if (!budget.Purchase(use,price,place)) throw new InvalidOperationException("Harbor town placement: "+use);
            }
            void Street(Vector2Int a,Vector2Int b)=>Buy(BuildTool.Road,CityBudget.QuoteSpan(BuildTool.Road,new Road(a,b).Length),()=>roads.Place(a,b));
            roads.Place(Interstate.Gate,Interstate.StarterEnd,starterGrant:true);
            Street(new(14,-14),new(14,-2)); Street(new(16,2),new(16,14));
            Street(new(16,14),new(18,14)); Street(new(18,14),new(18,16));
            z.Survey(roads);
            void Pier(BuildTool kind,int row)
            {
                var key=RoadNetwork.Snap(new Vector3(CoastalMap.Coast(row*4),0,row*4));
                Buy(kind,CityBudget.UnitPrice(kind),()=>z.MarkField(z.ProjectSite(kind,key,roads),kind,0,roads));
            }
            Pier(BuildTool.FerryPier,-10); Pier(BuildTool.FerryPier,10); Pier(BuildTool.CargoPier,-5); Pier(BuildTool.CruisePier,5);
            BuildingLot Site(BuildTool kind,float x,float row)
            {
                var point=new Vector3(x,0,row*4);
                var lot=z.Available.Where(l=>l.Accepts(kind)).OrderBy(l=>(l.Center-point).sqrMagnitude).First();
                Buy(kind,CityBudget.UnitPrice(kind),()=>z.Mark(lot,kind,0)); return lot;
            }
            Site(BuildTool.Water,68,16); Site(BuildTool.Sewage,68,14); Site(BuildTool.Power,51,-14);
            var from=RoadNetwork.World(new Vector2Int(14,-2)); var to=RoadNetwork.World(new Vector2Int(16,2));
            foreach (var link in new[]{BuildTool.Line,BuildTool.Trench})
                Buy(link,CityBudget.QuoteSpan(link,Vector3.Distance(from,to)),()=>z.Links.Place(link,from,to,roads.Land));
            Site(BuildTool.Residential,59,10); Site(BuildTool.Residential,59,9); Site(BuildTool.Residential,59,11);
            Site(BuildTool.Commercial,51,-10); Site(BuildTool.Commercial,51,-11);
            Site(BuildTool.Garden,59,5).PropertyName="Mariners’ Gardens";
            Site(BuildTool.Industrial,51,-5); Site(BuildTool.Farm,51,-3);
            var warehouse=Site(BuildTool.Warehouse,51,-7);
            warehouse.WarehouseCargo=Cargo.Ore; warehouse.BuyReserve=true;
            z.Grow(15);
            var streets=new StreetRoutes(); streets.Rebuild(roads,z); w.Harbor.Bind(z,streets);
            w.Harbor.Data.ports.First(p=>p.kind==BuildTool.CargoPier).order=Cargo.Ore;
            w.People.Buses=w.Buses; w.People.Refresh(z,roads,streets,false);
            budget.Assess(z.Marked); w.Demand.Assess(z,w.People);
            // Start just before the first ocean arrivals, with commuters already traveling.
            for (int i=0;i<285;i++) { w.Harbor.Advance(.1f); w.People.Step(.1f); }
            return w;
        }

        public static CitySave.World Crossing()
        {
            var w=Create(); w.Views.name="Founders Crossing";
            var z=w.Zoning; var rail=z.Rail; var budget=w.Budget; var roads=w.Roads;
            var passenger=new Vector2Int(-16,3); var depot=new Vector2Int(-22,3);
            var east=new Vector2Int(passenger.x,RegionalRail.Gate.y);
            void Buy(BuildTool tool,int cost,Func<bool> place)
            {
                if (!budget.Purchase(tool,cost,place)) throw new InvalidOperationException("Could not place "+tool);
            }
            void Track(Vector2Int a,Vector2Int b)=>Buy(BuildTool.Track,CityBudget.QuoteSpan(BuildTool.Track,new Road(a,b).Length),()=>rail.PlaceTrack(a,b,roads,z.Marked));
            var crossingStreet=new Road(new(-19,0),new(-19,12));
            Buy(BuildTool.Road,CityBudget.QuoteSpan(BuildTool.Road,crossingStreet.Length),()=>roads.Place(crossingStreet.Start,crossingStreet.End));
            Track(RegionalRail.Gate,east); Track(east,passenger); Track(new Vector2Int(depot.x,east.y),depot);
            foreach (var cell in new[]{passenger,depot})
                Buy(BuildTool.RailStation,CityBudget.UnitPrice(BuildTool.RailStation),()=>rail.PlaceStation(cell,roads,z.Marked));
            var terminal=rail.Region.At(passenger); terminal.name="Garden Street"; terminal.service=RegionalRail.Service.Passenger;
            var yard=rail.Region.At(depot); yard.name="West Goods Yard"; yard.service=RegionalRail.Service.Freight; yard.order=Cargo.Timber;
            z.Survey(roads);
            BuildingLot Develop(BuildTool use,float x)
            {
                var target=new Vector3(x,0,-4);
                var site=z.Available.Where(l=>l.Accepts(use) && l.Center.z<0).OrderBy(l=>(l.Center-target).sqrMagnitude).First();
                Buy(use,CityBudget.UnitPrice(use),()=>z.Mark(site,use,0)); return site;
            }
            Develop(BuildTool.Garden,-64).PropertyName="Founders Gardens";
            var warehouse=Develop(BuildTool.Warehouse,-86);
            warehouse.PropertyName="West Timber Exchange"; warehouse.WarehouseMode=WarehouseMode.Receive;
            warehouse.WarehouseCargo=Cargo.Timber; warehouse.BuyReserve=true;
            var shop=z.Available.Where(l=>l.Accepts(BuildTool.Commercial)).OrderBy(l=>(l.Center-RoadNetwork.World(crossingStreet.End)).sqrMagnitude).First();
            Buy(BuildTool.Commercial,CityBudget.UnitPrice(BuildTool.Commercial),()=>z.Mark(shop,BuildTool.Commercial,0));
            shop.PropertyName="Crossing Market";
            z.Grow(20);
            var streets=new StreetRoutes(); w.Buses.Attach(streets); streets.Rebuild(roads,z);
            var stops=new[]{RoadNetwork.World(crossingStreet.End),RoadNetwork.World(new Vector2Int(-16,0))};
            var error=w.Buses.Create(stops,roads,z,streets);
            if (error!=null) throw new InvalidOperationException(error);
            w.Buses.Lines[^1].Name="Crossing shuttle";
            w.RailPeople.Bind(rail,streets.Feet); w.RailCargo.Bind(rail,z.Marked);
            w.People.Refresh(z,roads,streets,false); budget.Assess(z.Marked); w.Demand.Assess(z,w.People);
            w.Views.places[0]=new CityViews.Bookmark {name="Garden Street",set=true,focus=RoadNetwork.World(passenger),zoom=22,yaw=16,pitch=50};
            w.Views.places[1]=new CityViews.Bookmark {name="West Goods Yard",set=true,focus=RoadNetwork.World(depot),zoom=22,yaw=324,pitch=52};
            w.Views.places[2]=new CityViews.Bookmark {name="Market level crossing",set=true,focus=RoadNetwork.World(new Vector2Int(-19,8)),zoom=15,yaw=35,pitch=40};
            rail.Region.Advance(32);
            return w;
        }

        public static CitySave.World Freight()
        {
            var w=Create(); w.Views.name="Cedar Junction"; var z=w.Zoning; var roads=w.Roads; var rail=z.Rail;
            // Select a clear east-side corridor with street frontage near both terminals.
            foreach (int row in new[]{3,-3,4,-4,5,-5})
            {
                var a=new Vector2Int(2,row); var b=new Vector2Int(15,row);
                if (!rail.CanTrack(a,b,roads,z.Marked,z.Walkways)) continue;
                var preview=new CityRail(); preview.PlaceTrack(a,b,roads,z.Marked);
                var candidates=Enumerable.Range(a.x,b.x-a.x+1).Select(x=>new Vector2Int(x,row))
                    .Where(cell=>preview.CanStation(cell,roads,z.Marked,z.Walkways)).ToArray();
                if (candidates.Length<2 || candidates[^1].x-candidates[0].x<8) continue;
                var first=candidates[0]; var last=candidates[^1];
                bool Buy(BuildTool tool,int cost,Func<bool> place)=>w.Budget.Purchase(tool,cost,place);
                if (!Buy(BuildTool.Track,CityBudget.QuoteSpan(BuildTool.Track,new Road(a,b).Length),()=>rail.PlaceTrack(a,b,roads,z.Marked))) break;
                foreach (var cell in new[]{first,last})
                    if (!Buy(BuildTool.RailStation,CityBudget.UnitPrice(BuildTool.RailStation),()=>rail.PlaceStation(cell,roads,z.Marked))) throw new InvalidOperationException("Freight platform site");
                z.Survey(roads);
                BuildingLot Place(Vector2Int cell,WarehouseMode mode)
                {
                    var site=z.Available.Where(l=>l.Accepts(BuildTool.Warehouse)).OrderBy(l=>(l.Center-RoadNetwork.World(cell)).sqrMagnitude).First();
                    if (Vector3.Distance(site.Center,RoadNetwork.World(cell))>Warehousing.RailReach ||
                        !Buy(BuildTool.Warehouse,CityBudget.UnitPrice(BuildTool.Warehouse),()=>z.Mark(site,BuildTool.Warehouse,0))) throw new InvalidOperationException("Freight warehouse site");
                    site.WarehouseCargo=Cargo.Crops; site.WarehouseMode=mode; return site;
                }
                var source=Place(first,WarehouseMode.Ship); Place(last,WarehouseMode.Receive);
                source.FreightStock=12; source.PropertyName="Cedar Grain Exchange";
                w.Views.places[1]=new CityViews.Bookmark {name="Goods yard",set=true,focus=RoadNetwork.World(last),zoom=20,yaw=32,pitch=46};
                w.Views.places[2]=new CityViews.Bookmark {name="Harbor overlook",set=true,focus=new Vector3(59,0,16),zoom=34,yaw=302,pitch=49};
                // The junction grew around its goods yard. Homes and retail also give the train passenger traffic.
                BuildingLot Nearby(BuildTool use,Vector3 point)
                {
                    var site=z.Available.Where(l=>l.Accepts(use)).OrderBy(l=>(l.Center-point).sqrMagnitude).FirstOrDefault();
                    return site!=null && Buy(use,CityBudget.UnitPrice(use),()=>z.Mark(site,use,0))?site:null;
                }
                Nearby(BuildTool.Residential,RoadNetwork.World(first)); Nearby(BuildTool.Residential,RoadNetwork.World(first));
                Nearby(BuildTool.Commercial,RoadNetwork.World(last)); Nearby(BuildTool.Plaza,RoadNetwork.World(last));
                Nearby(BuildTool.Battery,new Vector3(43,0,-5)); Nearby(BuildTool.WaterTower,new Vector3(63,0,-5));
                z.Grow(15); var streets=new StreetRoutes(); w.Buses.Attach(streets); streets.Rebuild(roads,z);
                w.RailPeople.Bind(rail,streets.Feet); w.People.Refresh(z,roads,streets,false); w.RailCargo.Bind(rail,z.Marked);
                w.Budget.Assess(z.Marked); w.Demand.Assess(z,w.People);
                return w;
            }
            throw new InvalidOperationException("No clear freight corridor");
        }

        public static CitySave.World Create()
        {
            var city=new CitySave.World(); city.Views.name="Juniper Square";
            var roads=city.Roads; var zones=city.Zoning; var budget=city.Budget;
            roads.Place(Interstate.Gate,Interstate.StarterEnd,starterGrant:true);
            void Street(int x1,int z1,int x2,int z2,RoadType type=RoadType.Street)
            {
                var r=new Road(new(x1,z1),new(x2,z2),type);
                if (!budget.Purchase(BuildTool.Road,CityBudget.QuoteSpan(BuildTool.Road,r.Length,type),()=>roads.Place(r.Start,r.End,type)))
                    throw new InvalidOperationException("Example street placement");
            }
            Street(-15,0,18,0); Street(18,0,19,5); Street(19,5,19,12);
            Street(-11,-5,-11,5); Street(-2,-5,-2,5);
            Street(-11,5,-2,5); Street(-11,-5,-2,-5);
            var start=new Vector3(-26,0,-20); var end=new Vector3(-26,0,0);
            if (!budget.Purchase(BuildTool.Walkway,160,()=>zones.Walkways.Place(start,end,roads,zones)))
                throw new InvalidOperationException("Example walking path placement");
            zones.Survey(roads);
            BuildingLot Place(BuildTool use,float x,float z)
            {
                var p=new Vector3(x,0,z);
                var site=zones.Available.Where(l=>l.Accepts(use)).OrderBy(l=>(l.Center-p).sqrMagnitude).First();
                if (!budget.Purchase(use,CityBudget.UnitPrice(use),()=>zones.Mark(site,use,0))) throw new InvalidOperationException("Example building placement");
                return site;
            }
            Place(BuildTool.Water,74,27); Place(BuildTool.Sewage,78,43);
            Place(BuildTool.WindTurbine,61,5); Place(BuildTool.SolarArray,46,5);
            Place(BuildTool.Landfill,32,-4); Place(BuildTool.Industrial,38,4); Place(BuildTool.Farm,20,-4);
            var market=Place(BuildTool.ShoppingCenter,-6,4); market.PropertyName="Juniper Market";
            Place(BuildTool.Commercial,-14,-4); Place(BuildTool.Commercial,-17,-4);
            var apartments=Place(BuildTool.Apartments,-38,16);
            Place(BuildTool.Apartments,-32,16);
            for (int i=0;i<8;i++) Place(BuildTool.Residential,-42+i*4,-17);
            Place(BuildTool.Elementary,-19,15); Place(BuildTool.Clinic,-12,14); Place(BuildTool.Firehouse,-3,-5);
            Place(BuildTool.Park,-32,-2);
            zones.Grow(10);
            var statue=new[]{new Vector2Int(2,2),new(1,-2),new(-7,2),new(8,3)}.Select(p=>zones.ProjectSite(BuildTool.Statue,p,roads)).FirstOrDefault(l=>l!=null);
            if (statue!=null) budget.Purchase(BuildTool.Statue,CityBudget.UnitPrice(BuildTool.Statue),()=>zones.MarkField(statue,BuildTool.Statue,0,roads));
            zones.Grow(12);
            int id=budget.Districts.Create(); budget.Districts.Rename(id,"Juniper Square");
            foreach (var site in zones.Marked)
                if (UrbanDensity.IsHome(site.Use)) budget.Districts.Paint(site.Center,id,2,roads.Land);
            budget.Districts.EndStroke(); budget.Districts.All[id].Policies=LocalPolicy.Recycling;
            budget.Districts.Assign(zones.Marked);
            var streets=new StreetRoutes(); streets.Rebuild(roads,zones);
            var stops=new[]{CityBuses.Snap(roads,apartments.StreetAddress).Value,CityBuses.Snap(roads,market.StreetAddress).Value,new Vector3(32,0,0)};
            var result=city.Buses.Create(stops,roads,zones,streets);
            if (result!=null) throw new InvalidOperationException(result);
            city.Buses.Lines[0].Name="Juniper local";
            city.Signals.Rebuild(streets); city.Signals.Toggle(city.Signals.Pick(new Vector3(-8,0,0)));
            city.People.Buses=city.Buses; city.People.Refresh(zones,roads,streets,false);
            city.Education.Enroll(zones.Marked); city.Sanitation.Refresh(zones.Marked); city.Safety.Refresh(zones.Marked);
            budget.Quality.Bind(roads,null); budget.Assess(zones.Marked); city.Demand.Assess(zones,city.People); city.Demand.Sample(0);
            return city;
        }
    }
}
