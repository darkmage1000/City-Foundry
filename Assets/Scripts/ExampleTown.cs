using System;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal static class ExampleTown
    {
        public static CitySave.World Create()
        {
            var city=new CitySave.World();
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
            var market=Place(BuildTool.ShoppingCenter,-6,4);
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
