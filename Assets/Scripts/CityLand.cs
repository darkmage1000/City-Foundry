using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class CityLand
    {
        public const int Count = 13;
        public const int Band = 17;
        internal sealed class Parcel
        {
            public readonly RectInt Grid;
            public readonly string Name;
            public readonly int Column, BandIndex;
            public readonly BuildingLot Area;
            public bool Owned { get; internal set; }

            public Parcel(string name, int column, int band, RectInt grid)
            {
                Name = name; Column = column; BandIndex = band; Grid = grid;
                const float s = RoadNetwork.Spacing;
                Area = new BuildingLot(new Vector3(grid.center.x*s, 0, grid.center.y*s), Vector3.right,
                    Vector3.forward, grid.width*s/2, halfDepth: grid.height*s/2);
            }
        }

        readonly Parcel[] parcels = new Parcel[Count];
        readonly Stack<int> purchased = new();
        public Parcel this[int index] => parcels[index];
        public int OwnedCount => 1 + purchased.Count;

        public CityLand()
        {
            const int west = RoadNetwork.MinX, east = RoadNetwork.MaxX;
            parcels[0] = new Parcel("Founders' district", 0, 0, new RectInt(west,-Band,east-west,2*Band)) { Owned = true };
            int[] cuts = { west, -8, 7, east };
            string[] terrain = { "woods", "meadow", "shore" };
            int id = 1;
            foreach (int band in new[] { 1, 2, -1, -2 })
            for (int col = 0; col < 3; col++)
            {
                string side = band > 0 ? "North" : "South";
                string name = (Mathf.Abs(band) == 2 ? "Outer " + side.ToLowerInvariant() : side) + " " + terrain[col];
                int low = band > 0 ? band*Band : (band-1)*Band;
                parcels[id++] = new Parcel(name, col, band, new RectInt(cuts[col],low,cuts[col+1]-cuts[col],Band));
            }
        }

        static bool Adjacent(RectInt a, RectInt b) =>
            ((a.xMin == b.xMax || a.xMax == b.xMin) && a.yMin < b.yMax && a.yMax > b.yMin) ||
            ((a.yMin == b.yMax || a.yMax == b.yMin) && a.xMin < b.xMax && a.xMax > b.xMin);

        public bool Available(int id)
        {
            if (id <= 0 || id >= Count || parcels[id].Owned) return false;
            foreach (var parcel in parcels)
                if (parcel.Owned && Adjacent(parcel.Grid, parcels[id].Grid)) return true;
            return false;
        }

        public int Price(int id) => 5000 + purchased.Count*1000 + (parcels[id].Column == 2 ? 500 : 0);
        public bool Buy(int id, CityBudget budget)
        {
            if (!Available(id)) return false;
            return budget.Purchase(BuildTool.Land, Price(id), () =>
            {
                parcels[id].Owned = true;
                purchased.Push(id);
                return true;
            });
        }

        public void UndoLast() => parcels[purchased.Pop()].Owned = false;

        public bool Owns(Vector3 point)
        {
            foreach (var parcel in parcels)
                if (parcel.Owned && parcel.Area.Contains(point)) return true;
            return false;
        }

        // Outer survey and coastline checks are performed by each placement tool. Inside the
        // survey, rotated lots, paths and corridors must clear every unpurchased parcel.
        public bool AllowsFootprint(BuildingLot lot)
        {
            foreach (var parcel in parcels)
                if (!parcel.Owned && parcel.Area.Overlaps(lot)) return false;
            return true;
        }

        // Join the intervals of owned rectangles along the span. This also handles utility
        // lines that lie exactly on a parcel edge or cross an unowned gap between owned ends.
        public bool CoversSpan(Vector3 a, Vector3 b)
        {
            bool Clip(float origin, float delta, float min, float max, ref float enter, ref float exit)
            {
                if (Mathf.Abs(delta) < .00001f) return origin >= min && origin <= max;
                float t0 = (min-origin)/delta, t1 = (max-origin)/delta;
                enter = Mathf.Max(enter, Mathf.Min(t0,t1));
                exit = Mathf.Min(exit, Mathf.Max(t0,t1));
                return enter <= exit;
            }
            const float s = RoadNetwork.Spacing;
            var d = b-a;
            float reached = 0;
            while (reached < 1)
            {
                float next = reached;
                foreach (var p in parcels)
                {
                    if (!p.Owned) continue;
                    float enter = 0, exit = 1;
                    if (Clip(a.x,d.x,p.Grid.xMin*s,p.Grid.xMax*s,ref enter,ref exit) &&
                        Clip(a.z,d.z,p.Grid.yMin*s,p.Grid.yMax*s,ref enter,ref exit) && enter <= reached+.000001f)
                        next = Mathf.Max(next,exit);
                }
                if (next <= reached) return false;
                reached = next;
            }
            return true;
        }
    }
}
