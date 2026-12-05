#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class PollutionChecks
    {
        sealed class FixedRoll : System.Random
        {
            public override double NextDouble() => .045;
        }

        [MenuItem("City Foundry/Tests/Check industrial pollution")]
        public static void Run()
        {
            void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
            var city = new CityBudget();
            var sites = new List<BuildingLot>();
            BuildingLot Add(BuildTool use, float x, bool built = true)
            {
                var lot = new BuildingLot(new Vector3(x, 0, -10), Vector3.right, Vector3.forward, 2);
                lot.Mark(use, 0);
                if (built) lot.Grow(30);
                lot.Supply = Supply.All;
                sites.Add(lot);
                return lot;
            }
            var near = Add(BuildTool.Residential, -14);
            var far = Add(BuildTool.Residential, 60);
            var oil = Add(BuildTool.OilField, -10, false);
            city.Assess(sites);
            Check(near.Pollution == 0 && city.Pollution.At(near.Center, true) == 90, "Planned pollution visible before construction");
            Check(near.Value.Assessed == far.Value.Assessed, "Blueprints do not penalize homes");
            oil.Grow(30);
            oil.FreightIdle = true;
            city.Assess(sites);
            int idle = near.Pollution;
            Check(idle > 0 && idle < 30, "Idle sites have reduced emissions");
            oil.FreightIdle = false;
            city.Assess(sites);
            Check(near.Pollution == 90 && near.Value.IndustryPenalty == 27 && far.Pollution == 0 &&
                far.Value.Assessed == 1200, "Distance changes assessments and leaves a safe buffer");
            new CitySafety(new FixedRoll()).Advance(5, sites);
            Check(near.Incident == Incident.Illness && far.Incident == Incident.None, "Equal health rolls at different exposures");
            var farm = Add(BuildTool.Farm, -18);
            city.Assess(sites);
            Check(near.Pollution == 100, "Nearby plumes add together and saturate at 100");
            sites.Remove(oil);
            city.Assess(sites);
            Check(near.Pollution == 10, "Removing a source preserves the other plume");
            var preview = CityPollution.Profile(BuildTool.Mine);
            int before = city.Pollution.At(near.Center, true, preview.At(oil.Center, near.Center));
            Add(BuildTool.Mine, -10);
            city.Assess(sites);
            Check(near.Pollution == before, "Mine placement forecast matches the completed site");
            int lastPeak = 0, lastRadius = 0;
            foreach (var use in new[] { BuildTool.Farm, BuildTool.Logging, BuildTool.Industrial, BuildTool.Mine, BuildTool.OilField })
            {
                var p = CityPollution.Profile(use);
                Check(p.Peak > lastPeak && p.Radius > lastRadius && p.At(Vector3.zero, Vector3.right*p.Radius) == 0, "Distinct industrial footprints");
                lastPeak = p.Peak; lastRadius = p.Radius;
            }
            city.Pollution.Weather=CoastalWeather.At(3);
            city.Assess(sites);
            var downwind=oil.Center+Vector3.left*40; var upwind=oil.Center+Vector3.right*40;
            Check(city.Pollution.At(downwind)>0 && city.Pollution.At(upwind)==0,"Coastal wind moves mine emissions beyond their calm radius downwind");
            Check(city.Pollution.At(downwind)==Mathf.RoundToInt(city.Pollution.Forecast(preview,oil.Center,downwind)),"Placement and the operating plume agree under wind");
            sites.Clear();
            city.Assess(sites);
            Check(city.Pollution.At(farm.Center) == 0, "Cleared sites leave no stale map data");
            Debug.Log("INDUSTRIAL POLLUTION, SITING FORECASTS, PROPERTY AND HEALTH VERIFIED");
        }
    }
}
#endif
