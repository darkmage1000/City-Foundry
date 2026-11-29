#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class UtilityNetworkChecks
    {
        [MenuItem("City Foundry/Tests/Check utility connections")]
        public static void Run()
        {
            void Check(bool ok, string name) { if (!ok) throw new Exception(name); }
            var roads = new RoadNetwork();
            roads.Place(new(-16,0),new(0,0));
            var zoning = new LotZoning();
            var graph = new StreetRoutes();
            zoning.Survey(roads);
            var home = zoning.Available[0];
            zoning.Mark(home,BuildTool.Residential,0);
            BuildingLot Field(int x,int z,BuildTool use)
            {
                var site=zoning.FieldSite(new(x,z),roads);
                Check(site!=null && zoning.MarkField(site,use,0,roads),"place field facility");
                return site;
            }
            var plant=Field(-8,7,BuildTool.Power);
            BuildingLot OnBank(int z, BuildTool use)
            {
                Check(roads.Place(new(19,z),new(19,z+2)),"Lay a separate bank road");
                zoning.Survey(roads);
                var site = zoning.Available.First(l => l.WaterfrontFrontage && l.StreetAddress.z >= z*4 && l.StreetAddress.z <= (z+2)*4);
                Check(zoning.Mark(site,use,0),"Waterfront facility");
                return site;
            }
            var well=OnBank(4,BuildTool.Water);
            var treatment=OnBank(9,BuildTool.Sewage);
            zoning.Grow(20); graph.Rebuild(roads,zoning);
            Check(home.Supply==Supply.None && zoning.Utilities.Power.Capacity==CityServices.PlantCapacity,"remote plant isolated");
            Vector3 street=RoadNetwork.World(new(-8,0));
            var links=zoning.Links;
            void Link(BuildTool kind,Vector3 a,Vector3 b)
            {
                Check(links.Place(kind,a,b,roads.Land),"place utility span");
                graph.Rebuild(roads,zoning);
            }
            Link(BuildTool.Line,plant.Socket,street);
            Check(home.Supply==Supply.Power,"power-only connection");
            Check(!links.Place(BuildTool.Line,street,plant.Socket,roads.Land),"reverse duplicate");
            var tap=(street+plant.Socket)*.5f;
            Link(BuildTool.Line,well.Socket,tap);
            Link(BuildTool.Line,treatment.Socket,tap);
            Check(zoning.Utilities.Water.Capacity==CityServices.WaterCapacity && zoning.Utilities.Sewage.Capacity==CityServices.TreatmentCapacity,"powered waterfront facilities");
            Check(home.Supply==Supply.Power,"power poles never transmit water");
            Link(BuildTool.Trench,well.Socket,street);
            Check(home.Supply==(Supply.Power|Supply.Water),"water available without treatment");
            Link(BuildTool.Trench,treatment.Socket,street);
            Check(home.Supply==Supply.All,"sewer reaches treatment through independent fluid network");
            links.Undo(BuildTool.Trench); graph.Rebuild(roads,zoning);
            Check(home.Supply==(Supply.Power|Supply.Water),"undo sewage trench retains other services");
            links.Undo(BuildTool.Line); links.Undo(BuildTool.Line); graph.Rebuild(roads,zoning);
            Check(home.Supply==Supply.Power && zoning.Utilities.Water.Capacity==0,"unpowered water works stop supplying");
            Check(!links.Place(BuildTool.Line,tap,tap,roads.Land),"zero-length span");
            Check(zoning.FieldSite(new(-8,7),roads)==null && zoning.FieldSite(new(-9,0),roads)==null,"field placement collisions");
            // Cross a live line in its interior without tapping it.
            var isolated = OnBank(13,BuildTool.Water);
            zoning.Grow(30);
            Link(BuildTool.Line,isolated.Socket,new Vector3(-8,0,12));
            Check(isolated.Supply==Supply.None,"crossing without endpoint is isolated");
            Check(links.Snap(BuildTool.Line,plant.Center,roads,zoning)==plant.Socket,"facility socket snapping");
            CheckNeighborhoodCapacity();
            Debug.Log("UTILITY CONNECTIONS AND NEIGHBORHOOD CAPACITY VERIFIED");
        }

        static void CheckNeighborhoodCapacity()
        {
            var services = new CityServices();
            var lots = new List<BuildingLot>();
            var district = new Dictionary<BuildingLot, int>();

            void Add(BuildTool use)
            {
                var lot = new BuildingLot(Vector3.right * lots.Count * 8, Vector3.right, Vector3.forward, 3);
                lot.Mark(use, 0);
                lot.Grow(10);
                lots.Add(lot);
                district.Add(lot, 1);
            }

            void AddFacilities()
            {
                Add(BuildTool.Power);
                Add(BuildTool.Water);
                Add(BuildTool.Sewage);
            }

            AddFacilities();
            for (int i = 0; i < 121; i++) Add(BuildTool.Residential);
            services.Recalculate(lots, district, district);
            if (services.Power.Capacity != 160 || services.Power.Served != 123 ||
                lots.Count(lot => lot.Use == BuildTool.Residential && lot.Supply == Supply.All) != 120 ||
                lots[lots.Count - 1].Supply != Supply.Power)
                throw new Exception("Expected one facility set to fully serve 120 homes.");

            AddFacilities();
            services.Recalculate(lots, district, district);
            if (services.Power.Capacity != 320 || services.Water.Capacity != 240 || services.Sewage.Capacity != 240 ||
                lots.Any(lot => lot.Use == BuildTool.Residential && lot.Supply != Supply.All))
                throw new Exception("Expected a second facility set to double capacity and serve the waiting home.");
        }
    }
}
#endif
