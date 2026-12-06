using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RailDrawing
    {
        // Poles, lamps and striped arms share the vehicle mesh, so their pose follows city time.
        void DrawGates(LevelCrossings network)
        {
            foreach (var g in network.Gates)
            {
                for (int sign=1;sign>=-1;sign-=2)
                {
                    if (g.oneWay && sign<0) continue;
                    var forward=g.road*sign; var side=g.Side*sign;
                    var pivot=g.center-forward*(g.stop-1.75f)+side*(g.width+.24f);
                    var reach=side*(g.oneWay?g.width*2+.4f:g.width+.36f);
                    var bar=pivot-forward*.52f+Vector3.up*.245f;
                    vehicles.Strip(bar-side*.24f,bar-reach,.17f,Tint(0xf9efd5));
                    var mast=new BuildingLot(pivot,forward,side,.18f,halfDepth:.17f);
                    WorkplaceDrawing.Box(vehicles,mast,-.13f,.13f,-2.5f,2.5f,.16f,2.12f,Tint(0x5e6463));
                    Vector3 lamp=pivot-forward*.16f+Vector3.up*1.63f;
                    for (int which=-1;which<=1;which+=2)
                    {
                        bool lit=g.Closed && ((int)(network.Time*3)%2==0)==(which>0);
                        var lens=new BuildingLot(lamp+side*.22f*which,forward,side,.18f,halfDepth:.18f);
                        var color=Tint(lit?0xff493a:0x492f32);
                        if (lit) color.a=.125f;
                        WorkplaceDrawing.Box(vehicles,lens,-.16f,.16f,-3.0f,3.0f,-.13f,.13f,color);
                    }
                    var cross=pivot+Vector3.up*2.15f;
                    Beam(cross-side*.42f-Vector3.up*.22f,cross+side*.42f+Vector3.up*.22f,forward,.07f,Tint(0xece7d9));
                    Beam(cross-side*.42f+Vector3.up*.22f,cross+side*.42f-Vector3.up*.22f,forward,.07f,Tint(0xece7d9));
                    float angle=(1-g.arm)*80*Mathf.Deg2Rad;
                    var start=pivot+Vector3.up*.88f;
                    var end=start-reach*Mathf.Cos(angle)+Vector3.up*(reach.magnitude*Mathf.Sin(angle));
                    int bands=Mathf.Max(4,Mathf.CeilToInt(reach.magnitude/.46f));
                    for (int k=0;k<bands;k++)
                        Beam(Vector3.Lerp(start,end,(float)k/bands),Vector3.Lerp(start,end,(float)(k+1)/bands),
                            forward,.095f,Tint(k%2==0?0xf5e3cb:0xcc4339));
                }
            }
        }
        void Beam(Vector3 a,Vector3 b,Vector3 forward,float half,Color color)
        {
            var thickness=Vector3.Cross(forward,(b-a).normalized)*half;
            var depth=forward*half;
            vehicles.Quad(a+thickness-depth,b+thickness-depth,b-thickness-depth,a-thickness-depth,color);
            vehicles.Quad(a+thickness+depth,b+thickness+depth,b+thickness-depth,a+thickness-depth,color);
            vehicles.Quad(a-thickness+depth,b-thickness+depth,b+thickness+depth,a+thickness+depth,color*.87f);
            vehicles.Quad(a-thickness-depth,b-thickness-depth,b-thickness+depth,a-thickness+depth,color*.87f);
            vehicles.Quad(a+thickness-depth,a-thickness-depth,a-thickness+depth,a+thickness+depth,color);
            vehicles.Quad(b+thickness+depth,b-thickness+depth,b-thickness-depth,b+thickness-depth,color);
        }
    }
}