using System.Collections.Generic;
using UnityEngine;

namespace Codebreaker
{
    /// <summary>Small immediate-mode drawing vocabulary, scaled by the game to a 1600x900 canvas.</summary>
    public sealed class FieldUI
    {
        public static readonly Color Ink = Hex("071511");
        public static readonly Color Panel = Hex("18231C");
        public static readonly Color Line = Hex("3D493A");
        public static readonly Color Paper = Hex("E9E4CF");
        public static readonly Color Muted = Hex("A3AD97");
        public static readonly Color Amber = Hex("D5B574");
        public static readonly Color Green = Hex("A2D6A7");
        public static readonly Color Red = Hex("CF8B73");
        public readonly Font Sans, Mono, Serif;
        private readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
        public GUIStyle InputStyle { get; }
        public GUIStyle CodeStyle { get; }
        public GUIStyle OutputStyle { get; }

        public FieldUI()
        {
            Sans = Resources.Load<Font>("Fonts/Sans");
            Mono = Resources.Load<Font>("Fonts/Mono");
            Serif = Resources.Load<Font>("Fonts/Serif");
            InputStyle = new GUIStyle()
            {
                font = Mono, fontSize = 16, padding = new RectOffset(6, 6, 5, 5),
                normal = { textColor = Green, background = null },
                focused = { textColor = Green, background = null },
                hover = { textColor = Green, background = null },
                active = { textColor = Green, background = null },
                border = new RectOffset(), wordWrap = false
            };
            CodeStyle = new GUIStyle(InputStyle)
            {
                fontSize = 14, padding = new RectOffset(4, 4, 4, 4), wordWrap = false,
                normal = { textColor = Green }, focused = { textColor = Green }
            };
            OutputStyle = new GUIStyle(CodeStyle)
            { fontSize = 14, padding = new RectOffset(0, 8, 0, 0), wordWrap = true };
        }

        public static Color Hex(string hex)
        { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        public static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Border(Rect r, Color c, float width = 1)
        {
            Fill(new Rect(r.x, r.y, r.width, width), c);
            Fill(new Rect(r.x, r.yMax - width, r.width, width), c);
            Fill(new Rect(r.x, r.y, width, r.height), c);
            Fill(new Rect(r.xMax - width, r.y, width, r.height), c);
        }

        public static void Card(Rect rect, float alpha = 1f)
        {
            var color = Panel; color.a = alpha;
            Fill(rect, color);
            Border(rect, Line);
        }

        public GUIStyle Style(int size, Color color, Font font = null, bool wrap = false,
            TextAnchor align = TextAnchor.UpperLeft)
        {
            font = font != null ? font : Sans;
            string key = size + "/" + color + "/" + font.name + "/" + wrap + "/" + align;
            if (styles.TryGetValue(key, out var style)) return style;
            style = new GUIStyle(GUI.skin.label)
            {
                font = font, fontSize = size, wordWrap = wrap, alignment = align,
                padding = new RectOffset(), margin = new RectOffset(), richText = false,
                normal = { textColor = color }
            };
            styles[key] = style;
            return style;
        }

        public void Text(Rect rect, string text, int size = 16, Color? color = null,
            Font font = null, bool wrap = false, TextAnchor align = TextAnchor.UpperLeft) =>
            GUI.Label(rect, text, Style(size, color ?? Paper, font, wrap, align));

        public void Tag(float x, float y, string text, Color? color = null) =>
            Text(new Rect(x, y, 1000, 22), text, 12, color ?? Amber, Mono);

        public bool Button(Rect rect, string text, bool primary = false, bool enabled = true)
        {
            bool hover = rect.Contains(Event.current.mousePosition) && enabled;
            Fill(rect, !enabled ? Hex("222A23") : primary ? (hover ? Hex("E2C88F") : Amber)
                : hover ? Hex("354234") : Hex("253128"));
            Border(rect, enabled ? primary ? Amber : Line : Hex("303A30"));
            Color foreground = !enabled ? Hex("697361") : primary ? Ink : Paper;
            bool old = GUI.enabled;
            GUI.enabled = old && enabled;
            bool clicked = GUI.Button(rect, text, Style(14, foreground, Mono, false, TextAnchor.MiddleCenter));
            GUI.enabled = old;
            return clicked;
        }

        public static void Wire(Vector2 a, Vector2 b, Color color, float thickness = 2)
        {
            Matrix4x4 matrix = GUI.matrix;
            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(a.x, a.y, 0),
                Quaternion.Euler(0, 0, angle), Vector3.one);
            Fill(new Rect(0, -thickness / 2, Vector2.Distance(a, b), thickness), color);
            GUI.matrix = matrix;
        }

        public static void Grid(Rect rect, float spacing = 32)
        {
            var c = new Color(0.6f, 0.7f, 0.5f, 0.045f);
            for (float x = rect.x; x < rect.xMax; x += spacing) Fill(new Rect(x, rect.y, 1, rect.height), c);
            for (float y = rect.y; y < rect.yMax; y += spacing) Fill(new Rect(rect.x, y, rect.width, 1), c);
        }
    }
}
