using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal readonly struct Road
    {
        public readonly Vector2Int Start;
        public readonly Vector2Int End;

        public readonly RoadType Type;
        public readonly bool StarterGrant,Trees,Cycle;
        public readonly string StreetName;
        public readonly int Pace;
        public float Speed=>Profile.Speed*StreetDirectory.Factor(Pace);
        public RoadProfile Profile => RoadProfile.For(Type);

        public Road(Vector2Int start, Vector2Int end, RoadType type = RoadType.Street, bool starterGrant = false,string streetName=null,int pace=0,bool trees=false,bool cycle=false)
        {
            StreetName=streetName; Pace=pace; Cycle=cycle && RoadProfile.For(type).Sidewalks; Trees=trees && RoadProfile.For(type).Sidewalks;
            StarterGrant = starterGrant;
            Type = type;
            Start = start;
            End = end;
        }

        public Road WithType(RoadType type) => new(Start, End, type, StarterGrant,StreetName,Pace,Trees,Cycle);
        public float Length => Vector2Int.Distance(Start, End) * RoadNetwork.Spacing;
    }

    internal sealed partial class RoadNetwork
    {
        public const float Spacing = 4f;
        public const int MinX = -24, MaxX = 22, MinZ = -3 * CityLand.Band, MaxZ = 3 * CityLand.Band;
        public readonly CityLand Land = new();
        readonly List<Road> segments = new();
        public IReadOnlyList<Road> Segments => segments;
        public float TotalLength { get; private set; }

        public static Vector2Int Snap(Vector3 world) => new(
            Mathf.RoundToInt(world.x / Spacing), Mathf.RoundToInt(world.z / Spacing));

        public static Vector3 World(Vector2Int point, float height = 0) =>
            new(point.x * Spacing, height, point.y * Spacing);

        public static bool IsBuildable(Vector2Int p) =>
            p.x >= MinX && p.x <= MaxX && p.y >= MinZ && p.y <= MaxZ && p.x * Spacing <= Waterfront.BankX(p.y * Spacing);

        bool FitsSurvey(Vector2Int start, Vector2Int end, RoadType type)
        {
            if (start == end || !IsBuildable(start) || !IsBuildable(end) ||
                !Waterfront.DryRoad(World(start),World(end),RoadProfile.For(type).Radius)) return false;
            Vector3 aWorld = World(start), bWorld = World(end);
            float radius = RoadProfile.For(type).Radius;
            Vector3 along = (bWorld-aWorld).normalized;
            var strip = new BuildingLot((aWorld+bWorld)/2, along, Vector3.Cross(Vector3.up,along),
                Vector3.Distance(aWorld,bWorld)/2, halfDepth: radius);
            return Land.CoversSpan(aWorld,bWorld) && Land.AllowsFootprint(strip);
        }

        public bool CanPlace(Vector2Int start, Vector2Int end, RoadType type = RoadType.Street)
        {
            if (!FitsSurvey(start,end,type)) return false;
            foreach (var island in islands) if (island.Blocks(new Road(start,end,type))) return false;
            foreach (Road road in segments)
            {
                // Collinear segments may share a tip, but cannot occupy the same pavement.
                Vector2Int axis = end - start, a = road.Start - start, b = road.End - start;
                if (axis.x * a.y != axis.y * a.x || axis.x * b.y != axis.y * b.x) continue;
                int p = axis.x * a.x + axis.y * a.y, q = axis.x * b.x + axis.y * b.y;
                if (Mathf.Min(axis.sqrMagnitude, Mathf.Max(p, q)) > Mathf.Max(0, Mathf.Min(p, q))) return false;
            }
            return true;
        }

        public bool Place(Vector2Int start, Vector2Int end, RoadType type = RoadType.Street, bool starterGrant = false)
        {
            if (!CanPlace(start, end, type)) return false;
            var road = new Road(start, end, type, starterGrant);
            segments.Add(road);
            TotalLength += road.Length;
            return true;
        }

        public bool Undo()
        {
            if (segments.Count == 0) return false;
            TotalLength -= segments[^1].Length;
            segments.RemoveAt(segments.Count - 1);
            if (segments.Count == 0) TotalLength = 0;
            return true;
        }
    }
}
