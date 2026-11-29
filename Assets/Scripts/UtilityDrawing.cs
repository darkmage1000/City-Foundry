using UnityEngine;
using static CityFoundry.MapMesh;
using static CityFoundry.WorkplaceDrawing;

namespace CityFoundry
{
    internal static class UtilityDrawing
    {
        public static void Draw(MapMesh mesh, BuildingLot lot, Color trim)
        {
            float w = lot.HalfWidth - .08f;
            Box(mesh, lot, -w, w, -3.1f, 3.1f, .05f, .09f, trim);
            Box(mesh, lot, -w+.15f, w-.15f, -2.95f, 2.95f, .09f, .17f, Tint(0xbebdad));
            if (!lot.Completed) return;
            switch (lot.Use)
            {
                case BuildTool.Power:
                    Box(mesh, lot, -w*.83f, w*.85f, -.3f, 2.45f, .17f, 1.85f, Tint(0x697a73));
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 stack = lot.ModelPoint(i*w*.52f, 1.6f);
                        Drum(mesh, stack, .19f, 1.85f, 3.45f, Tint(0xb7af90));
                        Drum(mesh, stack, .23f, 3.45f, 3.66f, Tint(0x585d57));
                        Box(mesh, lot, (i-.3f)*w*.52f, (i+.3f)*w*.52f, -2.3f,-.85f,.17f,.99f,Tint(0xc8954d));
                    }
                    break;
                case BuildTool.Water:
                    Vector3 tower = lot.ModelPoint(0,.75f);
                    float radius = Mathf.Min(w*.76f, lot.HalfDepth * .50f);
                    Drum(mesh,tower,.35f,.17f,3f,Tint(0x697e7d));
                    Drum(mesh,tower,radius,2.65f,4.14f,Tint(0x6298a8));
                    Drum(mesh,tower,radius*1.04f,4.14f,4.34f,Tint(0xc1d9d4));
                    Box(mesh,lot,-w*.63f,w*.63f,-2.45f,-1.06f,.17f,1.02f,Tint(0x6c969d));
                    break;
                case BuildTool.Sewage:
                    float tank = Mathf.Min(w*.75f, lot.HalfDepth * .40f);
                    foreach (float z in BasinCenters)
                    {
                        Vector3 center = lot.ModelPoint(0,z);
                        Drum(mesh,center,tank,.17f,.85f,Tint(0x9eaa97));
                        mesh.Disc(center+Vector3.up*.86f,tank*.84f,Tint(0x557e79));
                        mesh.Strip(lot.ModelPoint(-tank,z,.9f),lot.ModelPoint(tank,z,.9f),.15f,Tint(0xd2c7a9));
                        Drum(mesh,center,.17f,.86f,1.03f,Tint(0x657472));
                    }
                    break;
            }
        }

        static readonly float[] BasinCenters = { -1.48f, 1.42f };
        static void Drum(MapMesh mesh, Vector3 center, float radius, float low, float high, Color color)
        {
            Vector3 rim = Vector3.right * radius;
            for (int i=1; i<=16; i++)
            {
                float angle = i * Mathf.PI / 8;
                Vector3 next = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)) * radius;
                Vector3 a=center+rim, b=center+next;
                mesh.Quad(a+Vector3.up*low,b+Vector3.up*low,b+Vector3.up*high,a+Vector3.up*high,
                    color*(.83f+.12f*Mathf.Cos(angle+1)));
                rim=next;
            }
            mesh.Disc(center+Vector3.up*high,radius,color);
        }
    }
}
