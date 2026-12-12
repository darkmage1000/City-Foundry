using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class CoastalMap
    {
        readonly struct Tree
        {
            public readonly Vector3 Point;
            public readonly float Size;
            public readonly int Species;
            public Tree(Vector3 point, float size, int species) { Point = point; Size = size; Species = species; }
        }

        readonly MapMesh land;
        readonly MapMesh woodland, survey;
        readonly List<Tree> trees = new();
        readonly System.Random random = new(1870);
        const int Extent = 450;
        internal static float Coast(float z) => 74 + Mathf.Sin(z * .033f) * 7 + Mathf.Sin(z * .077f + .4f) * 2.2f;
        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        public CoastalMap(Transform parent, Material material, RoadNetwork roads, LotZoning zoning)
        {
            land = new MapMesh(parent, "Coast and survey grid", material);
            survey = new MapMesh(parent, "Owned survey grid", material);
            woodland = new MapMesh(parent, "Woodland", material,true);
            Color grass = Palette(0xaac79a,.25f);
            for (int z = -Extent; z < Extent; z += 2)
            {
                float x = Coast(z), next = Coast(z + 2);
                Band(-Extent, -Extent, x, next, z, grass);
                Band(x, next, x + 1.1f, next + 1.1f, z, Tint(0xbfc89e));
                Band(x + 1.1f, next + 1.1f, x + 2.6f, next + 2.6f, z, Tint(0xdad2ae));
                Band(x + 2.6f, next + 2.6f, x + 3.1f, next + 3.1f, z, Tint(0xd9e5d5));
                Band(x + 3.1f, next + 3.1f, x + 6f, next + 6f, z, Palette(0x85cfbc,.35f));
                Band(x + 6f, next + 6f, x + 11f, next + 11f, z, Palette(0x65bcb9,.35f));
                Band(x + 11f, next + 11f, Extent, Extent, z, Palette(0x52a2b2,.35f));
            }
            for (int i = 0; i < 420; i++)
            {
                float z = Range(-190, 190);
                float x = Coast(z) + Range(5, 90);
                land.Strip(new Vector3(x, .012f, z), new Vector3(x + Range(.5f, 3.2f), .012f, z + .08f),
                    Range(.04f, .14f), Tint(i % 3 == 0 ? 0xb9d9cb : 0x98c4c1));
            }

            // Small, low-contrast clusters of grass give the survey field a sense of scale.
            for (int i = 0; i < 2100; i++)
            {
                float z = Range(-185, 185), x = Range(-200, Coast(z) - 2);
                Vector3 p = new(x, .012f, z);
                land.Strip(p, p + new Vector3(.4f, 0, .2f), .13f, Tint(0x9dbb91));
                if (i % 3 == 0) land.Strip(p + Vector3.right * .6f, p + new Vector3(.95f, 0, .12f), .1f, Tint(0xa1bd92));
            }
            UpdateSurvey(roads.Land);
            land.Apply();
            Grove(-70, 23, 24, 18, 130);
            Grove(-43, -49, 25, 12, 115);
            Grove(-5, 63, 36, 13, 160);
            Grove(47, 45, 20, 16, 110);
            Grove(53, -42, 13, 19, 85);
            Grove(-26, 15, 6, 4, 13);
            Grove(27, -12, 5, 4, 9);
            Grove(-111, -29, 29, 48, 220);
            Grove(-44, 97, 60, 28, 220);
            Grove(-23, -98, 60, 28, 210);
            UpdateWoodland(roads, zoning);
        }

        void Band(float left, float nextLeft, float right, float nextRight, int z, Color color)
        {
            land.Quad(new(left, 0, z), new(nextLeft, 0, z + 2),
                new(nextRight, 0, z + 2), new(right, 0, z), color);
        }

        public void ShowGrid(bool visible)=>survey.Visible=visible;

        public void UpdateSurvey(CityLand holdings)
        {
            survey.Clear();
            for (int i = 0; i < CityLand.Count; i++)
                if (holdings[i].Owned) DrawGrid(holdings[i].Grid);
            survey.Apply();
        }

        void DrawGrid(RectInt grid)
        {
            const float s = RoadNetwork.Spacing;
            for (int x = grid.xMin; x <= grid.xMax; x++)
            {
                float worldX = x*s;
                if (worldX < 64)
                {
                    GridLine(new(worldX,.025f,grid.yMin*s),new(worldX,.025f,grid.yMax*s),x);
                    continue;
                }
                for (float z = grid.yMin*s; z < grid.yMax*s; z += 2)
                {
                    float a = Waterfront.BankX(z) - worldX, b = Waterfront.BankX(z+2) - worldX;
                    if (a < 0 && b < 0) continue;
                    float from = z, to = z+2;
                    if (a < 0) from = z+2*a/(a-b);
                    if (b < 0) to = z+2*a/(a-b);
                    GridLine(new(worldX,.025f,from),new(worldX,.025f,to),x);
                }
            }
            for (int z = grid.yMin; z <= grid.yMax; z++)
            {
                float end = Mathf.Min(grid.xMax*s, Waterfront.BankX(z*s));
                if (end > grid.xMin*s) GridLine(new(grid.xMin*s, .025f, z*s), new(end, .025f, z*s), z);
            }
        }

        void GridLine(Vector3 start, Vector3 end, int index)
        {
            bool major = index % 4 == 0;
            survey.Strip(start, end, major ? .085f : .055f, Tint(major ? 0x97b391 : 0xa2bc96));
        }

        void Grove(float cx, float cz, float rx, float rz, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Range(0, 2 * Mathf.PI), radius = Mathf.Sqrt(Range(0, 1));
                float z = cz + Mathf.Sin(angle) * rz * radius;
                float x = cx + Mathf.Cos(angle) * rx * radius;
                if (x < Coast(z) - 2)
                    trees.Add(new Tree(new(x, .04f, z), Range(.65f, 1.4f), random.Next(5)));
            }
        }

        public void UpdateWoodland(RoadNetwork roads, LotZoning zoning)
        {
            woodland.Clear();
            foreach (Tree tree in trees)
            {
                if (Interstate.ClearsTree(tree.Point) || RoadTouches(tree.Point, roads) || zoning.ClearsTree(tree.Point)) continue;
                DrawTree(woodland,tree.Point,tree.Size,tree.Species);
            }
            woodland.Apply();
        }

        static bool RoadTouches(Vector3 p, RoadNetwork roads)
        {
            foreach (Road segment in roads.Segments)
            {
                Vector3 start = RoadNetwork.World(segment.Start), diff = RoadNetwork.World(segment.End) - start;
                float t = Mathf.Clamp01(Vector3.Dot(p - start, diff) / diff.sqrMagnitude);
                float clearance = segment.Profile.Radius + 1.28f;
                if ((p - (start + diff * t)).sqrMagnitude < clearance * clearance) return true;
            }
            return false;
        }

        internal static void DrawTree(MapMesh woodland,Vector3 p,float h,int species)
        {
            woodland.Disc(p + new Vector3(.47f, .001f, .22f) * h, 1.12f * h, Tint(0x8eaa89), 7);
            Cone(woodland,p, .17f * h, 2.6f * h, 0x857d61, 5);
            if (species < 3)
            {
                int green = species == 0 ? 0x4a7863 : species == 1 ? 0x59866c : 0x658e6b;
                Cone(woodland,p + Vector3.up * .7f * h, 1.25f * h, 2.65f * h, green, 7);
                Cone(woodland,p + Vector3.up * 1.65f * h, .88f * h, 2.3f * h, green, 7);
            }
            else
            {
                int green = species == 3 ? 0x86a668 : 0x789967;
                Vector3 middle = p + Vector3.up * 2.25f * h;
                Cone(woodland,middle, 1.27f * h, 1.25f * h, green, 8);
                Cone(woodland,middle, 1.27f * h, -.95f * h, green, 8);
            }
        }

        static void Cone(MapMesh woodland,Vector3 p, float radius, float height, int rgb, int sides)
        {
            Color baseColor = Tint(rgb);
            float phase = p.x * .44f;
            for (int i = 0; i < sides; i++)
            {
                float a = phase + i * 2 * Mathf.PI / sides, b = a + 2 * Mathf.PI / sides;
                Vector3 first = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
                Vector3 next = p + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * radius;
                Color face = baseColor * ((height < 0 ? .84f : 1.0f) + .12f * Mathf.Cos(a + 1.9f));
                face.a = rgb==0x857d61?1:(rgb==0x86a668 || rgb==0x789967) ? .45f : .55f;
                woodland.Triangle(first, next, p + Vector3.up * height, face);
            }
        }

        public void Dispose() { land.Dispose(); woodland.Dispose(); survey.Dispose(); }
    }
}
