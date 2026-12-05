using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class CityPollution
    {
        internal readonly struct Emissions
        {
            public readonly int Peak, Radius;
            public Emissions(int peak, int radius) { Peak = peak; Radius = radius; }

            public float At(Vector3 source, Vector3 point)
            {
                float dx = source.x - point.x, dz = source.z - point.z;
                float distanceSquared = dx * dx + dz * dz;
                if (distanceSquared >= Radius * Radius) return 0;
                return Peak * (1f - Mathf.Sqrt(distanceSquared) / Radius);
            }
        }

        public static Emissions Profile(BuildTool use) => use switch
        {
            BuildTool.Farm => new(15, 12),
            BuildTool.Logging => new(35, 18),
            BuildTool.Industrial => new(75, 30),
            BuildTool.Mine => new(85, 34),
            BuildTool.OilField => new(100, 40),
            _ => default
        };

        readonly struct Source
        {
            public readonly Vector3 Center;
            public readonly Emissions Profile;
            public readonly float Activity;
            public Source(BuildingLot lot, Emissions profile)
            {
                Center = lot.Center;
                Profile = profile;
                Activity = !lot.Completed ? 0f :
                    lot.FreightIdle || lot.Supply != Supply.All || lot.Incident != Incident.None ? .25f : 1f;
            }
        }

        internal CoastalWeather Weather=CoastalWeather.At(1);
        public float Reach(Emissions profile,Vector3 unit)=>profile.Radius*(1+Weather.Drift*Vector3.Dot(unit,Weather.Downwind));
        public float Forecast(Emissions profile,Vector3 source,Vector3 point)
        {
            if (Weather.Drift==0) return profile.At(source,point);
            var delta=point-source; delta.y=0;
            float distance=delta.magnitude;
            if (distance<.001f) return profile.Peak;
            float reach=Reach(profile,delta/distance);
            return reach>distance?profile.Peak*(1-distance/reach):0;
        }

        const int CellWidth = 16;
        readonly Dictionary<Vector2Int, List<Source>> cells = new();
        static int Cell(float position) => Mathf.FloorToInt(position / CellWidth);

        public void Rebuild(IReadOnlyList<BuildingLot> lots)
        {
            foreach (var bucket in cells.Values) bucket.Clear();
            foreach (var lot in lots)
            {
                var profile = Regulated(Profile(lot.Use),lot.Policies);
                if (profile.Radius == 0) continue;
                var source = new Source(lot, profile);
                float r=profile.Radius*(1+Weather.Drift);
                for (int x = Cell(lot.Center.x-r); x <= Cell(lot.Center.x+r); x++)
                for (int z = Cell(lot.Center.z-r); z <= Cell(lot.Center.z+r); z++)
                {
                    var key = new Vector2Int(x, z);
                    if (!cells.TryGetValue(key, out var bucket)) cells[key] = bucket = new List<Source>();
                    bucket.Add(source);
                }
            }
        }

        public int At(Vector3 point, bool fullProduction = false, float additional = 0)
        {
            float total = additional;
            if (cells.TryGetValue(new Vector2Int(Cell(point.x), Cell(point.z)), out var bucket))
                foreach (var site in bucket)
                    total += Forecast(site.Profile,site.Center,point) * (fullProduction ? 1f : site.Activity);
            return Mathf.Clamp(Mathf.RoundToInt(total), 0, 100);
        }

        public static Emissions Regulated(Emissions profile,LocalPolicy policies) =>
            (policies & LocalPolicy.AirFilters)!=0 ? new Emissions(Mathf.RoundToInt(profile.Peak*.6f),profile.Radius) : profile;

        public static string Level(int score) => score == 0 ? "Clean" : score < 25 ? "Low" : score < 60 ? "Moderate" : "High";
        public static Color ColorFor(int score) => MapMesh.Tint(score == 0 ? 0x4f8e70 : score < 25 ? 0xd8b556 : score < 60 ? 0xd37a43 : 0xa53f47);
    }
}
