using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class BuildingLot
    {
        public const float HalfDepth = 3.2f;
        public readonly Vector3 Center, Along, Back;
        public readonly float HalfWidth;
        public readonly int Style;
        public readonly bool Remote;
        public readonly Vector3 StreetAddress;
        public Vector3 Socket => Point(HalfWidth-.35f, -HalfDepth+.35f);
        public float ReadyAt { get; private set; }
        public Supply Supply { get; set; }
        public bool Completed { get; private set; }
        public BuildTool Use { get; private set; }
        public bool Zoned => Use != BuildTool.Road;

        public BuildingLot(Vector3 center, Vector3 along, Vector3 back, float halfWidth, bool remote = false, Vector3 streetAddress = default)
        {
            Remote = remote;
            StreetAddress = streetAddress;
            Center = center; Along = along; Back = back; HalfWidth = halfWidth;
            int seed = Mathf.RoundToInt(center.x * 11) * 397 ^ Mathf.RoundToInt(center.z * 17);
            Style = (seed & int.MaxValue) % 12;
        }

        public Vector3 Point(float x, float z, float y = 0) => Center + Along * x + Back * z + Vector3.up * y;

        public bool Contains(Vector3 p, float margin = 0) =>
            Mathf.Abs(Vector3.Dot(p - Center, Along)) <= HalfWidth + margin &&
            Mathf.Abs(Vector3.Dot(p - Center, Back)) <= HalfDepth + margin;

        float RadiusOn(Vector3 axis) =>
            Mathf.Abs(Vector3.Dot(Along, axis)) * HalfWidth + Mathf.Abs(Vector3.Dot(Back, axis)) * HalfDepth;

        public bool InsideSurvey()
        {
            float rx = RadiusOn(Vector3.right), rz = RadiusOn(Vector3.forward);
            return Center.x - rx >= RoadNetwork.MinX * RoadNetwork.Spacing && Center.x + rx <= RoadNetwork.MaxX * RoadNetwork.Spacing &&
                Center.z - rz >= RoadNetwork.MinZ * RoadNetwork.Spacing && Center.z + rz <= RoadNetwork.MaxZ * RoadNetwork.Spacing;
        }

        public bool Overlaps(BuildingLot other)
        {
            Vector3 delta = other.Center - Center;
            bool Separated(Vector3 axis) => Mathf.Abs(Vector3.Dot(delta, axis)) >= RadiusOn(axis) + other.RadiusOn(axis);
            return !(Separated(Along) || Separated(Back) || Separated(other.Along) || Separated(other.Back));
        }

        public bool Blocks(Road road)
        {
            Vector3 a = RoadNetwork.World(road.Start), b = RoadNetwork.World(road.End);
            Vector3 mid = (a + b) * .5f - Center, half = (b - a) * .5f;
            float x = Vector3.Dot(mid, Along), z = Vector3.Dot(mid, Back);
            float dx = Vector3.Dot(half, Along), dz = Vector3.Dot(half, Back);
            float w = HalfWidth + road.Profile.Radius, h = HalfDepth + road.Profile.Radius;
            // Separating axes of the lot and the road segment in lot-local coordinates.
            return Mathf.Abs(x) <= w + Mathf.Abs(dx) && Mathf.Abs(z) <= h + Mathf.Abs(dz) &&
                Mathf.Abs(x * dz - z * dx) <= w * Mathf.Abs(dz) + h * Mathf.Abs(dx);
        }

        public void Mark(BuildTool use, float now, float buildTimeFactor = 1)
        {
            Use = use;
            ReadyAt = now + (2f + Style * .14f) * buildTimeFactor;
        }

        public bool Grow(float now)
        {
            if (Completed || !Zoned || now < ReadyAt) return false;
            Completed = true;
            return true;
        }
    }

    internal sealed class LotZoning
    {
        readonly List<BuildingLot> available = new(), marked = new();
        public IReadOnlyList<BuildingLot> Available => available;
        public IReadOnlyList<BuildingLot> Marked => marked;
        public readonly UtilityLinks Links = new();
        public readonly CityServices Utilities = new();
        int completedCount;
        readonly int[] completed = new int[(int)BuildTool.Sewage + 1];
        public int Count(BuildTool use) => completed[(int)use];

        public void Survey(RoadNetwork roads)
        {
            available.Clear();
            for (int r = 0; r < roads.Segments.Count; r++)
            {
                Road road = roads.Segments[r];
                if (!road.Profile.Frontage) continue;
                Vector3 start = RoadNetwork.World(road.Start);
                Vector3 along = (RoadNetwork.World(road.End) - start).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, along);
                int count = Mathf.Max(1, Mathf.RoundToInt(road.Length / 7.5f));
                float pitch = road.Length / count;
                for (int i = 0; i < count; i++)
                {
                    Vector3 curb = start + along * ((i + .5f) * pitch);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 back = right * side;
                        Vector3 center = curb + back * (road.Profile.Radius + .25f + BuildingLot.HalfDepth);
                        var lot = new BuildingLot(center, along, back, pitch * .5f - .18f, streetAddress: curb);
                        if (Fits(lot, roads, r)) available.Add(lot);
                    }
                }
            }
        }

        bool Fits(BuildingLot lot, RoadNetwork roads, int frontage)
        {
            if (!lot.InsideSurvey()) return false;
            for (int r = 0; r < roads.Segments.Count; r++)
                if (r != frontage && lot.Blocks(roads.Segments[r])) return false;
            foreach (var other in marked) if (lot.Overlaps(other)) return false;
            foreach (var other in available) if (lot.Overlaps(other)) return false;
            return true;
        }

        public BuildingLot At(Vector3 world)
        {
            foreach (var lot in marked) if (lot.Contains(world)) return lot;
            foreach (var lot in available) if (lot.Contains(world)) return lot;
            return null;
        }

        public BuildingLot FieldSite(Vector2Int cell, RoadNetwork roads)
        {
            var lot = new BuildingLot(RoadNetwork.World(cell),Vector3.right,Vector3.forward,3.2f,true);
            return Fits(lot,roads,-1) ? lot : null;
        }

        public bool MarkField(BuildingLot lot, BuildTool use, float now, RoadNetwork roads)
        {
            if (lot == null || !lot.Remote || !CityServices.IsFacility(use) || !Fits(lot,roads,-1)) return false;
            lot.Mark(use,now);
            marked.Add(lot);
            return true;
        }

        public bool Mark(BuildingLot lot, BuildTool use, float now, float buildTimeFactor = 1)
        {
            if (use == BuildTool.Road || lot == null || !available.Remove(lot)) return false;
            lot.Mark(use, now, buildTimeFactor);
            marked.Add(lot);
            return true;
        }

        public bool Grow(float now)
        {
            if (completedCount == marked.Count) return false;
            bool changed = false;
            foreach (var lot in marked)
            {
                if (!lot.Grow(now)) continue;
                completed[(int)lot.Use]++;
                completedCount++;
                changed = true;
            }
            return changed;
        }

        public void UndoLastLot(RoadNetwork roads)
        {
            if (marked.Count == 0) return;
            if (marked[^1].Completed) { completed[(int)marked[^1].Use]--; completedCount--; }
            marked.RemoveAt(marked.Count - 1);
            Survey(roads);
        }

        public bool BlocksRoad(Road road)
        {
            foreach (var lot in marked) if (lot.Blocks(road)) return true;
            return false;
        }

        public bool ClearsTree(Vector3 point)
        {
            foreach (var lot in marked) if (lot.Contains(point, .9f)) return true;
            return false;
        }
    }
}
