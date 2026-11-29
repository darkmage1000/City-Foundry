using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal readonly struct UtilitySpan
    {
        public readonly Vector3 A, B;
        public UtilitySpan(Vector3 a, Vector3 b) { A = a; B = b; }

        public Vector3 Closest(Vector3 p)
        {
            Vector3 delta = B - A;
            return A + delta * Mathf.Clamp01(Vector3.Dot(p - A, delta) / delta.sqrMagnitude);
        }

        public bool Touches(Vector3 p) => (Closest(p) - p).sqrMagnitude < .01f;
    }

    internal sealed class UtilityLinks
    {
        readonly List<UtilitySpan> lines = new(), trenches = new();
        public IReadOnlyList<UtilitySpan> Spans(BuildTool tool) => tool == BuildTool.Line ? lines : trenches;
        public static bool IsLink(BuildTool tool) => tool == BuildTool.Line || tool == BuildTool.Trench;

        public Vector3? Snap(BuildTool tool, Vector3 world, RoadNetwork roads, LotZoning zoning)
        {
            world.y = 0;
            if (!roads.Land.Owns(world) || !RoadNetwork.IsBuildable(RoadNetwork.Snap(world))) return null;
            foreach (var lot in zoning.Marked)
                if (CityServices.IsFacility(lot.Use) && lot.Contains(world, .5f)) return lot.Socket;
            Vector3 result = RoadNetwork.World(RoadNetwork.Snap(world));
            float best = 2.1f * 2.1f;
            void Consider(Vector3 candidate)
            {
                float distance = (candidate-world).sqrMagnitude;
                if (distance > best) return;
                best = distance; result = candidate;
            }
            foreach (var span in Spans(tool))
            {
                Consider(span.Closest(world));
                if ((world-span.A).sqrMagnitude < 1) return span.A;
                if ((world-span.B).sqrMagnitude < 1) return span.B;
            }
            foreach (var road in roads.Segments)
                Consider(new UtilitySpan(RoadNetwork.World(road.Start),RoadNetwork.World(road.End)).Closest(world));
            return result;
        }

        public bool CanPlace(BuildTool tool, Vector3 a, Vector3 b, CityLand land)
        {
            if (!land.CoversSpan(a,b) || !IsLink(tool) || !RoadNetwork.IsBuildable(RoadNetwork.Snap(a)) || !RoadNetwork.IsBuildable(RoadNetwork.Snap(b)) ||
                (a-b).sqrMagnitude < 1) return false;
            foreach (var span in Spans(tool))
            {
                Vector3 direction = (b-a).normalized;
                if (Vector3.Cross(direction,(span.B-span.A).normalized).sqrMagnitude > .00001f ||
                    Vector3.Cross(direction,span.A-a).sqrMagnitude > .01f) continue;
                float p = Vector3.Dot(span.A-a,direction), q = Vector3.Dot(span.B-a,direction);
                if (Mathf.Min((b-a).magnitude,Mathf.Max(p,q)) - Mathf.Max(0,Mathf.Min(p,q)) > .1f) return false;
            }
            return true;
        }

        public bool Place(BuildTool tool, Vector3 a, Vector3 b, CityLand land)
        {
            if (!CanPlace(tool,a,b,land)) return false;
            (tool == BuildTool.Line ? lines : trenches).Add(new UtilitySpan(a,b));
            return true;
        }

        public void Undo(BuildTool tool)
        {
            var list = tool == BuildTool.Line ? lines : trenches;
            list.RemoveAt(list.Count-1);
        }

        // Each street district already distributes both services. Join districts
        // separately for each layer, using only endpoints as deliberate taps.
        public Dictionary<BuildingLot,int> Connect(BuildTool tool, RoadNetwork roads, int[] roadDistricts,
            Dictionary<BuildingLot,int> baseDistricts, int districtCount)
        {
            var spans = Spans(tool);
            var roots = new int[districtCount+1+spans.Count];
            for (int i=0; i<roots.Length; i++) roots[i]=i;
            int Root(int id)
            {
                while (id != roots[id]) { roots[id]=roots[roots[id]]; id=roots[id]; }
                return id;
            }
            for(int i=0; i<spans.Count; i++)
            {
                int node=districtCount+1+i;
                var span=spans[i];
                for(int j=0; j<roads.Segments.Count; j++)
                {
                    var road=roads.Segments[j];
                    var axis=new UtilitySpan(RoadNetwork.World(road.Start),RoadNetwork.World(road.End));
                    if(axis.Touches(span.A) || axis.Touches(span.B)) roots[Root(node)] = Root(roadDistricts[j]);
                }
                foreach(var pair in baseDistricts)
                {
                    var lot=pair.Key;
                    if(CityServices.IsFacility(lot.Use) && (lot.Contains(span.A) || lot.Contains(span.B)))
                        roots[Root(node)] = Root(pair.Value);
                }
                for(int j=0; j<i; j++)
                {
                    var other=spans[j];
                    if(other.Touches(span.A) || other.Touches(span.B) || span.Touches(other.A) || span.Touches(other.B))
                        roots[Root(node)] = Root(districtCount+1+j);
                }
            }
            var connected=new Dictionary<BuildingLot,int>();
            foreach(var pair in baseDistricts) connected[pair.Key]=Root(pair.Value);
            return connected;
        }
    }
}
