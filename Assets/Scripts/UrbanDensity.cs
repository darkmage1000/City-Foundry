using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal static class UrbanDensity
    {
        public static bool IsHome(BuildTool use)=>use==BuildTool.Residential || use==BuildTool.Apartments;
        public static bool IsRetail(BuildTool use)=>use==BuildTool.Commercial || use==BuildTool.ShoppingCenter;
        public static int Homes(BuildTool use)=>use==BuildTool.Apartments ? 4 : use==BuildTool.Residential ? 1 : 0;
        public static int Shops(BuildTool use)=>use==BuildTool.ShoppingCenter ? 3 : use==BuildTool.Commercial ? 1 : 0;
        public static bool Garage(BuildTool use)=>Offices.IsOffice(use) || use==BuildTool.Apartments || use==BuildTool.ShoppingCenter;

        public static void Draw(MapMesh mesh,BuildingLot lot,float w)
        {
            bool apartments=lot.Use==BuildTool.Apartments;
            int floors=(apartments ? 4+lot.Style%2 : 3)+lot.Level-1;
            int wall=apartments ? (lot.Style%2==0 ? 0xc0886a : 0xdbbc99) : 0xb9b6a6;
            int trim=apartments ? 0xe4d3b7 : 0x477b7a;
            void Box(float left,float right,float front,float back,float low,float high,int color)=>
                WorkplaceDrawing.Box(mesh,lot,left*w,right*w,front,back,low,high,color==0xb0c0aa || color==0x798e8d ? WindowTint(color,lot) : Tint(color));
            Box(-1,1,-2.2f,2.52f,.12f,.26f,0x9f9d8a);
            for (int i=0;i<floors;i++)
            {
                float baseY=.26f+i*1.22f;
                Box(-.90f,.90f,-1.69f,2.19f,baseY,baseY+1.18f,wall);
                Box(-.96f,.96f,-1.78f,2.26f,baseY+1.09f,baseY+1.22f,trim);
                for (int window=0;window<3;window++)
                {
                    float left=-.77f+.55f*window;
                    int glass=(lot.Style+window+i)%3==0 ? 0xb0c0aa : 0x637f85;
                    Box(left,left+.38f,-1.73f,-1.67f,baseY+.31f,baseY+.91f,glass);
                    Box(left,left+.38f,2.16f,2.23f,baseY+.31f,baseY+.91f,glass);
                }
                for (int side=-1;side<=1;side+=2)
                    for (int j=0;j<3;j++)
                        Box(.90f*side-.014f,.90f*side+.014f,-1.16f+j*1.10f,-.56f+j*1.10f,baseY+.35f,baseY+.88f,0x798e8d);
                if (apartments && i>0) Box(-.84f,-.27f,-1.99f,-1.62f,baseY+.08f,baseY+.27f,0xbac1af);
            }
            float roof=.26f+floors*1.22f;
            Box(-.92f,.92f,-1.72f,2.22f,roof,roof+.12f,0x666f6b);
            Box(-.66f,-.18f,.52f,1.65f,roof+.12f,roof+.55f,0x85918a);
            Box(-.35f,.22f,-1.76f,-1.61f,.19f,1.22f,0x566c6e);
            Box(apartments?-.45f:-.99f,apartments?.30f:.99f,-2.16f,-1.60f,1.22f,1.40f,apartments?0x6c8071:0xd29050);
        }
    }
}
