using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal static class WorkplaceDrawing
    {
        public static void Draw(MapMesh mesh, BuildingLot lot, Color zoningColor)
        {
            float w = lot.HalfWidth - .09f;
            Box(mesh, lot, -w, w, -3.1f, 3.1f, .04f, .075f, zoningColor);
            Box(mesh, lot, -w+.13f, w-.13f, -2.97f, 2.97f, .075f, .10f, Tint(0xc4c1af));
            float x = Mathf.Min(w * .86f, 3.7f);
            Box(mesh, lot, -x, x, -1.72f, 2.3f, .10f, .19f, Tint(0xa89f8d));
            if (!lot.Completed) return;
            if (CityTrade.IsSource(lot.Use)) ResourceSite(mesh, lot, x);
            else if (lot.Use==BuildTool.Apartments || lot.Use==BuildTool.ShoppingCenter) UrbanDensity.Draw(mesh,lot,x);
            else if (Offices.IsOffice(lot.Use)) Offices.Draw(mesh,lot,x);
            else if (lot.Use == BuildTool.Commercial) Shop(mesh, lot, x);
            else Factory(mesh, lot, x);
        }

        static void ResourceSite(MapMesh mesh, BuildingLot lot, float x)
        {
            void Part(float left, float right, float front, float back, float bottom, float top, int color) =>
                Box(mesh, lot, x*left, x*right, front, back, bottom, top, Tint(color));
            switch (lot.Use)
            {
                case BuildTool.Farm:
                    Part(-1, 1, -1.75f, 1, .18f, .26f, 0x865e3c);
                    for (int i=0; i<5; i++)
                        Part(-.94f+i*.39f, -.73f+i*.39f, -1.6f, .94f, .26f, .55f, 0xb1ba50);
                    Part(-.86f, .15f, 1.15f, 2.55f, .12f, 1.55f, 0xa4523e);
                    Part(-.94f, .23f, 1.04f, 2.64f, 1.55f, 1.81f, 0xe7cba0);
                    break;
                case BuildTool.Logging:
                    Part(-.93f, .97f, .7f, 2.61f, .16f, 1.44f, 0x906e4d);
                    Part(-1, 1, .58f, 2.68f, 1.44f, 1.68f, 0x476252);
                    for (int i=0; i<4; i++)
                        Part(-.87f+i*.43f, -.52f+i*.43f, -1.9f, .38f, .19f, .66f, 0xb7824b);
                    Part(-.45f, .37f, -1.64f, .39f, .66f, 1.04f, 0xc89555);
                    break;
                case BuildTool.Mine:
                    Part(-1, 1, -1.78f, 1.06f, .19f, .79f, 0x85858a);
                    Part(-.68f, .61f, -1.42f, .84f, .79f, 1.26f, 0x99959a);
                    Part(-.68f, -.44f, 1.2f, 1.65f, .15f, 2.98f, 0x69594a);
                    Part(.44f, .68f, 1.2f, 1.65f, .15f, 2.98f, 0x69594a);
                    Part(-.8f, .8f, 1.05f, 1.8f, 2.98f, 3.32f, 0xab8656);
                    break;
                case BuildTool.OilField:
                    Part(-.96f, -.12f, 1.04f, 2.48f, .16f, 1.84f, 0xc3c7b5);
                    Part(-.52f, -.16f, -.48f, .26f, .19f, 2.36f, 0x48585a);
                    Part(-.72f, -.04f, -1.67f, 1.08f, 2.36f, 2.68f, 0xc48549);
                    Part(-.66f, -.1f, -1.81f, -1.45f, 1.86f, 2.7f, 0xa56a3d);
                    Part(-.45f, -.31f, -1.7f, -1.56f, .18f, 1.86f, 0x4a4c46);
                    break;
            }
        }

        static void Shop(MapMesh mesh, BuildingLot lot, float x)
        {
            const float h = 2.65f;
            Color trim = Tint(lot.Style % 2 == 0 ? 0x327989 : 0xbb6b4c);
            Color cream = Tint(0xf3e3ba);
            Box(mesh, lot, -x, x, -1.7f, 2.3f, .19f, h, Tint(0xe1cda8));
            Box(mesh, lot, -x-.07f, x+.07f, -1.8f, 2.38f, h, h+.2f, cream);
            Box(mesh, lot, -x+.14f, x-.14f, -1.55f, 2.12f, h+.2f, h+.22f, Tint(0x888d85));
            Box(mesh, lot, x*.15f, x*.65f, .55f, 1.38f, h+.22f, h+.58f, Tint(0xacb6ae));
            Box(mesh, lot, -x*.91f, x*.91f, -1.75f, -1.7f, .43f, 1.88f, WindowTint(0x467c86,lot));
            Box(mesh, lot, -x*.14f, x*.14f, -1.79f, -1.75f, .19f, 1.91f, Tint(0x32535b));
            Box(mesh, lot, -x, x, -1.80f, -1.7f, 2.02f, 2.59f, trim);
            int stripes = x > 2 ? 9 : 5;
            for (int i = 0; i < stripes; i++)
            {
                float a = -x + 2*x*i/stripes, b = -x + 2*x*(i+1)/stripes;
                Color color = i % 2 == 0 ? trim : cream;
                mesh.Quad(lot.ModelPoint(a,-1.79f,2.18f), lot.ModelPoint(b,-1.79f,2.18f),
                    lot.ModelPoint(b,-2.57f,1.94f), lot.ModelPoint(a,-2.57f,1.94f), color);
                mesh.Quad(lot.ModelPoint(a,-2.57f,1.94f), lot.ModelPoint(b,-2.57f,1.94f),
                    lot.ModelPoint(b,-2.57f,1.78f), lot.ModelPoint(a,-2.57f,1.78f), color * .9f);
            }
        }

        static void Factory(MapMesh mesh, BuildingLot lot, float x)
        {
            const float h = 3.1f;
            Box(mesh, lot, -x, x, -1.7f, 2.3f, .19f, h, Tint(0xa77d64));
            Box(mesh, lot, -x*.72f, x*.48f, -1.78f, -1.7f, .2f, 2.22f, Tint(0x566568));
            for (float y=.52f; y<2.2f; y+=.36f)
                Box(mesh, lot, -x*.7f, x*.46f, -1.79f, -1.78f, y, y+.06f, Tint(0x84908b));
            for (int i = 0; i < 3; i++)
            {
                float z = -1.7f + i * 1.33f, back = z + 1.33f;
                mesh.Quad(lot.ModelPoint(-x,z,h), lot.ModelPoint(x,z,h), lot.ModelPoint(x,back,h+.63f), lot.ModelPoint(-x,back,h+.63f), Tint(0x677e80));
                mesh.Quad(lot.ModelPoint(-x,back,h), lot.ModelPoint(x,back,h), lot.ModelPoint(x,back,h+.63f), lot.ModelPoint(-x,back,h+.63f), Tint(0xb1d4ce));
                foreach (int side in Sides)
                    mesh.Triangle(lot.ModelPoint(side*x,z,h),lot.ModelPoint(side*x,back,h),lot.ModelPoint(side*x,back,h+.63f),Tint(0x869693));
            }
            Vector3 basePoint = lot.ModelPoint(x*.6f, 1.48f, h);
            float top = 2.85f + lot.Style % 3 * .28f;
            StackSection(mesh, basePoint, 0, top-.88f, Tint(0x955f4c));
            StackSection(mesh, basePoint, top-.88f, top-.5f, Tint(0xe1c9a8));
            StackSection(mesh, basePoint, top-.5f, top, Tint(0x955f4c));
            mesh.Disc(basePoint + Vector3.up * top, .34f, Tint(0x484c48), 10);
        }

        static readonly int[] Sides = { -1, 1 };

        static void StackSection(MapMesh mesh, Vector3 center, float low, float high, Color brick)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 Rim(int j) => new Vector3(Mathf.Cos(j*Mathf.PI/5),0,Mathf.Sin(j*Mathf.PI/5)) * .34f;
                Vector3 a = center + Rim(i), b = center + Rim(i+1);
                mesh.Quad(a+Vector3.up*low, b+Vector3.up*low, b+Vector3.up*high, a+Vector3.up*high,
                    brick * (.9f+.1f*Mathf.Sin(i*Mathf.PI/5)));
            }
        }

        internal static void Box(MapMesh mesh, BuildingLot lot, float left, float right, float front, float back,
            float low, float high, Color color)
        {
            Vector3 a = lot.ModelPoint(left,front,high), b = lot.ModelPoint(right,front,high);
            Vector3 c = lot.ModelPoint(right,back,high), d = lot.ModelPoint(left,back,high);
            Vector3 drop = Vector3.down * (high-low);
            mesh.Quad(a,b,c,d,color);
            mesh.Quad(a,b,b+drop,a+drop,color*.92f);
            mesh.Quad(b,c,c+drop,b+drop,color*.78f);
            mesh.Quad(c,d,d+drop,c+drop,color*.84f);
            mesh.Quad(d,a,a+drop,d+drop,color*.88f);
        }
    }
}
