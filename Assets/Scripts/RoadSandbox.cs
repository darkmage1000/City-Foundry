using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum BuildTool { Road, Residential }

    public sealed class RoadSandbox : MonoBehaviour
    {
        [SerializeField] MapCamera mapCamera;
        [SerializeField] Material mapMaterial;
        readonly RoadNetwork roads = new();
        readonly ResidentialZoning zoning = new();
        readonly Stack<BuildTool> history = new();
        readonly RoadHud hud = new();
        CoastalMap map;
        RoadDrawing roadDrawing;
        ResidentialDrawing residentialDrawing;
        BuildTool tool;
        Vector2Int? anchor, hover;
        ResidentialLot hoverLot;
        bool valid, blockedByLot;

        void Start()
        {
            map = new CoastalMap(transform, mapMaterial, roads, zoning);
            roadDrawing = new RoadDrawing(transform, mapMaterial);
            residentialDrawing = new ResidentialDrawing(transform, mapMaterial);
            Application.targetFrameRate = 60;
        }

        void Update()
        {
            mapCamera.Navigate();
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SetTool(BuildTool.Road);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SetTool(BuildTool.Residential);
            if (zoning.Grow(Time.time)) residentialDrawing.Rebuild(zoning);
            if (Input.GetKeyDown(KeyCode.Z)) { Undo(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                if (tool == BuildTool.Residential) SetTool(BuildTool.Road);
                ClearPreview();
                return;
            }

            Vector3 mouse = Input.mousePosition;
            bool inside = mouse.x >= 0 && mouse.x < Screen.width && mouse.y >= 0 && mouse.y < Screen.height;
            Vector3? world = inside && !hud.Covers(mouse) && !Input.GetMouseButton(2) ? mapCamera.GroundAt(mouse) : null;
            bool click = Input.GetMouseButtonDown(0);
            if (tool == BuildTool.Residential) UpdateResidential(world, click);
            else UpdateRoad(world, click);
        }

        void UpdateRoad(Vector3? world, bool click)
        {
            Vector2Int? point = world.HasValue ? RoadNetwork.Snap(world.Value) : null;
            if (point == hover && !click) return;
            hover = point;
            bool onGrid = point.HasValue && RoadNetwork.IsBuildable(point.Value);
            blockedByLot = anchor.HasValue && onGrid && zoning.BlocksRoad(new Road(anchor.Value, point.Value));
            valid = onGrid && (!anchor.HasValue || (roads.CanPlace(anchor.Value, point.Value) && !blockedByLot));
            if (click && valid)
            {
                if (!anchor.HasValue) anchor = point;
                else if (roads.Place(anchor.Value, point.Value))
                {
                    history.Push(BuildTool.Road);
                    anchor = null;
                    zoning.Survey(roads);
                    roadDrawing.Rebuild(roads);
                    map.UpdateWoodland(roads, zoning);
                }
            }
            roadDrawing.Preview(anchor, hover, valid || anchor == hover);
        }

        void UpdateResidential(Vector3? world, bool click)
        {
            ResidentialLot lot = world.HasValue ? zoning.At(world.Value) : null;
            if (lot != hoverLot)
            {
                hoverLot = lot;
                residentialDrawing.Hover(lot);
            }
            if (!click || !zoning.Mark(lot, Time.time)) return;
            history.Push(BuildTool.Residential);
            residentialDrawing.Hover(null);
            residentialDrawing.Rebuild(zoning);
            residentialDrawing.ShowFrontage(zoning, true);
            map.UpdateWoodland(roads, zoning);
        }

        void SetTool(BuildTool next)
        {
            if (tool == next) return;
            tool = next;
            ClearPreview();
            residentialDrawing.ShowFrontage(zoning, tool == BuildTool.Residential);
        }

        void ClearPreview()
        {
            anchor = hover = null;
            hoverLot = null;
            valid = blockedByLot = false;
            roadDrawing.Preview(null, null, false);
            residentialDrawing.Hover(null);
        }

        void Undo()
        {
            ClearPreview();
            if (history.Count == 0) return;
            if (history.Pop() == BuildTool.Residential)
            {
                zoning.UndoLastLot(roads);
                residentialDrawing.Rebuild(zoning);
            }
            else
            {
                roads.Undo();
                zoning.Survey(roads);
                roadDrawing.Rebuild(roads);
            }
            residentialDrawing.ShowFrontage(zoning, tool == BuildTool.Residential);
            map.UpdateWoodland(roads, zoning);
        }

        string Prompt()
        {
            if (tool == BuildTool.Residential)
            {
                if (roads.Segments.Count == 0) return "Build a road first to open roadside lots";
                if (hoverLot?.HasHouse == true) return "Occupied home";
                if (hoverLot?.Zoned == true) return "House under construction";
                if (zoning.Available.Count == 0) return "Extend a road to open more lots";
                return "Click an outlined lot to zone a home";
            }
            if (hover.HasValue && !RoadNetwork.IsBuildable(hover.Value)) return "Choose a point inside the survey grid";
            if (!anchor.HasValue) return "Click a grid point to start a road";
            if (blockedByLot) return "This route crosses a residential lot";
            if (!hover.HasValue || hover == anchor) return "Click a second point to build";
            if (!valid) return "A road already connects these points";
            return $"Click to build  ·  {new Road(anchor.Value, hover.Value).Length:0} m";
        }

        void OnGUI()
        {
            if (roadDrawing == null) return;
            var action = hud.Draw(tool, Prompt(), history.Count > 0, roads.TotalLength, zoning.Homes);
            switch (action)
            {
                case RoadHud.Action.Road: SetTool(BuildTool.Road); break;
                case RoadHud.Action.Residential: SetTool(BuildTool.Residential); break;
                case RoadHud.Action.Undo: Undo(); break;
            }
        }

        void OnDestroy() { map?.Dispose(); roadDrawing?.Dispose(); residentialDrawing?.Dispose(); }
    }
}
