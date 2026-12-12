using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class HarborDrawing
    {
        readonly MapMesh fleet;
        bool visible;
        public HarborDrawing(Transform parent,Material material) { fleet=new MapMesh(parent,"Harbor vessels and shore parties",material,true); }
        public void Dispose()=>fleet.Dispose();
        public static void Pier(MapMesh mesh,BuildingLot site)
        {
            float w=site.HalfWidth;
            void Box(float l,float r,float a,float b,float bottom,float top,int rgb)=>
                WorkplaceDrawing.Box(mesh,site,l,r,a,b,bottom,top,Tint(rgb));
            Box(-w,w,-3,3,.1f,.66f,0xb6a98a);
            for (float i=-w+1;i<w;i+=2)
            {
                Box(i,i+.22f,-3.13f,-2.8f,.03f,.92f,0x534e44);
                Box(i,i+.22f,2.8f,3.13f,.03f,.92f,0x534e44);
            }
            if (site.Use==BuildTool.CargoPier)
            {
                for (int i=0;i<3;i++) Box(-w+1+i*2,-w+2.7f+i*2,-2.4f,-.1f,.66f,2,i==1?0x557f79:0xae6249);
                Box(w-2,w-1.4f,.5f,1.1f,.66f,6,0xd99a3a);
                Box(w-3,w+3.4f,.45f,1.15f,5.6f,6,0xe5ac4f);
                Box(w+2.9f,w+3.05f,.7f,.9f,3,5.6f,0x384b51);
            }
            else
            {
                int roof=site.Use==BuildTool.FerryPier?0x387e83:0x385b79;
                Box(-w+.5f,w*.25f,-2,2,.66f,2.3f,0xe8ddbd);
                Box(-w+.8f,w*.25f-.2f,-2.05f,-1.97f,1.1f,1.9f,0x537578);
                Box(-w+.2f,w*.25f+.3f,-2.3f,2.3f,2.3f,2.55f,roof);
            }
        }
        public void Draw(CityHarbor harbor)
        {
            var h=harbor.Data;
            bool active=h.ferry.phase!=CityHarbor.Phase.Idle || h.freighter.phase!=CityHarbor.Phase.Idle || h.liner.phase!=CityHarbor.Phase.Idle;
            if (!active && !visible) return;
            visible=active;
            fleet.Clear(); Ship(h.ferry,0); Ship(h.freighter,1); Ship(h.liner,2);
            if (h.tour!=null)
            {
                var p=h.tour.Position;
                for (int i=0;i<5;i++) fleet.Disc(p+new Vector3((i%3-1)*.42f,.55f,i/3*.48f),.21f,Tint(i%2==0?0xf6d48e:0xc96f55),8);
            }
            fleet.Apply();
        }
        void Ship(CityHarbor.Vessel ship,int type)
        {
            if (ship.phase==CityHarbor.Phase.Idle) return;
            var forward=ship.heading; var right=Vector3.Cross(Vector3.up,forward);
            float width=type==0?1.05f:type==1?2.05f:2.4f, length=type==0?3:type==1?6.7f:8.3f;
            Vector3 P(float x,float z,float y)=>ship.position+right*(x*width)+forward*(z*length)+Vector3.up*y;
            void Deck(float a,float b,float c,float d,float lo,float hi,int rgb)
            {
                Color col=Tint(rgb);
                var v=P(a,c,hi); var w=P(b,c,hi); var x=P(b,d,hi); var y=P(a,d,hi);
                var down=Vector3.down*(hi-lo);
                fleet.Quad(v,w,x,y,col); fleet.Quad(v,w,w+down,v+down,col*.72f);
                fleet.Quad(w,x,x+down,w+down,col*.86f); fleet.Quad(x,y,y+down,x+down,col*.91f); fleet.Quad(y,v,v+down,y+down,col*.77f);
            }
            int hull=type==1?0x394f59:type==2?0x354863:0x24777b;
            Deck(-1,1,-1,.62f,.12f,1,hull);
            var bow=P(0,1,1); var left=P(-1,.62f,1); var starboard=P(1,.62f,1);
            fleet.Triangle(left,starboard,bow,Tint(hull)); var drop=Vector3.down*.82f;
            fleet.Quad(left,bow,bow+drop,left+drop,Tint(hull)*.8f); fleet.Quad(starboard,bow,bow+drop,starboard+drop,Tint(hull)*.9f);
            if (type==1)
            {
                Deck(-.81f,.81f,-.93f,-.59f,1,2.5f,0xe6e5d1);
                for (int i=0;i<3;i++) for (int j=0;j<2;j++) Deck(-.86f+j*.88f,-.1f+j*.88f,-.48f+i*.35f,-.18f+i*.35f,1,2.1f,(i+j)%2==0?0xb85c41:0x438287);
            }
            else
            {
                Deck(-.88f,.88f,-.86f,.58f,1,1.55f,0xf1ead7); Deck(-.78f,.78f,-.7f,.52f,1.55f,2,0x567982);
                Deck(-.83f,.83f,-.74f,.56f,2,2.2f,0xf3ebd5);
                if (type==2) { Deck(-.65f,.65f,-.6f,.42f,2.2f,3.15f,0xe7e4d7); Deck(-.24f,.24f,-.36f,-.13f,3.15f,4.25f,0xb85e46); }
            }
            if (ship.phase==CityHarbor.Phase.Moored) return;
            for (int side=-1;side<=1;side+=2)
                fleet.Strip(P(.85f*side,-.85f,.08f),P(1.45f*side,-1.65f,.08f),.16f,Tint(0xc1ded2));
        }
    }
}
