using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RoadNetwork
    {
        readonly Stack<(int index, Road before)> replacements = new();

        public int PickSegment(Vector3 point)
        {
            point.y = 0;
            float best = float.PositiveInfinity;
            int picked = -1;
            for (int i = 0; i < segments.Count; i++)
            {
                var road = segments[i];
                var line = new UtilitySpan(World(road.Start), World(road.End));
                float distance = (point-line.Closest(point)).sqrMagnitude;
                float reach = road.Profile.Radius + .65f;
                if (distance >= best || distance > reach*reach) continue;
                best = distance;
                picked = i;
            }
            return picked;
        }

        bool CrowdsParallelRoad(int index, Road next)
        {
            Vector3 a = World(next.Start), axis = (World(next.End)-a).normalized;
            for (int i = 0; i < segments.Count; i++)
            {
                if (i == index) continue;
                var other = segments[i];
                Vector3 from = World(other.Start)-a, to = World(other.End)-a;
                if (Vector3.Cross(axis,(to-from).normalized).sqrMagnitude > .000001f) continue;
                float t0 = Vector3.Dot(from,axis), t1 = Vector3.Dot(to,axis);
                if (Mathf.Min(t0,t1) >= next.Length || Mathf.Max(t0,t1) <= 0) continue;
                if (Vector3.Cross(from,axis).magnitude < next.Profile.Radius + other.Profile.Radius) return true;
            }
            return false;
        }

        public string ReplacementIssue(int index, RoadType type, LotZoning zoning)
        {
            if (index < 0 || index >= segments.Count) return "Point at a city road";
            Road before = segments[index], next = before.WithType(type);
            if (before.Type == type) return "This segment already uses that road type";
            if (!FitsSurvey(next.Start,next.End,type)) return "The new width needs owned, dry land";
            bool wider = next.Profile.Radius > before.Profile.Radius;
            if (wider && CrowdsParallelRoad(index,next)) return "The new width overlaps a parallel road";
            if (zoning.Walkways.Conflicts(next)) return "The road would cover a walking path";
            if (wider && zoning.Rail.BlocksRoad(next)) return "The new width conflicts with the railway";
            foreach (var lot in zoning.Marked)
            {
                bool served = lot.FrontageRoad == index;
                if (served && !next.Profile.Frontage) return "Expressways cannot serve existing roadside lots";
                if (served && Waterfront.Required(lot.Use))
                {
                    Vector3 street = lot.Center - lot.Back*Vector3.Dot(lot.Center-lot.StreetAddress,lot.Back);
                    if (!Waterfront.BesideWater(street,next.Profile.Radius)) return "This change would break waterfront access";
                }
                if (wider && (lot.Blocks(next) || (!served && lot.Path != null && lot.Path.Blocks(next))))
                    return "The new width needs space occupied by a lot or driveway";
            }
            return null;
        }

        public bool Replace(int index, RoadType type, LotZoning zoning)
        {
            if (ReplacementIssue(index,type,zoning) != null) return false;
            replacements.Push((index,segments[index]));
            SetSegment(index,segments[index].WithType(type),zoning);
            return true;
        }

        void SetSegment(int index, Road road, LotZoning zoning)
        {
            segments[index] = road;
            foreach (var lot in zoning.Marked)
                if (lot.FrontageRoad == index) lot.MoveCurb(road.Profile.Radius);
            zoning.Survey(this);
        }

        public void UndoReplacement(LotZoning zoning)
        {
            var previous = replacements.Pop();
            SetSegment(previous.index,previous.before,zoning);
        }
    }
}
