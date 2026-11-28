using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class RoadHud
    {
        public enum Action { None, Road, Residential, Commercial, Industrial, Undo }
        static readonly Color Ink = Tint(0x203b39), Paper = Tint(0xf7f4e7), Mint = Tint(0xa8d9b3);
        GUIStyle title, body, small, darkSmall, darkNumber, footer, buttonLight, buttonDark;
        static float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 1180f, Screen.height / 680f), .42f, 1.6f);
        static float W => Screen.width / Scale;
        static float H => Screen.height / Scale;
        static Rect Brand => new(20, 20, 218, 59);
        static Rect Counter => new(W - 393, 20, 373, 59);
        static Rect Tray => new((W - 640) / 2, H - 127, 640, 85);
        static Rect Hint => new((W - 640) / 2, H - 42, 640, 24);

        public bool Covers(Vector3 screenPoint)
        {
            Vector2 pos = new(screenPoint.x / Scale, (Screen.height - screenPoint.y) / Scale);
            return Brand.Contains(pos) || Counter.Contains(pos) || Tray.Contains(pos) || Hint.Contains(pos);
        }

        static GUIStyle Text(int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = align, padding = new RectOffset(0, 0, 0, 0), clipping = TextClipping.Clip
            };
            style.normal.textColor = color;
            return style;
        }

        void Init()
        {
            if (title != null) return;
            title = Text(23, Paper, true);
            small = Text(11, Mint, true);
            body = Text(15, Paper);
            darkSmall = Text(10, Ink, true);
            darkNumber = Text(22, Ink, true);
            footer = Text(12, Paper, false, TextAnchor.MiddleCenter);
            buttonLight = Text(14, Paper, true, TextAnchor.MiddleCenter);
            buttonDark = Text(14, Ink, true, TextAnchor.MiddleCenter);
        }

        static void Box(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        bool ToolButton(Rect rect, string label, bool selected)
        {
            Box(rect, selected ? Mint : Tint(0x38524e));
            GUI.Label(rect, label, selected ? buttonDark : buttonLight);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        public Action Draw(BuildTool tool, string prompt, bool canUndo, float length, LotZoning zoning)
        {
            Init();
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            Rect r = Brand;
            Box(r, Ink);
            Box(new Rect(r.x + 12, r.y + 13, 6, 31), Mint);
            Box(new Rect(r.x + 18, r.y + 13, 21, 6), Mint);
            Box(new Rect(r.x + 18, r.y + 25, 15, 5), Paper);
            GUI.Label(new Rect(r.x + 53, r.y + 6, 160, 29), "City Foundry", title);
            GUI.Label(new Rect(r.x + 54, r.y + 34, 155, 15), "COASTAL SANDBOX", small);

            r = Counter;
            Box(r, Paper);
            GUI.Label(new Rect(r.x + 14, r.y + 6, 112, 16), "ROAD LENGTH", darkSmall);
            GUI.Label(new Rect(r.x + 13, r.y + 20, 112, 32), $"{length:0} m", darkNumber);
            void CountAt(float x, string label, BuildTool use)
            {
                Box(new Rect(x - 12, r.y + 10, 1, 39), Tint(0xd2d8ca));
                GUI.Label(new Rect(x, r.y + 6, 75, 16), label, darkSmall);
                GUI.Label(new Rect(x, r.y + 20, 75, 32), zoning.Count(use).ToString(), darkNumber);
            }
            CountAt(r.x + 124, "HOMES", BuildTool.Residential);
            CountAt(r.x + 209, "SHOPS", BuildTool.Commercial);
            CountAt(r.x + 294, "FACTORIES", BuildTool.Industrial);

            r = Tray;
            Box(r, Ink);
            Box(new Rect(r.x, r.y, r.width, 2), Mint);
            Action action = Action.None;
            if (ToolButton(new Rect(r.x + 12, r.y + 11, 136, 32), "1   Two-lane road", tool == BuildTool.Road)) action = Action.Road;
            if (ToolButton(new Rect(r.x + 153, r.y + 11, 140, 32), "2   Residential", tool == BuildTool.Residential)) action = Action.Residential;
            if (ToolButton(new Rect(r.x + 298, r.y + 11, 120, 32), "3   Business", tool == BuildTool.Commercial)) action = Action.Commercial;
            if (ToolButton(new Rect(r.x + 423, r.y + 11, 115, 32), "4   Industrial", tool == BuildTool.Industrial)) action = Action.Industrial;
            Rect undo = new(r.xMax - 89, r.y + 11, 77, 32);
            if (canUndo)
            {
                if (ToolButton(undo, "Undo   Z", false)) action = Action.Undo;
            }
            else GUI.Label(undo, "Undo   Z", footer);
            GUI.Label(new Rect(r.x + 15, r.y + 48, r.width - 30, 29), prompt, body);
            r = Hint;
            Box(r, Tint(0x38524e));
            GUI.Label(r, "WASD / arrows   Pan    ·    Middle drag   Pan    ·    Wheel / ±   Zoom    ·    Esc   Cancel", footer);
            GUI.matrix = old;
            return action;
        }
    }
}
