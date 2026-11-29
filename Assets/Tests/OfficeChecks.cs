#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class OfficeChecks
    {
        [MenuItem("City Foundry/Tests/Check educated employment")]
        public static void Run()
        {
            void Check(bool ok,string message) { if (!ok) throw new Exception(message); }
            var roads=new RoadNetwork();
            roads.Place(Interstate.Gate,Interstate.StarterEnd);
            WaterfrontChecks.ConnectCoast(roads);
            var zoning=new LotZoning();
            zoning.Survey(roads);
            var residents=new Residents();
            var routes=new StreetRoutes();
            var education=new CityEducation();
            var budget=new CityBudget();
            BuildingLot Place(BuildTool use)
            {
                var lot=zoning.Available.First(l=>l.Accepts(use));
                Check(zoning.Mark(lot,use,0),"Place "+use);
                return lot;
            }
            void Refresh()
            {
                zoning.Grow(20);
                routes.Rebuild(roads,zoning);
                residents.Refresh(zoning,roads,routes,false);
                education.Enroll(zoning.Marked);
                budget.Assess(zoning.Marked);
            }
            for (int i=0;i<4;i++) Place(BuildTool.Residential);
            foreach (var use in new[]{BuildTool.Power,BuildTool.Water,BuildTool.Sewage,BuildTool.High,BuildTool.College})
                Place(use);
            for (int i=0;i<4;i++) Place(BuildTool.Commercial);
            var office=Place(BuildTool.Office);
            var tower=Place(BuildTool.OfficeTower);
            Refresh();
            Check(office.Employees==0 && tower.Employees==0 && residents.People.All(r=>r.Work.Use==BuildTool.Commercial),
                "School enrollment alone does not qualify a worker");
            int shops=budget.Revenue(BuildTool.Commercial);
            education.Advance(CityEducation.TermSeconds,zoning.Marked);
            residents.AssignJobs(); budget.Assess(zoning.Marked);
            var clerk=residents.People[2]; var engineer=residents.People[3];
            Check(clerk.Home.Diploma==BuildTool.High && clerk.Work==office && office.Employees==1,"High school graduate promoted");
            Check(engineer.Home.Diploma==BuildTool.College && engineer.Work==tower && tower.Employees==1,"College graduate promoted");
            Check(engineer.Occupation=="Project engineer" && residents.Workplace(engineer).StartsWith("Office tower"),"Inspector names the specialist job");
            Check(budget.Revenue(BuildTool.Commercial)>shops && budget.Rate(BuildTool.OfficeTower)==budget.Rate(BuildTool.Commercial),"Staffed offices pay business tax");
            Check(office.Supply==Supply.All && tower.Supply==Supply.All && zoning.PeakSize==10,"Utilities and city growth");
            bool worked=false;
            for(int i=0;i<1600;i++)
            {
                residents.Step(.1f);
                worked |= engineer.Site==tower && engineer.Task=="Working a shift" && engineer.CarInGarage;
            }
            Check(worked,"Commute and park at the tower");
            education.Advance(CityEducation.TermSeconds,zoning.Marked); residents.AssignJobs();
            Check(clerk.Work==tower && engineer.Home.Diploma==BuildTool.College,"Degree persists and opens the higher tier");

            // Stress hiring caps across multiple buildings, then remove the tower and refill remaining jobs.
            for (int i=0;i<16;i++) Place(BuildTool.Residential);
            Refresh();
            foreach (var r in residents.People) r.Home.Diploma=BuildTool.College;
            residents.AssignJobs();
            Check(tower.Employees==12 && office.Employees==4 && residents.People.Count(r=>r.Work==tower)==12,"Physical job limits");
            for (int i=0;i<17;i++) zoning.UndoLastLot(roads);
            Refresh();
            Check(residents.People.All(r=>r.Work==office) && office.Employees==4,"Workers reassigned after tower removal");
            Check(CityBudget.UnitPrice(BuildTool.Office)==1400 && CityBudget.UnitPrice(BuildTool.OfficeTower)==4800,"Zoning charges");
            Debug.Log("EDUCATED EMPLOYMENT, OFFICE COMMUTES AND TAXES VERIFIED");
        }
    }
}
#endif
