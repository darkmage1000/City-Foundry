using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal static class Offices
    {
        public static bool IsOffice(BuildTool use) => use == BuildTool.Office || use == BuildTool.OfficeTower;
        public static int Tier(BuildTool use) => use == BuildTool.OfficeTower ? 2 : use == BuildTool.Office ? 1 : 0;
        public static int Qualification(BuildingLot home) => home.Diploma == BuildTool.College ? 2 : home.Diploma == BuildTool.High ? 1 : 0;
        public static string Credential(BuildingLot home) => Qualification(home) switch
        {
            2 => "College degree", 1 => "High school diploma", _ => "No diploma yet"
        };
        public static int Seats(BuildTool use) => use == BuildTool.OfficeTower ? 12 : 4;
        public static string Requirement(BuildTool use) => use == BuildTool.OfficeTower ? "College degree" : "High school diploma";
        public static string Name(BuildTool use) => use == BuildTool.OfficeTower ? "Office tower" : "Office";

        public static void Draw(MapMesh mesh, BuildingLot lot, float width)
        {
            bool tower = lot.Use == BuildTool.OfficeTower;
            int floors = tower ? 12 + lot.Style % 3 : 3 + lot.Style % 2;
            const float floorHeight = .91f;
            int glass = tower ? 0x4b8192 : 0x648487;
            int trim = tower ? 0xccd6ce : 0xd4bc98;
            void Box(float x, float front, float back, float low, float high, int color) =>
                WorkplaceDrawing.Box(mesh,lot,-x,x,front,back,low,high,Tint(color));

            Box(width,-1.82f,2.5f,.16f,1.25f,tower ? 0x596968 : 0xb98267);
            WorkplaceDrawing.Box(mesh,lot,-width*.76f,-width*.24f,-1.85f,-1.78f,.18f,.92f,Tint(0x344e59));
            Box(width+.07f,-2.02f,2.55f,1.25f,1.42f,trim);
            float roof = 1.42f;
            for (int floor = 0; floor < floors; floor++)
            {
                bool setback = tower && floor >= floors-3;
                float x = width * (setback ? .71f : .94f);
                float front = setback ? -.99f : -1.63f;
                Box(x,front,2.25f,roof,roof+floorHeight,glass);
                for (int i=-1; i<=1; i++)
                {
                    float mullion = x*i*.67f;
                    WorkplaceDrawing.Box(mesh,lot,mullion-.027f,mullion+.027f,front-.02f,front,roof,roof+floorHeight,Tint(trim));
                }
                roof += floorHeight;
                Box(x+.04f,front-.04f,2.3f,roof-.13f,roof,trim);
            }
            Box(width*.39f,-.05f,1.42f,roof,roof+.46f,0x738582);
            if (tower) Box(.045f,.62f,.73f,roof+.46f,roof+1.65f,0xc3c8b8);
        }
    }
}
