using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class RoadDrawing
    {
        readonly MapMesh built;
        readonly MapMesh preview;

        public RoadDrawing(Transform parent, Material material)
        {
            built = new MapMesh(parent, "Two-lane roads", material);
            preview = new MapMesh(parent, "Placement preview", material);
        }

        public void Rebuild(RoadNetwork roads)
        {
            built.Clear();
            foreach (Road road in roads.Segments)
            {
                Vector3 a = RoadNetwork.World(road.Start, .09f), b = RoadNetwork.World(road.End, .09f);
                RoundedStrip(built, a, b, RoadNetwork.ShoulderRadius * 2, Tint(0xd8d2b9));
                a.y = b.y = .12f;
                RoundedStrip(built, a, b, 2.95f, Tint(0x4c5a5b));
                Vector3 direction = (b - a).normalized;
                a.y = .14f;
                for (float offset = 1.5f; offset < road.Length - 1.25f; offset += 3.1f)
                {
                    float end = Mathf.Min(offset + 1.25f, road.Length - 1);
                    built.Strip(a + direction * offset, a + direction * end, .12f, Tint(0xf3dfa4));
                }
            }
            built.Apply();
        }

        static void RoundedStrip(MapMesh mesh, Vector3 start, Vector3 end, float width, Color color)
        {
            mesh.Strip(start, end, width, color);
            mesh.Disc(start, width * .5f, color);
            mesh.Disc(end, width * .5f, color);
        }

        public void Preview(Vector2Int? anchor, Vector2Int? hover, bool valid)
        {
            preview.Clear();
            Color ink = Tint(valid ? 0x176867 : 0xb65d40);
            if (anchor.HasValue && hover.HasValue && anchor != hover)
            {
                Vector3 a = RoadNetwork.World(anchor.Value, .18f), b = RoadNetwork.World(hover.Value, .18f);
                RoundedStrip(preview, a, b, RoadNetwork.ShoulderRadius * 2, ink);
                a.y = b.y = .2f;
                RoundedStrip(preview, a, b, 2.9f, Tint(valid ? 0x78b9a8 : 0xd69c83));
            }
            if (anchor.HasValue) Pin(anchor.Value, Tint(0x176867));
            if (hover.HasValue) Pin(hover.Value, ink);
            preview.Apply();
        }

        void Pin(Vector2Int point, Color ink)
        {
            Vector3 center = RoadNetwork.World(point, .22f);
            preview.Disc(center, 1.07f, ink);
            center.y += .02f;
            preview.Disc(center, .64f, Tint(0xf8f3dc));
        }

        public void Dispose() { built.Dispose(); preview.Dispose(); }
    }
}
