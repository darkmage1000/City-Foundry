using UnityEngine;

namespace CityFoundry
{
    public sealed class RoadSandbox : MonoBehaviour
    {
        [SerializeField] MapCamera mapCamera;
        [SerializeField] Material mapMaterial;
        readonly RoadNetwork roads = new();
        readonly RoadHud hud = new();
        CoastalMap map;
        RoadDrawing drawing;
        Vector2Int? anchor, hover;
        bool valid;

        void Start()
        {
            map = new CoastalMap(transform, mapMaterial, roads);
            drawing = new RoadDrawing(transform, mapMaterial);
            Application.targetFrameRate = 60;
        }

        void Update()
        {
            mapCamera.Navigate();
            Vector2Int? previousAnchor = anchor, previousHover = hover;
            bool previousValid = valid;
            Vector3 mouse = Input.mousePosition;
            bool inside = mouse.x >= 0 && mouse.x < Screen.width && mouse.y >= 0 && mouse.y < Screen.height;
            hover = inside && !hud.Covers(mouse) && !Input.GetMouseButton(2)
                ? RoadNetwork.Snap(mapCamera.GroundAt(mouse)) : null;

            if (Input.GetKeyDown(KeyCode.Z)) Undo();
            else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) anchor = null;
            else if (hover.HasValue && Input.GetMouseButtonDown(0)) SelectPoint(hover.Value);

            valid = hover.HasValue && (anchor.HasValue
                ? roads.CanPlace(anchor.Value, hover.Value)
                : RoadNetwork.IsBuildable(hover.Value));
            if (anchor != previousAnchor || hover != previousHover || valid != previousValid)
                drawing.Preview(anchor, hover, valid || anchor == hover);
        }

        void SelectPoint(Vector2Int point)
        {
            if (!RoadNetwork.IsBuildable(point)) return;
            if (!anchor.HasValue) { anchor = point; return; }
            if (!roads.Place(anchor.Value, point)) return;
            anchor = null;
            RefreshRoads();
        }

        void Undo()
        {
            anchor = null;
            if (roads.Undo()) RefreshRoads();
            drawing.Preview(null, null, false);
            hover = null;
        }

        void RefreshRoads()
        {
            drawing.Rebuild(roads);
            map.UpdateWoodland(roads);
        }

        void OnGUI()
        {
            string prompt;
            if (hover.HasValue && !RoadNetwork.IsBuildable(hover.Value))
                prompt = "Choose a point inside the survey grid";
            else if (!anchor.HasValue) prompt = "Click a grid point to start";
            else if (hover.HasValue && hover != anchor && !valid) prompt = "A road already connects these points";
            else if (hover.HasValue && hover != anchor)
                prompt = $"Click to build  ·  {new Road(anchor.Value, hover.Value).Length:0} m";
            else prompt = "Click a second point to build";
            if (hud.Draw(prompt, roads.Segments.Count, roads.TotalLength)) Undo();
        }

        void OnDestroy() { map?.Dispose(); drawing?.Dispose(); }
    }
}
