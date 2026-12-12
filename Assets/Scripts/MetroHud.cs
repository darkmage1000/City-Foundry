using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public bool DraftMetro;
        public IReadOnlyList<Vector3> DraftRoute;

        // The diagram stays visible above tall buildings at every camera pitch.
        void DrawTunnel(IReadOnlyList<Vector3> route, CityBuses.Line line)
        {
            if (Event.current.type!=EventType.Repaint || route.Count==0) return;
            Vector2 Project(Vector3 world)
            {
                var p=Navigation.ScreenPoint(world);
                return new Vector2(p.x/Scale,H-p.y/Scale);
            }
            var color=line==null?Tint(0xffc460):line.Active?Tint(line.Color):Tint(0x787d87);
            var matrix=GUI.matrix;
            int segments=route.Count==2 ? 1 : route.Count;
            for (int i=0;i<segments && route.Count>1;i++)
            {
                var a=Project(route[i]);
                var delta=Project(route[(i+1)%route.Count])-a;
                GUI.matrix=matrix*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg),Vector3.one);
                Box(new Rect(0,-4,delta.magnitude,8),Ink);
                Box(new Rect(0,-2,delta.magnitude,4),color);
            }
            GUI.matrix=matrix;
            for (int i=0;i<route.Count;i++)
            {
                var p=Project(route[i]);
                var r=new Rect(p.x-12,p.y-12,24,24);
                Box(r,Paper);
                Caption(r,(i+1).ToString(),buttonDark);
            }
            if (line?.Active==true)
            {
                var p=Project(line.Position);
                Box(new Rect(p.x-15,p.y-34,30,22),Ink);
                Caption(new Rect(p.x-15,p.y-34,30,22),"M",buttonLight);
            }
        }
    }
}
