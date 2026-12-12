using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    public sealed partial class RoadSandbox
    {
        static readonly int NightTint=Shader.PropertyToID("_FoundryNight");
        CityStatistics statistics=>world.Statistics;
        readonly TrafficSurvey trafficSurvey=new();
        readonly List<Vector3> draftStops=new();
        CityBuses buses;
        CivicDrawing civic;
        FleetDrawing fleetDrawing;
        WeatherDrawing sky;
        Vector3? strokeLast;
        bool brushDown, strokeChanged;
        float surveyTimer;
        int fleetOverlayTick=-1,resourceRevision=-1,waterMapRevision=-1;
        int rotorTick,qualityRevision=-1,fundingRevision,coverageTick=-1,coverageRevision=-1;

        string pathHint="Click a street or a point on owned land to start a walking path";
        void UpdateWalkway(Vector3? world,bool click)
        {
            Vector3? point=world.HasValue ? zoning.Walkways.Snap(world.Value,roads) : null;
            if (point==linkHover && !click) return;
            linkHover=point;
            string issue=linkStart.HasValue && point.HasValue ? zoning.Walkways.Issue(linkStart.Value,point.Value,roads,zoning) : null;
            bool allowed=point.HasValue && roads.Land.Owns(point.Value) && issue==null;
            pathHint=!linkStart.HasValue ? "Click to start a pedestrian path" : issue??"Click to finish the path. Streets provide pedestrian access.";
            if (click && allowed)
            {
                if (!linkStart.HasValue) { linkStart=point; pathHint="Click a second point to finish"; }
                else if (budget.Purchase(tool,LinkCost(linkStart.Value,point.Value),()=>zoning.Walkways.Place(linkStart.Value,point.Value,roads,zoning)))
                { zoning.Survey(roads); RefreshReplacement(); return; }
            }
            linkDrawing.Preview(linkStart,point,allowed && (!linkStart.HasValue || budget.Cash>=LinkCost(linkStart.Value,point.Value)));
        }

        HarborDrawing harborDrawing;
        void StartPlanning()
        {
            budget.Quality.Bind(roads,trafficSurvey);
            civic=new CivicDrawing(transform,mapMaterial);
            civic.Defences(budget.Flood);
            fleetDrawing=new FleetDrawing(transform,mapMaterial);
            hud.Operations=world; hud.DraftRoute=draftStops; hud.Navigation=mapCamera;
            sky=new WeatherDrawing(transform,mapMaterial); SetWeather();
            buses=world.Buses;
            buses.Attach(traffic.Streets);
            traffic.Streets.Rebuild(roads,zoning);
            residents.Buses=buses;
            traffic.Events=budget.Events;
            traffic.Services=world.Fleet;
            safety.Fleet=sanitation.Fleet=world.Fleet;
            traffic.Buses=buses; traffic.Harbor=world.Harbor;
            harborDrawing=new HarborDrawing(transform,mapMaterial);
            traffic.Signals=world.Signals;
            traffic.Aviation=world.Aviation;
            traffic.Tourism=budget.Tourism;
            world.Signals.Time=clock.Elapsed;
            RefreshPlanningNetwork();
            safety.Refresh(zoning.Marked);
            fleetDrawing.Pose(world.Fleet,(float)clock.Elapsed); world.Charter.Observe(world);
        }

        void RefreshPlanningNetwork()
        {
            budget.CheckEventVenue(zoning.Marked);
            world.Aviation.Bind(zoning,traffic.Streets); civic.Aircraft(world.Aviation);
            world.Harbor.Bind(zoning,traffic.Streets); harborDrawing.Draw(world.Harbor);
            world.Fleet.Bind(traffic.Streets,zoning.Marked);
            world.RailCargo.Bind(zoning.Rail,zoning.Marked);
            world.RailPeople.Bind(zoning.Rail,traffic.Streets.Feet);
            buses.Rebuild(roads,traffic.Streets);
            civic.RebuildStops(buses,roads);
            world.Signals.Rebuild(traffic.Streets);
            civic.Crosswalks(world.Signals);
            civic.Signals(world.Signals);
            civic.Paths(zoning.Walkways,traffic.Streets.Feet);
            civic.StreetLights(roads);
            civic.Turbines(zoning.Marked,(float)clock.Elapsed);
            SampleStreets();
            if (hud.Planning==PlanningView.Stops) civic.Lines(buses,draftStops);
            if (hud.Planning==PlanningView.LineMap) civic.Lines(buses,draftStops,buses.Lines[hud.LineIndex]);
        }

        void SampleStreets()
        {
            traffic.Sample(trafficSurvey,roads,residents);
            if (hud.Planning==PlanningView.Traffic) civic.Traffic(roads,trafficSurvey,world.Signals);
        }

        void SetWeather()
        {
            var forecast=CoastalWeather.At(budget.Month);
            budget.Pollution.Weather=zoning.Utilities.Weather=budget.Trade.Resources.Weather=forecast;
            traffic.WeatherSpeed=forecast.Traffic;
        }

        void UpdatePlanning(float delta,int priorMonth)
        {
            int solar=Renewables.Solar(clock.Hour);
            bool weatherChanged=budget.Month!=priorMonth;
            if (weatherChanged)
            {
                SetWeather();
                if (hud.Planning==PlanningView.FloodMap) DrawFloodRisk();
                budget.Flood.Estimate(zoning.Marked,FloodProtection.Reach(budget.Month),out int hit,out _);
                if (hit>0) Tell($"Coastal flood   ·   {hit} properties exposed   ·   Calendar has flood protection");
                else if (budget.Flood.LastBill>0) Tell("Flood cleanup cost "+CityBudget.Money(budget.Flood.LastBill));
                else if (budget.Flood.Estimate(zoning.Marked,FloodProtection.Reach(budget.Month+1),out int due,out _)>0)
                    Tell($"Flood warning for {due} properties next month. Open Calendar.");
            }
            if (weatherChanged || solar!=zoning.Utilities.SolarOutput)
            {
                zoning.Utilities.SolarOutput=solar;
                if (weatherChanged || zoning.Count(BuildTool.SolarArray)>0) ApplyDistricts();
                if (weatherChanged && (tool==BuildTool.Pollution || CityTrade.IsIndustry(tool))) zoneDrawing.ShowFrontage(zoning,tool);
            }
            int tick=(int)(clock.Elapsed*12);
            if (tick!=rotorTick || weatherChanged) { rotorTick=tick; civic.Spin((float)clock.Elapsed); }
            civic.Festival(budget.Events); civic.Shore(zoning.Utilities.Quality);
            sky.Draw(zoning.Utilities.Weather,(float)clock.Elapsed,mapCamera.Focus,mapCamera.Zoom,hud.ShowWeather && !touring);
            Shader.SetGlobalFloat(NightTint,ViewDarkness);
            float sun=(float)(clock.Hour-12)*.13f;
            float season=(budget.Month-1)%12;
            Shader.SetGlobalVector("_FoundryLight",new Vector4(Mathf.Clamp(sun,-1,1),.42f+.2f*Mathf.Abs(sun),
                season>=6 && season<9 ? 1:0,season>=9 ? 1:0));
            Shader.SetGlobalFloat("_FoundryTime",(float)(clock.Elapsed%20000));
            civic.Night(ViewDarkness>.3f);
            if (delta>0) { civic.Pose(); fleetDrawing.Pose(world.Fleet,(float)clock.Elapsed); }
            if (hud.Planning==PlanningView.FollowCrew)
            {
                var unit=hud.TrackedCrew();
                if (unit!=null && hud.CameraFollow) mapCamera.FocusAt(unit.Position);
                if (tick!=fleetOverlayTick) { fleetOverlayTick=tick; civic.CrewRoute(unit); }
            }
            surveyTimer+=delta;
            if (surveyTimer>=1 || budget.Month!=priorMonth)
            {
                surveyTimer%=1;
                world.Charter.Observe(world); SampleStreets();
                if (world.Signals.Operating>0) civic.Signals(world.Signals);
            }
            if (budget.Month!=priorMonth)
            {
                zoneDrawing.Rebuild(zoning);
            }
        }

        void ApplyDistricts()
        {
            budget.Districts.Assign(zoning.Marked);
            zoning.Utilities.RefreshCapacity();
            traffic.Streets.UpdateServedAddresses();
            budget.CheckEventVenue(zoning.Marked);
            world.Fleet.Bind(traffic.Streets,zoning.Marked,false);
            world.RailCargo.Bind(zoning.Rail,zoning.Marked);
            safety.Refresh(zoning.Marked);
            sanitation.Refresh(zoning.Marked);
            education.Enroll(zoning.Marked);
            residents.AssignJobs();
            budget.Assess(zoning.Marked);
            demand.Assess(zoning,residents);
            zoneDrawing.Rebuild(zoning);
        }

        void FinishBrush()
        {
            budget.Districts.EndStroke();
            brushDown=false;
            strokeLast=null;
            if (!strokeChanged) return;
            strokeChanged=false;
            ApplyDistricts();
        }

        void FocusCrossing()
        {
            var gates=zoning.Rail.Crossings.Gates;
            if (gates.Count==0) return;
            hud.CrossingIndex%=gates.Count;
            mapCamera.Restore(gates[hud.CrossingIndex].center,Mathf.Min(mapCamera.Zoom,20),mapCamera.Yaw,mapCamera.Pitch);
        }

        void ChangePlan(PlanningView view)
        {
            if (hud.Planning==PlanningView.Paint) FinishBrush();
            if (hud.Planning==PlanningView.Stops && view!=PlanningView.Stops) draftStops.Clear();
            for (int i=0;i<buses.Lines.Count;i++) if (string.IsNullOrWhiteSpace(buses.Lines[i].Name)) buses.Lines[i].Name=buses.Lines[i].Mode+" "+(i+1);
            foreach (var d in budget.Districts.All)
                if (string.IsNullOrWhiteSpace(d.Name)) d.Name="Unnamed district";
            if (hud.Planning==PlanningView.Closed)
            {
                if (view!=PlanningView.Closed && world.Views.pauseAtCityHall && !clock.Paused) clock.TogglePause();
                if (hud.DemandOpen) hud.ToggleDemand(demand);
                hud.LandOpen=false;
                hud.RoadMenu=hud.BudgetOpen=false;
                SetTool(BuildTool.Road);
                ClearPreview();
            }
            civic.Clear(); hud.SetPlanning(view);
            if (view==PlanningView.Find) hud.StartFinder();
            if (view==PlanningView.Trial && !clock.Paused) clock.TogglePause();
            if (hud.QualityMap) DrawQualityMap();
            if (view==PlanningView.Street) hud.SelectStreet(hud.StreetIndex);
            if (view==PlanningView.Ruler) { drawnRulerStart=drawnRulerEnd=null; civic.Measure(rulerStart,rulerEnd); }
            if (view==PlanningView.Plume) UpdatePlume();
            if (view==PlanningView.Coverage) UpdateCoverage();
            if (view==PlanningView.PropertyMap) DrawQualityMap();
            if (view==PlanningView.WaterMap) { civic.WaterMap(zoning.Utilities.Quality,zoning.Marked); waterMapRevision=-1; }
            if (view==PlanningView.RailMap) civic.RailMap(zoning.Rail,traffic.Streets.Feet);
            if (view==PlanningView.Resources) civic.Resources(budget.Trade.Resources,hud.Resource);
            if (view==PlanningView.Files) hud.RefreshFiles();
            if (view==PlanningView.Settings) hud.RefreshAutos();
            if (view==PlanningView.FollowCrew) { civic.CrewRoute(hud.TrackedCrew()); fleetOverlayTick=-1; }
            if (view==PlanningView.Paint) civic.Districts(budget.Districts);
            if (view==PlanningView.Stops) civic.Lines(buses,draftStops);
            if (view==PlanningView.LineMap) civic.Lines(buses,draftStops,buses.Lines[hud.LineIndex]);
            if (view==PlanningView.Atlas) hud.OpenAtlas();
            if (view==PlanningView.WalkMap) WalkSurvey();
            if (view==PlanningView.FloodMap)
            {
                hud.SimulateStorm=true;
                mapCamera.FocusAt(new Vector3(67,0,mapCamera.Focus.z));
                DrawFloodRisk();
            }
            if (view==PlanningView.BikeMap) { hud.RemoveLanes=false; civic.CycleMap(roads,zoning.Walkways); }
            if (view==PlanningView.Traffic) SampleStreets();
            if (view==PlanningView.Closed) zoneDrawing.ShowFrontage(zoning,tool);
        }

        void HandlePlan(PlanningAction action)
        {
            if (hud.Trial.Active && action is PlanningAction.Save or PlanningAction.Load or PlanningAction.ResumeAuto
                or PlanningAction.TitleMenu or PlanningAction.NewCity or PlanningAction.Meridian or PlanningAction.ExampleTown or PlanningAction.CrossingTown or PlanningAction.HarborTown or PlanningAction.FreightTown)
            { ChangePlan(PlanningView.Trial); return; }
            var districts=budget.Districts;
            switch (action)
            {
                case PlanningAction.Tour: BeginTour(); break;
                case PlanningAction.Diary:
                    hud.DiaryFor(residents.Selected??hud.Reader);
                    ChangePlan(PlanningView.Diary); break;
                case PlanningAction.Join:
                    if (hud.Reader!=null) { BeginTour(); SetView(Perspective.Person); }
                    break;
                case PlanningAction.ShowReader:
                    if (hud.Reader==null) break;
                    ChangePlan(PlanningView.Closed); SetTool(BuildTool.People);
                    residents.Select(hud.Reader); residentDrawing.Mark(hud.Reader); mapCamera.FocusAt(hud.Reader.Location);
                    break;
                case PlanningAction.Atlas: ChangePlan(PlanningView.Atlas); break;
                case PlanningAction.AtlasJump:
                    ChangePlan(PlanningView.Closed);
                    mapCamera.Restore(hud.AtlasPoint,Mathf.Min(30,mapCamera.Zoom),mapCamera.Yaw,mapCamera.Pitch);
                    break;
                case PlanningAction.WalkMap: ChangePlan(PlanningView.WalkMap); break;
                case PlanningAction.WalkBuild:
                case PlanningAction.WalkLink:
                    ChangePlan(PlanningView.Closed);
                    SetTool(action==PlanningAction.WalkLink?BuildTool.Walkway:WalkAccess.Tools[hud.Access.Category]);
                    break;
                case PlanningAction.WalkGap:
                    hud.Access.NextGap();
                    if (hud.Access.Selected!=null) mapCamera.FocusAt(hud.Access.Selected.Lot.Center);
                    goto case PlanningAction.RefreshWalk;
                case PlanningAction.RefreshWalk:
                    hud.Access.Tally(); civic.WalkMap(hud.Access,traffic.Streets.Feet);
                    break;
                case PlanningAction.FloodMap: ChangePlan(PlanningView.FloodMap); break;
                case PlanningAction.RefreshFlood: DrawFloodRisk(); break;
                case PlanningAction.BikeMap: ChangePlan(PlanningView.BikeMap); break;
                case PlanningAction.Council: ChangePlan(PlanningView.Council); break;
                case PlanningAction.SignPetition:
                    if (world.Council.Sign(hud.Requested,world)) Tell("Pledge signed. Review progress in City council.");
                    break;
                case PlanningAction.HelpSigner:
                case PlanningAction.FindSigner: VisitSigner(action==PlanningAction.HelpSigner); break;
                case PlanningAction.Find: ChangePlan(PlanningView.Find); break;
                case PlanningAction.Launch: LaunchResult(); break;
                case PlanningAction.Trial: ChangePlan(PlanningView.Trial); break;
                case PlanningAction.BeginTrial: BeginTrial(); break;
                case PlanningAction.RestoreTrial: RestoreTrial(); break;
                case PlanningAction.AcceptTrial:
                    hud.Trial.End(); ChangePlan(PlanningView.Closed); Tell("Trial accepted. You can save this city now."); break;
                case PlanningAction.RunTrial:
                    if (hud.Trial.Active) { ChangePlan(PlanningView.Closed); clock.Play(4); }
                    break;
                case PlanningAction.Ruler: ChangePlan(PlanningView.Ruler); break;
                case PlanningAction.ClearRuler: rulerStart=rulerEnd=null; civic.Measure(null,null); break;
                case PlanningAction.Plume: ChangePlan(PlanningView.Plume); break;
                case PlanningAction.Coverage: ChangePlan(PlanningView.Coverage); break;
                case PlanningAction.NextGap:
                    var gap=hud.Coverage.NextGap();
                    if (gap!=null) mapCamera.FocusAt(gap.Center);
                    break;
                case PlanningAction.PropertyCare: ChangePlan(PlanningView.PropertyCare); break;
                case PlanningAction.Register: ChangePlan(PlanningView.Register); break;
                case PlanningAction.LocateProperty:
                    if (hud.Property!=null) mapCamera.FocusAt(hud.Property.Center);
                    ChangePlan(PlanningView.PropertyMap); break;
                case PlanningAction.PropertyMap: ChangePlan(PlanningView.PropertyMap); break;
                case PlanningAction.Settings: ChangePlan(PlanningView.Settings); break;
                case PlanningAction.Views: ChangePlan(PlanningView.Views); break;
                case PlanningAction.ResumeAuto: LoadAuto(); break;
                case PlanningAction.RecallView: ChangePlan(PlanningView.Closed); RecallView(hud.ViewSlot); break;
                case PlanningAction.SaveView: SaveView(hud.ViewSlot); hud.PlanMessage="Viewpoint stored."; break;
                case PlanningAction.PhotoMode: ChangePlan(PlanningView.Closed); photoMode=true; Tell("L changes lighting   ·   F12 takes a photo   ·   F10 returns"); break;
                case PlanningAction.Charter: world.Charter.Observe(world); ChangePlan(PlanningView.Charter); break;
                case PlanningAction.ClaimGrant: budget.ClaimGrant(world.Charter,hud.GrantId); break;
                case PlanningAction.FindEntry: ChangePlan(PlanningView.Closed); mapCamera.FocusAt(hud.JournalPoint); break;
                case PlanningAction.WaterMap: ChangePlan(PlanningView.WaterMap); mapCamera.FocusAt(new Vector3(72,0,24)); break;
                case PlanningAction.Reserves: ChangePlan(PlanningView.Reserves); break;
                case PlanningAction.ReservePolicy:
                    if (hud.ReserveSite!=null) { hud.ReserveSite.StorageMode=hud.ReservePolicy; ApplyDistricts(); } break;
                case PlanningAction.FindReserve:
                    if (hud.ReserveSite!=null) { ChangePlan(PlanningView.Closed); SetTool(hud.ReserveSite.Use); mapCamera.FocusAt(hud.ReserveSite.Center); } break;
                case PlanningAction.Crossings: ChangePlan(PlanningView.Crossings); FocusCrossing(); break;
                case PlanningAction.NextCrossing: hud.CrossingIndex++; FocusCrossing(); break;
                case PlanningAction.StationOperations: ChangePlan(PlanningView.StationOperations); break;
                case PlanningAction.BeginBranch: ChangePlan(PlanningView.Closed); BeginRegionalBranch(); break;
                case PlanningAction.Airport: ChangePlan(PlanningView.Airport); break;
                case PlanningAction.NewAirport: ChangePlan(PlanningView.Closed); SetTool(BuildTool.Airport); break;
                case PlanningAction.LocateAirport:
                    ChangePlan(PlanningView.Closed); mapCamera.FocusAt(world.Aviation.Data.fields[hud.AirportIndex].center); break;
                case PlanningAction.RidePlane: BeginTour(); SetView(Perspective.Flight); break;
                case PlanningAction.Harbor: ChangePlan(PlanningView.Harbor); break;
                case PlanningAction.PlacePier:
                    ChangePlan(PlanningView.Closed); SetTool(hud.HarborTool); mapCamera.FocusAt(new Vector3(71,0,0)); break;
                case PlanningAction.LocatePier:
                    ChangePlan(PlanningView.Closed); mapCamera.FocusAt(hud.HarborPoint); break;
                case PlanningAction.RailDesk: ChangePlan(PlanningView.RailDesk); break;
                case PlanningAction.RailMap:
                    ChangePlan(PlanningView.RailMap);
                    if (zoning.Rail.Stations.Count>0) mapCamera.FocusAt(RoadNetwork.World(zoning.Rail.Stations[hud.PlatformIndex%zoning.Rail.Stations.Count])); break;
                case PlanningAction.LocateTrain:
                    if (zoning.Rail.Trains.Count>0) mapCamera.FocusAt(zoning.Rail.Trains[hud.TrainIndex%zoning.Rail.Trains.Count].Position); break;
                case PlanningAction.NextPlatform:
                    if (zoning.Rail.Stations.Count>0) { hud.PlatformIndex=(hud.PlatformIndex+1)%zoning.Rail.Stations.Count; mapCamera.FocusAt(RoadNetwork.World(zoning.Rail.Stations[hud.PlatformIndex])); } break;
                case PlanningAction.Calendar: ChangePlan(PlanningView.Calendar); break;
                case PlanningAction.BookEvent:
                    hud.PlanMessage=budget.BookEvent(hud.EventVenue,budget.Month+hud.LeadMonths,hud.TicketPrice)??"Booking confirmed."; break;
                case PlanningAction.CancelEvent:
                    if (budget.CancelEvent()) hud.PlanMessage="Booking cancelled and fee returned."; break;
                case PlanningAction.LocateEvent:
                    if (budget.Events.Venue!=null) { ChangePlan(PlanningView.Closed); mapCamera.FocusAt(budget.Events.Venue.Center); } break;
                case PlanningAction.PlantStreet:
                    if (budget.PlantStreet(roads,hud.StreetIndex,zoning))
                    { RefreshReplacement(); hud.SelectStreet(hud.StreetIndex); hud.PlanMessage="Street trees planted. Z undoes the planting from the city map."; }
                    else hud.PlanMessage="Insufficient funds for this planting.";
                    break;
                case PlanningAction.Street: ChangePlan(PlanningView.Street); break;
                case PlanningAction.UpdateStreet:
                case PlanningAction.ReverseStreet:
                    if (budget.EditStreet(roads,hud.StreetIndex,hud.StreetName,hud.StreetPace,action==PlanningAction.ReverseStreet,zoning))
                    { RefreshReplacement(); hud.SelectStreet(hud.StreetIndex); hud.PlanMessage="Street updated. Z undoes the change from the city map."; }
                    break;
                case PlanningAction.SeeStreet:
                    var selected=roads.Segments[hud.StreetIndex];
                    ChangePlan(PlanningView.Traffic); mapCamera.FocusAt((RoadNetwork.World(selected.Start)+RoadNetwork.World(selected.End))*.5f); break;
                case PlanningAction.Logistics: ChangePlan(PlanningView.Logistics); break;
                case PlanningAction.Resources: ChangePlan(PlanningView.Resources); break;
                case PlanningAction.ZoneResource: ChangePlan(PlanningView.Closed); SetTool(CityTrade.IndustryTools[(int)hud.Resource+1]); break;
                case PlanningAction.PlaceWarehouse: ChangePlan(PlanningView.Closed); SetTool(BuildTool.Warehouse); break;
                case PlanningAction.LocateWarehouse:
                    if (hud.Stockroom!=null) { ChangePlan(PlanningView.Closed); mapCamera.FocusAt(hud.Stockroom.Center); SetTool(BuildTool.Warehouse); } break;
                case PlanningAction.HarborTown: LoadHarborTown(); break;
                case PlanningAction.CrossingTown: LoadCrossingTown(); break;
                case PlanningAction.FreightTown: LoadFreightTown(); break;
                case PlanningAction.Dispatch: ChangePlan(PlanningView.Dispatch); break;
                case PlanningAction.FollowCrew:
                    hud.CameraFollow=true; ChangePlan(PlanningView.FollowCrew); break;
                case PlanningAction.PlayPause: clock.TogglePause(); break;
                case PlanningAction.EmptyDump:
                    if (hud.Depot!=null) world.Fleet.ToggleEmpty(hud.Depot); break;
                case PlanningAction.Practice:
                    if (hud.Depot==null) break;
                    var issue=world.Fleet.Practice(hud.Depot);
                    if (issue!=null) { hud.PlanMessage=issue; break; }
                    hud.Track(world.Fleet.Units[^1]); fleetDrawing.Pose(world.Fleet,(float)clock.Elapsed);
                    ChangePlan(PlanningView.FollowCrew); break;
                case PlanningAction.Environment: ChangePlan(PlanningView.Environment); break;
                case PlanningAction.Noise: ChangePlan(PlanningView.Noise); break;
                case PlanningAction.Happiness: ChangePlan(PlanningView.Happiness); break;
                case PlanningAction.Levels: ChangePlan(PlanningView.Levels); break;
                case PlanningAction.Files: ChangePlan(PlanningView.Files); break;
                case PlanningAction.Save: SaveSlot(); break;
                case PlanningAction.Load: LoadSlot(); break;
                case PlanningAction.TitleMenu: ReloadMap(true); break;
                case PlanningAction.NewCity: ReloadMap(); break;
                case PlanningAction.Meridian: LoadMeridian(); break;
                case PlanningAction.ExampleTown: LoadExample(); break;
                case PlanningAction.Close: ChangePlan(PlanningView.Closed); break;
                case PlanningAction.Districts: ChangePlan(PlanningView.Districts); break;
                case PlanningAction.Transit: ChangePlan(PlanningView.Transit); break;
                case PlanningAction.ShowLine:
                    hud.StopIndex=0; ChangePlan(PlanningView.LineMap); mapCamera.FocusAt(buses.Lines[hud.LineIndex].Stops[0]); break;
                case PlanningAction.LocateBus: mapCamera.FocusAt(buses.Lines[hud.LineIndex].Position); break;
                case PlanningAction.NextStop:
                    var stops=buses.Lines[hud.LineIndex].Stops; hud.StopIndex=(hud.StopIndex+1)%stops.Count; mapCamera.FocusAt(stops[hud.StopIndex]); break;
                case PlanningAction.Ledger: hud.LedgerBack=0; ChangePlan(PlanningView.Ledger); break;
                case PlanningAction.Statistics: ChangePlan(PlanningView.Statistics); break;
                case PlanningAction.Paint: ChangePlan(PlanningView.Paint); break;
                case PlanningAction.Metro:
                case PlanningAction.Stops:
                    hud.DraftMetro=action==PlanningAction.Metro;
                    ChangePlan(PlanningView.Stops); break;
                case PlanningAction.Traffic: ChangePlan(PlanningView.Traffic); break;
                case PlanningAction.AddDistrict:
                    int id=districts.Create();
                    if (id>=0) hud.DistrictId=id;
                    break;
                case PlanningAction.Policy:
                    districts.All[hud.DistrictId].Policies^=hud.SelectedPolicy;
                    ApplyDistricts(); break;
                case PlanningAction.UndoPaint:
                    FinishBrush();
                    if (districts.Undo()) { ApplyDistricts(); civic.Districts(districts); }
                    break;
                case PlanningAction.UndoStop:
                    if (draftStops.Count>0) draftStops.RemoveAt(draftStops.Count-1);
                    hud.PlanMessage=""; civic.Lines(buses,draftStops); break;
                case PlanningAction.OpenLine:
                    string error=buses.Create(draftStops,roads,zoning,traffic.Streets,hud.DraftMetro);
                    if (error!=null) { hud.PlanMessage=error; break; }
                    hud.LineIndex=buses.Lines.Count-1;
                    RefreshPlanningNetwork(); ChangePlan(PlanningView.Transit); break;
                case PlanningAction.ToggleLine:
                    buses.Toggle(buses.Lines[hud.LineIndex]); civic.Pose(); break;
                case PlanningAction.RemoveLine:
                    buses.Remove(buses.Lines[hud.LineIndex],traffic.Streets);
                    traffic.Streets.Rebuild(roads,zoning);
                    hud.LineIndex=Mathf.Max(0,hud.LineIndex-1);
                    RefreshPlanningNetwork(); ChangePlan(PlanningView.Transit); break;
                case PlanningAction.FindTraffic:
                    if (trafficSurvey.PeakSegment<0) break;
                    var r=roads.Segments[trafficSurvey.PeakSegment];
                    mapCamera.FocusAt((RoadNetwork.World(r.Start)+RoadNetwork.World(r.End))*.5f);
                    break;
            }
        }

        Vector3? rulerStart,rulerEnd,drawnRulerStart,drawnRulerEnd;
        void SurveyDistance(Vector3? pointer,bool select)
        {
            if (pointer.HasValue && hud.SnapRuler) pointer=RoadNetwork.World(RoadNetwork.Snap(pointer.Value));
            if (pointer.HasValue && select)
            {
                if (!rulerStart.HasValue || rulerEnd.HasValue) { rulerStart=pointer; rulerEnd=null; }
                else rulerEnd=pointer;
            }
            var shown=rulerEnd??pointer;
            if (rulerStart!=drawnRulerStart || shown!=drawnRulerEnd)
            { civic.Measure(rulerStart,shown); drawnRulerStart=rulerStart; drawnRulerEnd=shown; }
            if (!rulerStart.HasValue || !shown.HasValue) { hud.PlanMessage="Choose a start point. The survey works while the city is paused."; return; }
            var delta=shown.Value-rulerStart.Value;
            float bearing=Mathf.Repeat(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,360);
            hud.PlanMessage=$"{delta.magnitude:0.0} m   ·   Bearing {bearing:0}° from north   ·   East {delta.x:+0.0;-0.0;0} m   ·   North {delta.z:+0.0;-0.0;0} m";
        }
        readonly CityPollution plumeForecast=new();
        int plumeRevision=-1,plumeMonth,exposedHouseholds;
        void UpdatePlume()
        {
            plumeMonth=budget.Month+hud.ForecastOffset; plumeRevision=budget.Quality.Revision;
            plumeForecast.Weather=CoastalWeather.At(plumeMonth); plumeForecast.Rebuild(zoning.Marked);
            exposedHouseholds=0;
            foreach (var site in zoning.Marked)
                if (site.Completed && UrbanDensity.IsHome(site.Use) && plumeForecast.At(site.Center,hud.ForecastFull)>=25)
                    exposedHouseholds+=UrbanDensity.Homes(site.Use);
            civic.Plume(plumeForecast,hud.ForecastFull,roads.Land,zoning.Marked);
        }
        void UpdateCoverage()
        {
            hud.Coverage.Survey(world,hud.CoverageFilter); civic.Coverage(hud.Coverage);
            coverageTick=(int)clock.Elapsed; coverageRevision=budget.Quality.Revision;
        }
        void DrawQualityMap()
        {
            civic.Quality(hud.Planning,budget.Quality,roads.Land,zoning.Marked);
            qualityRevision=budget.Quality.Revision;
        }

        void PlanningInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                ChangePlan(hud.Planning switch {
                    PlanningView.Views=>PlanningView.Settings, PlanningView.Atlas or PlanningView.Ledger=>PlanningView.Statistics, PlanningView.Diary or PlanningView.WalkMap=>PlanningView.Environment, PlanningView.FloodMap=>PlanningView.Calendar, PlanningView.Airport or PlanningView.BikeMap or PlanningView.Harbor=>PlanningView.Transit, PlanningView.Crossings=>PlanningView.StationOperations, PlanningView.Paint=>PlanningView.Districts, PlanningView.Stops or PlanningView.LineMap=>PlanningView.Transit,
                    PlanningView.Ruler=>PlanningView.Statistics, PlanningView.Plume=>PlanningView.Calendar, PlanningView.Coverage=>PlanningView.Dispatch, PlanningView.PropertyMap or PlanningView.PropertyCare=>PlanningView.Register, PlanningView.WaterMap=>PlanningView.Reserves, PlanningView.RailMap=>PlanningView.RailDesk, PlanningView.Resources=>PlanningView.Logistics, PlanningView.FollowCrew=>PlanningView.Dispatch, PlanningView.Traffic=>PlanningView.Statistics, _ when hud.QualityMap=>PlanningView.Environment, _=>PlanningView.Closed });
                return;
            }
            if (!hud.MapPlanning) return;
            mapCamera.Navigate();
            var mouse=Input.mousePosition;
            bool inside=mouse.x>=0 && mouse.y>=0 && mouse.x<Screen.width && mouse.y<Screen.height;
            Vector3? point=inside && !hud.PlanCovers(mouse) && !Input.GetMouseButton(2) ? mapCamera.GroundAt(mouse) : null;
            if (hud.Planning==PlanningView.WalkMap) { WalkInput(point); return; }
            if (hud.Planning==PlanningView.FloodMap) { FloodInput(point); return; }
            if (hud.Planning==PlanningView.BikeMap)
            {
                int index=point.HasValue?roads.PickSegment(point.Value):-1;
                hud.PlanMessage="";
                if (index<0) return;
                var road=roads.Segments[index];
                if (!road.Profile.Sidewalks) { hud.PlanMessage="Choose a street with sidewalks."; return; }
                if (road.Cycle!=hud.RemoveLanes) { hud.PlanMessage=road.Cycle?"This street already has bike lanes.":"No lanes to remove here."; return; }
                int cost=CityBudget.CyclePrice(road);
                hud.PlanMessage=$"{road.Profile.Name}    ·    {road.Length:0} m    ·    {CityBudget.Money(cost)}    ·    Cash {CityBudget.Money(budget.Cash)}";
                if (budget.Cash<cost) { hud.PlanMessage+="    ·    Not enough cash"; return; }
                if (Input.GetMouseButtonDown(0) && budget.CycleStreet(roads,index,zoning))
                {
                    RefreshNetwork(); roadDrawing.Rebuild(roads); civic.CycleMap(roads,zoning.Walkways);
                }
                return;
            }
            if (hud.Planning==PlanningView.Crossings)
            {
                if (point.HasValue && Input.GetMouseButtonDown(0))
                {
                    var gates=zoning.Rail.Crossings.Gates;
                    float best=36;
                    for (int i=0;i<gates.Count;i++)
                    {
                        float sq=(point.Value-gates[i].center).sqrMagnitude;
                        if (sq<best) { best=sq; hud.CrossingIndex=i; }
                    }
                    if (best<36) FocusCrossing();
                }
                return;
            }
            if (hud.Planning==PlanningView.Ruler) return;
            if (hud.Planning==PlanningView.Plume)
            {
                if (plumeMonth!=budget.Month+hud.ForecastOffset || plumeRevision!=budget.Quality.Revision) UpdatePlume();
                string sample=point.HasValue?$"{plumeForecast.At(point.Value,hud.ForecastFull)}/100 at pointer":"Hover to sample the map";
                hud.PlanMessage=$"Air drift {plumeForecast.Weather.WindLabel}   ·   {exposedHouseholds} homes at moderate or high exposure   ·   {sample}";
                return;
            }
            if (hud.Planning==PlanningView.Coverage)
            {
                if ((int)clock.Elapsed!=coverageTick || coverageRevision!=budget.Quality.Revision) UpdateCoverage();
                var site=point.HasValue?zoning.At(point.Value):null; var survey=hud.Coverage;
                hud.PlanMessage=site!=null && survey.Access.TryGetValue(site,out bool served)?(site.AddressLabel??PropertyRegister.Name(site.Use))+"   ·   "+(served?"Served":"No service")+"   ·   Click to inspect":
                    site!=null && survey.Providers.TryGetValue(site,out bool online)?PropertyRegister.Name(site.Use)+"   ·   "+(online?"In service":"Unavailable"):
                    $"{survey.Access.Count-survey.Gaps}/{survey.Access.Count} properties served   ·   Green served   ·   Red gap   ·   Blue provider";
                if (site?.Zoned==true && Input.GetMouseButtonDown(0)) { hud.OpenProperty(site); ChangePlan(PlanningView.Register); }
                return;
            }
            if (hud.Planning==PlanningView.PropertyMap)
            {
                if (qualityRevision!=budget.Quality.Revision) DrawQualityMap();
                var site=point.HasValue?zoning.At(point.Value):null;
                hud.PlanMessage=site?.Zoned==true?PropertyRegister.Name(site.Use)+"   ·   "+(site.AddressLabel??"Civic grounds")+"   ·   Click to inspect":"Click a property to inspect its services and assessment.";
                if (site?.Zoned==true && Input.GetMouseButtonDown(0)) { hud.OpenProperty(site); ChangePlan(PlanningView.Register); }
                return;
            }
            if (hud.Planning==PlanningView.WaterMap)
            {
                var water=zoning.Utilities.Quality;
                if (waterMapRevision!=water.Revision) { civic.WaterMap(water,zoning.Marked); waterMapRevision=water.Revision; }
                var site=point.HasValue?zoning.At(point.Value):null;
                if (site?.Completed==true && (site.Supply&Supply.Water)!=0) hud.PlanMessage=$"{site.Use}   ·   Drinking water quality {100-site.WaterPollution}%";
                else if (point.HasValue && point.Value.x>Waterfront.BankX(point.Value.z)-3) hud.PlanMessage=$"Coastal water quality   {100-Mathf.RoundToInt(water.Sample(point.Value.z,Mathf.Max(0,point.Value.x-Waterfront.BankX(point.Value.z))))}%";
                else hud.PlanMessage=$"{water.ExposedHomes} homes use contaminated water. Point at the shore or a supplied property.";
                return;
            }
            if (hud.Planning==PlanningView.Resources)
            {
                var resources=budget.Trade.Resources;
                if (resourceRevision!=resources.Revision) { resourceRevision=resources.Revision; civic.Resources(resources,hud.Resource); }
                hud.PlanMessage=point.HasValue && RoadNetwork.IsBuildable(RoadNetwork.Snap(point.Value)) && point.Value.x<Waterfront.BankX(point.Value.z)
                    ? resources.Describe(point.Value,hud.Resource) : "Point at land to survey the local yield.";
                return;
            }
            if (hud.Planning==PlanningView.Traffic)
            {
                var junction=point.HasValue ? world.Signals.Pick(point.Value) : null;
                if (junction!=null && Input.GetMouseButtonDown(0))
                {
                    world.Signals.Toggle(junction); civic.Signals(world.Signals); SampleStreets();
                }
                if (junction==null && point.HasValue)
                {
                    int street=roads.PickSegment(point.Value);
                    if (street>=0 && Input.GetMouseButtonDown(0)) { hud.SelectStreet(street); ChangePlan(PlanningView.Street); return; }
                }
                hud.PlanMessage=junction==null ? "Click a street to edit it or a junction to switch its lights." : junction.Enabled ? "Signals operating · click to remove" : "Uncontrolled junction · click to install signals";
                return;
            }
            if (hud.QualityMap)
            {
                if (qualityRevision!=budget.Quality.Revision) DrawQualityMap();
                var lot=point.HasValue ? zoning.At(point.Value) : null;
                if (lot?.Completed==true && CityBudget.IsZone(lot.Use))
                    hud.PlanMessage=$"{lot.Use}    ·    Level {lot.Level}    ·    Happiness {lot.Happiness}%    ·    Noise {lot.Noise}/100";
                else hud.PlanMessage=point.HasValue && hud.Planning==PlanningView.Noise ? $"Noise exposure   {budget.Quality.NoiseAt(point.Value)}/100" : "Point at a developed property to inspect it.";
                return;
            }
            if (hud.Planning==PlanningView.Paint)
            {
                if (Input.GetKeyDown(KeyCode.Z)) { HandlePlan(PlanningAction.UndoPaint); return; }
                var tint=hud.Erase ? Color.white : MapMesh.Tint(CityDistricts.Colors[hud.DistrictId]);
                civic.Brush(point,hud.BrushRadius,tint,roads.Land);
                if (Input.GetMouseButtonDown(0) && point.HasValue) brushDown=true;
                if (!Input.GetMouseButton(0)) { if (brushDown) FinishBrush(); return; }
                if (!brushDown || !point.HasValue) { strokeLast=null; return; }
                var to=point.Value; var from=strokeLast??to;
                int samples=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(from,to)/(CityDistricts.CellSize*.5f)));
                bool changed=false;
                for (int i=1;i<=samples;i++)
                    changed|=budget.Districts.Paint(Vector3.Lerp(from,to,(float)i/samples),hud.Erase ? -1 : hud.DistrictId,hud.BrushRadius,roads.Land);
                if (changed) { civic.Districts(budget.Districts); strokeChanged=true; }
                strokeLast=to;
            }
            else if (hud.Planning==PlanningView.Stops)
            {
                var stop=point.HasValue ? CityBuses.Snap(roads,point.Value) : null;
                civic.StopPointer(stop);
                if (!point.HasValue || !Input.GetMouseButtonDown(0)) return;
                if (!stop.HasValue) hud.PlanMessage="Choose a street with roadside zoning.";
                else if (draftStops.Count==CityBuses.MaxStops) hud.PlanMessage="This line has all 12 stops.";
                else if (draftStops.Exists(p=>(p-stop.Value).sqrMagnitude<9)) hud.PlanMessage="Space stops at least 3 m apart.";
                else { draftStops.Add(stop.Value); hud.PlanMessage=""; civic.Lines(buses,draftStops); }
            }
        }
    }
}
