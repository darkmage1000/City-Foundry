using System;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal static partial class ExampleTown
    {
        // Pre-built showcase with a one-time scenario grant. Every road,
        // project and transit line uses the normal construction accounts.
        public static CitySave.World Meridian()
        {
            var city=new CitySave.World();
            var roads=city.Roads; var zones=city.Zoning; var budget=city.Budget;
            city.Views.name="Meridian";
            budget.MatchGrant(150000);
            void Buy(BuildTool tool,int cost,Func<bool> place)
            {
                if (!budget.Purchase(tool,cost,place)) throw new InvalidOperationException("Meridian placement "+tool+" at "+budget.Cash);
            }
            void Street(int x,int z,int x2,int z2,RoadType type=RoadType.Street)
            {
                var road=new Road(new Vector2Int(x,z),new Vector2Int(x2,z2),type);
                Buy(BuildTool.Road,CityBudget.QuoteSpan(BuildTool.Road,road.Length,type),()=>roads.Place(road.Start,road.End,type));
            }
            roads.Place(Interstate.Gate,Interstate.StarterEnd,starterGrant:true);
            Street(-15,0,18,0,RoadType.Boulevard); Street(18,0,19,5); Street(19,5,19,12);
            Street(-11,-7,10,-7); Street(-11,7,10,7);
            foreach (int x in new[]{-11,-4,3,10}) Street(x,-7,x,7);
            zones.Survey(roads);
            for (int i=4;i<=8;i++)
            {
                if (!budget.CycleStreet(roads,i,zones)) throw new InvalidOperationException("Meridian cycle network");
            }
            budget.PlantStreet(roads,1,zones);
            budget.PlantStreet(roads,4,zones);
            budget.PlantStreet(roads,5,zones);

            BuildingLot Place(BuildTool tool,float x,float z)
            {
                Vector3 point=new(x,0,z);
                var lot=zones.Available.Where(s=>s.Accepts(tool) && (s.Center.z>-36 || s.Center.x<3 || s.Center.x>45))
                    .OrderBy(s=>(s.Center-point).sqrMagnitude).FirstOrDefault();
                if (lot==null) throw new InvalidOperationException("No Meridian site for "+tool);
                Buy(tool,CityBudget.UnitPrice(tool),()=>zones.Mark(lot,tool,0));
                return lot;
            }
            Place(BuildTool.Water,74,27); Place(BuildTool.Sewage,78,43);
            Place(BuildTool.Water,74,32); Place(BuildTool.Sewage,78,45);
            Place(BuildTool.Power,62,4);
            Place(BuildTool.Power,61,-6); Place(BuildTool.SolarArray,55,5);
            Place(BuildTool.Landfill,50,-5); Place(BuildTool.Firehouse,-16,8);
            Place(BuildTool.Police,-4,23); Place(BuildTool.Clinic,-18,-12);
            Place(BuildTool.Elementary,-26,26); Place(BuildTool.Middle,-37,-19);
            Place(BuildTool.High,-31,9); Place(BuildTool.College,5,21);
            Place(BuildTool.Garden,-14,-23).PropertyName="Wren Gardens";
            Place(BuildTool.Plaza,10,-24); Place(BuildTool.Playground,-33,-23);
            Place(BuildTool.Park,-25,21);
            for (int i=0;i<6;i++) Place(BuildTool.OfficeTower,-10+i*4,i%2==0?6:-6);
            for (int i=0;i<4;i++) Place(BuildTool.Office,4+6*i,8);
            for (int i=0;i<5;i++) Place(BuildTool.ShoppingCenter,-29+10*i,-13);
            for (int i=0;i<6;i++) Place(BuildTool.Commercial,-15+6*i,16);
            for (int i=0;i<4;i++) Place(BuildTool.Industrial,39,5+6*i);
            Place(BuildTool.Farm,48,5); Place(BuildTool.Logging,48,13);
            for (int i=0;i<10;i++) Place(BuildTool.Apartments,-38+i*3,i%2==0?-7:7);
            for (int i=0;i<18;i++) Place(BuildTool.Residential,-45+(i%9)*5,i<9?-28:28);
            zones.Grow(16);
            int residents=0;
            foreach (var lot in zones.Marked)
                if (UrbanDensity.IsHome(lot.Use))
                    lot.Diploma=(residents++%4) switch {0 or 1=>BuildTool.College,2=>BuildTool.High,_=>BuildTool.Road};
            void Landmark(BuildTool t,int x,int z)
            {
                var site=zones.ProjectSite(t,new Vector2Int(x,z),roads);
                if (site==null) throw new InvalidOperationException("No site in Meridian for "+t);
                Buy(t,CityBudget.UnitPrice(t),()=>zones.MarkField(site,t,0,roads));
            }
            Landmark(BuildTool.Airport,6,-11);
            Landmark(BuildTool.Stadium,-6,11);
            Landmark(BuildTool.Museum,-5,-11);
            zones.Grow(20);
            var district=budget.Districts.Create();
            budget.Districts.Rename(district,"Westfield");
            foreach (var lot in zones.Marked)
                if (lot.Center.x< -14) budget.Districts.Paint(lot.Center,district,2,roads.Land);
            budget.Districts.EndStroke();
            budget.Districts.All[district].Policies=LocalPolicy.Recycling|LocalPolicy.WaterMeters;
            budget.Districts.Assign(zones.Marked);
            var streets=new StreetRoutes();
            void Line(bool subway,string name,params Vector3[] stops)
            {
                string reason=city.Buses.Create(stops,roads,zones,streets,subway);
                if (reason!=null) throw new InvalidOperationException("Meridian "+name+" "+reason);
                city.Buses.Lines[^1].Name=name;
            }
            Line(false,"Crosstown",new Vector3(-40,0,0),Vector3.zero,new Vector3(36,0,0));
            Line(true,"Airport circle",new Vector3(-40,0,28),new Vector3(-16,0,12),new Vector3(-4,0,0),new Vector3(24,0,-28),new Vector3(-36,0,-28),new Vector3(-44,0,4));
            city.Signals.Rebuild(streets);
            foreach (var junction in city.Signals.Junctions) if (Mathf.Abs(junction.Center.z)<1) city.Signals.Toggle(junction);
            city.People.Buses=city.Buses; city.People.Refresh(zones,roads,streets,false);
            city.Education.Enroll(zones.Marked); city.Sanitation.Refresh(zones.Marked); city.Safety.Refresh(zones.Marked);
            city.Aviation.Bind(zones,streets);
            var terminal=city.Aviation.Data.fields.Single();
            terminal.time=4.7f;
            if (!terminal.Connected) throw new InvalidOperationException("Meridian needs airport road access");
            budget.Quality.Bind(roads,null); budget.Assess(zones.Marked);
            city.Demand.Assess(zones,city.People); city.Demand.Sample(0);
            city.Views.places[0]=new CityViews.Bookmark {set=true,name="Downtown",focus=Vector3.zero,zoom=32,yaw=28,pitch=42};
            city.Views.places[1]=new CityViews.Bookmark {set=true,name="Runway",focus=terminal.center,zoom=20,yaw=12,pitch=43};
            city.Views.places[2]=new CityViews.Bookmark {set=true,name="Westfield",focus=new Vector3(-32,0,0),zoom=26,yaw=296,pitch=43};
            return city;
        }
    }
}
