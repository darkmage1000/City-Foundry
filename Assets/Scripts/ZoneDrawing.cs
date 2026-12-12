using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class ZoneDrawing
    {
        readonly MapMesh buildings, outlines, pointer;
        readonly LotZoning lots;
        readonly CityPollution pollution;
        readonly CityDistricts districts;
        BuildingLot cursor;
        public int HomesInRange { get; private set; }
        static readonly Color Outline = Tint(0x51816a), Highlight = Tint(0x286f58);
        static readonly int[] Roofs = { 0xa85d47, 0x485e6b, 0x748267, 0xb37851 };
        static readonly int[] Walls = { 0xe6d9b8, 0xd9e1cd, 0xf0dcc3 };

        public ZoneDrawing(Transform parent, Material material, LotZoning lots, CityPollution pollution, CityDistricts districts=null)
        {
            this.lots = lots; this.districts=districts;
            this.pollution = pollution;
            buildings = new MapMesh(parent, "Zoned lots and buildings", material,true);
            outlines = new MapMesh(parent, "Available zoning cells", material);
            pointer = new MapMesh(parent, "Zoning cursor", material);
        }

        public void ShowFrontage(LotZoning zoning, BuildTool tool)
        {
            outlines.Clear();
            if (tool == BuildTool.Pollution)
            {
                DrawPollution(outlines);
                foreach (var lot in zoning.Marked)
                    if (lot.Completed && CityBudget.IsZone(lot.Use))
                        Border(outlines, lot, CityPollution.ColorFor(lot.Pollution), .30f, .24f);
            }
            else if (tool == BuildTool.Values)
            {
                foreach (var lot in zoning.Marked)
                {
                    if (lot.Value.Base == 0) continue;
                    int percent = lot.Value.Percent;
                    Border(outlines, lot, Tint(percent > 100 ? 0x087a52 : percent < 100 ? 0xbe5d40 : 0xe8cd83), .34f, .23f);
                }
            }
            else if (tool != BuildTool.People && tool != BuildTool.Sanitation && !CityHarbor.NewPier(tool) && !CityProjects.IsProject(tool) && !CityRail.IsTool(tool) && tool!=BuildTool.Layout && tool!=BuildTool.Walkway && tool != BuildTool.Bulldoze && tool != BuildTool.ReplaceRoad && tool != BuildTool.Road && tool != BuildTool.Safety && tool != BuildTool.Education && !UtilityLinks.IsLink(tool))
                foreach (var lot in zoning.Available)
                    if (lot.Accepts(tool)) Border(outlines, lot, ZoneColor(tool, Outline), Waterfront.Required(tool) ? .24f : .105f, .065f);
            if (CitySanitation.IsView(tool))
                foreach (var lot in zoning.Marked)
                    if (lot.Completed && CityBudget.IsZone(lot.Use))
                        Border(outlines,lot,Tint(lot.Trash > 0 ? 0xbc684a : 0x46866b),.24f,.21f);
            if (tool == BuildTool.Education || CityEducation.IsSchool(tool))
                foreach (var lot in zoning.Marked)
                    if (lot.Completed && UrbanDensity.IsHome(lot.Use) && (tool == BuildTool.Education || lot.StudentLevel == tool))
                        Border(outlines, lot, Tint(lot.Campus != null ? 0x28775e : 0xb64d36), .27f, .21f);
            if (CitySafety.IsStation(tool))
                foreach (var lot in zoning.Marked)
                    if (lot.Completed && CityBudget.IsZone(lot.Use))
                        Border(outlines, lot, Tint(CitySafety.HasCover(lot, tool) ? 0x28775e : 0xb64d36), .24f, .20f);
            if (CityServices.IsFacility(tool) || UtilityLinks.IsLink(tool))
            {
                Supply selected = tool == BuildTool.Line ? Supply.Power : tool == BuildTool.Trench ? Supply.Water | Supply.Sewage : CityServices.Service(tool);
                foreach (var lot in zoning.Marked)
                {
                    if (!lot.Completed || lot.Use == BuildTool.Landfill || Recreation.Park(lot.Use) || CityHarbor.NewPier(lot.Use) || CityProjects.IsProject(lot.Use)) continue;
                    if (CityServices.IsFacility(lot.Use) && lot.Use != tool) continue;
                    if (lot.Use == BuildTool.Incinerator && selected != Supply.Power) continue;
                    bool supplied = (lot.Supply & selected) == selected;
                    Border(outlines, lot, Tint(supplied ? 0x28775e : 0xb64d36), .34f, .19f);
                }
            }
            outlines.Apply();
            if (cursor != null) Hover(cursor, tool);
        }

        // Stamp small ground tiles below the pavement so streets and buildings stay legible.
        void DrawPollution(MapMesh mesh, BuildingLot candidate = null, BuildTool use = BuildTool.Road)
        {
            var profile = CityPollution.Regulated(CityPollution.Profile(use), candidate==null ? LocalPolicy.None : districts?.AtPolicy(candidate.Center) ?? LocalPolicy.None);
            int x0 = RoadNetwork.MinX, x1 = RoadNetwork.MaxX, z0 = RoadNetwork.MinZ, z1 = RoadNetwork.MaxZ;
            const float step = RoadNetwork.Spacing;
            if (candidate != null)
            {
                float radius=profile.Radius*(1+pollution.Weather.Drift);
                x0 = Mathf.Max(x0, Mathf.FloorToInt((candidate.Center.x-radius)/step));
                x1 = Mathf.Min(x1, Mathf.CeilToInt((candidate.Center.x+radius)/step));
                z0 = Mathf.Max(z0, Mathf.FloorToInt((candidate.Center.z-radius)/step));
                z1 = Mathf.Min(z1, Mathf.CeilToInt((candidate.Center.z+radius)/step));
            }
            Vector3 dx = Vector3.right * 1.65f, dz = Vector3.forward * 1.65f;
            for (int z = z0; z < z1; z++)
            for (int x = x0; x < x1; x++)
            {
                Vector3 p = new((x+.5f)*step, .055f, (z+.5f)*step);
                float extra = candidate == null ? 0 : pollution.Forecast(profile,candidate.Center,p);
                if (candidate != null && extra <= 0) continue;
                int level = pollution.At(p, candidate != null, extra);
                if (level == 0 || p.x + dx.x > Waterfront.BankX(p.z)) continue;
                mesh.Quad(p-dx-dz, p-dx+dz, p+dx+dz, p+dx-dz, CityPollution.ColorFor(level));
            }
        }

        public void Batch(System.Collections.Generic.IReadOnlyList<BuildingLot> sites,Vector3? first,Vector3? last,BuildTool tool,bool funded)
        {
            cursor=null; pointer.Clear(); Color color=funded?ZoneColor(tool,Tint(0x65a983)):Tint(0xc77960);
            foreach (var lot in sites)
            {
                Ground(pointer,lot,lot.HalfWidth,lot.HalfDepth,.076f,color); Border(pointer,lot,Tint(0x355f54),.12f,.09f);
            }
            if (first.HasValue && last.HasValue)
            {
                var a=first.Value; var c=last.Value; a.y=c.y=.23f;
                var b=new Vector3(a.x,.23f,c.z); var d=new Vector3(c.x,.23f,a.z);
                pointer.Strip(a,b,.25f,color); pointer.Strip(b,c,.25f,color); pointer.Strip(c,d,.25f,color); pointer.Strip(d,a,.25f,color);
            }
            pointer.Apply();
        }
        public void Hover(BuildingLot lot, BuildTool tool)
        {
            pointer.Clear();
            cursor = lot;
            HomesInRange = 0;
            if (LotZoning.CanUpgrade(lot,tool)) Border(pointer,lot,Tint(0x8bd6a3),.38f,.26f);
            else if (tool==BuildTool.Bulldoze && lot!=null) Border(pointer,lot,Tint(0xd2634c),.45f,.26f);
            else if (tool == BuildTool.Pollution && lot != null)
                Border(pointer, lot, Tint(0xfff0be), .21f, .26f);
            else if (tool == BuildTool.Values && lot?.Value.Base > 0)
                Border(pointer, lot, Tint(0xfff0be), .19f, .25f);
            else if (tool != BuildTool.People && tool != BuildTool.Sanitation && tool != BuildTool.Values && tool != BuildTool.Safety && tool != BuildTool.Education && lot != null && !lot.Zoned)
            {
                if (lot.Path != null)
                    Ground(pointer, lot.Path, lot.Path.HalfWidth, lot.Path.HalfDepth, .072f, Highlight);
                Ground(pointer, lot, lot.HalfWidth, lot.HalfDepth, .07f, ZoneColor(tool, Tint(0x97c997)));
                Border(pointer, lot, Highlight, .18f, .085f);
                var profile = CityPollution.Regulated(CityPollution.Profile(tool),districts?.AtPolicy(lot.Center) ?? LocalPolicy.None);
                if (profile.Radius > 0)
                {
                    DrawPollution(pointer, lot, tool);
                    foreach (var home in lots.Marked)
                    {
                        if (!UrbanDensity.IsHome(home.Use)) continue;
                        float added = pollution.Forecast(profile,lot.Center,home.Center);
                        if (added <= 0) continue;
                        HomesInRange++;
                        Border(pointer, home, CityPollution.ColorFor(pollution.At(home.Center, true, added)), .38f, .26f);
                    }
                }
                if (profile.Radius > 0 || Recreation.Park(tool) || CitySafety.IsStation(tool) || CityEducation.IsSchool(tool))
                {
                    float reach = profile.Radius > 0 ? profile.Radius : CityEducation.IsSchool(tool) ? CityEducation.Reach(tool) :
                        Recreation.Park(tool) ? PropertyValue.ParkRadius : CitySafety.Reach;
                    Vector3 center = lot.Center + Vector3.up * .22f;
                    Vector3 last = center + Vector3.right * (profile.Radius>0?pollution.Reach(profile,Vector3.right):reach);
                    for (int i = 1; i <= 64; i++)
                    {
                        float angle = i * Mathf.PI / 32;
                        var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        var next=center+radial*(profile.Radius>0?pollution.Reach(profile,radial):reach);
                        if (i % 2 == 1) pointer.Strip(last, next, .15f, profile.Radius > 0 ? Tint(0x9a533b) : Highlight);
                        last = next;
                    }
                }
            }
            pointer.Apply();
        }

        public void Rebuild(LotZoning zoning)
        {
            buildings.Clear();
            foreach (var lot in zoning.Marked)
            {
                if (lot.Path != null) DrawAccess(lot);
                DrawLot(lot);
                if (CityBudget.IsZone(lot.Use) && lot.Trash >= 4) WasteDrawing.DrawBags(buildings, lot);
                if (lot.Incident != Incident.None) DrawIncident(lot);
            }
            buildings.Apply();
        }

        void DrawAccess(BuildingLot lot)
        {
            var path = lot.Path;
            Ground(buildings, path, path.HalfWidth, path.HalfDepth, .049f, Tint(0xc4bba3));
            Vector3 end = path.Point(0, path.HalfDepth, .051f);
            buildings.Strip(end, lot.Center + Vector3.up * .051f, .45f, Tint(0xc4bba3));
        }

        static void Ground(MapMesh mesh, BuildingLot lot, float x, float z, float y, Color color) =>
            mesh.Quad(lot.Point(-x, -z, y), lot.Point(-x, z, y), lot.Point(x, z, y), lot.Point(x, -z, y), color);

        static void Border(MapMesh mesh, BuildingLot lot, Color color, float width, float y)
        {
            float x = lot.HalfWidth, z = lot.HalfDepth;
            Vector3 a = lot.Point(-x, -z, y), b = lot.Point(-x, z, y);
            Vector3 c = lot.Point(x, z, y), d = lot.Point(x, -z, y);
            mesh.Strip(a, b, width, color); mesh.Strip(b, c, width, color);
            mesh.Strip(c, d, width, color); mesh.Strip(d, a, width, color);
        }

        static Color ZoneColor(BuildTool use, Color residential) => use switch
        {
            BuildTool.Apartments => Tint(0x53a374), BuildTool.ShoppingCenter => Tint(0x398399), BuildTool.Commercial => Tint(0x64a9c3), BuildTool.Office => Tint(0x76aaa3), BuildTool.OfficeTower => Tint(0x777fac),
            BuildTool.Warehouse => Tint(0x738f9e), BuildTool.Industrial => Tint(0xd6ad60), BuildTool.Farm => Tint(0xa8bd68), BuildTool.Logging => Tint(0x7aa386),
            BuildTool.Mine => Tint(0xa4a5b0), BuildTool.OilField => Tint(0x9d8975),
            BuildTool.WindTurbine => Tint(0x8faf9c), BuildTool.SolarArray => Tint(0x728ba0), BuildTool.Power => Tint(0xe2ba50), BuildTool.Water => Tint(0x67afd4),
            BuildTool.Sewage => Tint(0xad94bf),
            BuildTool.Park => Tint(0x739c61),
            _ => residential
        };

        void DrawLot(BuildingLot lot)
        {
            if (lot.Incident == Incident.Repairs)
            {
                Ground(buildings, lot, lot.HalfWidth, lot.HalfDepth, .08f, Tint(0x88877b));
                float w = lot.HalfWidth * .82f;
                WorkplaceDrawing.Box(buildings, lot,-w,w,-1.8f,1.9f,.1f,.72f,Tint(0x5f625d));
                WorkplaceDrawing.Box(buildings, lot,-w,-w+.18f,-1.8f,1.9f,.72f,1.9f,Tint(0x68665f));
                WorkplaceDrawing.Box(buildings, lot,-w,w,1.7f,1.9f,.72f,1.56f,Tint(0x736e64));
                foreach (int side in Sides)
                    WorkplaceDrawing.Box(buildings, lot,w*side-.09f,w*side+.09f,-2.0f,-1.84f,.1f,1.45f,Tint(0xc6ab7f));
                WorkplaceDrawing.Box(buildings, lot,-w,w,-2.0f,-1.84f,1.2f,1.38f,Tint(0xbba168));
                return;
            }
            if (lot.Use == BuildTool.Residential) DrawHouse(lot);
            else if (CitySanitation.IsFacility(lot.Use)) WasteDrawing.Draw(buildings,lot);
            else if (lot.Use == BuildTool.Park) DrawPark(lot);
            else if (Recreation.Park(lot.Use)) RecreationDrawing.Draw(buildings,lot);
            else if (CityHarbor.NewPier(lot.Use)) HarborDrawing.Pier(buildings,lot);
            else if (CityProjects.IsProject(lot.Use)) ProjectDrawing.Draw(buildings, lot);
            else if (CitySafety.IsStation(lot.Use)) DrawStation(lot);
            else if (lot.Use==BuildTool.Warehouse) Warehousing.Draw(buildings,lot);
            else if (CityEducation.IsSchool(lot.Use)) DrawSchool(lot);
            else if (CityServices.IsFacility(lot.Use)) UtilityDrawing.Draw(buildings, lot, ZoneColor(lot.Use, Outline));
            else
            {
                WorkplaceDrawing.Draw(buildings, lot, ZoneColor(lot.Use, Outline));
                if (lot.Completed && lot.Path!=null) DrawDriveway(lot);
            }
            if (lot.Level>=2 && lot.Completed && CityBudget.IsZone(lot.Use))
            {
                float w=lot.HalfWidth;
                WorkplaceDrawing.Box(buildings,lot,-w*.85f,-w*.46f,2.47f,2.84f,.11f,.38f,Tint(0xaf936e));
                WorkplaceDrawing.Box(buildings,lot,-w*.86f,-w*.45f,2.43f,2.86f,.38f,.78f,Tint(0x63906c));
                if (lot.Level==3) WorkplaceDrawing.Box(buildings,lot,w*.30f,w*.83f,2.44f,2.86f,.12f,.83f,Tint(0x83a876));
            }
        }

        void DrawSchool(BuildingLot lot)
        {
            Ground(buildings, lot, lot.HalfWidth, lot.HalfDepth, .08f, Tint(0xa3aa89));
            if (!lot.Completed) return;
            float w = lot.HalfWidth * .84f;
            void Box(float left, float right, float front, float back, float low, float high, int color) =>
                WorkplaceDrawing.Box(buildings, lot, left*w, right*w, front, back, low, high, Tint(color));
            int level = (int)lot.Use - (int)BuildTool.Elementary;
            float h = 1.45f + level * .47f;
            int trim = lot.Use switch { BuildTool.Elementary => 0xd29a4e, BuildTool.Middle => 0x678b7d,
                BuildTool.High => 0x617c96, _ => 0x925d50 };
            Box(-1,1,-1.5f,2.28f,.09f,h,0xdcc7aa);
            Box(-1,1,-1.58f,2.34f,h,h+.23f,trim);
            for (int i = -1; i <= 1; i++)
            {
                Box(i*.60f-.16f,i*.60f+.16f,-1.55f,-1.50f,h-.72f,h-.28f,0x59818b);
                if (level > 1) Box(i*.60f-.16f,i*.60f+.16f,-1.55f,-1.50f,.30f,.85f,0x59818b);
            }
            if (level == 3)
            {
                Box(-.66f,.66f,-2.32f,-1.45f,1.55f,1.78f,0xe9dfc3);
                foreach (int side in Sides) Box(side*.52f-.07f,side*.52f+.07f,-2.28f,-2.05f,.1f,1.55f,0xeadfca);
                Box(-.30f,.30f,.35f,1.40f,h+.23f,h+1.04f,trim);
            }
            else if (level == 0)
            {
                Box(-.78f,.78f,-2.70f,-1.9f,.085f,.12f,0x7796a1);
                Box(-.07f,.07f,-2.13f,-1.97f,.12f,.82f,0xc69263);
            }
            else Box(-.85f,-.4f,.20f,1.5f,h+.23f,h+.63f,trim);
        }

        void DrawStation(BuildingLot lot)
        {
            float w = lot.HalfWidth * .84f;
            Ground(buildings, lot, lot.HalfWidth, lot.HalfDepth, .08f, Tint(lot.Use == BuildTool.Cemetery ? 0x869d72 : 0xc3c4af));
            if (!lot.Completed) return;
            void Box(float left, float right, float front, float back, float low, float high, int color) =>
                WorkplaceDrawing.Box(buildings, lot, left*w, right*w, front, back, low, high, Tint(color));
            if (lot.Use == BuildTool.Cemetery)
            {
                buildings.Strip(lot.Point(0,-lot.HalfDepth,.10f),lot.Point(0,lot.HalfDepth,.10f),.35f,Tint(0xe2d7c0));
                foreach (int side in Sides)
                    for (int i = 0; i < 3; i++)
                        Box(side*.60f-.14f,side*.60f+.14f,-1.8f+i*1.6f,-1.52f+i*1.6f,.1f,.64f,0xc5c7bf);
                return;
            }
            int trim = lot.Use == BuildTool.Firehouse ? 0xae513c : lot.Use == BuildTool.Police ? 0x465d83 : 0x438c82;
            Box(-1,1,-2.3f,2.35f,.1f,2.15f,0xe0d7be);
            Box(-1,1,-2.35f,2.38f,2.15f,2.43f,trim);
            if (lot.Use == BuildTool.Clinic)
            {
                Box(-.48f,.48f,-.28f,.28f,2.44f,2.55f,0xfff4df);
                Box(-.13f,.13f,-1.07f,1.07f,2.44f,2.56f,0xfff4df);
            }
            else if (lot.Use == BuildTool.Police) Box(-.72f,-.31f,.7f,1.53f,2.43f,3.35f,0x637d98);
            foreach (int side in Sides) Box(side*.47f-.32f,side*.47f+.32f,-2.37f,-2.30f,.17f,1.72f,trim);
        }

        void DrawIncident(BuildingLot lot)
        {
            int color = lot.Incident switch {
                Incident.Fire => 0xe97932, Incident.Crime => 0x438bc2, Incident.Illness => 0xc95853,
                Incident.Death => 0x88699e, _ => 0x777e80
            };
            Border(buildings, lot, Tint(color), .26f, .22f);
            if (lot.Incident == Incident.Fire)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 p = lot.Point(lot.HalfWidth * i * .48f, -lot.HalfDepth * .65f, 1.35f);
                    Vector3 peak = p + lot.Along * .13f + Vector3.up * (i == 0 ? 3.1f : 2.2f);
                    Vector3 a = p - lot.Along * .45f, b = p + lot.Along * .45f;
                    Vector3 frontEdge = p - lot.Back * .48f;
                    buildings.Triangle(a,frontEdge,peak,Tint(0xf29a35));
                    buildings.Triangle(frontEdge,b,peak,Tint(0xffcd62));
                    buildings.Triangle(b,a,peak,Tint(0xd76837));
                }
            }
            // Face the badge toward the fixed map camera and lift it above factory chimneys.
            Vector3 center = lot.Center + Vector3.up * (lot.Use == BuildTool.Industrial ? 7.3f : 5.0f);
            Quaternion camera = Quaternion.Euler(57, 14, 0);
            Vector3 x = camera * Vector3.right, y = camera * Vector3.up, front = camera * Vector3.back * .025f;
            buildings.Quad(center-x*.78f,center+y*.78f,center+x*.78f,center-y*.78f,Tint(color));
            center += front;
            void Bar(float left,float right,float bottom,float top) => buildings.Quad(center+x*left+y*bottom,
                center+x*left+y*top,center+x*right+y*top,center+x*right+y*bottom,Tint(0xfff8dc));
            if (lot.Incident == Incident.Fire)
                buildings.Triangle(center-x*.30f-y*.21f, center+y*.43f, center+x*.27f-y*.21f, Tint(0xffe99b));
            else if (lot.Incident == Incident.Illness || lot.Incident == Incident.Death)
            {
                Bar(-.08f,.08f,-.37f,.38f);
                Bar(-.29f,.29f,lot.Incident == Incident.Death ? .10f : -.08f,.20f);
            }
            else { Bar(-.08f,.08f,-.06f,.35f); Bar(-.08f,.08f,-.30f,-.14f); }
        }

        void DrawPark(BuildingLot lot)
        {
            Ground(buildings, lot, lot.HalfWidth, lot.HalfDepth, .07f, Tint(lot.Completed ? 0x83aa67 : 0xb29f7d));
            if (!lot.Completed) return;
            buildings.Strip(lot.Point(0, -lot.HalfDepth, .08f), lot.Point(0, lot.HalfDepth, .08f), .38f, Tint(0xe2d5af));
            WorkplaceDrawing.Box(buildings, lot, -.38f, .38f, -.65f, -.42f, .12f, .31f, Tint(0x896347));
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 foot = lot.Point(i * lot.HalfWidth * .52f, i * lot.HalfDepth * .48f);
                float radius = Mathf.Min(lot.HalfWidth * .42f, .75f);
                Vector3 trunk = foot + Vector3.up * .85f;
                Vector3 top = trunk + Vector3.up * (radius + .42f);
                for (int j = 0; j < 8; j++)
                {
                    Vector3 a = Quaternion.Euler(0, 45 * j, 0) * Vector3.right;
                    Vector3 b = Quaternion.Euler(0, 45 * (j + 1), 0) * Vector3.right;
                    buildings.Quad(foot + a * .09f, foot + b * .09f, trunk + b * .09f, trunk + a * .09f, Tint(0x775f49));
                    buildings.Triangle(trunk + a * radius, trunk + b * radius, top, Tint(j < 4 ? 0x528055 : 0x629263));
                }
            }
        }

        void DrawDriveway(BuildingLot lot)
        {
            if (Residents.SideDrive(lot))
            {
                float side = Residents.DriveSide(lot);
                float x = side*(lot.HalfWidth-.37f);
                Vector3 turn = lot.Point(x,-lot.HalfDepth+.38f,.118f);
                float lane = Vector3.Dot(lot.StreetAddress-lot.Center,lot.Along);
                Vector3 entry = lot.Point(lane,-lot.HalfDepth+.38f,.118f);
                buildings.Strip(lot.Point(x,1.06f,.118f),turn,.71f,Tint(0xb5b6ab));
                buildings.Strip(turn,entry,.67f,Tint(0xb5b6ab));
                buildings.Strip(entry,lot.Path.Point(0,-lot.Path.HalfDepth,.118f),.59f,Tint(0xb5b6ab));
                return;
            }
            float z = -lot.HalfDepth+.43f;
            float accessX = Vector3.Dot(lot.StreetAddress-lot.Center,lot.Along);
            Vector3 mouth = lot.Point(accessX,z,.118f);
            float opposite = accessX > 0 ? -lot.HalfWidth+.10f : lot.HalfWidth-.10f;
            buildings.Strip(mouth,lot.Point(opposite,z,.118f),.67f,Tint(0xb5b6ab));
            buildings.Strip(mouth,lot.Path.Point(0,-lot.Path.HalfDepth,.118f),.59f,Tint(0xb5b6ab));
        }

        void DrawHouse(BuildingLot lot)
        {
            float x = Mathf.Min(lot.HalfWidth * .86f, 2.55f), z = lot.HalfDepth * (.52f + (lot.Style % 3) * .025f);
            float setback = .41f;
            float shift = 0;
            if (Residents.SideDrive(lot))
            {
                shift = -Residents.DriveSide(lot)*.40f;
                x = Mathf.Min(x,lot.HalfWidth-.58f);
            }
            Ground(buildings, lot, lot.HalfWidth, lot.HalfDepth, .055f, Tint(0x99b988));
            Border(buildings, lot, Tint(0x739b73), .12f, .065f);
            if (lot.Completed)
            {
                float edge = Mathf.Min(x + .55f, lot.HalfWidth - .13f);
                buildings.Quad(lot.Point(-x,-z,.07f), lot.Point(edge,-z+.22f,.07f),
                    lot.Point(edge,z+.55f,.07f), lot.Point(-x,z+.36f,.07f), Tint(0x84a27c));
            }
            buildings.Quad(lot.Point(shift-x-.12f,setback-z-.12f,.08f),lot.Point(shift+x+.12f,setback-z-.12f,.08f),
                lot.Point(shift+x+.12f,setback+z+.12f,.08f),lot.Point(shift-x-.12f,setback+z+.12f,.08f),Tint(0xc8baa0));
            if (lot.Completed) DrawDriveway(lot);
            buildings.Strip(lot.Point(0, -lot.HalfDepth, .08f), lot.Point(0, setback-z, .08f), .78f, Tint(0xddcfb5));
            if (!lot.Completed) return;

            float eave = 2.05f + (lot.Style % 2) * .42f + (lot.Level-1)*.48f, ridge = eave + 1.3f;
            Color wall = Tint(Walls[lot.Style % Walls.Length]), roof = Tint(Roofs[lot.Style % Roofs.Length]);
            Vector3 P(float u, float v, float h) => lot.Point(u+shift, v+setback, h);
            buildings.Quad(P(-x,-z,.09f), P(x,-z,.09f), P(x,-z,eave), P(-x,-z,eave), wall);
            buildings.Quad(P(-x,z,.09f), P(x,z,.09f), P(x,z,eave), P(-x,z,eave), wall * .92f);
            foreach (int side in Sides)
            {
                float edge = side * x;
                buildings.Quad(P(edge,-z,.09f), P(edge,z,.09f), P(edge,z,eave), P(edge,-z,eave), wall * .82f);
                buildings.Triangle(P(edge,-z,eave), P(edge,z,eave), P(edge,0,ridge), wall * .88f);
                float trim = edge + side * .018f;
                buildings.Quad(P(trim,-.4f,.82f), P(trim,.4f,.82f), P(trim,.4f,1.48f), P(trim,-.4f,1.48f), WindowTint(0x65868a,lot));
            }
            float rx = Mathf.Min(x + .12f, lot.HalfWidth - .025f), rz = z + .13f;
            buildings.Quad(P(-rx,-rz,eave-.1f), P(rx,-rz,eave-.1f), P(rx,0,ridge), P(-rx,0,ridge), roof);
            buildings.Quad(P(-rx,0,ridge), P(rx,0,ridge), P(rx,rz,eave-.1f), P(-rx,rz,eave-.1f), roof * .78f);
            buildings.Strip(P(-rx,0,ridge+.025f), P(rx,0,ridge+.025f), .12f, roof * 1.12f);
            if (lot.Style % 3 != 0)
            {
                float u = x * .55f, top = ridge + .42f;
                Vector3 a = P(u-.21f,.1f,top), b = P(u+.21f,.1f,top);
                Vector3 c = P(u+.21f,.58f,top), d = P(u-.21f,.58f,top);
                Vector3 drop = Vector3.down * 1.12f;
                Color brick = Tint(0xab7963);
                buildings.Quad(a, b, b+drop, a+drop, brick);
                buildings.Quad(b, c, c+drop, b+drop, brick * .8f);
                buildings.Quad(c, d, d+drop, c+drop, brick * .88f);
                buildings.Quad(d, a, a+drop, d+drop, brick * .76f);
                buildings.Quad(a, b, c, d, Tint(0xc3a489));
                buildings.Quad(P(u-.11f,.21f,top+.01f), P(u+.11f,.21f,top+.01f),
                    P(u+.11f,.47f,top+.01f), P(u-.11f,.47f,top+.01f), Tint(0x695b50));
            }

            Color door = Tint(0x58635d), glass = WindowTint(0x729798,lot);
            void Front(float left, float right, float low, float high, Color color) =>
                buildings.Quad(P(left,-z-.022f,low), P(right,-z-.022f,low), P(right,-z-.022f,high), P(left,-z-.022f,high), color);
            Front(-.25f, .25f, .09f, 1.38f, door);
            foreach (int side in Sides)
            {
                float middle = side * x * .65f;
                Front(middle-.30f, middle+.30f, .73f, 1.49f, Tint(0xf5e9d8));
                buildings.Quad(P(middle-.25f,-z-.029f,.79f),P(middle+.25f,-z-.029f,.79f),
                    P(middle+.25f,-z-.029f,1.43f),P(middle-.25f,-z-.029f,1.43f),glass);
                buildings.Quad(P(middle-.25f,z+.024f,.79f),P(middle+.25f,z+.024f,.79f),
                    P(middle+.25f,z+.024f,1.43f),P(middle-.25f,z+.024f,1.43f),glass);
                buildings.Strip(P(middle-.34f,-z-.05f,.77f),P(middle+.34f,-z-.05f,.77f),.13f,Tint(0xe2cdab));
            }
            buildings.Strip(P(-.41f,-z-.22f,1.57f),P(.41f,-z-.22f,1.57f),.45f,roof);
            buildings.Strip(P(-.38f,-z-.17f,.17f),P(.38f,-z-.17f,.17f),.39f,Tint(0xc8b293));
            if (lot.Style%2==0)
                CoastalMap.DrawTree(buildings,lot.Point(-lot.HalfWidth+.62f,lot.HalfDepth-.69f,.08f),.41f,3);
            Vector3 hedgeStart = lot.Point(-lot.HalfWidth + .34f, lot.HalfDepth - .25f, .19f);
            Vector3 hedgeEnd = lot.Point(lot.HalfWidth * .64f, lot.HalfDepth - .25f, .19f);
            buildings.Strip(hedgeStart, hedgeEnd, .4f, Tint(0x688961));
        }

        static readonly int[] Sides = { -1, 1 };
        public void Dispose() { buildings.Dispose(); outlines.Dispose(); pointer.Dispose(); }
    }
}
