using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal static class WasteDrawing
    {
        public static void DrawBags(MapMesh mesh, BuildingLot lot)
        {
            int bags = Mathf.Min(3, lot.Trash / 4);
            for (int i = 0; i < bags; i++)
            {
                float x = lot.HalfWidth - .25f - i*.42f;
                float z = -lot.HalfDepth + .26f;
                Vector3 center = lot.Point(x,z,.24f);
                Vector3 top = center + Vector3.up*.26f, bottom = center - Vector3.up*.14f;
                for (int side = 0; side < 5; side++)
                {
                    Vector3 Rim(int n)
                    {
                        float angle = n * Mathf.PI * .4f;
                        return center + lot.Along*(.19f*Mathf.Cos(angle)) + lot.Back*(.19f*Mathf.Sin(angle));
                    }
                    Vector3 a = Rim(side), b = Rim(side+1);
                    var color = Tint(side%2 == 0 ? 0x4b5550 : 0x596059);
                    mesh.Triangle(a,b,top,color);
                    mesh.Triangle(b,a,bottom,color*.82f);
                }
            }
        }

        public static void Draw(MapMesh mesh, BuildingLot lot)
        {
            float w = lot.HalfWidth - .07f;
            void Box(float left,float right,float front,float back,float low,float high,int color) =>
                WorkplaceDrawing.Box(mesh,lot,left*w,right*w,front,back,low,high,Tint(color));
            Box(-1,1,-3.1f,3.1f,.06f,.14f,0xa29271);
            if (!lot.Completed) return;
            if (lot.Use == BuildTool.Landfill)
            {
                Box(-.95f,-.84f,-2.5f,2.95f,.14f,.63f,0x897d64);
                Box(.84f,.95f,-2.5f,2.95f,.14f,.63f,0x897d64);
                Box(-.84f,.84f,2.7f,2.95f,.14f,.63f,0x897d64);
                Box(-.8f,.8f,-.6f,2.6f,.14f,.19f,0x635c49);
                if (lot.Trash > 0)
                {
                    float fill = (float)lot.Trash / CitySanitation.DumpStorage;
                    Vector3 peak = lot.ModelPoint(.07f*w,.95f,.27f + fill*1.65f);
                    Vector3 a = lot.ModelPoint(-.75f*w,-.47f,.20f), b = lot.ModelPoint(.74f*w,-.45f,.20f);
                    Vector3 c = lot.ModelPoint(.73f*w,2.53f,.20f), d = lot.ModelPoint(-.72f*w,2.5f,.20f);
                    mesh.Triangle(a,b,peak,Tint(0x817a66)); mesh.Triangle(b,c,peak,Tint(0x8e8877));
                    mesh.Triangle(c,d,peak,Tint(0x79785c)); mesh.Triangle(d,a,peak,Tint(0x976f55));
                }
                // The scale house and yellow compactor identify an empty dump.
                Box(-.83f,-.22f,-2.85f,-1.24f,.14f,.81f,0xbbbd9a);
                Box(-.87f,-.19f,-2.92f,-1.18f,.81f,.93f,0x536760);
                Box(.12f,.66f,-2.53f,-1.19f,.14f,.36f,0x565951);
                Box(.13f,.66f,-2.47f,-1.24f,.36f,.59f,0xebba50);
                Box(.18f,.53f,-1.9f,-1.30f,.59f,.94f,0xb3ab83);
                return;
            }
            Box(-.88f,.61f,-2.56f,2.65f,.14f,1.68f,0xab7159);
            Box(-.91f,.65f,-2.62f,2.7f,1.68f,1.89f,0x59686a);
            Box(-.72f,.28f,-2.64f,-2.51f,.16f,1.16f,0x546267);
            Box(.57f,.94f,.5f,1.58f,.14f,3.93f,0xc8b89a);
            Box(.55f,.96f,.43f,1.65f,3.34f,3.62f,0xa25b44);
            Box(.52f,.99f,.36f,1.72f,3.93f,4.13f,0x556269);
            Box(-.60f,.13f,-.37f,1.04f,1.89f,2.27f,0x899698);
        }
    }
}
