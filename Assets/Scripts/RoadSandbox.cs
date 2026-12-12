using UnityEngine;

namespace CityFoundry
{
    internal enum BuildTool { Road, Residential, Commercial, Industrial, Power, Water, Sewage, Line, Trench, Park, Values,
        Firehouse, Police, Clinic, Cemetery, Safety, Elementary, Middle, High, College, Education,
        Statue, Dock, Museum, Stadium, Airport, LaunchPad, Track, RailStation, Sanitation, Landfill, Incinerator, People, Office, OfficeTower, Farm, Logging, Mine, OilField, Pollution, Land, ReplaceRoad, Apartments, ShoppingCenter, WindTurbine, SolarArray, Bulldoze, RemoveStreet, Walkway, Warehouse, Layout, StreetEdit, Playground, SportsCourt, Plaza, Garden, Battery, WaterTower, Reclamation, ZoneBatch, Redevelop, FerryPier, CargoPier, CruisePier, FloodDefence }

    public sealed partial class RoadSandbox : MonoBehaviour
    {
        [SerializeField] MapCamera mapCamera;
        [SerializeField] Material mapMaterial;
        CitySave.World world=new();
        RoadNetwork roads=>world.Roads;
        LotZoning zoning=>world.Zoning;
        CityBudget budget=>world.Budget;
        CityClock clock=>world.Clock;
        CitySafety safety=>world.Safety;
        CitySanitation sanitation=>world.Sanitation;
        CityEducation education=>world.Education;
        readonly RoadHud hud = new();
        CityDemand demand=>world.Demand;
        CoastalMap map;
        RoadDrawing roadDrawing;
        ZoneDrawing zoneDrawing;
        Interstate interstate;
        CityTraffic traffic;
        Residents residents=>world.People;
        ResidentDrawing residentDrawing;
        UtilityLinkDrawing linkDrawing;
        RailDrawing railDrawing;
        Vector3? linkStart, linkHover;
        Vector2Int? fieldCell;
        BuildingLot fieldSite;
        BuildTool tool;
        RoadType roadType;
        int replacementIndex = -1;
        string replacementIssue;
        Vector2Int? anchor, hover;
        BuildingLot hoverLot;
        int nextIncident;
        Vector3? strokePoint, inspectionPoint;
        bool valid, blockedByLot;

        void Start()
        {
            if (Object.FindFirstObjectByType<AudioListener>()==null) mapCamera.gameObject.AddComponent<AudioListener>();
            CitySound.Start();
            PrepareHome();
            bool restored=pendingCity!=null;
            if (restored)
            {
                world=pendingCity; pendingCity=null;
                mapCamera.Restore(pendingFocus,pendingZoom,pendingYaw,pendingPitch);
            }
            else
            {
                roads.Place(Interstate.Gate, Interstate.StarterEnd, starterGrant: true);
                zoning.Survey(roads);
            }
            MapMesh.Sunlight(mapMaterial);
            map = new CoastalMap(transform, mapMaterial, roads, zoning);
            roadDrawing = new RoadDrawing(transform, mapMaterial);
            zoneDrawing = new ZoneDrawing(transform, mapMaterial, zoning, budget.Pollution,budget.Districts);
            railDrawing = new RailDrawing(transform, mapMaterial);
            linkDrawing = new UtilityLinkDrawing(transform,mapMaterial);
            roadDrawing.Rebuild(roads);
            interstate = new Interstate(transform, mapMaterial);
            traffic = new CityTraffic(transform, mapMaterial, roads, zoning,budget.Tourism);
            residentDrawing = new ResidentDrawing(transform,mapMaterial);
            StartPlanning();
            railDrawing.Rebuild(zoning.Rail);
            if (restored)
            {
                if (world.SavedVehicles!=null) { traffic.Restore(world.SavedVehicles,zoning.Marked); world.SavedVehicles=null; }
                residents.Refresh(zoning,roads,traffic.Streets,false); residentDrawing.Sync(residents);
                zoneDrawing.Rebuild(zoning);
                linkDrawing.Refresh(tool,roads,zoning); zoneDrawing.ShowFrontage(zoning,tool);
            }
            demand.Assess(zoning,residents);
            demand.Sample(clock.Elapsed);
            Application.targetFrameRate = 60;
            if (homeScreen)
            {
                hud.RefreshFiles(); hud.RefreshAutos();
                BeginTour(); radius=44; elevation=18; heading=22;
                MoveTour(true);
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8)) RoadHud.ReadingLens=!RoadHud.ReadingLens;
            var audioFocus=touring?eye:mapCamera.Focus;
            CitySound.Mix(audioFocus.x,audioFocus.z,zoning.Utilities.Weather,clock.Night);
            if (homeScreen) { UpdateHome(); return; }
            if (!touring && !photoMode && hud.Planning==PlanningView.Closed && Input.GetKeyDown(KeyCode.F4)) hud.FocusMode=!hud.FocusMode;
            if (!touring && !photoMode && Input.GetKeyDown(KeyCode.F7))
            {
                ChangePlan(hud.Planning==PlanningView.Atlas?PlanningView.Closed:PlanningView.Atlas);
                return;
            }
            if (Input.GetKeyDown(KeyCode.F6))
            {
                if (touring) EndTour(); else BeginTour();
                return;
            }
            if (touring && Input.GetKeyDown(KeyCode.Escape)) { EndTour(); return; }
            if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.K))
            {
                EndTour(); photoMode=false;
                ChangePlan(hud.Planning==PlanningView.Find ? PlanningView.Closed : PlanningView.Find);
                return;
            }
            CameraKeys();
            if (Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.F9))
            {
                EndTour(); photoMode=false; bool save=Input.GetKeyDown(KeyCode.F5);
                ChangePlan(PlanningView.Files); hud.RequestFileAction(save); return;
            }
            bool hallKey=!photoMode && !touring && Input.GetKeyDown(KeyCode.Tab);
            if (hallKey) ChangePlan(hud.Planning==PlanningView.Closed ? PlanningView.Council : PlanningView.Closed);
            bool planning=hud.Planning!=PlanningView.Closed || hallKey || photoMode || touring;
            if ((!planning || hud.MapPlanning || photoMode || touring) && Input.GetKeyDown(KeyCode.Space)) clock.TogglePause();
            if (fundingRevision!=budget.Funding.Revision) { fundingRevision=budget.Funding.Revision; ApplyDistricts(); }
            float cityDelta = clock.Advance(Time.deltaTime);
            if (zoning.Utilities.AdvanceReserves(cityDelta)) ApplyDistricts();
            residents.Night=clock.Night;
            long previousCash = budget.Cash;
            int previousMonth = budget.Month;
            budget.Advance(cityDelta, zoning.Marked, traffic.Streets);
            if (previousMonth!=budget.Month) statistics.Record(previousMonth,budget,residents,buses,trafficSurvey,this.world);
            if (budget.Month != previousMonth && (tool == BuildTool.Pollution || tool == BuildTool.Values))
                zoneDrawing.ShowFrontage(zoning, tool);
            if (sanitation.Advance(cityDelta, zoning.Marked))
            {
                budget.Assess(zoning.Marked);
                zoneDrawing.Rebuild(zoning);
                if (CitySanitation.IsView(tool) || tool == BuildTool.Values) zoneDrawing.ShowFrontage(zoning, tool);
            }
            if (education.Advance(cityDelta, zoning.Marked))
            {
                residents.AssignJobs();
                demand.Assess(zoning,residents);
                budget.Assess(zoning.Marked);
                zoneDrawing.ShowFrontage(zoning, tool);
            }
            if (budget.Cash != previousCash)
            {
                if (tool == BuildTool.ReplaceRoad) ClearPreview();
                hover = null;
                linkHover = null;
            }
            bool atlasKey = !planning && Input.GetKeyDown(KeyCode.U) && !hud.DemandOpen;
            if (atlasKey) ToggleLand();
            if (!planning && !hud.LandOpen && !atlasKey && Input.GetKeyDown(KeyCode.N)) hud.ToggleDemand(demand);
            if (!planning && !hud.DemandOpen && !hud.LandOpen && !atlasKey) HandleToolInput();
            if (cityDelta > 0 && zoning.Grow((float)clock.Elapsed))
            {
                RefreshNetwork();
                zoneDrawing.Rebuild(zoning);
                zoneDrawing.ShowFrontage(zoning, tool);
            }
            if (cityDelta > 0)
            {
                traffic.Step(cityDelta,residents);
                this.world.Aviation.Step(cityDelta); civic.Aircraft(this.world.Aviation);
                harborDrawing.Draw(this.world.Harbor);
                residentDrawing.Pose(residents);
                railDrawing.DrawTrains(zoning.Rail);
            }
            bool serviceChanges=this.world.Fleet.TakeChanges();
            if (serviceChanges) { safety.Recount(zoning.Marked); sanitation.Refresh(zoning.Marked); }
            if (safety.Advance(cityDelta, zoning.Marked) || serviceChanges)
            {
                budget.Assess(zoning.Marked);
                zoneDrawing.Rebuild(zoning);
                zoneDrawing.ShowFrontage(zoning, tool);
            }
            demand.Sample(clock.Elapsed);
            UpdatePlanning(cityDelta,previousMonth);
            if (hud.FollowingResident) TrackResident();
            if (previousMonth!=budget.Month)
            {
                string news=this.world.Council.Review(this.world);
                if (news!=null) Tell(news);
                AutoSaveAtMonthEnd(previousMonth);
            }
            if (budget.Ledger.ShouldPause(budget.Cash))
            {
                if (!clock.Paused) clock.TogglePause();
                Tell("Cash reached the reserve alert. Clock paused. Open Budget for details.");
            }
            if (hud.Trial.CheckDeadline(clock.Elapsed))
            {
                EndTour(); photoMode=false;
                ChangePlan(PlanningView.Trial);
                return;
            }
            if (touring) { MoveTour(); return; }
            if (photoMode) { mapCamera.Navigate(); return; }
            if (planning) { if (!hallKey) PlanningInput(); return; }
            if (hud.LandOpen || atlasKey)
            {
                if (hud.LandOpen && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))) ToggleLand();
                return;
            }
            if (hud.DemandOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) hud.ToggleDemand(demand);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Z)) { Undo(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                hud.BudgetOpen = false;
                hud.ProjectMenu = hud.RailMenu = hud.RoadMenu = hud.UtilityMenu = false;
                if (tool != BuildTool.Road && !linkStart.HasValue && !anchor.HasValue) SetTool(BuildTool.Road);
                ClearPreview();
                return;
            }

            Vector3 mouse = Input.mousePosition;
            bool inside = mouse.x >= 0 && mouse.x < Screen.width && mouse.y >= 0 && mouse.y < Screen.height;
            Vector3? world = inside && !hud.Covers(mouse) && !Input.GetMouseButton(2) ? mapCamera.GroundAt(mouse) : null;
            bool click = Input.GetMouseButtonDown(0);
            if (click && (hud.RoadMenu || hud.UtilityMenu || hud.ProjectMenu || hud.RailMenu)) return;
            if (click && world.HasValue && (tool==BuildTool.People || (tool==BuildTool.Road && !anchor.HasValue && !hud.RoadMenu && !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift))))
            {
                var picked = ResidentDrawing.Pick(residents,mapCamera,mouse,zoning);
                if (picked!=null)
                {
                    SetTool(BuildTool.People);
                    residents.Select(picked); residentDrawing.Mark(picked); routeTick=-1; return;
                }
            }
            if (CityBudget.IsZone(tool) && hud.BrushMode!=ZoneBrush.Paint) { UpdateZoneBrush(world,click); return; }
            if (tool==BuildTool.Layout) { UpdateLayout(world,click); return; }
            if (tool==BuildTool.Walkway) { UpdateWalkway(world,click); return; }
            if (tool==BuildTool.Bulldoze) { UpdateBulldozer(world,click); return; }
            if (tool==BuildTool.People) return;
            if (CityRail.IsTool(tool)) { UpdateRail(world, click); return; }
            if (UtilityLinks.IsLink(tool)) UpdateLink(world,click);
            else if (tool == BuildTool.ReplaceRoad) UpdateReplacement(world,click);
            else if (tool != BuildTool.Road) UpdateZoning(world, click);
            else UpdateRoad(world, click);
        }

        void HandleToolInput()
        {
            if (Input.GetKeyDown(KeyCode.Delete)) SetTool(tool==BuildTool.Bulldoze ? BuildTool.Road : BuildTool.Bulldoze);
            if (Input.GetKeyDown(KeyCode.G)) ToggleProjects(false);
            if (Input.GetKeyDown(KeyCode.T)) ToggleProjects(true);
            if (Input.GetKeyDown(KeyCode.B)) hud.ToggleBudget();
            if (Input.GetKeyDown(KeyCode.P)) SetTool(BuildTool.Park);
            if (Input.GetKeyDown(KeyCode.K)) TogglePollution();
            if (Input.GetKeyDown(KeyCode.V)) SetTool(BuildTool.Values);
            if (Input.GetKeyDown(KeyCode.H)) ToggleSafety();
            if (Input.GetKeyDown(KeyCode.O)) SetTool(BuildTool.Office);
            if (Input.GetKeyDown(KeyCode.Y)) SetTool(BuildTool.OfficeTower);
            if (Input.GetKeyDown(KeyCode.I)) TogglePeople();
            if (Input.GetKeyDown(KeyCode.J)) ToggleSanitation();
            if (Input.GetKeyDown(KeyCode.E)) SetTool(tool == BuildTool.Education ? BuildTool.Road : BuildTool.Education);
            if (Input.GetKeyDown(KeyCode.F)) SetTool(BuildTool.Firehouse);
            if (Input.GetKeyDown(KeyCode.L)) SetTool(BuildTool.Police);
            if (Input.GetKeyDown(KeyCode.C)) SetTool(BuildTool.Clinic);
            if (Input.GetKeyDown(KeyCode.M)) SetTool(BuildTool.Cemetery);
            mapCamera.Navigate();
            if (Input.GetKeyDown(KeyCode.X)) SetTool(tool == BuildTool.ReplaceRoad ? BuildTool.Road : BuildTool.ReplaceRoad);
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) ToggleRoadMenu();
            if ((tool == BuildTool.Road || tool == BuildTool.ReplaceRoad || tool==BuildTool.Layout) && Input.GetKeyDown(KeyCode.R)) ToggleRoadMenu();
            if ((tool == BuildTool.Road || tool == BuildTool.ReplaceRoad || tool==BuildTool.Layout) && Input.GetKeyDown(KeyCode.RightBracket)) SelectRoad((RoadType)(((int)roadType + 1) % RoadProfile.Count));
            if ((tool == BuildTool.Road || tool == BuildTool.ReplaceRoad || tool==BuildTool.Layout) && Input.GetKeyDown(KeyCode.LeftBracket)) SelectRoad((RoadType)(((int)roadType + RoadProfile.Count - 1) % RoadProfile.Count));
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SetTool(BuildTool.Residential);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SetTool(BuildTool.Commercial);
            if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) SetTool(BuildTool.Industrial);
            if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) SetTool(BuildTool.Power);
            if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) SetTool(BuildTool.Water);
            if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7)) SetTool(BuildTool.Sewage);
            if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8)) SetTool(BuildTool.Line);
            if (Input.GetKeyDown(KeyCode.Alpha9) || Input.GetKeyDown(KeyCode.Keypad9)) SetTool(BuildTool.Trench);
        }

        void RefreshNetwork(bool removed = false)
        {
            budget.Districts.Assign(zoning.Marked);
            traffic.NetworkChanged(roads, zoning, removed);
            railDrawing.DrawTrains(zoning.Rail);
            RefreshPlanningNetwork();
            residents.Refresh(zoning,roads,traffic.Streets,removed);
            residentDrawing.Sync(residents);
            safety.Refresh(zoning.Marked);
            sanitation.Refresh(zoning.Marked);
            education.Enroll(zoning.Marked);
            budget.Assess(zoning.Marked);
            demand.Assess(zoning,residents);
        }

        void UpdateRoad(Vector3? world, bool click)
        {
            Vector2Int? point = world.HasValue ? RoadNetwork.Snap(world.Value) : null;
            if (point == hover && !click) return;
            hover = point;
            bool onGrid = point.HasValue && RoadNetwork.IsBuildable(point.Value) && roads.Land.Owns(RoadNetwork.World(point.Value));
            blockedByLot = anchor.HasValue && onGrid && (zoning.Walkways.Conflicts(new Road(anchor.Value,point.Value,roadType)) || zoning.BlocksRoad(new Road(anchor.Value, point.Value, roadType)) || zoning.Rail.BlocksRoad(new Road(anchor.Value, point.Value, roadType)));
            valid = onGrid && (!anchor.HasValue || (roads.CanPlace(anchor.Value, point.Value, roadType) && !blockedByLot));
            if (click && valid)
            {
                hud.RoadMenu = false;
                if (!anchor.HasValue) anchor = point;
                else if (budget.Purchase(tool, RoadCost(anchor.Value, point.Value),
                    () => roads.Place(anchor.Value, point.Value, roadType)))
                {
                    anchor = null;
                    zoning.Survey(roads);
                    RefreshNetwork();
                    roadDrawing.Rebuild(roads);
                    linkDrawing.Refresh(tool, roads, zoning);
                    map.UpdateWoodland(roads, zoning);
                }
            }
            bool affordable = !anchor.HasValue || !point.HasValue || RoadCost(anchor.Value, point.Value) <= budget.Cash;
            roadDrawing.Preview(anchor, hover, (valid && affordable) || anchor == hover, roadType);
        }

        void UpdateReplacement(Vector3? world, bool click)
        {
            int index = world.HasValue ? roads.PickSegment(world.Value) : -1;
            if (index == replacementIndex && !click) return;
            replacementIndex = index;
            replacementIssue = roads.ReplacementIssue(index,roadType,zoning);
            if (index < 0 || roads.Segments[index].Type == roadType)
            {
                roadDrawing.Preview(null,null,false);
                return;
            }
            Road segment = roads.Segments[index];
            bool affordable = CityBudget.ReplacementCost(segment,roadType) <= budget.Cash;
            roadDrawing.Preview(segment.Start,segment.End,replacementIssue == null && affordable,roadType);
            if (click && replacementIssue == null && budget.ReplaceRoad(roads,index,roadType,zoning))
            {
                hud.RoadMenu = false;
                RefreshReplacement();
            }
        }

        void RefreshReplacement()
        {
            ClearPreview();
            RefreshNetwork(removed: true);
            roadDrawing.Rebuild(roads);
            zoneDrawing.Rebuild(zoning);
            zoneDrawing.ShowFrontage(zoning,tool);
            linkDrawing.Refresh(tool,roads,zoning);
            map.UpdateWoodland(roads,zoning);
        }

        void UpdateRail(Vector3? world, bool click)
        {
            Vector2Int? point = world.HasValue ? RoadNetwork.Snap(world.Value) : null;
            if (anchor.HasValue && point.HasValue) point = CityRail.Align(anchor.Value, point.Value);
            if (point == hover && !click) return;
            hover = point;
            var rail = zoning.Rail;
            bool station = tool == BuildTool.RailStation;
            valid = point.HasValue && RoadNetwork.IsBuildable(point.Value) && roads.Land.Owns(RoadNetwork.World(point.Value));
            if (valid && station) valid = rail.CanStation(point.Value, roads, zoning.Marked,zoning.Walkways);
            if (valid && anchor.HasValue) valid = rail.CanTrack(anchor.Value, point.Value, roads, zoning.Marked,zoning.Walkways);
            if (click && valid && !station && !anchor.HasValue)
            {
                anchor = point;
            }
            else if (click && valid)
            {
                int cost = station ? CityBudget.UnitPrice(tool) : TrackCost(anchor.Value,point.Value);
                if (budget.Purchase(tool, cost, () => station ? rail.PlaceStation(point.Value,roads,zoning.Marked)
                    : rail.PlaceTrack(anchor.Value,point.Value,roads,zoning.Marked)))
                {
                    anchor = hover = null;
                    zoning.Survey(roads);
                    RefreshNetwork();
                    railDrawing.Rebuild(rail);
                    map.UpdateWoodland(roads,zoning);
                }
            }
            bool funded = station ? budget.Cash >= CityBudget.UnitPrice(tool)
                : !anchor.HasValue || !point.HasValue || budget.Cash >= TrackCost(anchor.Value,point.Value);
            railDrawing.Preview(anchor, hover, valid && funded);
        }

        static int TrackCost(Vector2Int a, Vector2Int b) =>
            CityBudget.QuoteSpan(BuildTool.Track, new Road(a,b).Length);

        void UpdateLink(Vector3? world, bool click)
        {
            Vector3? point = world.HasValue ? zoning.Links.Snap(tool,world.Value,roads,zoning) : null;
            if (linkHover == point && !click) return;
            linkHover = point;
            valid = point.HasValue && (!linkStart.HasValue || zoning.Links.CanPlace(tool,linkStart.Value,point.Value,roads.Land));
            if (click && valid)
            {
                if (!linkStart.HasValue) linkStart = point;
                else if (budget.Purchase(tool, LinkCost(linkStart.Value, point.Value),
                    () => zoning.Links.Place(tool, linkStart.Value, point.Value, roads.Land)))
                {
                    linkStart = null;
                    RefreshNetwork();
                    linkDrawing.Refresh(tool,roads,zoning);
                    zoneDrawing.ShowFrontage(zoning, tool);
                }
            }
            bool affordable = !linkStart.HasValue || !point.HasValue || LinkCost(linkStart.Value, point.Value) <= budget.Cash;
            linkDrawing.Preview(linkStart, point, valid && affordable);
        }

        void UpdateZoning(Vector3? world, bool click)
        {
            inspectionPoint = world;
            BuildingLot lot = world.HasValue ? zoning.At(world.Value) : null;
            if (lot != null && !lot.Accepts(tool)) lot = null;
            bool project = CityProjects.IsProject(tool) || CityHarbor.NewPier(tool);
            if (world.HasValue && (project || (lot == null && (Renewables.Generator(tool) || UtilityReserve.IsStore(tool)))))
            {
                Vector2Int cell = RoadNetwork.Snap(world.Value);
                if (fieldCell != cell)
                {
                    fieldCell = cell;
                    fieldSite = project ? zoning.ProjectSite(tool,cell,roads) : zoning.FieldSite(cell,roads);
                }
                lot = fieldSite;
            }
            if (lot != hoverLot)
            {
                hoverLot = lot;
                zoneDrawing.Hover(lot, tool);
            }
            if (tool == BuildTool.Pollution || tool == BuildTool.Values || tool == BuildTool.Safety || tool == BuildTool.Education || tool == BuildTool.Sanitation) return;
            if (click && LotZoning.CanUpgrade(lot,tool) && budget.Upgrade(lot,tool,zoning)) { RefreshReplacement(); return; }
            bool paint = CityBudget.IsZone(tool);
            bool placed = false;
            if (paint && world.HasValue && Input.GetMouseButton(0) && (click || strokePoint.HasValue))
            {
                Vector3 start = strokePoint ?? world.Value;
                if (click || start != world.Value)
                {
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, world.Value)));
                    for (int i = 1; i <= steps; i++)
                    {
                        var cell = zoning.At(Vector3.Lerp(start, world.Value, (float)i / steps));
                        if (cell != null && !cell.Zoned && TryBuyLot(cell)) placed = true;
                    }
                }
                strokePoint = world;
            }
            else
            {
                strokePoint = null;
                if (click && lot != null && !lot.Zoned) placed = TryBuyLot(lot);
            }
            if (!placed) return;
            if (CityTrade.IsIndustry(tool)) budget.Pollution.Rebuild(zoning.Marked);
            demand.Assess(zoning,residents);
            fieldCell = null;
            hoverLot = null;
            zoneDrawing.Hover(null, tool);
            zoneDrawing.Rebuild(zoning);
            linkDrawing.Refresh(tool, roads, zoning);
            zoneDrawing.ShowFrontage(zoning, tool);
            map.UpdateWoodland(roads, zoning);
        }

        bool TryBuyLot(BuildingLot lot)
        {
            return budget.Purchase(tool, CityBudget.UnitPrice(tool), () => lot.Remote
                ? zoning.MarkField(lot, tool, (float)clock.Elapsed, roads)
                : zoning.Mark(lot, tool, (float)clock.Elapsed, budget.BuildTimeFactor(tool)));
        }

        void ToggleProjects(bool rail)
        {
            bool open = rail ? !hud.RailMenu : !hud.ProjectMenu;
            ClearPreview();
            hud.RoadMenu = hud.UtilityMenu = hud.BudgetOpen = false;
            hud.ProjectMenu = open && !rail;
            hud.RailMenu = open && rail;
        }

        void ToggleRoadMenu()
        {
            if (tool != BuildTool.ReplaceRoad && tool!=BuildTool.Layout) SetTool(BuildTool.Road);
            ClearPreview();
            hud.BudgetOpen = hud.UtilityMenu = false;
            hud.RoadMenu = !hud.RoadMenu;
        }

        void SelectRoad(RoadType type)
        {
            roadType = type;
            hud.RoadMenu = false;
            ClearPreview();
        }

        void BeginRegionalBranch()
        {
            SetTool(BuildTool.Track); ClearPreview(); anchor=RegionalRail.Gate;
            mapCamera.FocusAt(RoadNetwork.World(RegionalRail.Gate));
        }
        void SetTool(BuildTool next)
        {
            hud.ProjectMenu = hud.RailMenu = hud.UtilityMenu = false;
            if (tool == next) return;
            tool = next;
            if (next!=BuildTool.People) { StopFollowingResident(); residents.Select(null); residentDrawing.Mark(null); }
            hud.RoadMenu = false;
            ClearPreview();
            linkDrawing.Refresh(tool,roads,zoning);
            zoneDrawing.ShowFrontage(zoning, tool);
        }

        void ToggleLand()
        {
            ClearPreview();
            hud.LandOpen = !hud.LandOpen;
            hud.RoadMenu = hud.UtilityMenu = hud.ProjectMenu = hud.RailMenu = false;
        }

        void RefreshLand()
        {
            ClearPreview();
            zoning.Survey(roads);
            zoneDrawing.ShowFrontage(zoning,tool);
            map.UpdateSurvey(roads.Land);
        }

        int routeTick=-1;
        void StopFollowingResident()
        {
            if (!hud.FollowingResident) return;
            hud.FollowingResident=false; civic.Clear();
        }
        void TrackResident()
        {
            var person=residents.Selected;
            if (person==null || tool!=BuildTool.People || hud.Planning!=PlanningView.Closed || hud.LandOpen) { StopFollowingResident(); return; }
            mapCamera.FocusAt(person.Location);
            int tick=(int)(clock.Elapsed*4);
            if (tick!=routeTick) { routeTick=tick; civic.ResidentJourney(person); }
        }
        void TogglePeople() => SetTool(tool==BuildTool.People ? BuildTool.Road : BuildTool.People);

        void ToggleSanitation() => SetTool(CitySanitation.IsView(tool) ? BuildTool.Road : BuildTool.Sanitation);

        void TogglePollution() => SetTool(tool == BuildTool.Pollution ? BuildTool.Industrial : BuildTool.Pollution);

        void ToggleSafety() => SetTool(tool == BuildTool.Safety ? BuildTool.Road : BuildTool.Safety);

        void LocateIncident()
        {
            for (int i = 0; i < zoning.Marked.Count; i++)
            {
                nextIncident %= zoning.Marked.Count;
                var lot = zoning.Marked[nextIncident++];
                if (lot.Incident == Incident.None) continue;
                mapCamera.FocusAt(lot.Center);
                return;
            }
        }

        void ClearPreview()
        {
            layoutHandle=null; layoutPreview=null; ResetZoneBrush();
            replacementIndex = -1;
            demolitionHint="Select a building or an empty street";
            replacementIssue = null;
            strokePoint = inspectionPoint = null;
            linkStart = linkHover = null;
            fieldCell = null;
            fieldSite = null;
            linkDrawing.Preview(null,null,false);
            railDrawing.Preview(null,null,false);
            anchor = hover = null;
            hoverLot = null;
            valid = blockedByLot = false;
            roadDrawing.Preview(null, null, false);
            zoneDrawing.Hover(null, tool);
        }

        void Undo()
        {
            ClearPreview();
            budget.Undo(RemoveLast);
        }

        void RemoveLast(BuildTool last)
        {
            if (last==BuildTool.FloodDefence)
            {
                budget.Flood.Undo(); budget.Assess(zoning.Marked);
                civic.Defences(budget.Flood); return;
            }
            if (last==BuildTool.StreetEdit) { roads.UndoReplacement(zoning); RefreshReplacement(); return; }
            if (last==BuildTool.ZoneBatch || last==BuildTool.Redevelop)
            {
                if (last==BuildTool.ZoneBatch) zoning.UndoBatch(roads); else zoning.UndoUpgrade();
                RefreshReplacement(); return;
            }
            if (last==BuildTool.Layout) { roads.UndoLayout(); zoning.Survey(roads); RefreshReplacement(); return; }
            if (last==BuildTool.Walkway) { zoning.Walkways.Undo(); zoning.Survey(roads); RefreshReplacement(); return; }
            if (last==BuildTool.Bulldoze || last==BuildTool.RemoveStreet)
            {
                if (last==BuildTool.Bulldoze) zoning.RestoreDemolition(roads); else roads.RestoreDemolition(zoning);
                RefreshReplacement(); return;
            }
            if (last == BuildTool.ReplaceRoad)
            {
                roads.UndoReplacement(zoning);
                RefreshReplacement();
                return;
            }
            if (last == BuildTool.Land)
            {
                roads.Land.UndoLast();
                budget.Districts.Trim(roads.Land);
                ApplyDistricts();
                RefreshLand();
                return;
            }
            if (CityRail.IsTool(last))
            {
                zoning.Rail.Undo(last);
                zoning.Survey(roads);
                RefreshNetwork();
                railDrawing.Rebuild(zoning.Rail);
            }
            else if (UtilityLinks.IsLink(last))
            {
                zoning.Links.Undo(last);
                RefreshNetwork();
            }
            else if (last != BuildTool.Road)
            {
                zoning.UndoLastLot(roads);
                RefreshNetwork();
                zoneDrawing.Rebuild(zoning);
            }
            else
            {
                roads.Undo();
                zoning.Survey(roads);
                RefreshNetwork(removed: true);
                roadDrawing.Rebuild(roads);
            }
            linkDrawing.Refresh(tool,roads,zoning);
            zoneDrawing.ShowFrontage(zoning, tool);
            map.UpdateWoodland(roads, zoning);
        }

        int RoadCost(Vector2Int start, Vector2Int end) =>
            CityBudget.QuoteSpan(BuildTool.Road, new Road(start, end).Length, roadType);

        int LinkCost(Vector3 start, Vector3 end) => CityBudget.QuoteSpan(tool, Vector3.Distance(start, end));

        string PriceLabel()
        {
            if (CityBudget.IsZone(tool) && hud.BrushMode!=ZoneBrush.Paint) return batchSites.Count==0?"":CityBudget.Money(batchSites.Count*CityBudget.UnitPrice(tool));
            if (LotZoning.CanUpgrade(hoverLot,tool)) return CityBudget.Money(CityBudget.UpgradeCost(hoverLot,tool));
            if (tool==BuildTool.Layout) return layoutPreview==null ? "" : CityBudget.Money(layoutPreview.Cost);
            if (tool==BuildTool.Walkway) return linkStart.HasValue && linkHover.HasValue ? CityBudget.Money(LinkCost(linkStart.Value,linkHover.Value)) : "$8 / metre";
            if (tool==BuildTool.Bulldoze) return "No charge";
            if (tool == BuildTool.ReplaceRoad)
            {
                if (replacementIndex < 0 || replacementIssue != null) return "";
                int cost = CityBudget.ReplacementCost(roads.Segments[replacementIndex],roadType);
                return cost <= budget.Cash ? $"Replace for {CityBudget.Money(cost)}" : $"Short {CityBudget.Money(cost-budget.Cash)}";
            }
            if (tool == BuildTool.Pollution || tool == BuildTool.People || tool == BuildTool.Safety || tool == BuildTool.Education || tool == BuildTool.Sanitation) return "";
            if (tool == BuildTool.Values)
                return hoverLot?.Value.Base > 0 ? $"Assessed {CityBudget.Money(hoverLot.Value.Assessed)}" : "";
            int price;
            if (tool == BuildTool.Road && anchor.HasValue && hover.HasValue && valid && anchor != hover)
                price = RoadCost(anchor.Value, hover.Value);
            else if (UtilityLinks.IsLink(tool) && linkStart.HasValue && linkHover.HasValue && valid && linkStart != linkHover)
                price = LinkCost(linkStart.Value, linkHover.Value);
            else if (tool == BuildTool.Track && anchor.HasValue && hover.HasValue && valid && anchor != hover)
                price = TrackCost(anchor.Value,hover.Value);
            else if (tool == BuildTool.Track || tool == BuildTool.Road || UtilityLinks.IsLink(tool))
                return $"{CityBudget.Money(CityBudget.UnitPrice(tool, roadType))} / metre";
            else price = CityBudget.UnitPrice(tool);
            return budget.Cash < price ? $"{CityBudget.Money(price)}   ·   Short {CityBudget.Money(price - budget.Cash)}"
                : CityBudget.IsZone(tool)
                    ? $"{CityBudget.Money(price)} / lot" : $"Build for {CityBudget.Money(price)}";
        }

        string Prompt()
        {
            if (CityBudget.IsZone(tool) && hud.BrushMode!=ZoneBrush.Paint) return ZoneBrushPrompt();
            if (LotZoning.CanUpgrade(hoverLot,tool)) return "Click to redevelop this property at higher density";
            if (tool==BuildTool.Layout) return LayoutPrompt();
            if (tool==BuildTool.Walkway) return pathHint;
            if (tool==BuildTool.Bulldoze) return demolitionHint;
            if (tool == BuildTool.ReplaceRoad)
            {
                if (replacementIndex < 0) return $"Replace with {RoadProfile.For(roadType).Name.ToLowerInvariant()} · Point at a city road";
                if (replacementIssue != null) return replacementIssue;
                return $"{roads.Segments[replacementIndex].Profile.Name} → {RoadProfile.For(roadType).Name}";
            }
            if (tool == BuildTool.Pollution)
            {
                if (!inspectionPoint.HasValue || !RoadNetwork.IsBuildable(RoadNetwork.Snap(inspectionPoint.Value)))
                    return "Hover over city land or a building to measure pollution";
                Vector3 point = hoverLot?.Center ?? inspectionPoint.Value;
                int score = budget.Pollution.At(point);
                return $"{CityPollution.Level(score)} · {score}/100 now · {budget.Pollution.At(point, true)}/100 at full production";
            }
            if (UrbanDensity.IsHome(tool) && hoverLot != null && !hoverLot.Zoned)
            {
                int forecast = budget.Pollution.At(hoverLot.Center, true);
                return $"{(tool==BuildTool.Apartments ? "4 apartments" : "Zone home")} · {CityPollution.Level(forecast)} pollution at full production ({forecast}/100)";
            }
            if (Recreation.Park(tool) && hoverLot?.Zoned!=true) return $"{Recreation.Name(tool)} · recreation, local property value and events";
            if (tool==BuildTool.Reclamation) return "Water reclamation · 180 treatment capacity · removes 91.5% of standard outfall pollution";
            if (tool==BuildTool.Water && hoverLot?.Use==BuildTool.Water) return $"Intake · {WaterQuality.Level(hoverLot.WaterPollution)} · {100-hoverLot.WaterPollution}% water quality";
            if (UtilityReserve.IsStore(tool))
                return hoverLot?.Use==tool ? $"{UtilityReserve.Name(tool)} · {hoverLot.Reserve}/{UtilityReserve.Capacity(tool)} · {UtilityReserve.Status(hoverLot)}" :
                    $"{UtilityReserve.Name(tool)} · stores {UtilityReserve.Capacity(tool)} units · connect to {(tool==BuildTool.Battery?"power":"pipes")}";
            if (tool==BuildTool.Warehouse) return hoverLot?.Use==tool ? Warehousing.Describe(hoverLot) : "Place a warehouse by a street. A station within 18 m also connects it to freight rail.";
            if (CityTrade.IsSource(tool) && hoverLot!=null)
                return budget.Trade.Resources.Describe(hoverLot.Center,CityTrade.Output(tool))+$" · {zoneDrawing.HomesInRange} homes in pollution range";
            if (CityTrade.IsIndustry(tool) && hoverLot != null && !hoverLot.Zoned)
                return $"{CityTrade.SiteName(tool)} · {CityPollution.Profile(tool).Radius} m calm-weather reach · Homes in range  {zoneDrawing.HomesInRange}";
            if (tool != BuildTool.Road && inspectionPoint.HasValue && !roads.Land.Owns(inspectionPoint.Value) &&
                RoadNetwork.IsBuildable(RoadNetwork.Snap(inspectionPoint.Value)))
                return "Outside city land · U opens the parcel map";
            if (tool==BuildTool.WindTurbine && inspectionPoint.HasValue)
                return $"Wind turbine · {budget.Funding.Capacity(Department.Electricity,zoning.Utilities.WindAt(hoverLot?.Center ?? fieldSite?.Center ?? inspectionPoint.Value))} power units at this site · connect with streets or a line";
            if (tool==BuildTool.WindTurbine) return "Point at a site to preview its wind output";
            if (tool==BuildTool.SolarArray) return $"Solar array · {budget.Funding.Capacity(Department.Electricity,zoning.Utilities.SolarNow)}/{budget.Funding.Capacity(Department.Electricity,(Renewables.SolarPeak*zoning.Utilities.Weather.Solar+50)/100)} units now · no generation after sunset";
            if (hoverLot?.Completed==true && CityTourism.Attraction(hoverLot.Use))
                return hoverLot.VisitorAccess ? $"{CityTourism.Name(hoverLot.Use)} · {hoverLot.Visitors} visitors · {CityBudget.Money(CityTourism.Admission(hoverLot.Use))} admission" : $"{CityTourism.Name(hoverLot.Use)} · Connect a nearby street to the interstate for visitors";
            if (tool == BuildTool.People) return "Click a resident, a household car, or a home";
            if (tool == BuildTool.Track) return !anchor.HasValue ? "Track · Click to start a straight run" :
                valid ? "Click to lay track · Esc cancels" : "Choose a clear run along either grid axis";
            if (tool == BuildTool.RailStation) return "Station · Place on track within 18 m of a street for freight and visitors";
            if (CityHarbor.NewPier(tool)) return CityHarbor.Name(tool)+" · Click the eastern shoreline near a street";
            if (CityProjects.IsProject(tool))
                return CityProjects.For(tool).Name + (tool == BuildTool.Dock ? " · Click the eastern shoreline" : " · Click clear ground inside the grid");
            if (CitySanitation.IsView(tool)) return tool == BuildTool.Sanitation || hoverLot?.Zoned == true
                ? CitySanitation.Describe(hoverLot,budget.Funding.Capacity(Department.Sanitation,CitySanitation.BurnRate)) : "Click a highlighted curbside lot on the collection network";
            if (tool == BuildTool.Education) return education.Describe(hoverLot);
            if (CityEducation.IsSchool(tool)) return hoverLot?.Zoned == true ? education.Describe(hoverLot)
                : $"{CityEducation.Name(tool)} · {education.FundedSeats(tool)} seats · {CityEducation.Reach(tool)} m reach";
            if (tool == BuildTool.Safety) return hoverLot?.Zoned == true ? safety.Describe(hoverLot) : "Hover over a marked lot to inspect its incident or service.";
            if (CitySafety.IsStation(tool)) return hoverLot?.Zoned == true ? safety.Describe(hoverLot)
                : $"{CitySafety.Name(tool)} · one crew · {safety.Radius:0} m on connected streets";
            if (tool == BuildTool.Values)
            {
                if (hoverLot?.Value.Base > 0)
                {
                    var value = hoverLot.Value;
                    return $"{CityBudget.Money(value.Base)} · Park +{value.ParkBonus}% · School +{value.SchoolBonus}% · Pollution −{value.IndustryPenalty}% · Noise −{value.NoisePenalty}% · Services −{value.ServicePenalty}% · Trash −{value.TrashPenalty}% · Level +{value.DevelopmentBonus}%";
                }
                return "Hover over a completed home, shop, or factory to see its assessment";
            }
            if (tool == BuildTool.Park) return "Click an empty lot to plant a pocket park   ·   24 m reach";
            if (UtilityLinks.IsLink(tool))
            {
                if (!linkStart.HasValue) return "Click a facility socket, street, existing span, or grid point to start";
                if (linkHover.HasValue && !valid) return "Choose a different endpoint without overlapping an existing span";
                return "Click to finish the connection · Esc cancels";
            }
            if (tool != BuildTool.Road)
            {
                if (roads.Segments.Count == 0) return "Build a road first to open roadside lots";
                if (hoverLot?.Completed == true && Offices.IsOffice(hoverLot.Use))
                    return $"{Offices.Name(hoverLot.Use)} · {hoverLot.Employees}/{Offices.Seats(hoverLot.Use)} jobs filled · {Offices.Requirement(hoverLot.Use)}";
                if (hoverLot?.Completed == true && (CityTrade.IsIndustry(hoverLot.Use) || UrbanDensity.IsRetail(hoverLot.Use)))
                {
                    string name = UrbanDensity.IsRetail(hoverLot.Use) ? (hoverLot.Use==BuildTool.ShoppingCenter ? "Shopping center" : "Shop") : CityTrade.SiteName(hoverLot.Use);
                    if (hoverLot.Supply != Supply.All) return $"{name} · {CityServices.Status(hoverLot)}";
                    if (hoverLot.FreightIdle) return $"{name} · Idle last month · See Budget / Trade";
                    return $"{name} · {(hoverLot.InterstateFreight ? "Interstate freight access" : "Local roads only")}";
                }
                if (hoverLot?.Completed == true) return $"{hoverLot.Use} · {CityServices.Status(hoverLot)}";
                if (hoverLot?.Zoned == true) return $"{hoverLot.Use} building under construction";
                if (tool == BuildTool.Power) return $"Place a plant on a roadside lot or clear ground · {budget.Funding.Capacity(Department.Electricity,CityServices.PlantCapacity)} power units";
                if (tool == BuildTool.Water) return "Water works · Choose a highlighted waterfront road lot";
                if (tool == BuildTool.Sewage) return "Treatment works · Choose a highlighted waterfront road lot";
                if (CityTrade.IsSource(tool)) return $"Zone a {CityTrade.SiteName(tool).ToLowerInvariant()} · Produces {CityTrade.CargoNames[(int)CityTrade.Output(tool)].ToLowerInvariant()}";
                if (Offices.IsOffice(tool)) return $"Zone {Offices.Name(tool).ToLowerInvariant()} · {Offices.Seats(tool)} jobs · {Offices.Requirement(tool)}";
                if (zoning.Available.Count == 0) return "Extend a road to open more lots";
                return tool switch { BuildTool.Apartments => "Zone four apartments on one lot", BuildTool.ShoppingCenter => "Zone a shopping center with three retail jobs", BuildTool.Commercial => "Click or drag across cells to zone shops", BuildTool.Industrial => "Click or drag across cells to zone factories", _ => "Click or drag across cells to zone homes" };
            }
            if (hover.HasValue && !RoadNetwork.IsBuildable(hover.Value)) return "Choose a point inside the survey grid";
            if (hover.HasValue && !roads.Land.Owns(RoadNetwork.World(hover.Value))) return "Unowned parcel · Press U to view land for sale";
            var profile = RoadProfile.For(roadType);
            if (!anchor.HasValue) return profile.OneWay ? "One-way street   ·   Click the start, then the direction of travel" :
                $"{profile.Name}   ·   Click a grid point to start   ·   {(profile.Frontage ? "Roadside zoning" : "Through traffic only")}";
            if (blockedByLot) return "This route conflicts with a lot, access path, or railway";
            if (!hover.HasValue || hover == anchor) return "Click a second point to build";
            if (!valid) return "Keep the road on owned, dry land and clear of pavement";
            return $"{profile.Name}   ·   {new Road(anchor.Value, hover.Value).Length:0} m";
        }

        void OnGUI()
        {
            if (roadDrawing == null || capturingPhoto) return;
            if (homeScreen) { HandlePlan(hud.HomeMenu()); return; }
            if (touring) { DrawTour(); DrawToast(); return; }
            if (photoMode) { DrawToast(); return; }
            if (hud.Planning!=PlanningView.Closed)
            {
                if (hud.Planning==PlanningView.Ruler)
                {
                    var e=Event.current;
                    var pixel=new Vector3(e.mousePosition.x,Screen.height-e.mousePosition.y,0);
                    bool inside=pixel.x>=0 && pixel.y>=0 && pixel.x<Screen.width && pixel.y<Screen.height;
                    Vector3? point=inside && !hud.PlanCovers(pixel)?mapCamera.GroundAt(pixel):null;
                    if (e.type==EventType.Repaint || e.type==EventType.MouseDown)
                        SurveyDistance(point,e.type==EventType.MouseDown && e.button==0);
                }
                HandlePlan(hud.DrawPlanning(budget.Districts,buses,statistics,trafficSurvey,budget,residents,clock,draftStops.Count));
                DrawToast();
                return;
            }
            var action = hud.Draw(tool, roadType, Prompt(), PriceLabel(), budget, clock, roads, zoning, safety, education, sanitation, residents, demand);
            DrawToast();
            switch (action)
            {
                case RoadHud.Action.Diary: HandlePlan(PlanningAction.Diary); break;
                case RoadHud.Action.Tour: BeginTour(); break;
                case RoadHud.Action.Find: ChangePlan(PlanningView.Find); break;
                case RoadHud.Action.Ledger: HandlePlan(PlanningAction.Ledger); break;
                case RoadHud.Action.Trial: ChangePlan(PlanningView.Trial); break;
                case RoadHud.Action.PlanningDesk: ChangePlan(PlanningView.Council); break;
                case RoadHud.Action.Land: ToggleLand(); break;
                case RoadHud.Action.BuyLand:
                    if (roads.Land.Buy(hud.SelectedParcel,budget)) RefreshLand();
                    break;
                case RoadHud.Action.ViewLand:
                    ToggleLand();
                    mapCamera.FocusAt(roads.Land[hud.SelectedParcel].Area.Center);
                    break;
                case RoadHud.Action.DemandBuild: ClearPreview(); SetTool(hud.DemandTool); break;
                case RoadHud.Action.People: TogglePeople(); break;
                case RoadHud.Action.NextResident:
                    residents.NextResident(); residentDrawing.Mark(residents.Selected); routeTick=-1;
                    if (residents.Selected!=null) mapCamera.FocusAt(residents.Selected.Location);
                    break;
                case RoadHud.Action.FindWork:
                    StopFollowingResident();
                    if (residents.Selected?.Work!=null) mapCamera.FocusAt(residents.Selected.Work.Center);
                    break;
                case RoadHud.Action.FollowResident:
                    if (hud.FollowingResident) StopFollowingResident();
                    else if (residents.Selected!=null) { hud.FollowingResident=true; routeTick=-1; TrackResident(); }
                    break;
                case RoadHud.Action.FindHome:
                    StopFollowingResident();
                    if (residents.Selected!=null) mapCamera.FocusAt(residents.Selected.Home.Center);
                    break;
                case RoadHud.Action.FindPerson:
                    if (residents.Selected!=null) mapCamera.FocusAt(residents.Selected.Location);
                    break;
                case RoadHud.Action.Sanitation: ToggleSanitation(); break;
                case RoadHud.Action.Landfill: SetTool(BuildTool.Landfill); break;
                case RoadHud.Action.Incinerator: SetTool(BuildTool.Incinerator); break;
                case RoadHud.Action.Coast: mapCamera.FocusAt(new Vector3(Waterfront.BankX(32) - 8,0,32)); break;
                case RoadHud.Action.Projects: ToggleProjects(false); break;
                case RoadHud.Action.Rail: ToggleProjects(true); break;
                case RoadHud.Action.ProjectTool: SetTool(hud.ChosenProject); break;
                case RoadHud.Action.Utilities:
                    hud.RailMenu = hud.ProjectMenu = false;
                    ClearPreview();
                    hud.RoadMenu = hud.BudgetOpen = false;
                    hud.UtilityMenu = !hud.UtilityMenu;
                    break;
                case RoadHud.Action.Road: ToggleRoadMenu(); break;
                case RoadHud.Action.Walkway: hud.RoadMenu=false; SetTool(BuildTool.Walkway); break;
                case RoadHud.Action.Bulldoze: hud.RoadMenu=false; SetTool(BuildTool.Bulldoze); break;
                case RoadHud.Action.ZoneBrush: ClearPreview(); break;
                case RoadHud.Action.Reclamation: SetTool(BuildTool.Reclamation); break;
                case RoadHud.Action.Battery: SetTool(BuildTool.Battery); break;
                case RoadHud.Action.WaterTower: SetTool(BuildTool.WaterTower); break;
                case RoadHud.Action.Reserves: ChangePlan(PlanningView.Reserves); break;
                case RoadHud.Action.Leisure: SetTool(hud.LeisureTool); break;
                case RoadHud.Action.Crossings: ChangePlan(PlanningView.Crossings); FocusCrossing(); break;
                case RoadHud.Action.StationOperations: ChangePlan(PlanningView.StationOperations); break;
                case RoadHud.Action.RegionalTrack: BeginRegionalBranch(); break;
                case RoadHud.Action.RailDesk: ChangePlan(PlanningView.RailDesk); break;
                case RoadHud.Action.Calendar: ChangePlan(PlanningView.Calendar); break;
                case RoadHud.Action.StreetDirectory: hud.RoadMenu=false; ChangePlan(PlanningView.Street); break;
                case RoadHud.Action.Layout:
                    hud.RoadMenu=false; SetTool(BuildTool.Layout); ClearPreview(); break;
                case RoadHud.Action.ScaleLayout: ClearLayoutHover(); break;
                case RoadHud.Action.NewRoad: SetTool(BuildTool.Road); hud.RoadMenu = true; break;
                case RoadHud.Action.ReplaceRoad: SetTool(BuildTool.ReplaceRoad); hud.RoadMenu = true; break;
                case RoadHud.Action.ChooseRoad: SelectRoad(hud.ChosenRoad); break;
                case RoadHud.Action.Apartments: SetTool(BuildTool.Apartments); break;
                case RoadHud.Action.ShoppingCenter: SetTool(BuildTool.ShoppingCenter); break;
                case RoadHud.Action.Residential: SetTool(BuildTool.Residential); break;
                case RoadHud.Action.Office: SetTool(BuildTool.Office); break;
                case RoadHud.Action.OfficeTower: SetTool(BuildTool.OfficeTower); break;
                case RoadHud.Action.Commercial: SetTool(BuildTool.Commercial); break;
                case RoadHud.Action.Pollution: TogglePollution(); break;
                case RoadHud.Action.Source: SetTool(hud.ChosenIndustry); break;
                case RoadHud.Action.Industrial: SetTool(BuildTool.Industrial); break;
                case RoadHud.Action.Wind: SetTool(BuildTool.WindTurbine); break;
                case RoadHud.Action.Solar: SetTool(BuildTool.SolarArray); break;
                case RoadHud.Action.Power: SetTool(BuildTool.Power); break;
                case RoadHud.Action.Water: SetTool(BuildTool.Water); break;
                case RoadHud.Action.Sewage: SetTool(BuildTool.Sewage); break;
                case RoadHud.Action.Line: SetTool(BuildTool.Line); break;
                case RoadHud.Action.Trench: SetTool(BuildTool.Trench); break;
                case RoadHud.Action.Undo: Undo(); break;
                case RoadHud.Action.Park: SetTool(BuildTool.Park); break;
                case RoadHud.Action.Values: SetTool(BuildTool.Values); break;
                case RoadHud.Action.Safety: ToggleSafety(); break;
                case RoadHud.Action.Locate: LocateIncident(); break;
                case RoadHud.Action.Firehouse: SetTool(BuildTool.Firehouse); break;
                case RoadHud.Action.Police: SetTool(BuildTool.Police); break;
                case RoadHud.Action.Clinic: SetTool(BuildTool.Clinic); break;
                case RoadHud.Action.Cemetery: SetTool(BuildTool.Cemetery); break;
                case RoadHud.Action.Education: SetTool(BuildTool.Education); break;
                case RoadHud.Action.School: SetTool(hud.ChosenSchool); break;
            }
        }

        void OnDestroy() { horizon?.Dispose(); Shader.SetGlobalFloat("_FoundryTour",0); MapMesh.ResetSun(); Shader.SetGlobalFloat(NightTint,0); harborDrawing?.Dispose(); civic?.Dispose(); sky?.Dispose(); fleetDrawing?.Dispose(); hud.Dispose(); residentDrawing?.Dispose(); railDrawing?.Dispose(); linkDrawing?.Dispose(); traffic?.Dispose(); interstate?.Dispose(); map?.Dispose(); roadDrawing?.Dispose(); zoneDrawing?.Dispose(); }
    }
}
