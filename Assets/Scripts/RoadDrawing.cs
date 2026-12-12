using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class RoadDrawing
    {
        readonly MapMesh built;
        readonly MapMesh preview;

        public RoadDrawing(Transform parent, Material material)
        {
            built = new MapMesh(parent, "City streets", material,true);
            preview = new MapMesh(parent, "Placement preview", material);
        }

        public void Rebuild(RoadNetwork roads)
        {
            built.Clear();
            foreach (var road in roads.Segments)
            {
                var profile = road.Profile;
                Vector3 start = RoadNetwork.World(road.Start, .09f), end = RoadNetwork.World(road.End, .09f);
                RoundedStrip(built, start, end, profile.Radius * 2, Tint(profile.Shoulder));
                if (profile.Sidewalks) Sidewalks(built,start,end,profile);
                start.y = end.y = .12f;
                RoundedStrip(built, start, end, profile.Pavement, Tint(profile.Surface));
                MarkRoad(road, roads, start, end);
            }
            foreach (var island in roads.Islands) DrawIsland(island);
            built.Apply();
        }

        void DrawIsland(BuildingLot site)
        {
            var p=site.Center+Vector3.up*.085f;
            built.Disc(p,site.HalfWidth*1.25f,Tint(0xc6bc9e),24);
            built.Disc(p+Vector3.up*.02f,site.HalfWidth*1.14f,Tint(0x8baa74),24);
            built.Disc(p+Vector3.up*.035f,site.HalfWidth*.57f,Tint(0xe0b66e),18);
            built.Disc(p+Vector3.up*.05f,site.HalfWidth*.32f,Tint(0x6c9471),15);
        }
        public void LayoutPreview(RoadLayout plan,Vector2Int? start,Vector2Int? handle,Vector2Int? cursor,bool valid)
        {
            preview.Clear(); var tint=Tint(valid?0x6fae98:0xd39175);
            if (plan!=null)
                foreach (var r in plan.Segments)
                    RoundedStrip(preview,RoadNetwork.World(r.Start,.19f),RoadNetwork.World(r.End,.19f),r.Profile.Pavement,tint);
            if (handle.HasValue && start.HasValue) preview.Strip(RoadNetwork.World(start.Value,.20f),RoadNetwork.World(handle.Value,.20f),.21f,Tint(0xeaab67));
            if (start.HasValue) Pin(start.Value,Tint(0x276e62)); if (handle.HasValue) Pin(handle.Value,Tint(0xd49850));
            if (cursor.HasValue) Pin(cursor.Value,tint); preview.Apply();
        }

        static void Sidewalks(MapMesh mesh, Vector3 start, Vector3 end, RoadProfile profile)
        {
            Vector3 along = (end-start).normalized;
            Vector3 side = Vector3.Cross(Vector3.up,along);
            float length = Vector3.Distance(start,end);
            for (int sign=-1; sign<=1; sign+=2)
            {
                Vector3 across = side*sign;
                Vector3 edge = start + across*(profile.Pavement/2) + Vector3.up*.015f;
                Vector3 middle = edge + across*(profile.Verge/2);
                mesh.Strip(middle,middle+along*length,profile.Verge,Tint(0xc9c6b8));
                mesh.Strip(edge,edge+along*length,.11f,Tint(0xf0e7cf));
                for (float d=1.8f; d<length; d+=1.8f)
                {
                    Vector3 joint = edge + along*d + Vector3.up*.003f;
                    mesh.Strip(joint+across*.07f,joint+across*(profile.Verge-.04f),.045f,Tint(0x949c91));
                }
            }
        }

        void MarkRoad(Road road, RoadNetwork roads, Vector3 start, Vector3 end)
        {
            if (road.Type == RoadType.Alley && !road.Trees) return;
            var profile = road.Profile;
            Vector3 forward = (end - start).normalized, side = Vector3.Cross(Vector3.up, forward);
            start.y = .15f;
            Color stripe = Tint(0xe7e6d9);
            // Split paint and medians at junctions so turns cross clear pavement.
            bool InJunction(float distance)
            {
                Vector3 point = start + forward * distance;
                point.y = 0;
                foreach (var other in roads.Segments)
                {
                    if (other.Start == road.Start && other.End == road.End) continue;
                    var axis = new UtilitySpan(RoadNetwork.World(other.Start), RoadNetwork.World(other.End));
                    if ((point - axis.Closest(point)).sqrMagnitude < other.Profile.Radius * other.Profile.Radius) return true;
                }
                return false;
            }

            for (float d = .5f; d < road.Length - .5f; d += 1.5f)
            {
                float next = Mathf.Min(d + 1.5f, road.Length - .5f);
                if (InJunction((d + next) / 2)) continue;
                Vector3 a = start + forward * d, b = start + forward * next;
                if (road.Cycle)
                {
                    var curb=side*(profile.Pavement*.5f+.15f);
                    built.Strip(a+curb,b+curb,.32f,Tint(0x19917b));
                    built.Strip(a-curb,b-curb,.32f,Tint(0x19917b));
                }
                if (road.Type == RoadType.Gravel)
                {
                    for (int track = -1; track <= 1; track += 2)
                        built.Strip(a + side * track * .67f, b + side * track * .67f, .28f, Tint(0xcbb999));
                    continue;
                }
                int index = Mathf.RoundToInt((d - .5f) / 1.5f);
                if (road.Trees && index%5==2 && d>3 && d<road.Length-3)
                {
                    float offset=profile.Pavement*.5f+profile.Verge*.65f;
                    for (int sign=-1;sign<=1;sign+=2)
                    {
                        var tree=(a+b)*.5f+side*(offset*sign);
                        CoastalMap.DrawTree(built,tree,.69f,3+(index/5)%2);
                    }
                }
                if (road.Type==RoadType.Alley) continue;
                if (profile.Median > 0)
                    built.Strip(a, b, profile.Median, Tint(road.Type == RoadType.Boulevard ? 0x829d6a : 0xb8b89e));
                if (index % 2 == 0)
                {
                    for (int i = 1; i < profile.Lanes; i++)
                    {
                        float offset = (i - profile.Lanes * .5f) * profile.LaneWidth;
                        bool center = offset == 0 && !profile.OneWay;
                        if (center && profile.Median > 0) continue;
                        if (offset != 0) offset += Mathf.Sign(offset) * profile.Median / 2;
                        built.Strip(a + side * offset, b + side * offset, .13f, center ? Tint(0xf3dfa4) : stripe);
                    }
                }
                if (profile.OneWay && index % 6 == 1)
                {
                    Vector3 tip = b + side * profile.LaneWidth / 2;
                    built.Triangle(tip, tip - forward * .9f + side * .38f, tip - forward * .9f - side * .38f, stripe);
                }
            }
        }


        static void RoundedStrip(MapMesh mesh, Vector3 start, Vector3 end, float width, Color color)
        {
            mesh.Strip(start, end, width, color);
            mesh.Disc(start, width * .5f, color);
            mesh.Disc(end, width * .5f, color);
        }

        public void Preview(Vector2Int? anchor, Vector2Int? hover, bool valid, RoadType type = RoadType.Street)
        {
            preview.Clear();
            Color ink = Tint(valid ? 0x176867 : 0xb65d40);
            if (anchor.HasValue && hover.HasValue && anchor != hover)
            {
                Vector3 a = RoadNetwork.World(anchor.Value, .18f), b = RoadNetwork.World(hover.Value, .18f);
                RoundedStrip(preview, a, b, RoadProfile.For(type).Radius * 2, ink);
                a.y = b.y = .2f;
                RoundedStrip(preview, a, b, RoadProfile.For(type).Pavement, Tint(valid ? 0x78b9a8 : 0xd69c83));
                if (RoadProfile.For(type).OneWay)
                {
                    Vector3 forward = (b - a).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, forward) * .7f;
                    Vector3 tip = (a + b) * .5f + forward + Vector3.up * .02f;
                    preview.Triangle(tip, tip - forward * 1.6f + side, tip - forward * 1.6f - side, ink);
                }
            }
            if (anchor.HasValue) Pin(anchor.Value, Tint(0x176867));
            if (hover.HasValue) Pin(hover.Value, ink);
            preview.Apply();
        }

        void Pin(Vector2Int point, Color ink)
        {
            Vector3 center = RoadNetwork.World(point, .22f);
            preview.Disc(center, 1.07f, ink);
            center.y += .02f;
            preview.Disc(center, .64f, Tint(0xf8f3dc));
        }

        public void Dispose() { built.Dispose(); preview.Dispose(); }
    }
}
