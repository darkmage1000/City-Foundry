using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal enum WarehouseMode { Buffer, Receive, Ship, Liquidate }

    internal static class Warehousing
    {
        public const int Capacity=36, RailReach=18;
        public static readonly string[] Modes={"Local buffer","Receive rail","Ship by rail","Sell stock"};
        public static readonly int[] Colors={0xcfac55,0x7d996a,0x898dab,0xb37657,0x548e9a};
        public static bool Online(BuildingLot site)=>site.Completed && site.StreetDistrict!=0 && (site.Supply&Supply.Power)!=0;
        public static int Space(BuildingLot site)=>Mathf.Max(0,Capacity-site.FreightStock-site.IncomingCargo-site.OutgoingCargo);
        public static string Describe(BuildingLot site)=>$"{CityTrade.CargoNames[(int)site.WarehouseCargo]} · {site.FreightStock}/{Capacity} stored · {Modes[(int)site.WarehouseMode]}";
        public static bool ChangeCargo(BuildingLot site,Cargo type)
        {
            if (site.FreightStock+site.OutgoingCargo+site.IncomingCargo!=0 || (uint)type>4) return false;
            site.WarehouseCargo=type; return true;
        }
        public static void Draw(MapMesh mesh,BuildingLot lot)
        {
            float w=lot.HalfWidth*.91f;
            void Box(float x,float xx,float z,float zz,float low,float high,int color)
                =>WorkplaceDrawing.Box(mesh,lot,x*w,xx*w,z,zz,low,high,Tint(color));
            Box(-1,1,-3.05f,3.06f,.055f,.12f,0xa3a796);
            if (!lot.Completed) return;
            Box(-.91f,.91f,-.42f,2.83f,.12f,2.07f,0x859ca0);
            Box(-.96f,.96f,-.5f,2.91f,2.07f,2.22f,0x4d696d);
            for (int i=0;i<3;i++) Box(-.82f+i*.63f,-.45f+i*.63f,-.45f,-.41f,.14f,1.48f,0xe6d8a1);
            Box(-1,1,-.93f,-.4f,1.59f,1.68f,0x6b7e79);
            int stacks=Mathf.CeilToInt(6*(float)lot.FreightStock/Capacity);
            for (int i=0;i<stacks;i++)
            {
                float x=-.82f+(i%3)*.60f,z=-2.74f+(i/3)*.72f;
                Box(x,x+.47f,z,z+.63f,.12f,.59f,Colors[(int)lot.WarehouseCargo]);
                Box(x+.20f,x+.26f,z,z+.63f,.59f,.61f,0xe1ceaa);
            }
        }
    }
}
