#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class RoadTypeChecks
    {
        [MenuItem("City Foundry/Tests/Check road types")]
        public static void Run()
        {
            void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
            var routes = new StreetRoutes();
            Vector2Int gate = Interstate.Gate, east = gate + new Vector2Int(12, 0);
            var outward = new List<Vector3>();
            var homeward = new List<Vector3>();
            for (int i = 0; i < RoadProfile.Count; i++)
            {
                var type = (RoadType)i;
                var profile = RoadProfile.For(type);
                var roads = new RoadNetwork();
                var zoning = new LotZoning();
                Check(roads.Place(gate, east, type), "Place " + type);
                Check(!roads.CanPlace(east, gate + Vector2Int.right), "Reject overlapping pavement");
                zoning.Survey(roads);
                Check((zoning.Available.Count > 0) == profile.Frontage, "Frontage for " + type);
                foreach (var lot in zoning.Available)
                {
                    Vector3 pathStart = lot.Path.Point(0, -lot.Path.HalfDepth);
                    float setback = Vector3.Dot(pathStart - lot.StreetAddress, lot.Back);
                    Check(Mathf.Abs(setback - profile.Radius - .10f) < .001f, "Path connects to curb for " + type);
                    Check(!lot.Blocks(roads.Segments[0]), "Building clears pavement for " + type);
                }
                if (profile.Frontage)
                {
                    zoning.Mark(zoning.Available[0], BuildTool.Power, 0);
                    zoning.Mark(zoning.Available[0], BuildTool.Residential, 0);
                    zoning.Grow(10);
                }
                routes.Rebuild(roads, zoning);
                if (profile.Frontage) Check(zoning.Marked[1].Supply == Supply.Power, "Roadside power for " + type);
                outward.Clear(); homeward.Clear();
                Check(routes.Trip(1, outward, homeward) != profile.OneWay, "Round trip on " + type);
                Check(roads.Undo() && roads.Segments.Count == 0 && roads.TotalLength == 0, "Undo " + type);
            }

            var loop = new RoadNetwork();
            Vector2Int corner = east + Vector2Int.up * 3;
            loop.Place(gate, east, RoadType.OneWay);
            loop.Place(east, corner, RoadType.OneWay);
            loop.Place(corner, gate, RoadType.OneWay);
            routes.Rebuild(loop, new LotZoning());
            outward.Clear(); homeward.Clear();
            Check(routes.Trip(1, outward, homeward), "One-way loop accepts traffic");
            outward.AddRange(homeward.GetRange(1, homeward.Count - 1));
            Vector2Int[] expected = { gate, east, corner, gate };
            Check(outward.Count == expected.Length, "Complete legal round trip");
            for (int i = 0; i < expected.Length; i++)
                Check(RoadNetwork.Snap(outward[i]) == expected[i], "Follow painted arrows");

            var alternatives = new RoadNetwork();
            alternatives.Place(gate, east, RoadType.Alley);
            alternatives.Place(gate, corner, RoadType.Expressway);
            alternatives.Place(corner, east, RoadType.Expressway);
            routes.Rebuild(alternatives, new LotZoning());
            bool visitedEast = false;
            for (int i = 0; i < 2; i++)
            {
                outward.Clear(); homeward.Clear();
                Check(routes.Trip(i, outward, homeward), "Connected alternatives");
                if (RoadNetwork.Snap(outward[^1]) != east) continue;
                visitedEast = true;
                Check(outward.Count == 3 && RoadNetwork.Snap(outward[1]) == corner, "Take faster expressway detour");
            }
            Check(visitedEast, "Test route reached east end");
            Debug.Log("ROAD TYPES VERIFIED");
        }
    }
}
#endif
