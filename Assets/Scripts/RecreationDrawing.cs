using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal static class RecreationDrawing
    {
        public static void Draw(MapMesh mesh,BuildingLot lot)
        {
            float w=lot.HalfWidth*.94f;
            void Box(float x,float xx,float z,float zz,float h,float top,int color)=>WorkplaceDrawing.Box(mesh,lot,x*w,xx*w,z,zz,h,top,Tint(color));
            Vector3 P(float x,float z,float h)=>lot.ModelPoint(x*w,z,h);
            bool garden=lot.Use==BuildTool.Garden;
            Box(-1,1,-3,3,.05f,.11f,garden?0x89a66e:lot.Use==BuildTool.Plaza?0xd0bea0:lot.Use==BuildTool.SportsCourt?0x679597:0xd0b981);
            if (!lot.Completed) return;
            if (lot.Use==BuildTool.SportsCourt)
            {
                var line=Tint(0xf0e7bf);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    mesh.Strip(P(sign*.85f,-2.65f,.13f),P(sign*.85f,2.65f,.13f),.06f,line);
                    mesh.Strip(P(-.85f,sign*2.65f,.13f),P(.85f,sign*2.65f,.13f),.06f,line);
                    Box(-.04f,.04f,sign*2.78f-.05f,sign*2.78f+.05f,.12f,1.45f,0x506663);
                    Box(-.28f,.28f,sign*2.7f-.06f,sign*2.7f+.06f,1.14f,1.57f,0xeee9d8);
                    mesh.Disc(P(0,sign*2.45f,1.19f),.18f,Tint(0xc88858),9);
                }
                mesh.Strip(P(-.84f,0,.135f),P(.84f,0,.135f),.06f,line);
                mesh.Disc(P(0,0,.14f),.41f,line,16); mesh.Disc(P(0,0,.145f),.34f,Tint(0x679597),16);
            }
            else if (lot.Use==BuildTool.Playground)
            {
                Box(-.84f,-.09f,.60f,1.65f,.14f,1.10f,0xd88759);
                Box(-.91f,-.02f,.55f,1.72f,1.61f,1.74f,0x37878a);
                for (int i=0;i<2;i++) Box(-.79f+.58f*i,-.72f+.58f*i,.68f,.78f,1.10f,1.62f,0xe8c174);
                mesh.Quad(P(-.69f,.62f,1.12f),P(-.26f,.62f,1.12f),P(-.26f,-.98f,.14f),P(-.69f,-.98f,.14f),Tint(0x71a7a1));
                for (int i=0;i<2;i++) Box(.20f+i*.59f,.26f+i*.59f,-1.85f,-1.73f,.11f,1.63f,0x805f48);
                Box(.16f,.89f,-1.89f,-1.69f,1.58f,1.7f,0xe7b760);
                for (int i=0;i<2;i++) Box(.37f+i*.31f,.389f+i*.31f,-1.82f,-1.78f,.57f,1.58f,0x526362);
                Box(.33f,.73f,-1.98f,-1.62f,.51f,.58f,0x53778d);
            }
            else if (garden)
            {
                Box(-.13f,.13f,-3,3,.12f,.15f,0xcac2a1);
                for (int side=-1;side<=1;side+=2)
                for (int i=0;i<3;i++)
                {
                    float x=side*.52f,z=-1.9f+i*1.68f;
                    Box(x-.31f,x+.31f,z-.54f,z+.54f,.13f,.27f,0x8e7254);
                    for (int j=0;j<3;j++) mesh.Disc(P(x+(j-1)*.13f,z+.16f*(j%2),.34f),.19f,Tint(i==0?0xd98e96:i==1?0xe5bd60:0x9c8cb0),8);
                }
                Box(-.83f,.83f,2.36f,2.66f,1.30f,1.47f,0x729584);
                for (int s=-1;s<=1;s+=2) Box(s*.76f-.05f,s*.76f+.05f,2.40f,2.57f,.11f,1.31f,0x7d7857);
            }
            else
            {
                for (int s=-1;s<=1;s+=2)
                {
                    float x=s*.51f;
                    Box(x-.31f,x+.31f,.30f,1.64f,.13f,.78f,0xb28b61);
                    for (int i=0;i<3;i++) Box(x-.37f+i*.25f,x-.12f+i*.25f,.18f,1.76f,1.33f,1.46f,i%2==0?(s>0?0xd48164:0x62968a):0xe8dab3);
                    for (int i=0;i<2;i++) Box(x-.29f+i*.53f,x-.24f+i*.53f,.40f,.49f,.76f,1.34f,0x85684e);
                }
                mesh.Disc(P(0,-1.34f,.15f),.82f,Tint(0xa5a89a),16);
                mesh.Disc(P(0,-1.34f,.18f),.65f,Tint(0x79a9ad),16);
                Box(-.09f,.09f,-1.47f,-1.25f,.18f,.75f,0xbeb9a8);
            }
        }
        public static void Bunting(MapMesh mesh,BuildingLot lot)
        {
            float w=lot.HalfWidth*.85f,d=lot.HalfDepth*.84f;
            for (int s=-1;s<=1;s+=2)
            {
                var a=lot.Point(-w,s*d,2.4f); var b=lot.Point(w,s*d,2.4f);
                for (int end=-1;end<=1;end+=2)
                    WorkplaceDrawing.Box(mesh,lot,end*w-.055f,end*w+.055f,s*2.69f-.07f,s*2.69f+.07f,.1f,2.42f,Tint(0x836d55));
                for (int i=0;i<9;i++)
                {
                    var l=Vector3.Lerp(a,b,i/9f); var r=Vector3.Lerp(a,b,(i+1)/9f);
                    mesh.Triangle(l,r,(l+r)*.5f-Vector3.up*.44f,Tint(i%3==0?0xf1bd63:i%3==1?0xd77c68:0x5d9c9c));
                }
            }
        }
    }
}
