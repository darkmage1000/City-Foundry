#if UNITY_EDITOR
using System;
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
            var well=Field(-12,7,BuildTool.Water);
            var treatment=Field(-4,7,BuildTool.Sewage);
            zoning.Grow(20); graph.Rebuild(roads,zoning);
            Check(home.Supply==Supply.None && zoning.Utilities.Power.Capacity==16,"remote plant isolated");
            Vector3 street=RoadNetwork.World(new(-8,0));
            var links=zoning.Links;
            void Link(BuildTool kind,Vector3 a,Vector3 b)
            {
                Check(links.Place(kind,a,b),"place utility span");
                graph.Rebuild(roads,zoning);
            }
            Link(BuildTool.Line,plant.Socket,street);
            Check(home.Supply==Supply.Power,"power-only connection");
            Check(!links.Place(BuildTool.Line,street,plant.Socket),"reverse duplicate");
            var tap=(street+plant.Socket)*.5f;
            Link(BuildTool.Line,well.Socket,tap);
            Link(BuildTool.Line,treatment.Socket,tap);
            Check(zoning.Utilities.Water.Capacity==12 && zoning.Utilities.Sewage.Capacity==12,"powered field facilities");
            Check(home.Supply==Supply.Power,"power poles never transmit water");
            Link(BuildTool.Trench,well.Socket,street);
            Check(home.Supply==(Supply.Power|Supply.Water),"water available without treatment");
            Link(BuildTool.Trench,treatment.Socket,street);
            Check(home.Supply==Supply.All,"sewer reaches treatment through independent fluid network");
            links.Undo(BuildTool.Trench); graph.Rebuild(roads,zoning);
            Check(home.Supply==(Supply.Power|Supply.Water),"undo sewage trench retains other services");
            links.Undo(BuildTool.Line); links.Undo(BuildTool.Line); graph.Rebuild(roads,zoning);
            Check(home.Supply==Supply.Power && zoning.Utilities.Water.Capacity==0,"unpowered water works stop supplying");
            Check(!links.Place(BuildTool.Line,tap,tap),"zero-length span");
            Check(zoning.FieldSite(new(-8,7),roads)==null && zoning.FieldSite(new(-9,0),roads)==null,"field placement collisions");
            // Cross a live line in its interior without tapping it.
            var isolated = Field(-16,3,BuildTool.Water);
            zoning.Grow(30);
            Link(BuildTool.Line,isolated.Socket,new Vector3(-8,0,12));
            Check(isolated.Supply==Supply.None,"crossing without endpoint is isolated");
            Check(links.Snap(BuildTool.Line,plant.Center,roads,zoning)==plant.Socket,"facility socket snapping");
            Debug.Log("UTILITY CONNECTIONS VERIFIED");
        }
    }
}
#endif
