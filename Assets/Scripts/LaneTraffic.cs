using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    // Snapshot the moving vehicles before a substep so leaders and followers use the same instant.
    internal sealed class LaneTraffic
    {
        readonly Dictionary<Vector2Int,List<(Vector3 position,Vector3 heading)>> cells = new();
        readonly List<List<(Vector3 position,Vector3 heading)>> active = new();
        static Vector2Int Cell(Vector3 p) => new(Mathf.FloorToInt(p.x/5),Mathf.FloorToInt(p.z/5));
        public void Clear()
        {
            foreach (var cell in active) cell.Clear();
            active.Clear();
        }
        public void Add(Vector3 position,Vector3 heading)
        {
            var key=Cell(position);
            if (!cells.TryGetValue(key,out var occupants)) cells.Add(key,occupants=new());
            if (occupants.Count==0) active.Add(occupants);
            occupants.Add((position,heading));
        }
        public int WeatherSpeed=100;
        public CitySignals Signals;
        public float Limit(Vector3 position,Vector3 heading,float speed)
        {
            speed*=WeatherSpeed*.01f;
            if (Signals!=null) speed=Signals.Limit(position,heading,speed);
            var key=Cell(position);
            for (int x=-1;x<=1;x++)
            for (int z=-1;z<=1;z++)
            {
                if (!cells.TryGetValue(key+new Vector2Int(x,z),out var occupants)) continue;
                foreach (var lead in occupants)
                {
                    Vector3 delta=lead.position-position;
                    if (delta.sqrMagnitude>20 || Vector3.Dot(heading,lead.heading)<.7f) continue;
                    float forward=Vector3.Dot(delta,heading);
                    if (forward<=.01f || (delta-heading*forward).sqrMagnitude>.52f) continue;
                    speed=Mathf.Min(speed,Mathf.Max(0,forward-2.65f)*3);
                }
            }
            return speed;
        }
    }
}
