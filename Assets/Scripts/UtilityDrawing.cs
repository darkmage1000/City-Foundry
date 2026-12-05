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
                case BuildTool.Battery:
                    for (int i=0;i<3;i++)
                    {
                        float z=-2.45f+i*1.65f;
                        Box(mesh,lot,-w*.8f,w*.8f,z,z+1.14f,.17f,1.55f,Tint(0x738e89));
                        Box(mesh,lot,-w*.85f,w*.85f,z-.04f,z+1.19f,1.55f,1.68f,Tint(0xbed0ba));
                        for (int j=0;j<4;j++) Box(mesh,lot,-w*.68f+j*w*.36f,-w*.52f+j*w*.36f,z-.025f,z,.70f,1.28f,Tint(0x465c58));
                    }
                    break;
                case BuildTool.WaterTower:
                    float tankRadius=Mathf.Min(w*.86f,lot.HalfDepth*.7f);
                    for (int s=-1;s<=1;s+=2) for (int j=-1;j<=1;j+=2)
                        Box(mesh,lot,s*tankRadius*.6f-.08f,s*tankRadius*.6f+.08f,j*1.2f-.09f,j*1.2f+.09f,.17f,2.84f,Tint(0x748a81));
                    Drum(mesh,lot.Center,tankRadius,2.66f,4.02f,Tint(0x7aa8ac));
                    Drum(mesh,lot.Center,tankRadius*1.04f,3.94f,4.13f,Tint(0xe6d7af));
                    Drum(mesh,lot.Center,tankRadius*.85f,4.13f,4.34f,Tint(0xa0bfba));
                    break;
                case BuildTool.WindTurbine:
                    Drum(mesh,lot.Center,.28f,.17f,.45f,Tint(0x919e96));
                    Drum(mesh,lot.Center,.12f,.45f,4.30f,Tint(0xd2d5c7));
                    Box(mesh,lot,-.18f,.18f,-.38f,.42f,4.10f,4.53f,Tint(0xc3d1c5));
                    break;
                case BuildTool.SolarArray:
                    for (int row=0;row<3;row++)
                    {
                        float z=-2.5f+row*1.8f;
                        Box(mesh,lot,-w*.62f,w*.62f,z+.38f,z+.65f,.17f,.58f,Tint(0x7f8a80));
                        for (int col=0;col<3;col++)
                        {
                            float left=w*(-.93f+col*.62f);
                            mesh.Quad(lot.ModelPoint(left,z,.49f),lot.ModelPoint(left,z+1.42f,.88f),
                                lot.ModelPoint(left+w*.58f,z+1.42f,.88f),lot.ModelPoint(left+w*.58f,z,.49f),Tint((row+col)%2==0?0x405e80:0x4e7190));
                        }
                    }
                    break;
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
                case BuildTool.Reclamation:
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
                    if (lot.Use==BuildTool.Reclamation)
                    {
                        Box(mesh,lot,-w*.9f,w*.9f,-.64f,.62f,.17f,1.42f,Tint(0x6a9e96));
                        Box(mesh,lot,-w*.96f,w*.96f,-.74f,.73f,1.42f,1.55f,Tint(0xd8ddb9));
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
