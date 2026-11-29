using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal static class ProjectDrawing
    {
        public static void Draw(MapMesh mesh, BuildingLot lot)
        {
            // X and Z are fractions of this project's footprint, Y is in world metres.
            void Box(float x, float z, float w, float d, float bottom, float top, int color) =>
                WorkplaceDrawing.Box(mesh, lot, (x-w/2)*lot.HalfWidth, (x+w/2)*lot.HalfWidth,
                    (z-d/2)*3.2f, (z+d/2)*3.2f, bottom, top, Tint(color));
            Vector3 Point(float x, float z, float y) => lot.Point(x*lot.HalfWidth,z*lot.HalfDepth,y);
            const int stone = 0xe5dac1, metal = 0x586d72, glass = 0x598b98, ivory = 0xf3ecda, bronze = 0x508879;
            if (lot.Use == BuildTool.Dock) Box(-.64f,0,.72f,2,.05f,.22f,0xa18465);
            else Box(0,0,2,2,.05f,.16f,0xb6b4a2);
            if (!lot.Completed) return;
            switch (lot.Use)
            {
                case BuildTool.Statue:
                    Box(0,0,1.25f,1.25f,.16f,.45f,stone);
                    Box(0,0,.58f,.58f,.45f,1.45f,stone);
                    Box(0,0,.32f,.3f,1.45f,2.65f,bronze);
                    Box(0,0,.49f,.28f,2.65f,3.4f,bronze);
                    Box(0,0,.25f,.23f,3.4f,3.94f,bronze);
                    Box(.27f,0,.15f,.17f,3.13f,3.9f,bronze);
                    break;
                case BuildTool.Dock:
                    Box(-.66f,0,.59f,1.6f,.16f,2,0x927b67);
                    Box(-.66f,0,.65f,1.7f,2,2.3f,0x445c61);
                    for (int i=0; i<3; i++)
                    {
                        Box(.22f,-.70f+i*.62f,1.49f,.19f,.16f,.35f,0xccaa78);
                        Box(.82f,-.70f+i*.62f,.08f,.10f,.35f,.73f,metal);
                    }
                    Box(-.3f,.52f,.13f,.18f,.16f,3.6f,0xdfad53);
                    Box(.03f,.52f,.8f,.13f,3.3f,3.62f,0xdfad53);
                    break;
                case BuildTool.Museum:
                    Box(0,0,1.72f,1.66f,.16f,.48f,stone);
                    Box(0,.18f,1.48f,1.05f,.48f,3.1f,0xc6b49a);
                    for (int i=0; i<6; i++) Box(-.68f+i*.27f,-.63f,.075f,.12f,.48f,3.1f,ivory);
                    Box(0,0,1.68f,1.5f,3.1f,3.42f,ivory);
                    mesh.Triangle(Point(-.84f,-.75f,3.42f), Point(0,-.75f,4.65f), Point(.84f,-.75f,3.42f), Tint(stone));
                    foreach (int side in new[]{-1,1})
                        mesh.Quad(Point(side*.84f,-.75f,3.42f), Point(0,-.75f,4.65f), Point(0,.75f,4.65f), Point(side*.84f,.75f,3.42f), Tint(metal));
                    break;
                case BuildTool.Stadium:
                    Box(0,0,1.5f,1.3f,.16f,.24f,0x54865a);
                    Box(0,0,.018f,1.2f,.24f,.26f,ivory);
                    for (int side=-1; side<=1; side+=2)
                    {
                        for (int i=0; i<3; i++)
                        {
                            Box(0,side*(.65f+i*.12f),1.9f,.13f,.16f,.6f+i*.53f,0x527781);
                            Box(side*(.78f+i*.077f),0,.085f,1.18f,.16f,.6f+i*.53f,0xca8b61);
                        }
                        Box(side*.68f,0,.015f,.32f,.26f,.59f,ivory);
                    }
                    break;
                case BuildTool.Airport:
                    Box(0,-.34f,1.9f,.72f,.16f,.21f,0x505a5b);
                    for (int i=-4; i<=4; i++) Box(i*.2f,-.34f,.095f,.045f,.21f,.23f,ivory);
                    Box(-.22f,.55f,.96f,.48f,.16f,1.64f,glass);
                    Box(-.22f,.55f,1,.55f,1.64f,1.94f,stone);
                    Box(.53f,.53f,.12f,.2f,.16f,3.7f,stone);
                    Box(.53f,.53f,.23f,.32f,3.7f,4.68f,glass);
                    Box(.53f,.53f,.25f,.35f,4.68f,4.87f,metal);
                    // A parked light aircraft on the apron.
                    Box(-.78f,.33f,.28f,.06f,.31f,.53f,ivory);
                    Box(-.78f,.33f,.066f,.43f,.37f,.45f,ivory);
                    Box(-.89f,.33f,.041f,.16f,.45f,.64f,0xbd633e);
                    break;
                case BuildTool.LaunchPad:
                    mesh.Disc(Point(0,0,.18f),4.2f,Tint(metal),32);
                    Box(-.38f,.05f,.14f,.21f,.18f,7.8f,0xb5664f);
                    for (int i=1; i<=3; i++) Box(-.19f,.05f,.44f,.12f,i*2,i*2+.2f,metal);
                    for (int i=0; i<12; i++)
                    {
                        Vector3 Radial(int j) => new(Mathf.Cos(j*Mathf.PI/6),0,Mathf.Sin(j*Mathf.PI/6));
                        Vector3 a = Radial(i), b = Radial(i+1), c = lot.Center;
                        mesh.Quad(c+a*.76f+Vector3.up*.22f,c+b*.76f+Vector3.up*.22f,c+b*.76f+Vector3.up*6.4f,c+a*.76f+Vector3.up*6.4f,Tint(i%4==0 ? 0x67767a : ivory));
                        mesh.Triangle(c+a*.76f+Vector3.up*6.4f,c+b*.76f+Vector3.up*6.4f,c+Vector3.up*8.3f,Tint(ivory));
                        if (i%3==0) mesh.Triangle(c+a*1.42f+Vector3.up*.25f,c+a*.65f+Vector3.up*.25f,c+a*.65f+Vector3.up*2.1f,Tint(0xc57759));
                    }
                    break;
            }
        }
    }
}
