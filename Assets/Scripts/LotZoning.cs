using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class BuildingLot
    {
        public readonly float HalfDepth;
        public BuildingLot Path { get; private set; }
        public int FrontageRoad { get; internal set; }
        readonly float extentX, extentZ;
        public readonly Vector3 Center, Along, Back;
        public readonly float HalfWidth;
        public readonly int Style;
        public readonly bool Remote, WaterfrontFrontage;
        public int Trash { get; internal set; }
        public bool Accepts(BuildTool use) => (!Waterfront.Required(use) || WaterfrontFrontage) &&
            (!CitySanitation.IsFacility(use) || (Path != null && Path.HalfDepth <= LotZoning.CellSize / 4));
        public readonly Vector3 StreetAddress;
        internal string AddressLabel,PropertyName;
        internal bool Preserved;
        internal int LeisureMonths,LocalVisits,Reserve,StorageFlow;
        internal ReserveMode StorageMode;
        internal int WaterPollution,FloodLevel;
        internal float RefillPollution;
        internal double StoredContaminant;
        public Vector3 Socket => Point(HalfWidth-.35f, -HalfDepth+.35f);
        public float ReadyAt { get; private set; }
        public Supply Supply { get; set; }
        public PropertyValue Value { get; set; }
        public Incident Incident { get; internal set; }
        internal int IncidentTick, DispatchTick, NextRiskTick, StreetDistrict, Coverage;
        internal Cargo WarehouseCargo=Cargo.Goods;
        internal WarehouseMode WarehouseMode;
        internal bool BuyReserve;
        internal int IncomingCargo,OutgoingCargo;
        internal BuildingLot Responder;
        internal BuildTool StudentLevel, Diploma;
        internal int Level=1,GoodMonths,Noise,Happiness,Visitors;
        internal bool VisitorAccess;
        internal Vector3 VisitorEntrance,VisitorParking;
        internal int Employees, FreightStock, Pollution, RecyclingRemainder;
        internal LocalPolicy Policies;
        internal bool InterstateFreight, FreightIdle;
        internal BuildingLot Campus;
        internal double Attendance;
        internal int SeatsUsed;
        public bool Completed { get; private set; }
        public BuildTool Use { get; private set; }
        public bool Zoned => Use != BuildTool.Road;

        public BuildingLot(Vector3 center, Vector3 along, Vector3 back, float halfWidth, bool remote = false, Vector3 streetAddress = default,
            float halfDepth = 3.2f, BuildingLot path = null, bool waterfrontFrontage = false, int frontageRoad = -1)
        {
            FrontageRoad = frontageRoad;
            Remote = remote;
            WaterfrontFrontage = waterfrontFrontage;
            StreetAddress = streetAddress;
            Center = center; Along = along; Back = back; HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Path = path;
            extentX = RadiusOn(Vector3.right);
            extentZ = RadiusOn(Vector3.forward);
            int seed = Mathf.RoundToInt(center.x * 11) * 397 ^ Mathf.RoundToInt(center.z * 17);
            Style = (seed & int.MaxValue) % 12;
        }

        public Vector3 Point(float x, float z, float y = 0) => Center + Along * x + Back * z + Vector3.up * y;

        // The procedural models were authored on a 6.4-metre-deep lot.
        public Vector3 ModelPoint(float x, float z, float y = 0) => Point(x, z * (HalfDepth / 3.2f), y);

        public bool Contains(Vector3 p, float margin = 0) =>
            Mathf.Abs(Vector3.Dot(p - Center, Along)) <= HalfWidth + margin &&
            Mathf.Abs(Vector3.Dot(p - Center, Back)) <= HalfDepth + margin;

        float RadiusOn(Vector3 axis) =>
            Mathf.Abs(Vector3.Dot(Along, axis)) * HalfWidth + Mathf.Abs(Vector3.Dot(Back, axis)) * HalfDepth;

        public bool InsideSurvey()
        {
            float rx = RadiusOn(Vector3.right), rz = RadiusOn(Vector3.forward);
            return Center.x - rx >= RoadNetwork.MinX * RoadNetwork.Spacing && Center.x + rx <= RoadNetwork.MaxX * RoadNetwork.Spacing &&
                Center.z - rz >= RoadNetwork.MinZ * RoadNetwork.Spacing && Center.z + rz <= RoadNetwork.MaxZ * RoadNetwork.Spacing &&
                (Center.x + rx < 64 || Waterfront.DryStrip(Point(-HalfWidth,0), Point(HalfWidth,0), HalfDepth));
        }

        public bool Overlaps(BuildingLot other)
        {
            Vector3 delta = other.Center - Center;
            if (Mathf.Abs(delta.x) >= extentX + other.extentX || Mathf.Abs(delta.z) >= extentZ + other.extentZ) return false;
            bool Separated(Vector3 axis) => Mathf.Abs(Vector3.Dot(delta, axis)) >= RadiusOn(axis) + other.RadiusOn(axis);
            return !(Separated(Along) || Separated(Back) || Separated(other.Along) || Separated(other.Back));
        }

        public bool Conflicts(BuildingLot other) => Overlaps(other)
            || (Path != null && Path.Overlaps(other))
            || (other.Path != null && Overlaps(other.Path));

        public bool BlocksAccessOrSite(Road road) => Blocks(road) || (Path != null && Path.Blocks(road));

        public bool Blocks(Road road)
        {
            Vector3 a = RoadNetwork.World(road.Start), b = RoadNetwork.World(road.End);
            Vector3 mid = (a + b) * .5f - Center, half = (b - a) * .5f;
            float x = Vector3.Dot(mid, Along), z = Vector3.Dot(mid, Back);
            float dx = Vector3.Dot(half, Along), dz = Vector3.Dot(half, Back);
            float w = HalfWidth + road.Profile.Radius, h = HalfDepth + road.Profile.Radius;
            // Separating axes of the lot and the road segment in lot-local coordinates.
            return Mathf.Abs(x) <= w + Mathf.Abs(dx) && Mathf.Abs(z) <= h + Mathf.Abs(dz) &&
                Mathf.Abs(x * dz - z * dx) <= w * Mathf.Abs(dz) + h * Mathf.Abs(dx);
        }

        public void MoveCurb(float radius)
        {
            Vector3 curb = StreetAddress + Back*(radius+.10f);
            float depth = Vector3.Dot(Center-curb,Back);
            Path = new BuildingLot(curb+Back*(depth/2),Along,Back,.31f,halfDepth: depth/2);
        }

        public void Mark(BuildTool use, float now, float buildTimeFactor = 1)
        {
            Use = use;
            ReadyAt = now + (2f + Style * .14f) * buildTimeFactor;
        }

        public bool Grow(float now)
        {
            if (Completed || !Zoned || now < ReadyAt) return false;
            Completed = true;
            return true;
        }
    }

    internal sealed partial class LotZoning
    {
        readonly List<BuildingLot> available = new(), marked = new();
        public IReadOnlyList<BuildingLot> Available => available;
        public IReadOnlyList<BuildingLot> Marked => marked;
        public readonly CityWalkways Walkways=new();
        public readonly UtilityLinks Links = new();
        public readonly CityServices Utilities = new();
        int completedCount;
        public readonly CityRail Rail = new();
        public int PeakSize { get; private set; }
        readonly int[] completed = new int[(int)BuildTool.CruisePier + 1];
        public bool Unlocked(BuildTool tool) => PeakSize >= CityProjects.For(tool).Milestone;
        public int Count(BuildTool use) => completed[(int)use];

        public const float CellSize = 4f;
        public const int MaxRows = 4;

        public void Survey(RoadNetwork roads)
        {
            available.Clear();
            // Give both banks of every street first choice on their frontage before filling interiors.
            var streets = new List<int>();
            for (int i = 0; i < roads.Segments.Count; i++)
                if (roads.Segments[i].Profile.Frontage) streets.Add(i);
            streets.Sort((a, b) => CompareStreets(roads.Segments[a], roads.Segments[b]));
            for (int row = 0; row < MaxRows; row++)
                foreach (int index in streets) SurveyRow(roads, index, row);
        }

        static int ComparePoints(Vector2Int a, Vector2Int b) =>
            a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);

        static (Vector2Int start, Vector2Int end) Ends(Road road) =>
            ComparePoints(road.Start, road.End) < 0 ? (road.Start, road.End) : (road.End, road.Start);

        static int CompareStreets(Road a, Road b)
        {
            var first = Ends(a);
            var second = Ends(b);
            int order = ComparePoints(first.start, second.start);
            return order != 0 ? order : ComparePoints(first.end, second.end);
        }

        void SurveyRow(RoadNetwork roads, int index, int row)
        {
            Road road = roads.Segments[index];
            var ends = Ends(road);
            Vector3 start = RoadNetwork.World(ends.start);
            Vector3 along = (RoadNetwork.World(ends.end) - start).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, along);
            float curb = road.Profile.Radius + .10f;
            float depth = (row + .5f) * CellSize;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 back = right * side;
                bool AtJunction(float t)
                {
                    Vector3 point = start + along * t + back * (curb + CellSize / 2);
                    for (int i = 0; i < roads.Segments.Count; i++)
                    {
                        if (i == index) continue;
                        Road other = roads.Segments[i];
                        var axis = new UtilitySpan(RoadNetwork.World(other.Start), RoadNetwork.World(other.End));
                        float clearance = other.Profile.Radius + .32f;
                        if ((axis.Closest(point) - point).sqrMagnitude < clearance * clearance) return true;
                    }
                    return false;
                }
                float first = 0, last = road.Length;
                while (first < last && AtJunction(first)) first += .25f;
                while (last > first && AtJunction(last)) last -= .25f;
                if (last - first < 2.2f) continue;
                int columns = Mathf.Max(1, Mathf.RoundToInt((last - first) / CellSize));
                float pitch = (last - first) / columns;
                for (int col = 0; col < columns; col++)
                {
                    float low = first + col * pitch, high = first + (col + 1) * pitch;
                    bool pathAtEnd = col % 2 == 0;
                    bool TrySite(float left, float end, bool pathOnRight)
                    {
                        float lane = pathOnRight ? end : left;
                        left += pathOnRight ? .05f : .43f;
                        end -= pathOnRight ? .43f : .05f;
                        if (end - left < 1.65f) return false;
                        Vector3 address = start + along * lane;
                        Vector3 pathStart = address + back * curb;
                        var path = new BuildingLot(pathStart + back * (depth / 2), along, back, .31f,
                            halfDepth: depth / 2);
                        Vector3 center = start + along * ((left + end) / 2) + back * (curb + depth);
                        var lot = new BuildingLot(center, along, back, (end - left) / 2,
                            streetAddress: address, frontageRoad: index, halfDepth: CellSize / 2 - .06f, path: path,
                            waterfrontFrontage: row == 0 && Waterfront.BesideWater(start + along * ((left + end) / 2), road.Profile.Radius));
                        if (!Fits(lot, roads, index)) return false;
                        available.Add(lot);
                        return true;
                    }

                    if (TrySite(low, high, pathAtEnd)) continue;
                    // Trim either end at junctions and the coast. Keep a usable entrance on the clear side.
                    if (TrySite(low + .85f, high, true) || TrySite(low, high - .85f, false)) continue;
                    if (!TrySite(low + 1.75f, high, true)) TrySite(low, high - 1.75f, false);
                }
            }
        }

        bool Fits(BuildingLot lot, RoadNetwork roads, int frontage, bool checkAvailable = true, bool coastal = false)
        {
            if (!roads.Land.AllowsFootprint(lot) || (lot.Path != null && !roads.Land.AllowsFootprint(lot.Path))) return false;
            foreach (var island in roads.Islands) if (island.Conflicts(lot)) return false;
            if (Walkways.Blocks(lot)) return false;
            if ((!coastal && !lot.InsideSurvey()) || (lot.Path != null && !lot.Path.InsideSurvey()) || Rail.Blocks(lot)) return false;
            for (int r = 0; r < roads.Segments.Count; r++)
                if (r != frontage && lot.BlocksAccessOrSite(roads.Segments[r])) return false;
            foreach (var other in marked) if (lot.Conflicts(other)) return false;
            if (checkAvailable)
                foreach (var other in available) if (lot.Conflicts(other)) return false;
            return true;
        }


        public BuildingLot At(Vector3 world)
        {
            foreach (var lot in marked) if (lot.Contains(world)) return lot;
            foreach (var lot in available) if (lot.Contains(world)) return lot;
            return null;
        }

        public BuildingLot ProjectSite(BuildTool tool, Vector2Int cell, RoadNetwork roads)
        {
            if (CityHarbor.NewPier(tool))
            {
                var quay=CityHarbor.Site(tool,cell);
                return quay!=null && roads.Land.Owns(CityHarbor.Door(quay)) && Fits(quay,roads,-1,false,true)?quay:null;
            }
            if (!Unlocked(tool)) return null;
            var lot = CityProjects.Site(tool, cell);
            return lot != null && Fits(lot, roads, -1, false, tool == BuildTool.Dock) ? lot : null;
        }

        public BuildingLot FieldSite(Vector2Int cell, RoadNetwork roads)
        {
            var lot = new BuildingLot(RoadNetwork.World(cell),Vector3.right,Vector3.forward,3.2f,true);
            return Fits(lot,roads,-1,checkAvailable: false) ? lot : null;
        }

        public bool MarkField(BuildingLot lot, BuildTool use, float now, RoadNetwork roads)
        {
            if (lot == null || !lot.Remote) return false;
            if (CityProjects.IsProject(use) || CityHarbor.NewPier(use))
            {
                var site = ProjectSite(use, RoadNetwork.Snap(lot.Center), roads);
                if (site == null || site.Center != lot.Center || site.HalfWidth != lot.HalfWidth || site.HalfDepth != lot.HalfDepth) return false;
                lot = site;
            }
            else if ((!Renewables.Generator(use) && !UtilityReserve.IsStore(use)) || !Fits(lot,roads,-1,false)) return false;
            lot.Mark(use,now);
            marked.Add(lot);
            Survey(roads);
            return true;
        }

        public bool Mark(BuildingLot lot, BuildTool use, float now, float buildTimeFactor = 1)
        {
            if (use==BuildTool.Layout || use==BuildTool.Walkway || use == BuildTool.Bulldoze || use==BuildTool.RemoveStreet || use == BuildTool.ReplaceRoad || use == BuildTool.Land || use == BuildTool.Pollution || use == BuildTool.Sanitation || (use == BuildTool.Incinerator && PeakSize < CitySanitation.UnlockSize)) return false;
            if (CityHarbor.NewPier(use) || CityProjects.IsProject(use) || CityRail.IsTool(use) || use == BuildTool.Road || lot == null || !lot.Accepts(use) || !available.Remove(lot)) return false;
            lot.Mark(use, now, buildTimeFactor);
            marked.Add(lot);
            return true;
        }

        public bool Grow(float now)
        {
            if (completedCount == marked.Count) return false;
            bool changed = false;
            foreach (var lot in marked)
            {
                if (!lot.Grow(now)) continue;
                completed[(int)lot.Use]++;
                completedCount++;
                changed = true;
            }
            PeakSize = Mathf.Max(PeakSize, Count(BuildTool.Apartments) + Count(BuildTool.ShoppingCenter) + Count(BuildTool.Residential) + Count(BuildTool.Commercial) + Count(BuildTool.Industrial) + Count(BuildTool.Office) + Count(BuildTool.OfficeTower) + Count(BuildTool.Farm) + Count(BuildTool.Logging) + Count(BuildTool.Mine) + Count(BuildTool.OilField));
            return changed;
        }

        public void UndoLastLot(RoadNetwork roads)
        {
            if (marked.Count == 0) return;
            CitySanitation.ReturnStoredWaste(marked[^1], marked);
            if (marked[^1].Completed) { completed[(int)marked[^1].Use]--; completedCount--; }
            marked.RemoveAt(marked.Count - 1);
            Survey(roads);
        }

        public bool BlocksRoad(Road road)
        {
            foreach (var lot in marked) if (lot.BlocksAccessOrSite(road)) return true;
            return false;
        }

        public bool ClearsTree(Vector3 point)
        {
            if (Rail.ClearsTree(point) || Walkways.ClearsTree(point)) return true;
            foreach (var lot in marked) if (lot.Contains(point, .9f) || (lot.Path != null && lot.Path.Contains(point, .65f))) return true;
            return false;
        }
    }
}
