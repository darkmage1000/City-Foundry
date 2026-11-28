using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class RoadHud
    {
        static readonly Color Ink = Tint(0x203b39), Paper = Tint(0xf7f4e7), Mint = Tint(0xa8d9b3);
        GUIStyle title, body, small, darkSmall, darkNumber, footer;
        static float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 1180f, Screen.height / 680f), .42f, 1.6f);
        static float W => Screen.width / Scale;
        static float H => Screen.height / Scale;
        static Rect Brand => new(20, 20, 218, 59);
        static Rect Counter => new(W - 191, 20, 171, 59);
        static Rect Tray => new((W - 492) / 2, H - 110, 492, 68);
        static Rect Hint => new((W - 492) / 2, H - 42, 492, 24);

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
        }

        static void Box(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void RoadIcon(float x, float y, float size, Color back, Color foreground)
        {
            Box(new Rect(x, y, size, size), back);
            float edge = size * .27f;
            Box(new Rect(x + edge, y + 6, 1.7f, size - 12), foreground);
            Box(new Rect(x + size - edge - 2, y + 6, 1.7f, size - 12), foreground);
            for (int i = 0; i < 3; i++) Box(new Rect(x + size * .5f - 1, y + 7 + i * (size - 12) / 3, 2, 4), foreground);
        }

        public bool Draw(string prompt, int count, float length)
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
            GUI.Label(new Rect(r.x + 14, r.y + 6, 145, 16), "ROAD LENGTH", darkSmall);
            GUI.Label(new Rect(r.x + 13, r.y + 20, 145, 32), $"{length:0} m", darkNumber);

            r = Tray;
            Box(r, Ink);
            Box(new Rect(r.x, r.y, r.width, 2), Mint);
            RoadIcon(r.x + 12, r.y + 13, 42, Mint, Ink);
            GUI.Label(new Rect(r.x + 68, r.y + 9, 300, 22), "TWO-LANE ROAD", small);
            GUI.Label(new Rect(r.x + 68, r.y + 30, 335, 27), prompt, body);
            Rect undo = new(r.xMax - 78, r.y + 17, 62, 33);
            bool clicked = false;
            Box(undo, count > 0 ? Mint : Tint(0x38524e));
            GUI.Label(undo, "Undo", count > 0 ? UndoText : footer);
            if (count > 0) clicked = GUI.Button(undo, GUIContent.none, GUIStyle.none);
            r = Hint;
            Box(r, Tint(0x38524e));
            GUI.Label(r, "WASD / arrows   Pan    ·    Middle drag   Pan    ·    Wheel / ±   Zoom    ·    Esc   Cancel", footer);
            GUI.matrix = old;
            return clicked;
        }

        GUIStyle undoText;
        GUIStyle UndoText => undoText ??= Text(14, Ink, true, TextAnchor.MiddleCenter);
    }
}
