using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal readonly struct Road
    {
        public readonly Vector2Int Start;
        public readonly Vector2Int End;

        public Road(Vector2Int start, Vector2Int end)
        {
            Start = start;
            End = end;
        }

        public float Length => Vector2Int.Distance(Start, End) * RoadNetwork.Spacing;
    }

    internal sealed class RoadNetwork
    {
        public const float Spacing = 4f;
        public const float ShoulderRadius = 1.825f;
        public const int MinX = -24, MaxX = 14, MinZ = -17, MaxZ = 17;
        readonly List<Road> segments = new();
        public IReadOnlyList<Road> Segments => segments;
        public float TotalLength { get; private set; }

        public static Vector2Int Snap(Vector3 world) => new(
            Mathf.RoundToInt(world.x / Spacing), Mathf.RoundToInt(world.z / Spacing));

        public static Vector3 World(Vector2Int point, float height = 0) =>
            new(point.x * Spacing, height, point.y * Spacing);

        public static bool IsBuildable(Vector2Int p) =>
            p.x >= MinX && p.x <= MaxX && p.y >= MinZ && p.y <= MaxZ;

        public bool CanPlace(Vector2Int start, Vector2Int end)
        {
            if (start == end || !IsBuildable(start) || !IsBuildable(end)) return false;
            foreach (Road road in segments)
            {
                if ((road.Start == start && road.End == end) ||
                    (road.Start == end && road.End == start)) return false;
            }
            return true;
        }

        public bool Place(Vector2Int start, Vector2Int end)
        {
            if (!CanPlace(start, end)) return false;
            var road = new Road(start, end);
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
