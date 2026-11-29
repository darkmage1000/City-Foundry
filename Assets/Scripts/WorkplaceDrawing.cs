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
            if (Offices.IsOffice(lot.Use)) Offices.Draw(mesh,lot,x);
            else if (lot.Use == BuildTool.Commercial) Shop(mesh, lot, x);
            else Factory(mesh, lot, x);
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
            Box(mesh, lot, -x*.91f, x*.91f, -1.75f, -1.7f, .43f, 1.88f, Tint(0x467c86));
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
