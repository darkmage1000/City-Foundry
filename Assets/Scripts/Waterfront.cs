using UnityEngine;

namespace CityFoundry
{
    internal static class Waterfront
    {
        // Land and water bands in CoastalMap join vertices every two metres.
        public const float BankWidth = 8f;
        public static bool Required(BuildTool use) => use == BuildTool.Water || WaterQuality.Treats(use);

        public static float BankX(float z)
        {
            float start = Mathf.Floor(z / 2) * 2;
            return Mathf.Lerp(CoastalMap.Coast(start), CoastalMap.Coast(start + 2), (z - start) / 2) + 2.6f;
        }

        public static bool DryEdge(Vector3 a, Vector3 b)
        {
            if (Mathf.Max(a.x,b.x) < 64) return true;
            if (a.x > BankX(a.z) || b.x > BankX(b.z)) return false;
            if (a.z > b.z) (a,b) = (b,a);
            for (float z = 2 * (Mathf.Floor(a.z / 2) + 1); z < b.z; z += 2)
                if (Mathf.Lerp(a.x,b.x,(z-a.z)/(b.z-a.z)) > BankX(z)) return false;
            return true;
        }

        public static bool DryStrip(Vector3 a, Vector3 b, float radius)
        {
            if (Mathf.Max(a.x,b.x) + radius < 64) return true;
            Vector3 side = Vector3.Cross(Vector3.up,b-a).normalized * radius;
            return DryEdge(a+side,b+side) && DryEdge(a-side,b-side) &&
                DryEdge(a-side,a+side) && DryEdge(b-side,b+side);
        }

        static bool BankWithin(Vector3 center, float distance)
        {
            if (center.x + distance < 64) return false;
            int start = 2 * Mathf.FloorToInt((center.z - distance) / 2);
            Vector2 point = new(center.x,center.z);
            Vector2 a = new(BankX(start),start);
            for (int z = start+2; z <= center.z + distance + 2; z += 2)
            {
                Vector2 b = new(BankX(z),z);
                Vector2 axis = b-a;
                float t = Mathf.Clamp01(Vector2.Dot(point-a,axis)/axis.sqrMagnitude);
                if ((a + t*axis - point).sqrMagnitude <= distance*distance) return true;
                a = b;
            }
            return false;
        }

        public static bool DryRoad(Vector3 start, Vector3 end, float radius) =>
            DryStrip(start,end,radius) && !BankWithin(start,radius) && !BankWithin(end,radius);

        public static bool BesideWater(Vector3 roadCenter, float roadRadius) =>
            BankWithin(roadCenter,roadRadius + BankWidth);
    }
}
