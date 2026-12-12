using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    // Snapshot the moving vehicles before a substep so leaders and followers use the same instant.
    internal sealed class LaneTraffic
    {
        readonly List<Vector3> walkers=new();
        readonly Dictionary<Vector2Int,List<(Vector3 position,Vector3 heading,float speed)>> cells = new();
        readonly List<List<(Vector3 position,Vector3 heading,float speed)>> active = new();
        static Vector2Int Cell(Vector3 p) => new(Mathf.FloorToInt(p.x/5),Mathf.FloorToInt(p.z/5));
        public void Clear()
        {
            foreach (var cell in active) cell.Clear();
            active.Clear(); walkers.Clear();
        }
        public void AddWalker(Vector3 position)=>walkers.Add(position);
        public void Add(Vector3 position,Vector3 heading,float speed=float.PositiveInfinity)
        {
            var key=Cell(position);
            if (!cells.TryGetValue(key,out var occupants)) cells.Add(key,occupants=new());
            if (occupants.Count==0) active.Add(occupants);
            occupants.Add((position,heading,speed));
        }
        public LevelCrossings Crossings;
        public void Survey(LevelCrossings.Gate gate)
        {
            float radius=gate.stop+gate.width+6;
            var extent=new Vector3(radius,0,radius);
            var min=Cell(gate.center-extent); var max=Cell(gate.center+extent);
            for (int x=min.x;x<=max.x;x++) for (int z=min.y;z<=max.y;z++)
                if (cells.TryGetValue(new Vector2Int(x,z),out var occupants))
                    foreach (var car in occupants)
                    {
                        if (gate.Inside(car.position)) gate.busy=true;
                        else if (car.speed<1.3f && gate.Approach(car.position,car.heading)<5) gate.waiting++;
                    }
            foreach (var person in walkers) if (gate.Inside(person)) gate.busy=true;
        }
        public bool ExitBlocked(LevelCrossings.Gate gate,Vector3 position,Vector3 heading)
        {
            float alignment=Vector3.Dot(heading,gate.road);
            float along=Vector3.Dot(gate.center-position,gate.road)*Mathf.Sign(alignment);
            var exit=position+heading*((along+gate.stop)/Mathf.Abs(alignment));
            var key=Cell(exit);
            for (int x=-1;x<=1;x++) for (int z=-1;z<=1;z++)
                if (cells.TryGetValue(key+new Vector2Int(x,z),out var leaders))
                    foreach (var lead in leaders)
                    {
                        if (lead.speed>1 || Vector3.Dot(heading,lead.heading)<.75f) continue;
                        var delta=lead.position-exit; delta.y=0;
                        float ahead=Vector3.Dot(delta,heading);
                        if (ahead>=-1.5f && ahead<=2.8f && (delta-heading*ahead).sqrMagnitude<.52f) return true;
                    }
            return false;
        }
        public float CrossingStep(Vector3 position,Vector3 heading,float distance,bool road=true)=>
            Crossings==null?distance:Mathf.Min(distance,Crossings.StopDistance(position,heading,road?this:null));
        public int WeatherSpeed=100;
        public CitySignals Signals;
        public float Limit(Vector3 position,Vector3 heading,float speed)
        {
            speed*=WeatherSpeed*.01f;
            if (Crossings!=null) speed=Mathf.Min(speed,Crossings.StopDistance(position,heading,this)*2);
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
                    // Both drivers must agree who is ahead while their lanes
                    // converge. Separate projections can stop both indefinitely.
                    var axis=(heading+lead.heading).normalized;
                    float forward=Vector3.Dot(delta,axis);
                    if (forward<=.01f || (delta-axis*forward).sqrMagnitude>.52f) continue;
                    speed=Mathf.Min(speed,Mathf.Max(0,forward-2.65f)*3);
                }
            }
            return speed;
        }
    }
}
