#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CitySafetyChecks
    {
        sealed class Dice : System.Random
        {
            public double Roll = .99;
            public override double NextDouble() => Roll;
        }

        [MenuItem("City Foundry/Tests/Check public safety")]
        public static void Run()
        {
            void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
            var dice = new Dice();
            var safety = new CitySafety(dice);
            var lots = new List<BuildingLot>();
            BuildingLot Add(BuildTool type, float x)
            {
                var lot = new BuildingLot(Vector3.right * x, Vector3.right, Vector3.forward, 2);
                lot.Mark(type, 0); lot.Grow(20); lot.StreetDistrict = 1; lot.Supply = Supply.All;
                lots.Add(lot);
                return lot;
            }
            var a = Add(BuildTool.Residential, 0);
            var b = Add(BuildTool.Commercial, 5);
            var fire = Add(BuildTool.Firehouse, 4);
            var remote = Add(BuildTool.Police, 50);
            var budget = new CityBudget();
            safety.SetIncident(a, Incident.Fire); safety.SetIncident(b, Incident.Fire);
            safety.Refresh(lots);
            budget.Assess(lots);
            Check(safety.Active == 2 && budget.MonthlyTax == 0, "Interrupted properties stop paying tax");
            safety.Advance(0, lots);
            Check(a.Responder == null && b.Responder == null, "Pause freezes dispatch");
            safety.Advance(5, lots);
            Check((a.Responder == fire) != (b.Responder == fire), "One crew per call");
            safety.Advance(20, lots);
            budget.Assess(lots);
            Check(safety.Active == 0 && budget.MonthlyTax == 370, "Crew clears queue and tax resumes");
            fire.Supply = Supply.Power;
            safety.Refresh(lots);
            Check(!CitySafety.HasCover(a,BuildTool.Firehouse), "Fire station needs water");
            safety.SetIncident(a, Incident.Fire);
            safety.Advance(35, lots);
            Check(a.Incident == Incident.Repairs, "Uncontrolled fire damages lot");
            safety.Advance(45, lots);
            Check(a.Incident == Incident.None, "Reconstruction reopens lot");
            safety.SetIncident(b, Incident.Crime);
            safety.Advance(5, lots);
            Check(b.Responder == null, "Coverage radius");
            var police = Add(BuildTool.Police, 2);
            police.StreetDistrict = 2;
            safety.Refresh(lots);
            safety.Advance(5, lots);
            Check(b.Responder == null, "Disconnected station cannot dispatch");
            police.StreetDistrict = 1;
            safety.Refresh(lots);
            safety.Advance(5, lots);
            Check(b.Responder == police, "Police dispatch");
            lots.Remove(police);
            safety.Refresh(lots);
            Check(b.Responder == null, "Removing station releases assignment");
            lots.Add(police);
            var clinic = Add(BuildTool.Clinic, 9);
            safety.Refresh(lots);
            safety.SetIncident(a, Incident.Illness);
            safety.Advance(15, lots);
            Check(a.Incident == Incident.None && b.Incident == Incident.None, "Medical and police response");
            lots.Remove(clinic);
            lots.Remove(remote);
            lots.Remove(b);
            a.Supply = Supply.None;
            safety.Refresh(lots);
            safety.SetIncident(a, Incident.Illness);
            dice.Roll = .2;
            safety.Advance(45, lots);
            Check(a.Incident == Incident.Death && safety.Deaths == 1, "Untreated illness can cause a death");
            var cemetery = Add(BuildTool.Cemetery, 8);
            cemetery.Supply = Supply.None;
            safety.Refresh(lots);
            safety.Advance(15, lots);
            Check(a.Incident == Incident.None && safety.Deaths == 1, "Deathcare reopens lot and preserves death record");

            var rolls = new Dice();
            var plain = new CitySafety(rolls);
            a.Supply = Supply.All;
            var single = new List<BuildingLot>{a};
            foreach (var pair in new[]{(.001, Incident.Fire), (.009, Incident.Crime), (.016, Incident.Illness), (.023, Incident.Death)})
            {
                a.Incident = Incident.None;
                a.NextRiskTick = 0;
                plain.Refresh(single);
                rolls.Roll = pair.Item1;
                plain.Advance(5,single);
                Check(a.Incident == pair.Item2, "Generate " + pair.Item2);
            }
            var roads = new RoadNetwork();
            roads.Place(Interstate.Gate, Interstate.StarterEnd);
            WaterfrontChecks.ConnectCoast(roads);
            var zoning = new LotZoning();
            zoning.Survey(roads);
            foreach (var use in new[] { BuildTool.Residential, BuildTool.Power, BuildTool.Water, BuildTool.Sewage,
                BuildTool.Firehouse, BuildTool.Police, BuildTool.Clinic, BuildTool.Cemetery })
                Check(zoning.Mark(zoning.Available.First(l=>l.Accepts(use)), use, 0), "Place public service");
            zoning.Grow(20);
            new StreetRoutes().Rebuild(roads,zoning);
            safety.Refresh(zoning.Marked);
            for (int i = 4; i < zoning.Marked.Count; i++)
                Check(CitySafety.Online(zoning.Marked[i]) && CitySafety.HasCover(zoning.Marked[0],zoning.Marked[i].Use),
                    "Address and utilities activate " + zoning.Marked[i].Use);
            Check(zoning.Utilities.Power.Demand == 6 && zoning.Utilities.Water.Demand == 3 && zoning.Utilities.Sewage.Demand == 2,
                "Civic operating requirements are billed to the service networks");
            Debug.Log("CITY INCIDENTS AND EMERGENCY SERVICES VERIFIED");
        }
    }
}
#endif
