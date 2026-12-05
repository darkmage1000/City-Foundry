#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityEducationChecks
    {
        [MenuItem("City Foundry/Tests/Check school enrollment")]
        public static void Run()
        {
            void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
            var schools = new CityEducation();
            var roads = new RoadNetwork();
            roads.Place(Interstate.Gate, Interstate.StarterEnd);
            WaterfrontChecks.ConnectCoast(roads);
            var zoning = new LotZoning();
            zoning.Survey(roads);
            foreach (var type in new[]{BuildTool.Residential, BuildTool.Residential, BuildTool.Residential, BuildTool.Residential,
                BuildTool.Power,BuildTool.Water,BuildTool.Sewage,BuildTool.Elementary,BuildTool.Middle,BuildTool.High,BuildTool.College})
                Check(zoning.Mark(zoning.Available.First(l=>l.Accepts(type)),type,0), "Place " + type);
            zoning.Grow(10);
            new StreetRoutes().Rebuild(roads,zoning);
            schools.Enroll(zoning.Marked);
            foreach (var level in CityEducation.Levels)
                Check(schools.Demand(level) == 1 && schools.Enrolled(level) == 1 && schools.Capacity(level) == CityEducation.Seats(level),
                    "Real street access and utility service for " + level);
            var budget = new CityBudget();
            budget.Assess(zoning.Marked);
            int enrolledTax=(5280-12*zoning.Marked.Where(l=>l.Use==BuildTool.Residential).Sum(l=>l.Value.NoisePenalty)+5)/10;
            Check(budget.MonthlyTax == enrolledTax && zoning.Marked.Take(4).All(l=>l.Value.SchoolBonus==10), "Enrollment increases serviced home assessments");
            schools.Advance(0,zoning.Marked);
            Check(schools.Term == 1 && schools.SecondsLeft == 90, "Planning mode holds term clock");
            schools.Advance(90,zoning.Marked);
            Check(schools.Term == 2 && schools.Graduates == 1 && zoning.Marked[0].StudentLevel == BuildTool.Middle, "Term progression");
            schools.Advance(180,zoning.Marked);
            Check(schools.Term == 4 && schools.Graduates == 3 && zoning.Marked[0].StudentLevel == BuildTool.College, "Accelerated terms");
            zoning.UndoLastLot(roads);
            new StreetRoutes().Rebuild(roads,zoning);
            schools.Enroll(zoning.Marked);
            budget.Assess(zoning.Marked);
            Check(zoning.Marked[0].Campus == null && budget.MonthlyTax == enrolledTax-12 && schools.Capacity(BuildTool.College) == 0,
                "Removing campus releases students and property bonus");

            var homes = new List<BuildingLot>();
            BuildingLot Add(BuildTool type, float x)
            {
                var lot = new BuildingLot(Vector3.right * x,Vector3.right,Vector3.forward,2);
                lot.Mark(type,0); lot.Grow(10); lot.StreetDistrict = 1; lot.Supply = Supply.All;
                homes.Add(lot);
                return lot;
            }
            schools = new CityEducation();
            for (int i = 0; i < 52; i++) Add(BuildTool.Residential, 0);
            var campus = Add(BuildTool.Elementary,33);
            schools.Enroll(homes);
            Check(schools.Enrolled(BuildTool.Elementary) == 0, "Outside catchment");
            campus = Add(BuildTool.Elementary,4);
            campus.StreetDistrict = 2;
            schools.Enroll(homes);
            Check(schools.Enrolled(BuildTool.Elementary) == 0, "Disconnected network");
            campus.StreetDistrict = 1; campus.Supply = Supply.Power;
            schools.Enroll(homes);
            Check(schools.Enrolled(BuildTool.Elementary) == 0, "Unserved campus closed");
            schools.Advance(50,homes);
            campus.Supply = Supply.All;
            schools.Enroll(homes);
            Check(schools.Demand(BuildTool.Elementary) == 13 && campus.SeatsUsed == 12 && homes[48].Campus == null, "Limited seats");
            schools.Advance(40,homes);
            Check(homes[0].StudentLevel == BuildTool.Elementary && schools.Graduates == 0, "Partial attendance below half a term");
            Add(BuildTool.Elementary,3);
            schools.Enroll(homes);
            Check(schools.Enrolled(BuildTool.Elementary) == 13, "Second campus serves waiting student");
            Debug.Log("SCHOOL ENROLLMENT AND GRADUATION VERIFIED");
        }
    }
}
#endif
