using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class ZoneDrawing
    {
        readonly MapMesh buildings, outlines, pointer;
        static readonly Color Outline = Tint(0x51816a), Highlight = Tint(0x286f58);
        static readonly int[] Roofs = { 0xa85d47, 0x485e6b, 0x748267, 0xb37851 };
        static readonly int[] Walls = { 0xe6d9b8, 0xd9e1cd, 0xf0dcc3 };

        public ZoneDrawing(Transform parent, Material material)
        {
            buildings = new MapMesh(parent, "Zoned lots and buildings", material);
            outlines = new MapMesh(parent, "Available zoning cells", material);
            pointer = new MapMesh(parent, "Zoning cursor", material);
        }

        public void ShowFrontage(LotZoning zoning, BuildTool tool)
        {
            outlines.Clear();
            if (tool == BuildTool.Values)
            {
                foreach (var lot in zoning.Marked)
                {
                    if (lot.Value.Base == 0) continue;
                    int percent = lot.Value.Percent;
                    Border(outlines, lot, Tint(percent > 100 ? 0x087a52 : percent < 100 ? 0xbe5d40 : 0xe8cd83), .34f, .23f);
                }
            }
            else if (tool != BuildTool.Road && !UtilityLinks.IsLink(tool))
                foreach (var lot in zoning.Available) Border(outlines, lot, ZoneColor(tool, Outline), .105f, .065f);
            if (CityServices.IsFacility(tool) || UtilityLinks.IsLink(tool))
            {
                Supply selected = tool == BuildTool.Line ? Supply.Power : tool == BuildTool.Trench ? Supply.Water | Supply.Sewage : CityServices.Service(tool);
                foreach (var lot in zoning.Marked)
                {
                    if (!lot.Completed || lot.Use == BuildTool.Park) continue;
                    if (CityServices.IsFacility(lot.Use) && lot.Use != tool) continue;
                    bool supplied = (lot.Supply & selected) == selected;
                    Border(outlines, lot, Tint(supplied ? 0x28775e : 0xb64d36), .34f, .19f);
                }
            }
            outlines.Apply();
        }

        public void Hover(BuildingLot lot, BuildTool tool)
        {
            pointer.Clear();
            if (tool == BuildTool.Values && lot?.Value.Base > 0)
                Border(pointer, lot, Tint(0xfff0be), .19f, .25f);
            else if (tool != BuildTool.Values && lot != null && !lot.Zoned)
            {
                if (lot.Path != null)
                    Ground(pointer, lot.Path, lot.Path.HalfWidth, lot.Path.HalfDepth, .072f, Highlight);
                Ground(pointer, lot, lot.HalfWidth, lot.HalfDepth, .07f, ZoneColor(tool, Tint(0x97c997)));
                Border(pointer, lot, Highlight, .18f, .085f);
                if (tool == BuildTool.Park)
                {
                    Vector3 center = lot.Center + Vector3.up * .22f;
                    Vector3 last = center + Vector3.right * PropertyValue.ParkRadius;
                    for (int i = 1; i <= 64; i++)
                    {
                        float angle = i * Mathf.PI / 32;
                        var next = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * PropertyValue.ParkRadius;
                        if (i % 2 == 1) pointer.Strip(last, next, .15f, Highlight);
                        last = next;
                    }
                }
            }
            pointer.Apply();
        }

        public void Rebuild(LotZoning zoning)
        {
            buildings.Clear();
            foreach (var lot in zoning.Marked)
            {
                if (lot.Path != null) DrawAccess(lot);
                DrawLot(lot);
            }
            buildings.Apply();
        }

        void DrawAccess(BuildingLot lot)
        {
            var path = lot.Path;
            Ground(buildings, path, path.HalfWidth, path.HalfDepth, .049f, Tint(0xc4bba3));
            Vector3 end = path.Point(0, path.HalfDepth, .051f);
            buildings.Strip(end, lot.Center + Vector3.up * .051f, .45f, Tint(0xc4bba3));
        }

        static void Ground(MapMesh mesh, BuildingLot lot, float x, float z, float y, Color color) =>
            mesh.Quad(lot.Point(-x, -z, y), lot.Point(-x, z, y), lot.Point(x, z, y), lot.Point(x, -z, y), color);

        static void Border(MapMesh mesh, BuildingLot lot, Color color, float width, float y)
        {
            float x = lot.HalfWidth, z = lot.HalfDepth;
            Vector3 a = lot.Point(-x, -z, y), b = lot.Point(-x, z, y);
            Vector3 c = lot.Point(x, z, y), d = lot.Point(x, -z, y);
            mesh.Strip(a, b, width, color); mesh.Strip(b, c, width, color);
            mesh.Strip(c, d, width, color); mesh.Strip(d, a, width, color);
        }

        static Color ZoneColor(BuildTool use, Color residential) => use switch
        {
            BuildTool.Commercial => Tint(0x64a9c3),
            BuildTool.Industrial => Tint(0xd6ad60),
            BuildTool.Power => Tint(0xe2ba50), BuildTool.Water => Tint(0x67afd4),
            BuildTool.Sewage => Tint(0xad94bf),
            BuildTool.Park => Tint(0x739c61),
            _ => residential
        };

        void DrawLot(BuildingLot lot)
        {
            if (lot.Use == BuildTool.Residential) DrawHouse(lot);
            else if (lot.Use == BuildTool.Park) DrawPark(lot);
            else if (CityServices.IsFacility(lot.Use)) UtilityDrawing.Draw(buildings, lot, ZoneColor(lot.Use, Outline));
            else WorkplaceDrawing.Draw(buildings, lot, ZoneColor(lot.Use, Outline));
        }

        void DrawPark(BuildingLot lot)
        {
            Ground(buildings, lot, lot.HalfWidth, lot.HalfDepth, .07f, Tint(lot.Completed ? 0x83aa67 : 0xb29f7d));
            if (!lot.Completed) return;
            buildings.Strip(lot.Point(0, -lot.HalfDepth, .08f), lot.Point(0, lot.HalfDepth, .08f), .38f, Tint(0xe2d5af));
            WorkplaceDrawing.Box(buildings, lot, -.38f, .38f, -.65f, -.42f, .12f, .31f, Tint(0x896347));
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 foot = lot.Point(i * lot.HalfWidth * .52f, i * lot.HalfDepth * .48f);
                float radius = Mathf.Min(lot.HalfWidth * .42f, .75f);
                Vector3 trunk = foot + Vector3.up * .85f;
                Vector3 top = trunk + Vector3.up * (radius + .42f);
                for (int j = 0; j < 8; j++)
                {
                    Vector3 a = Quaternion.Euler(0, 45 * j, 0) * Vector3.right;
                    Vector3 b = Quaternion.Euler(0, 45 * (j + 1), 0) * Vector3.right;
                    buildings.Quad(foot + a * .09f, foot + b * .09f, trunk + b * .09f, trunk + a * .09f, Tint(0x775f49));
                    buildings.Triangle(trunk + a * radius, trunk + b * radius, top, Tint(j < 4 ? 0x528055 : 0x629263));
                }
            }
        }

        void DrawHouse(BuildingLot lot)
        {
            float x = Mathf.Min(lot.HalfWidth * .86f, 2.55f), z = lot.HalfDepth * (.66f + (lot.Style % 3) * .03f);
            Ground(buildings, lot, lot.HalfWidth, lot.HalfDepth, .055f, Tint(0x99b988));
            Border(buildings, lot, Tint(0x739b73), .12f, .065f);
            if (lot.Completed)
            {
                float edge = Mathf.Min(x + .55f, lot.HalfWidth - .13f);
                buildings.Quad(lot.Point(-x,-z,.07f), lot.Point(edge,-z+.22f,.07f),
                    lot.Point(edge,z+.55f,.07f), lot.Point(-x,z+.36f,.07f), Tint(0x84a27c));
            }
            Ground(buildings, lot, x + .12f, z + .12f, .08f, Tint(0xc8baa0));
            buildings.Strip(lot.Point(0, -lot.HalfDepth, .08f), lot.Point(0, -z, .08f), .78f, Tint(0xddcfb5));
            if (!lot.Completed) return;

            float eave = 2.05f + (lot.Style % 2) * .42f, ridge = eave + 1.3f;
            Color wall = Tint(Walls[lot.Style % Walls.Length]), roof = Tint(Roofs[lot.Style % Roofs.Length]);
            Vector3 P(float u, float v, float h) => lot.Point(u, v, h);
            buildings.Quad(P(-x,-z,.09f), P(x,-z,.09f), P(x,-z,eave), P(-x,-z,eave), wall);
            buildings.Quad(P(-x,z,.09f), P(x,z,.09f), P(x,z,eave), P(-x,z,eave), wall * .92f);
            foreach (int side in Sides)
            {
                float edge = side * x;
                buildings.Quad(P(edge,-z,.09f), P(edge,z,.09f), P(edge,z,eave), P(edge,-z,eave), wall * .82f);
                buildings.Triangle(P(edge,-z,eave), P(edge,z,eave), P(edge,0,ridge), wall * .88f);
                float trim = edge + side * .018f;
                buildings.Quad(P(trim,-.4f,.82f), P(trim,.4f,.82f), P(trim,.4f,1.48f), P(trim,-.4f,1.48f), Tint(0x65868a));
            }
            float rx = Mathf.Min(x + .12f, lot.HalfWidth - .025f), rz = z + .13f;
            buildings.Quad(P(-rx,-rz,eave-.1f), P(rx,-rz,eave-.1f), P(rx,0,ridge), P(-rx,0,ridge), roof);
            buildings.Quad(P(-rx,0,ridge), P(rx,0,ridge), P(rx,rz,eave-.1f), P(-rx,rz,eave-.1f), roof * .78f);
            buildings.Strip(P(-rx,0,ridge+.025f), P(rx,0,ridge+.025f), .12f, roof * 1.12f);
            if (lot.Style % 3 != 0)
            {
                float u = x * .55f, top = ridge + .42f;
                Vector3 a = P(u-.21f,.1f,top), b = P(u+.21f,.1f,top);
                Vector3 c = P(u+.21f,.58f,top), d = P(u-.21f,.58f,top);
                Vector3 drop = Vector3.down * 1.12f;
                Color brick = Tint(0xab7963);
                buildings.Quad(a, b, b+drop, a+drop, brick);
                buildings.Quad(b, c, c+drop, b+drop, brick * .8f);
                buildings.Quad(c, d, d+drop, c+drop, brick * .88f);
                buildings.Quad(d, a, a+drop, d+drop, brick * .76f);
                buildings.Quad(a, b, c, d, Tint(0xc3a489));
                buildings.Quad(P(u-.11f,.21f,top+.01f), P(u+.11f,.21f,top+.01f),
                    P(u+.11f,.47f,top+.01f), P(u-.11f,.47f,top+.01f), Tint(0x695b50));
            }

            Color door = Tint(0x58635d), glass = Tint(0x729798);
            void Front(float left, float right, float low, float high, Color color) =>
                buildings.Quad(P(left,-z-.022f,low), P(right,-z-.022f,low), P(right,-z-.022f,high), P(left,-z-.022f,high), color);
            Front(-.25f, .25f, .09f, 1.38f, door);
            foreach (int side in Sides)
            {
                float middle = side * x * .65f;
                Front(middle-.25f, middle+.25f, .79f, 1.43f, glass);
            }
            Vector3 hedgeStart = P(-lot.HalfWidth + .34f, lot.HalfDepth - .25f, .19f);
            Vector3 hedgeEnd = P(lot.HalfWidth * .64f, lot.HalfDepth - .25f, .19f);
            buildings.Strip(hedgeStart, hedgeEnd, .4f, Tint(0x688961));
        }

        static readonly int[] Sides = { -1, 1 };
        public void Dispose() { buildings.Dispose(); outlines.Dispose(); pointer.Dispose(); }
    }
}
