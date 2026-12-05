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
        Vector3? strokeLast;
        bool brushDown, strokeChanged;
        float surveyTimer;
        int rotorTick,qualityRevision=-1,fundingRevision;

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

        void StartPlanning()
        {
            budget.Quality.Bind(roads,trafficSurvey);
            civic=new CivicDrawing(transform,mapMaterial);
            buses=world.Buses;
            buses.Attach(traffic.Streets);
            traffic.Streets.Rebuild(roads,zoning);
            residents.Buses=buses;
            traffic.Buses=buses;
            traffic.Signals=world.Signals;
            traffic.Tourism=budget.Tourism;
            world.Signals.Time=clock.Elapsed;
            RefreshPlanningNetwork();
        }

        void RefreshPlanningNetwork()
        {
            buses.Rebuild(roads,traffic.Streets);
            civic.RebuildStops(buses,roads);
            world.Signals.Rebuild(traffic.Streets);
            civic.Signals(world.Signals);
            civic.Paths(zoning.Walkways);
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

        void UpdatePlanning(float delta,int priorMonth)
        {
            int solar=Renewables.Solar(clock.Hour);
            if (solar!=zoning.Utilities.SolarOutput)
            {
                zoning.Utilities.SolarOutput=solar;
                if (zoning.Count(BuildTool.SolarArray)>0) ApplyDistricts();
            }
            int tick=(int)(clock.Elapsed*12);
            if (tick!=rotorTick) { rotorTick=tick; civic.Spin((float)clock.Elapsed); }
            Shader.SetGlobalFloat(NightTint,clock.Darkness);
            civic.Night(clock.Darkness>.3f);
            if (delta>0) civic.Pose();
            surveyTimer+=delta;
            if (surveyTimer>=1 || budget.Month!=priorMonth)
            {
                surveyTimer%=1;
                SampleStreets();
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
            traffic.Streets.Rebuild(roads,zoning);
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

        void ChangePlan(PlanningView view)
        {
            if (hud.Planning==PlanningView.Paint) FinishBrush();
            if (hud.Planning==PlanningView.Stops && view!=PlanningView.Stops) draftStops.Clear();
            for (int i=0;i<buses.Lines.Count;i++) if (string.IsNullOrWhiteSpace(buses.Lines[i].Name)) buses.Lines[i].Name="Bus line "+(i+1);
            foreach (var d in budget.Districts.All)
                if (string.IsNullOrWhiteSpace(d.Name)) d.Name="Unnamed district";
            if (hud.Planning==PlanningView.Closed)
            {
                if (hud.DemandOpen) hud.ToggleDemand(demand);
                hud.LandOpen=false;
                hud.RoadMenu=hud.BudgetOpen=false;
                SetTool(BuildTool.Road);
                ClearPreview();
            }
            civic.Clear(); hud.SetPlanning(view);
            if (hud.QualityMap) DrawQualityMap();
            if (view==PlanningView.Files) hud.RefreshFiles();
            if (view==PlanningView.Paint) civic.Districts(budget.Districts);
            if (view==PlanningView.Stops) civic.Lines(buses,draftStops);
            if (view==PlanningView.LineMap) civic.Lines(buses,draftStops,buses.Lines[hud.LineIndex]);
            if (view==PlanningView.Traffic) SampleStreets();
            if (view==PlanningView.Closed) zoneDrawing.ShowFrontage(zoning,tool);
        }

        void HandlePlan(PlanningAction action)
        {
            var districts=budget.Districts;
            switch (action)
            {
                case PlanningAction.Environment: ChangePlan(PlanningView.Environment); break;
                case PlanningAction.Noise: ChangePlan(PlanningView.Noise); break;
                case PlanningAction.Happiness: ChangePlan(PlanningView.Happiness); break;
                case PlanningAction.Levels: ChangePlan(PlanningView.Levels); break;
                case PlanningAction.Files: ChangePlan(PlanningView.Files); break;
                case PlanningAction.Save: SaveSlot(); break;
                case PlanningAction.Load: LoadSlot(); break;
                case PlanningAction.NewCity: ReloadMap(); break;
                case PlanningAction.ExampleTown: LoadExample(); break;
                case PlanningAction.Close: ChangePlan(PlanningView.Closed); break;
                case PlanningAction.Districts: ChangePlan(PlanningView.Districts); break;
                case PlanningAction.Transit: ChangePlan(PlanningView.Transit); break;
                case PlanningAction.ShowLine:
                    hud.StopIndex=0; ChangePlan(PlanningView.LineMap); mapCamera.FocusAt(buses.Lines[hud.LineIndex].Stops[0]); break;
                case PlanningAction.LocateBus: mapCamera.FocusAt(buses.Lines[hud.LineIndex].Position); break;
                case PlanningAction.NextStop:
                    var stops=buses.Lines[hud.LineIndex].Stops; hud.StopIndex=(hud.StopIndex+1)%stops.Count; mapCamera.FocusAt(stops[hud.StopIndex]); break;
                case PlanningAction.Statistics: ChangePlan(PlanningView.Statistics); break;
                case PlanningAction.Paint: ChangePlan(PlanningView.Paint); break;
                case PlanningAction.Stops: ChangePlan(PlanningView.Stops); break;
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
                    string error=buses.Create(draftStops,roads,zoning,traffic.Streets);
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
                    PlanningView.Paint=>PlanningView.Districts, PlanningView.Stops or PlanningView.LineMap=>PlanningView.Transit,
                    PlanningView.Traffic=>PlanningView.Statistics, _ when hud.QualityMap=>PlanningView.Environment, _=>PlanningView.Closed });
                return;
            }
            if (!hud.MapPlanning) return;
            mapCamera.Navigate();
            var mouse=Input.mousePosition;
            bool inside=mouse.x>=0 && mouse.y>=0 && mouse.x<Screen.width && mouse.y<Screen.height;
            Vector3? point=inside && !hud.PlanCovers(mouse) && !Input.GetMouseButton(2) ? mapCamera.GroundAt(mouse) : null;
            if (hud.Planning==PlanningView.Traffic)
            {
                var junction=point.HasValue ? world.Signals.Pick(point.Value) : null;
                if (junction!=null && Input.GetMouseButtonDown(0))
                {
                    world.Signals.Toggle(junction); civic.Signals(world.Signals); SampleStreets();
                }
                hud.PlanMessage=junction==null ? "Click a junction marker to switch traffic lights on or off." : junction.Enabled ? "Signals operating · click to remove" : "Uncontrolled junction · click to install signals";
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
