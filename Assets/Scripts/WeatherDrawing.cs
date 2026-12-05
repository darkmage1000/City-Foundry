using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class WeatherDrawing
    {
        static readonly int Overcast=Shader.PropertyToID("_FoundryOvercast");
        readonly MapMesh mesh;
        int lastTick=-1;
        Vector2Int lastCenter;
        int lastExtent;
        bool active;
        public WeatherDrawing(Transform parent,Material material) { mesh=new MapMesh(parent,"Local precipitation",material); }
        public void Dispose() { Shader.SetGlobalFloat(Overcast,0); mesh.Dispose(); }
        static float Fraction(float v)=>v-Mathf.Floor(v);
        public void Draw(CoastalWeather weather,float time,Vector3 focus,float zoom,bool show)
        {
            Shader.SetGlobalFloat(Overcast,show?Mathf.Clamp01((100-weather.Solar)/65f):0);
            if (!show || !weather.Wet)
            {
                if (active) { mesh.Clear(); mesh.Apply(); active=false; }
                return;
            }
            int tick=Mathf.FloorToInt(time*10),extent=Mathf.CeilToInt(zoom*.24f)+2;
            var cell=new Vector2Int(Mathf.FloorToInt(focus.x/10),Mathf.FloorToInt(focus.z/10));
            if (active && tick==lastTick && cell==lastCenter && extent==lastExtent) return;
            active=true; lastTick=tick; lastCenter=cell; lastExtent=extent; mesh.Clear();
            bool snow=weather.Snowing;
            for (int x=cell.x-extent;x<=cell.x+extent;x++)
            for (int z=cell.y-extent;z<=cell.y+extent;z++)
            {
                uint seed=unchecked((uint)(x*73856093 ^ z*19349663)); seed^=seed>>14; seed*=1597334677u;
                if (weather.Kind!=WeatherKind.Storm && seed%3==0) continue;
                float phase=Fraction(((seed>>9)%997)*.001f-time*(snow?.23f:1.24f));
                float px=x*10+(seed%128)*.072f,pz=z*10+((seed>>16)%128)*.072f;
                var p=new Vector3(px+phase*(snow?1.8f:2.1f),.18f+phase*9,pz);
                if (snow) mesh.Disc(p,.15f,Tint(0xe8efea),4);
                else
                {
                    var tip=p+new Vector3(.21f,.91f,0); var side=Vector3.right*.049f;
                    mesh.Quad(p-side,p+side,tip+side,tip-side,Tint(0xa4bec0));
                }
            }
            mesh.Apply();
        }
    }
}
