#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class BlockZoningChecks
    {
        [MenuItem("City Foundry/Tests/Check block zoning")]
        public static void Run()
        {
            void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
            var roads = new RoadNetwork();
            roads.Place(Interstate.Gate, Interstate.StarterEnd);
            var zoning = new LotZoning();
            zoning.Survey(roads);
            int starterCount = zoning.Available.Count;
            Check(starterCount >= 64, "Four rows along both sides of the starter road");
            var inner = zoning.Available.First(lot => lot.Path.HalfDepth > 6 && lot.Center.x > -80);
            Check(zoning.Mark(inner, BuildTool.Residential, 0), "Zone an interior home first");
            Check(zoning.BlocksRoad(new Road(RoadNetwork.Snap(inner.Center + inner.Back * -8) - Vector2Int.right * 2,
                RoadNetwork.Snap(inner.Center + inner.Back * -8) + Vector2Int.right * 2)), "Protect access across empty front lots");
            WaterfrontChecks.ConnectCoast(roads);
            zoning.Survey(roads);
            foreach (BuildTool use in new[] { BuildTool.Power, BuildTool.Water, BuildTool.Sewage })
                zoning.Mark(zoning.Available.First(l=>l.Accepts(use)), use, 0);
            zoning.Grow(10);
            new StreetRoutes().Rebuild(roads, zoning);
            var budget = new CityBudget();
            budget.Assess(zoning.Marked);
            Check(inner.Supply == Supply.All && budget.MonthlyTax == 120, "Interior home receives utilities and pays tax");
            zoning.Survey(roads);
            Check(zoning.At(inner.Center) == inner && zoning.Available.All(lot => !lot.Conflicts(inner)), "Preserve developed sites and paths");
            for (int i = 0; i < 4; i++) zoning.UndoLastLot(roads);
            for (int i = 0; i < 3; i++) roads.Undo();
            zoning.Survey(roads);
            Check(zoning.Available.Count == starterCount, "Undo restores original layout");

            var corners = new[] { new Vector2Int(-8,-3), new Vector2Int(0,-3), new Vector2Int(0,3), new Vector2Int(-8,3) };
            var block = new RoadNetwork();
            for (int i = 0; i < corners.Length; i++) block.Place(corners[i], corners[(i+1) % corners.Length]);
            zoning.Survey(block);
            var inside = zoning.Available.Where(lot => lot.Center.x > -32 && lot.Center.x < 0 && Mathf.Abs(lot.Center.z) < 12).ToList();
            float radius = RoadProfile.For(RoadType.Street).Radius;
            float area = (32 - 2 * radius) * (24 - 2 * radius);
            float coverage = inside.Sum(lot => 4 * lot.HalfWidth * lot.HalfDepth) / area;
            Check(coverage > .66f, $"Interior parcel coverage {coverage:P1}");
            var ordered = inside.Select(lot => lot.Center).ToList();
            var reversed = new RoadNetwork();
            for (int i = corners.Length-1; i >= 0; i--) reversed.Place(corners[(i+1) % 4], corners[i]);
            zoning.Survey(reversed);
            Check(ordered.All(p => zoning.At(p)?.Center == p), "Stable layout when streets are drawn in reverse order");
            block.Place(corners[0], corners[2], RoadType.Boulevard);
            zoning.Survey(block);
            for (int i = 0; i < zoning.Available.Count; i++)
            {
                var lot = zoning.Available[i];
                Check(lot.InsideSurvey() && lot.Path.InsideSurvey(), "Survey boundary");
                foreach (var street in block.Segments)
                    Check(!lot.BlocksAccessOrSite(street), "Keep diagonal road and lane clear");
                for (int j = 0; j < i; j++) Check(!lot.Conflicts(zoning.Available[j]), "No overlapping lots or blocked entrances");
            }
            Debug.Log($"BLOCK ZONING VERIFIED: {starterCount} starter cells; {inside.Count} interior lots cover {coverage:P1} of the 32 x 24 block.");
        }
    }
}
#endif
