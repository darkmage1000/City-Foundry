using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class CitySignals
    {
        internal sealed class Junction
        {
            public Vector3 Center;
            public Vector3[] Arms,Axes;
            public float[] ArmWidths;
            public float Width;
            public bool Enabled;
            public int Phase(double time)
            {
                double cycle=Axes.Length*7;
                double local=(time+Mathf.Abs(Center.x*.51f+Center.z*.73f))%cycle;
                return local%7>=6.2 ? -1 : (int)(local/7);
            }
            public bool Green(Vector3 heading,double time)
            {
                int phase=Phase(time); return phase>=0 && Mathf.Abs(Vector3.Dot(heading,Axes[phase]))>.94f;
            }
        }
        readonly HashSet<Vector2Int> configured=new();
        readonly Dictionary<Vector2Int,List<Junction>> near=new();
        readonly List<Junction> junctions=new();
        public IReadOnlyList<Junction> Junctions=>junctions;
        public int Operating {get;private set;}
        public double Time;
        static Vector2Int Key(Vector3 p)=>new(Mathf.RoundToInt(p.x*1000),Mathf.RoundToInt(p.z*1000));
        static Vector2Int Bin(Vector3 p)=>new(Mathf.FloorToInt(p.x/20),Mathf.FloorToInt(p.z/20));
        public Vector2Int[] Save()=>configured.ToArray();
        public void Restore(Vector2Int[] keys) { if (keys!=null) configured.UnionWith(keys); }
        public void Rebuild(StreetRoutes streets)
        {
            junctions.Clear(); near.Clear(); Operating=0;
            foreach (var j in streets.Intersections)
            {
                j.Enabled=configured.Contains(Key(j.Center));
                if (j.Enabled) Operating++;
                junctions.Add(j);
                var bin=Bin(j.Center);
                for (int x=-1;x<=1;x++) for (int z=-1;z<=1;z++)
                {
                    var key=bin+new Vector2Int(x,z);
                    if (!near.TryGetValue(key,out var list)) near[key]=list=new();
                    list.Add(j);
                }
            }
        }
        public Junction Pick(Vector3 p)
        {
            if (!near.TryGetValue(Bin(p),out var list)) return null;
            Junction closest=null; float best=float.PositiveInfinity;
            foreach (var j in list)
            {
                float dist=(j.Center-p).sqrMagnitude;
                if (dist>=best || dist>(j.Width+2)*(j.Width+2)) continue;
                best=dist; closest=j;
            }
            return closest;
        }
        public void Toggle(Junction j)
        {
            if (j==null || !junctions.Contains(j)) return;
            j.Enabled=!j.Enabled;
            if (j.Enabled) {configured.Add(Key(j.Center));Operating++;}
            else {configured.Remove(Key(j.Center));Operating--;}
        }
        public float Limit(Vector3 pos,Vector3 heading,float speed)
        {
            if (Operating==0 || !near.TryGetValue(Bin(pos),out var nearby)) return speed;
            heading.y=0;
            foreach (var j in nearby)
            {
                if (!j.Enabled || j.Green(heading,Time)) continue;
                Vector3 delta=j.Center-pos; delta.y=0;
                float forward=Vector3.Dot(delta,heading),stop=j.Width+.75f;
                if (forward<stop-.55f || forward>stop+7 || (delta-heading*forward).sqrMagnitude>j.Width*j.Width) continue;
                bool approach=false;
                foreach (var arm in j.Arms) if (Vector3.Dot(heading,-arm)>.95f) { approach=true; break; }
                if (approach) speed=Mathf.Min(speed,Mathf.Max(0,(forward-stop)*2));
            }
            return speed;
        }
    }
}
