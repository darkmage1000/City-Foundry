using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum Need { Housing, Shops, Offices, Power, Water, Sewage }

    internal sealed partial class CityDemand
    {
        public const int Count=6, Interval=5, Window=6*CityBudget.MonthSeconds, Samples=Window/Interval+1;
        public static readonly string[] Names={"Housing","Shops","Offices","Power","Water","Sewage"};
        public static readonly int[] Colors={0xa7cf92,0x7ec5e5,0xb0a1e1,0xf0c36a,0x65d2c9,0xe19a7d};
        public sealed class Reading
        {
            public int Score, Level;
            public string Detail, Action;
            public BuildTool Tool;
        }
        sealed class District { public int Homes, Shops, Vacancies, Jobseekers; }
        readonly Reading[] readings=new Reading[Count];
        readonly int[,] history=new int[Samples,Count];
        int newest=-1, newPriority=-1, rising;
        public int SampleCount { get; private set; }
        public double Now { get; private set; }
        public int LastSample { get; private set; }
        public int Revision { get; private set; }
        public int NoticeVersion { get; private set; }
        public int NewCount { get; private set; }
        public Need LatestNotice { get; private set; }
        public int Active { get; private set; }
        public Need Top { get; private set; }
        public Reading this[Need need] => readings[(int)need];
        public CityDemand() { for(int i=0;i<Count;i++) readings[i]=new Reading(); }

        public void Assess(LotZoning zoning,Residents residents)
        {
            var districts=new Dictionary<int,District>();
            District At(int id)
            {
                if (!districts.TryGetValue(id,out var d)) districts[id]=d=new District();
                return d;
            }
            int homes=0, shops=0, plannedHomes=0, plannedShops=0, plannedOffices=0;
            int powerSites=0, waterSites=0, sewageSites=0;
            int officeVacancies=0, towerVacancies=0, officeSeekers=0, towerSeekers=0;
            foreach (var lot in zoning.Marked)
            {
                if (!lot.Completed)
                {
                    plannedHomes+=UrbanDensity.Homes(lot.Use);
                    plannedShops+=UrbanDensity.Shops(lot.Use);
                    if (Offices.IsOffice(lot.Use)) plannedOffices++;
                    if (Renewables.Generator(lot.Use)) powerSites++;
                    if (lot.Use==BuildTool.Water) waterSites++;
                    if (WaterQuality.Treats(lot.Use)) sewageSites++;
                    continue;
                }
                var d=At(lot.StreetDistrict);
                switch(lot.Use)
                {
                    case BuildTool.Apartments: case BuildTool.Residential:
                        int units=UrbanDensity.Homes(lot.Use); homes+=units; d.Homes+=units; break;
                    case BuildTool.ShoppingCenter: case BuildTool.Commercial:
                        int stores=UrbanDensity.Shops(lot.Use); shops+=stores; d.Shops+=stores; d.Vacancies+=stores-lot.Employees; break;
                    case BuildTool.Farm: case BuildTool.Logging: case BuildTool.Mine: case BuildTool.OilField:
                    case BuildTool.Industrial: d.Vacancies+=Residents.Bays(lot)-lot.Employees; break;
                    case BuildTool.Office: officeVacancies+=Offices.Seats(lot.Use)-lot.Employees; break;
                    case BuildTool.OfficeTower: towerVacancies+=Offices.Seats(lot.Use)-lot.Employees; break;
                }
            }
            foreach (var r in residents.People)
            {
                if (r.Work==null) At(r.Home.StreetDistrict).Jobseekers++;
                int qualification=Offices.Qualification(r.Home);
                if (qualification==0 || (r.Work!=null && Offices.Tier(r.Work.Use)>=qualification)) continue;
                if (qualification==2) towerSeekers++; else officeSeekers++;
            }
            int housingGap=0, shopGap=0;
            foreach (var d in districts.Values)
            {
                housingGap+=Mathf.Max(0,d.Vacancies-d.Jobseekers);
                shopGap+=Mathf.Max(0,(d.Homes+3)/4-d.Shops);
            }
            newPriority=-1; rising=0;
            int starter=Mathf.Max(0,4-homes);
            string housing=starter>housingGap ? $"Starter neighborhood: {homes} of 4 homes open." :
                $"{homes} homes. {housingGap} more workers needed to fill local shop and factory jobs.";
            Set(Need.Housing,Gap(Mathf.Max(starter,housingGap)),housing+Building(plannedHomes),"Zone housing",BuildTool.Residential);
            Set(Need.Shops,Gap(shopGap),$"{shops} shops for {homes} homes. Target: one shop per four homes in each street district. Short by {shopGap}."+Building(plannedShops),"Zone shops",BuildTool.Commercial);
            bool tower=towerSeekers>0 && towerSeekers>=officeSeekers;
            bool access=tower ? towerVacancies>0 : officeVacancies>0;
            string detail=$"{officeSeekers} high-school and {towerSeekers} college graduates need a job at their qualification level.";
            if (officeSeekers+towerSeekers>0 && access) detail+=" Suitable positions are vacant. Check return routes.";
            Set(Need.Offices,Gap(officeSeekers+towerSeekers),detail+Building(plannedOffices),
                access && officeSeekers+towerSeekers>0 ? "Connect streets" : tower ? "Zone high-rises" : "Zone offices",
                access && officeSeekers+towerSeekers>0 ? BuildTool.Road : tower ? BuildTool.OfficeTower : BuildTool.Office);
            Utility(Need.Power,zoning.Utilities.Power,BuildTool.Power,BuildTool.Line,0,powerSites);
            if (zoning.Utilities.Quality.ExposedHomes>0 && zoning.Utilities.Water.Served==zoning.Utilities.Water.Demand)
                Set(Need.Water,85,$"{zoning.Utilities.Quality.ExposedHomes} homes draw contaminated water. Place intakes upstream or upgrade sewage treatment.","Build reclamation",BuildTool.Reclamation);
            else Utility(Need.Water,zoning.Utilities.Water,BuildTool.Water,BuildTool.Trench,zoning.Count(BuildTool.Water)*CityServices.WaterCapacity,waterSites);
            Utility(Need.Sewage,zoning.Utilities.Sewage,BuildTool.Sewage,BuildTool.Trench,zoning.Count(BuildTool.Sewage)*CityServices.TreatmentCapacity+zoning.Count(BuildTool.Reclamation)*WaterQuality.ReclaimedCapacity,sewageSites);
            if (newPriority>=0) { NewCount=rising; NoticeVersion++; }
            Active=0; int best=-1;
            for(int i=0;i<Count;i++)
            {
                var r=readings[i];
                if(r.Level==0) continue;
                Active++;
                int priority=Priority((Need)i,r);
                if(priority>best) { best=priority; Top=(Need)i; }
            }
        }

        static string Building(int n) => n>0 ? $" Under construction: {n}." : "";
        static int Gap(int n) => n==0 ? 0 : Mathf.Min(100,55+11*n);
        static int Priority(Need need,Reading r) => r.Level*1000 + r.Score*2 + (need>=Need.Power ? 1 : 0);

        void Utility(Need need, CityServices.Meter meter, BuildTool facility, BuildTool link, int installed, int underConstruction)
        {
            int missing=meter.Demand-meter.Served;
            bool network=missing>0 && meter.Capacity>=meter.Demand;
            int score=missing>0 ? 85+Mathf.CeilToInt(15f*missing/meter.Demand) :
                Mathf.RoundToInt(75*Mathf.InverseLerp(.6f,1f,meter.PeakLoad));
            string detail=$"{meter.Served}/{meter.Demand} units served. City capacity: {meter.Capacity}. ";
            detail+=network ? "Capacity exists elsewhere. Check network connections." : missing>0 ?
                (need==Need.Power ? "More generating capacity is needed." : "Check that the works are powered and connected.") :
                meter.Demand==0 ? "No current draw." : $"Busiest network: {Mathf.RoundToInt(100*meter.PeakLoad)}% in use.";
            string action = network ? (need==Need.Power ? "Lay power lines" : "Lay pipes") :
                need==Need.Power ? "Build power plant" : need==Need.Water ? "Build water works" : "Build treatment";
            BuildTool tool=network ? link : facility;
            if (!network && missing>0 && installed>=meter.Demand)
            {
                detail=$"{meter.Served}/{meter.Demand} units served. Installed works could supply {installed}, but some are unpowered.";
                var power=this[Need.Power];
                tool=power.Tool; action=power.Action;
            }
            Set(need,score,detail+Building(underConstruction),action,tool);
        }

        void Set(Need need,int score,string detail,string action,BuildTool tool)
        {
            var r=this[need];
            int old=r.Level;
            int level=score>=85 || (old==2 && score>=75) ? 2 : score>=55 || (old>=1 && score>=40) ? 1 : 0;
            if (score!=r.Score) Revision++;
            r.Score=score; r.Detail=detail; r.Action=action; r.Tool=tool; r.Level=level;
            int priority=Priority(need,r);
            if (level>old)
            {
                rising++;
                if(priority>newPriority) { LatestNotice=need; newPriority=priority; }
            }
        }

        public void Sample(double cityTime)
        {
            Now=cityTime;
            if (SampleCount==0) Record(0);
            while (LastSample+Interval<=Now) Record(LastSample+Interval);
        }
        void Record(int time)
        {
            newest=(newest+1)%Samples;
            for(int i=0;i<Count;i++) history[newest,i]=readings[i].Score;
            SampleCount=Mathf.Min(Samples,SampleCount+1);
            LastSample=time; Revision++;
        }
        public int Past(Need need,int ago) => history[(newest-ago+Samples)%Samples,(int)need];
    }
}
