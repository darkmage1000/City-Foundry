using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum BuildTool { Road, Residential, Commercial, Industrial, Power, Water, Sewage, Line, Trench }

    public sealed class RoadSandbox : MonoBehaviour
    {
        [SerializeField] MapCamera mapCamera;
        [SerializeField] Material mapMaterial;
        readonly RoadNetwork roads = new();
        readonly LotZoning zoning = new();
        readonly Stack<BuildTool> history = new();
        readonly RoadHud hud = new();
        CoastalMap map;
        RoadDrawing roadDrawing;
        ZoneDrawing zoneDrawing;
        Interstate interstate;
        CityTraffic traffic;
        UtilityLinkDrawing linkDrawing;
        Vector3? linkStart, linkHover;
        Vector2Int? fieldCell;
        BuildingLot fieldSite;
        BuildTool tool;
        RoadType roadType;
        Vector2Int? anchor, hover;
        BuildingLot hoverLot;
        bool valid, blockedByLot;

        void Start()
        {
            roads.Place(Interstate.Gate, Interstate.StarterEnd);
            zoning.Survey(roads);
            map = new CoastalMap(transform, mapMaterial, roads, zoning);
            roadDrawing = new RoadDrawing(transform, mapMaterial);
            zoneDrawing = new ZoneDrawing(transform, mapMaterial);
            linkDrawing = new UtilityLinkDrawing(transform,mapMaterial);
            roadDrawing.Rebuild(roads);
            interstate = new Interstate(transform, mapMaterial);
            traffic = new CityTraffic(transform, mapMaterial, roads, zoning);
            Application.targetFrameRate = 60;
        }

        void Update()
        {
            mapCamera.Navigate();
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) ToggleRoadMenu();
            if (tool == BuildTool.Road && Input.GetKeyDown(KeyCode.R)) ToggleRoadMenu();
            if (tool == BuildTool.Road && Input.GetKeyDown(KeyCode.RightBracket)) SelectRoad((RoadType)(((int)roadType + 1) % RoadProfile.Count));
            if (tool == BuildTool.Road && Input.GetKeyDown(KeyCode.LeftBracket)) SelectRoad((RoadType)(((int)roadType + RoadProfile.Count - 1) % RoadProfile.Count));
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SetTool(BuildTool.Residential);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SetTool(BuildTool.Commercial);
            if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) SetTool(BuildTool.Industrial);
            if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) SetTool(BuildTool.Power);
            if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) SetTool(BuildTool.Water);
            if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7)) SetTool(BuildTool.Sewage);
            if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8)) SetTool(BuildTool.Line);
            if (Input.GetKeyDown(KeyCode.Alpha9) || Input.GetKeyDown(KeyCode.Keypad9)) SetTool(BuildTool.Trench);
            if (zoning.Grow(Time.time))
            {
                traffic.NetworkChanged(roads, zoning);
                zoneDrawing.Rebuild(zoning);
                zoneDrawing.ShowFrontage(zoning, tool);
            }
            traffic.Step(Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Z)) { Undo(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                hud.RoadMenu = false;
                if (tool != BuildTool.Road && !linkStart.HasValue) SetTool(BuildTool.Road);
                ClearPreview();
                return;
            }

            Vector3 mouse = Input.mousePosition;
            bool inside = mouse.x >= 0 && mouse.x < Screen.width && mouse.y >= 0 && mouse.y < Screen.height;
            Vector3? world = inside && !hud.Covers(mouse) && !Input.GetMouseButton(2) ? mapCamera.GroundAt(mouse) : null;
            bool click = Input.GetMouseButtonDown(0);
            if (UtilityLinks.IsLink(tool)) UpdateLink(world,click);
            else if (tool != BuildTool.Road) UpdateZoning(world, click);
            else UpdateRoad(world, click);
        }

        void UpdateRoad(Vector3? world, bool click)
        {
            Vector2Int? point = world.HasValue ? RoadNetwork.Snap(world.Value) : null;
            if (point == hover && !click) return;
            hover = point;
            bool onGrid = point.HasValue && RoadNetwork.IsBuildable(point.Value);
            blockedByLot = anchor.HasValue && onGrid && zoning.BlocksRoad(new Road(anchor.Value, point.Value, roadType));
            valid = onGrid && (!anchor.HasValue || (roads.CanPlace(anchor.Value, point.Value) && !blockedByLot));
            if (click && valid)
            {
                hud.RoadMenu = false;
                if (!anchor.HasValue) anchor = point;
                else if (roads.Place(anchor.Value, point.Value, roadType))
                {
                    history.Push(BuildTool.Road);
                    anchor = null;
                    zoning.Survey(roads);
                    traffic.NetworkChanged(roads, zoning);
                    roadDrawing.Rebuild(roads);
                    linkDrawing.Refresh(tool, roads, zoning);
                    map.UpdateWoodland(roads, zoning);
                }
            }
            roadDrawing.Preview(anchor, hover, valid || anchor == hover, roadType);
        }

        void UpdateLink(Vector3? world, bool click)
        {
            Vector3? point = world.HasValue ? zoning.Links.Snap(tool,world.Value,roads,zoning) : null;
            if (linkHover == point && !click) return;
            linkHover = point;
            valid = point.HasValue && (!linkStart.HasValue || zoning.Links.CanPlace(tool,linkStart.Value,point.Value));
            if (click && valid)
            {
                if (!linkStart.HasValue) linkStart = point;
                else if (zoning.Links.Place(tool,linkStart.Value,point.Value))
                {
                    history.Push(tool);
                    linkStart = null;
                    traffic.NetworkChanged(roads,zoning);
                    linkDrawing.Refresh(tool,roads,zoning);
                    zoneDrawing.ShowFrontage(zoning, tool);
                }
            }
            linkDrawing.Preview(linkStart,point,valid);
        }

        void UpdateZoning(Vector3? world, bool click)
        {
            BuildingLot lot = world.HasValue ? zoning.At(world.Value) : null;
            if (lot == null && world.HasValue && CityServices.IsFacility(tool))
            {
                Vector2Int cell = RoadNetwork.Snap(world.Value);
                if (fieldCell != cell)
                {
                    fieldCell = cell;
                    fieldSite = zoning.FieldSite(cell,roads);
                }
                lot = fieldSite;
            }
            if (lot != hoverLot)
            {
                hoverLot = lot;
                zoneDrawing.Hover(lot, tool);
            }
            if (!click || lot == null || lot.Zoned) return;
            bool placed = lot.Remote ? zoning.MarkField(lot,tool,Time.time,roads) : zoning.Mark(lot,tool,Time.time);
            if (!placed) return;
            fieldCell = null;
            history.Push(tool);
            zoneDrawing.Hover(null, tool);
            zoneDrawing.Rebuild(zoning);
            linkDrawing.Refresh(tool,roads,zoning);
            zoneDrawing.ShowFrontage(zoning, tool);
            map.UpdateWoodland(roads, zoning);
        }

        void ToggleRoadMenu()
        {
            SetTool(BuildTool.Road);
            ClearPreview();
            hud.RoadMenu = !hud.RoadMenu;
        }

        void SelectRoad(RoadType type)
        {
            roadType = type;
            hud.RoadMenu = false;
            ClearPreview();
        }

        void SetTool(BuildTool next)
        {
            if (tool == next) return;
            tool = next;
            hud.RoadMenu = false;
            ClearPreview();
            linkDrawing.Refresh(tool,roads,zoning);
            zoneDrawing.ShowFrontage(zoning, tool);
        }

        void ClearPreview()
        {
            linkStart = linkHover = null;
            fieldCell = null;
            fieldSite = null;
            linkDrawing.Preview(null,null,false);
            anchor = hover = null;
            hoverLot = null;
            valid = blockedByLot = false;
            roadDrawing.Preview(null, null, false);
            zoneDrawing.Hover(null, tool);
        }

        void Undo()
        {
            ClearPreview();
            if (history.Count == 0) return;
            BuildTool last = history.Pop();
            if (UtilityLinks.IsLink(last))
            {
                zoning.Links.Undo(last);
                traffic.NetworkChanged(roads,zoning);
            }
            else if (last != BuildTool.Road)
            {
                zoning.UndoLastLot(roads);
                traffic.NetworkChanged(roads, zoning);
                zoneDrawing.Rebuild(zoning);
            }
            else
            {
                roads.Undo();
                zoning.Survey(roads);
                traffic.NetworkChanged(roads, zoning, removed: true);
                roadDrawing.Rebuild(roads);
            }
            linkDrawing.Refresh(tool,roads,zoning);
            zoneDrawing.ShowFrontage(zoning, tool);
            map.UpdateWoodland(roads, zoning);
        }

        string Prompt()
        {
            if (UtilityLinks.IsLink(tool))
            {
                if (!linkStart.HasValue) return "Click a facility socket, street, existing span, or grid point to start";
                if (linkHover.HasValue && !valid) return "Choose a different endpoint without overlapping an existing span";
                return "Click to finish the connection · Esc cancels";
            }
            if (tool != BuildTool.Road)
            {
                if (roads.Segments.Count == 0) return "Build a road first to open roadside lots";
                if (hoverLot?.Completed == true) return $"{hoverLot.Use} · {CityServices.Status(hoverLot)}";
                if (hoverLot?.Zoned == true) return $"{hoverLot.Use} building under construction";
                if (tool == BuildTool.Power) return $"Place a plant on a roadside lot or clear ground · {CityServices.PlantCapacity} power units";
                if (tool == BuildTool.Water) return $"Place water works · {CityServices.WaterCapacity} units · requires electricity";
                if (tool == BuildTool.Sewage) return $"Place treatment works · {CityServices.TreatmentCapacity} units · requires electricity";
                if (zoning.Available.Count == 0) return "Extend a road to open more lots";
                return tool switch { BuildTool.Commercial => "Click an outlined lot to zone a shop", BuildTool.Industrial => "Click an outlined lot to zone a factory", _ => "Click an outlined lot to zone a home" };
            }
            if (hover.HasValue && !RoadNetwork.IsBuildable(hover.Value)) return "Choose a point inside the survey grid";
            var profile = RoadProfile.For(roadType);
            if (!anchor.HasValue) return profile.OneWay ? "One-way street   ·   Click the start, then the direction of travel" :
                $"{profile.Name}   ·   Click a grid point to start   ·   {(profile.Frontage ? "Roadside zoning" : "Through traffic only")}";
            if (blockedByLot) return "This route crosses a zoned lot";
            if (!hover.HasValue || hover == anchor) return "Click a second point to build";
            if (!valid) return "This route overlaps existing pavement";
            return $"{profile.Name}   ·   {new Road(anchor.Value, hover.Value).Length:0} m";
        }

        void OnGUI()
        {
            if (roadDrawing == null) return;
            var action = hud.Draw(tool, roadType, Prompt(), history.Count > 0, roads.TotalLength, zoning);
            switch (action)
            {
                case RoadHud.Action.Road: ToggleRoadMenu(); break;
                case RoadHud.Action.ChooseRoad: SelectRoad(hud.ChosenRoad); break;
                case RoadHud.Action.Residential: SetTool(BuildTool.Residential); break;
                case RoadHud.Action.Commercial: SetTool(BuildTool.Commercial); break;
                case RoadHud.Action.Industrial: SetTool(BuildTool.Industrial); break;
                case RoadHud.Action.Power: SetTool(BuildTool.Power); break;
                case RoadHud.Action.Water: SetTool(BuildTool.Water); break;
                case RoadHud.Action.Sewage: SetTool(BuildTool.Sewage); break;
                case RoadHud.Action.Line: SetTool(BuildTool.Line); break;
                case RoadHud.Action.Trench: SetTool(BuildTool.Trench); break;
                case RoadHud.Action.Undo: Undo(); break;
            }
        }

        void OnDestroy() { linkDrawing?.Dispose(); traffic?.Dispose(); interstate?.Dispose(); map?.Dispose(); roadDrawing?.Dispose(); zoneDrawing?.Dispose(); }
    }
}
