using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class ResidentialDrawing
    {
        readonly MapMesh homes, outlines, pointer;
        static readonly Color Outline = Tint(0x51816a), Highlight = Tint(0x286f58);
        static readonly int[] Roofs = { 0xa85d47, 0x485e6b, 0x748267, 0xb37851 };
        static readonly int[] Walls = { 0xe6d9b8, 0xd9e1cd, 0xf0dcc3 };

        public ResidentialDrawing(Transform parent, Material material)
        {
            homes = new MapMesh(parent, "Residential lots and houses", material);
            outlines = new MapMesh(parent, "Available residential frontage", material);
            pointer = new MapMesh(parent, "Residential cursor", material);
        }

        public void ShowFrontage(ResidentialZoning zoning, bool visible)
        {
            outlines.Clear();
            if (visible)
                foreach (var lot in zoning.Available) Border(outlines, lot, Outline, .105f, .065f);
            outlines.Apply();
        }

        public void Hover(ResidentialLot lot)
        {
            pointer.Clear();
            if (lot != null && !lot.Zoned)
            {
                Ground(pointer, lot, lot.HalfWidth, ResidentialLot.HalfDepth, .07f, Tint(0x97c997));
                Border(pointer, lot, Highlight, .18f, .085f);
            }
            pointer.Apply();
        }

        public void Rebuild(ResidentialZoning zoning)
        {
            homes.Clear();
            foreach (var lot in zoning.Marked) DrawLot(lot);
            homes.Apply();
        }

        static void Ground(MapMesh mesh, ResidentialLot lot, float x, float z, float y, Color color) =>
            mesh.Quad(lot.Point(-x, -z, y), lot.Point(-x, z, y), lot.Point(x, z, y), lot.Point(x, -z, y), color);

        static void Border(MapMesh mesh, ResidentialLot lot, Color color, float width, float y)
        {
            float x = lot.HalfWidth, z = ResidentialLot.HalfDepth;
            Vector3 a = lot.Point(-x, -z, y), b = lot.Point(-x, z, y);
            Vector3 c = lot.Point(x, z, y), d = lot.Point(x, -z, y);
            mesh.Strip(a, b, width, color); mesh.Strip(b, c, width, color);
            mesh.Strip(c, d, width, color); mesh.Strip(d, a, width, color);
        }

        void DrawLot(ResidentialLot lot)
        {
            float x = Mathf.Min(lot.HalfWidth * .72f, 2.55f), z = 1.56f + (lot.Style % 3) * .11f;
            Ground(homes, lot, lot.HalfWidth, ResidentialLot.HalfDepth, .055f, Tint(0x99b988));
            Border(homes, lot, Tint(0x739b73), .12f, .065f);
            if (lot.HasHouse)
            {
                float edge = Mathf.Min(x + .55f, lot.HalfWidth - .13f);
                homes.Quad(lot.Point(-x,-z,.07f), lot.Point(edge,-z+.22f,.07f),
                    lot.Point(edge,z+.55f,.07f), lot.Point(-x,z+.36f,.07f), Tint(0x84a27c));
            }
            Ground(homes, lot, x + .12f, z + .12f, .08f, Tint(0xc8baa0));
            homes.Strip(lot.Point(0, -ResidentialLot.HalfDepth, .08f), lot.Point(0, -z, .08f), .78f, Tint(0xddcfb5));
            if (!lot.HasHouse) return;

            float eave = 2.05f + (lot.Style % 2) * .42f, ridge = eave + 1.3f;
            Color wall = Tint(Walls[lot.Style % Walls.Length]), roof = Tint(Roofs[lot.Style % Roofs.Length]);
            Vector3 P(float u, float v, float h) => lot.Point(u, v, h);
            homes.Quad(P(-x,-z,.09f), P(x,-z,.09f), P(x,-z,eave), P(-x,-z,eave), wall);
            homes.Quad(P(-x,z,.09f), P(x,z,.09f), P(x,z,eave), P(-x,z,eave), wall * .92f);
            foreach (int side in Sides)
            {
                float edge = side * x;
                homes.Quad(P(edge,-z,.09f), P(edge,z,.09f), P(edge,z,eave), P(edge,-z,eave), wall * .82f);
                homes.Triangle(P(edge,-z,eave), P(edge,z,eave), P(edge,0,ridge), wall * .88f);
                float trim = edge + side * .018f;
                homes.Quad(P(trim,-.4f,.82f), P(trim,.4f,.82f), P(trim,.4f,1.48f), P(trim,-.4f,1.48f), Tint(0x65868a));
            }
            float rx = x + .16f, rz = z + .17f;
            homes.Quad(P(-rx,-rz,eave-.1f), P(rx,-rz,eave-.1f), P(rx,0,ridge), P(-rx,0,ridge), roof);
            homes.Quad(P(-rx,0,ridge), P(rx,0,ridge), P(rx,rz,eave-.1f), P(-rx,rz,eave-.1f), roof * .78f);
            homes.Strip(P(-rx,0,ridge+.025f), P(rx,0,ridge+.025f), .12f, roof * 1.12f);
            if (lot.Style % 3 != 0)
            {
                float u = x * .55f, top = ridge + .42f;
                Vector3 a = P(u-.21f,.1f,top), b = P(u+.21f,.1f,top);
                Vector3 c = P(u+.21f,.58f,top), d = P(u-.21f,.58f,top);
                Vector3 drop = Vector3.down * 1.12f;
                Color brick = Tint(0xab7963);
                homes.Quad(a, b, b+drop, a+drop, brick);
                homes.Quad(b, c, c+drop, b+drop, brick * .8f);
                homes.Quad(c, d, d+drop, c+drop, brick * .88f);
                homes.Quad(d, a, a+drop, d+drop, brick * .76f);
                homes.Quad(a, b, c, d, Tint(0xc3a489));
                homes.Quad(P(u-.11f,.21f,top+.01f), P(u+.11f,.21f,top+.01f),
                    P(u+.11f,.47f,top+.01f), P(u-.11f,.47f,top+.01f), Tint(0x695b50));
            }

            Color door = Tint(0x58635d), glass = Tint(0x729798);
            void Front(float left, float right, float low, float high, Color color) =>
                homes.Quad(P(left,-z-.022f,low), P(right,-z-.022f,low), P(right,-z-.022f,high), P(left,-z-.022f,high), color);
            Front(-.25f, .25f, .09f, 1.38f, door);
            foreach (int side in Sides)
            {
                float middle = side * x * .65f;
                Front(middle-.25f, middle+.25f, .79f, 1.43f, glass);
            }
            Vector3 hedgeStart = P(-lot.HalfWidth + .34f, 2.78f, .19f);
            Vector3 hedgeEnd = P(lot.HalfWidth * .64f, 2.78f, .19f);
            homes.Strip(hedgeStart, hedgeEnd, .4f, Tint(0x688961));
        }

        static readonly int[] Sides = { -1, 1 };
        public void Dispose() { homes.Dispose(); outlines.Dispose(); pointer.Dispose(); }
    }
}
