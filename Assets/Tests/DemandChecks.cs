#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class DemandChecks
    {
        [MenuItem("City Foundry/Tests/Check planning demand")]
        public static void Run()
        {
            void Check(bool ok,string message) { if(!ok) throw new Exception(message); }
            var zoning=new LotZoning();
            var roads=new RoadNetwork();
            roads.Place(Interstate.Gate,Interstate.StarterEnd);
            roads.Place(new(0,8),new(8,8));
            zoning.Survey(roads);
            var residents=new Residents();
            var routes=new StreetRoutes();
            var city=new CityDemand();
            void Refresh()
            {
                routes.Rebuild(roads,zoning);
                residents.Refresh(zoning,roads,routes,false);
                city.Assess(zoning,residents);
            }
            BuildingLot Place(BuildTool tool,bool island=false)
            {
                var lot=zoning.Available.First(l=>(l.Center.x>0)==island);
                Check(zoning.Mark(lot,tool,0),"Place "+tool);
                return lot;
            }
            Refresh(); city.Sample(0);
            Check(city.Active==1 && city.Top==Need.Housing && city[Need.Housing].Score>85,"Starter homes");
            int starter=city[Need.Housing].Score;
            var graduate=Place(BuildTool.Residential);
            for(int i=0;i<3;i++) Place(BuildTool.Residential);
            city.Assess(zoning,residents);
            Check(city[Need.Housing].Detail.Contains("Under construction: 4"),"Identify queued homes");
            zoning.Grow(20); Refresh(); city.Sample(5);
            Check(city[Need.Housing].Score==0 && city[Need.Shops].Level==1,"Homes ease demand and need a shop");
            Check(city[Need.Power].Level==2 && city[Need.Power].Tool==BuildTool.Power && city.NewCount>=3,"Power, water and sewage report loss of supply");
            int notices=city.NoticeVersion;
            Refresh(); city.Sample(5);
            Check(city.NoticeVersion==notices && city.SampleCount==2 && city.Past(Need.Housing,1)==starter,"Stable alerts and paused history");
            Place(BuildTool.Power,true); Place(BuildTool.Commercial,true);
            zoning.Grow(20); Refresh();
            Check(city[Need.Power].Tool==BuildTool.Line && city[Need.Shops].Score>0 && city[Need.Housing].Score>0,"Stranded utilities, shops and job vacancies");
            Place(BuildTool.Power); Place(BuildTool.Commercial);
            zoning.Grow(20); Refresh(); city.Sample(10);
            Check(city[Need.Power].Level==0 && city[Need.Shops].Level==0 && city.Past(Need.Power,1)==100,"Connected supplies resolve shortages");
            graduate.Diploma=BuildTool.College; Refresh();
            Check(city[Need.Offices].Level>0 && city[Need.Offices].Tool==BuildTool.OfficeTower,"Graduate needs a professional job");
            Place(BuildTool.OfficeTower,true);
            zoning.Grow(20); Refresh();
            Check(city[Need.Offices].Tool==BuildTool.Road,"Vacant but unreachable office");
            Place(BuildTool.OfficeTower); zoning.Grow(20); Refresh();
            Check(city[Need.Offices].Level==0,"Professional employed");
            zoning.UndoLastLot(roads); Refresh();
            Check(city[Need.Offices].Level>0,"Need can alert again after recovery");
            // A completed waterfront pump without electricity should point to power, not another pump.
            Check(roads.Place(new(19,5),new(19,12)),"Isolated coastal street");
            zoning.Survey(roads);
            var pump=zoning.Available.First(l=>l.WaterfrontFrontage);
            Check(zoning.Mark(pump,BuildTool.Water,0),"Place waterfront pump");
            zoning.Grow(20); Refresh();
            Check(city[Need.Water].Detail.Contains("unpowered") && city[Need.Water].Tool==BuildTool.Line,"Explain offline water capacity");
            var power=zoning.Utilities.Power;
            void Load(int units)
            {
                power.Clear();
                power.Add(new CityServices.Meter { Capacity=100,Demand=units,Served=units });
                city.Assess(zoning,residents);
            }
            Load(96);
            Check(city[Need.Power].Level==1,"Warn before running out of capacity");
            notices=city.NoticeVersion;
            Load(85); Load(96);
            Check(city.NoticeVersion==notices,"Hysteresis prevents repeated alerts");
            Load(70); Check(city[Need.Power].Level==0,"Healthy reserve clears alert");
            city.Sample(200);
            Check(city.SampleCount==CityDemand.Samples && city.LastSample==200,"Keep six months of samples");
            Debug.Log("CITY DEMAND, ALERTS AND HISTORY VERIFIED");
        }
    }
}
#endif
