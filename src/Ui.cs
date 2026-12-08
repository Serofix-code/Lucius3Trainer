using System;
using UnityEngine;

namespace Lucius3Trainer
{
    internal static class Ui
    {
        public static readonly Color Text = new Color32(236, 228, 220, 255);
        public static readonly Color Dim = new Color32(160, 148, 140, 255);
        public static readonly Color Red = new Color32(196, 44, 36, 255);
        public static readonly Color Green = new Color32(126, 211, 120, 255);
        public static readonly Color Orange = new Color32(240, 168, 84, 255);
        public static readonly Color Blue = new Color32(120, 190, 240, 255);

        public static GUIStyle Window, Title, Label, Small, Head, Button, Danger, Tab, TabOn, Row, On, Off, Field, Panel, Mark, Mission, Line, Choice, Tiny;
        static GUIStyle _bar, _thumb;
        static Texture2D _white;

        static Texture2D Solid(Color32 c)
        {
            var t = new Texture2D(1, 1, TextureFormat.ARGB32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        static GUIStyle Make(int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var s = new GUIStyle { fontSize = size, alignment = anchor, richText = true, font = GUI.skin.font };
            s.normal.textColor = color;
            return s;
        }

        static GUIStyle MakeButton(Color32 normal, Color32 hover, Color text, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var s = Make(13, text, anchor);
            s.normal.background = Solid(normal);
            s.hover.background = s.active.background = Solid(hover);
            s.hover.textColor = s.active.textColor = Color.white;
            s.padding = new RectOffset(10, 10, 5, 5);
            s.margin = new RectOffset(2, 2, 2, 2);
            return s;
        }

        // Needs to run inside OnGUI. Textures can get lost on a level change, so check for that too.
        public static void Init()
        {
            if (Window != null && _white) return;
            _white = Solid(Color.white);

            Window = new GUIStyle();
            Window.normal.background = Solid(new Color32(18, 13, 13, 245));
            Panel = new GUIStyle { padding = new RectOffset(12, 12, 10, 10) };
            Panel.normal.background = Solid(new Color32(14, 10, 10, 205));

            Title = Make(16, Text);
            Title.fontStyle = FontStyle.Bold;
            Label = Make(13, Text);
            Label.wordWrap = true;
            Label.margin = new RectOffset(2, 2, 2, 2);
            Line = Make(13, Text);
            Mission = new GUIStyle(Label) { fontSize = 14, fontStyle = FontStyle.Bold };
            Small = Make(12, Dim);
            Small.wordWrap = true;
            Small.margin = new RectOffset(2, 2, 0, 4);
            Tiny = Make(10, Dim, TextAnchor.MiddleLeft);
            Tiny.clipping = TextClipping.Clip;
            Head = Make(14, Text);
            Head.fontStyle = FontStyle.Bold;
            Head.margin = new RectOffset(2, 2, 12, 5);

            Button = MakeButton(new Color32(52, 40, 38, 255), new Color32(84, 58, 54, 255), Text);
            Danger = MakeButton(new Color32(96, 28, 24, 255), new Color32(150, 38, 32, 255), Text);
            On = MakeButton(Red, new Color32(220, 66, 56, 255), Color.white);
            On.fontStyle = FontStyle.Bold;
            Off = MakeButton(new Color32(44, 36, 35, 255), new Color32(84, 58, 54, 255), Dim);
            Choice = new GUIStyle(Off);
            Choice.onNormal.background = Choice.onHover.background = Choice.onActive.background = On.normal.background;
            Choice.onNormal.textColor = Choice.onHover.textColor = Choice.onActive.textColor = Color.white;
            Tab = MakeButton(new Color32(26, 19, 19, 255), new Color32(60, 40, 38, 255), Dim, TextAnchor.MiddleLeft);
            Tab.fontSize = 14;
            Tab.padding = new RectOffset(14, 8, 9, 9);
            Tab.margin = new RectOffset(0, 0, 0, 2);
            TabOn = new GUIStyle(Tab);
            TabOn.normal.background = TabOn.hover.background = TabOn.active.background = Solid(Red);
            TabOn.normal.textColor = Color.white;

            Row = new GUIStyle { padding = new RectOffset(10, 8, 6, 6), margin = new RectOffset(0, 0, 0, 3) };
            Row.normal.background = Solid(new Color32(30, 23, 22, 255));

            Field = Make(13, Text);
            Field.normal.background = Field.hover.background = Field.focused.background = Solid(new Color32(40, 32, 31, 255));
            Field.focused.textColor = Color.white;
            Field.padding = new RectOffset(8, 8, 5, 5);
            Field.margin = new RectOffset(2, 2, 2, 2);
            Field.clipping = TextClipping.Clip;

            _bar = new GUIStyle { fixedHeight = 6, margin = new RectOffset(4, 4, 11, 8) };
            _bar.normal.background = Solid(new Color32(62, 48, 46, 255));
            _thumb = new GUIStyle { fixedHeight = 6, fixedWidth = 12, overflow = new RectOffset(0, 0, 4, 4) };
            _thumb.normal.background = _thumb.hover.background = _thumb.active.background = Solid(Red);

            Mark = Make(12, Color.white, TextAnchor.UpperCenter);
            Mark.richText = false;
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        public static void Header(string text) => GUILayout.Label(text, Head);

        // One line with a name, what it does and an on/off button. Returns the new value.
        public static bool Toggle(string name, string info, bool value, KeyCode key = KeyCode.None)
        {
            GUILayout.BeginHorizontal(Row);
            GUILayout.BeginVertical();
            GUILayout.Label(key == KeyCode.None ? name : name + "   <color=#a0948c>" + key + "</color>", Label);
            if (!string.IsNullOrEmpty(info)) GUILayout.Label(info, Small);
            GUILayout.EndVertical();
            GUILayout.Space(8);
            if (GUILayout.Button(value ? "ON" : "OFF", value ? On : Off, GUILayout.Width(58), GUILayout.Height(28))) value = !value;
            GUILayout.EndHorizontal();
            return value;
        }

        public static float Slider(string name, float value, float min, float max, float normal, string format = "0.0x")
        {
            GUILayout.BeginHorizontal(Row);
            GUILayout.Label(name, Label, GUILayout.Width(150));
            float next = GUILayout.HorizontalSlider(value, min, max, _bar, _thumb);
            GUILayout.Label(next.ToString(format), Label, GUILayout.Width(52));
            if (GUILayout.Button("Reset", Button, GUILayout.Width(58))) next = normal;
            GUILayout.EndHorizontal();
            return next;
        }

        public static bool Btn(string text, float width = 0)
            => width > 0 ? GUILayout.Button(text, Button, GUILayout.Width(width)) : GUILayout.Button(text, Button);

        // Asks for a second click within three seconds
        static string _armed;
        static float _armedUntil;

        public static bool Confirm(string id, string text, float width)
        {
            bool armed = _armed == id && Time.unscaledTime < _armedUntil;
            if (!GUILayout.Button(armed ? "Sure?" : text, armed ? Danger : Button, GUILayout.Width(width))) return false;
            if (armed) { _armed = null; return true; }
            _armed = id;
            _armedUntil = Time.unscaledTime + 3f;
            return false;
        }

        public static void Icon(Sprite sprite, float size)
        {
            Rect r = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            if (!sprite || !sprite.texture || Event.current.type != EventType.Repaint) return;
            Rect t = sprite.textureRect;
            GUI.DrawTextureWithTexCoords(r, sprite.texture, new Rect(t.x / sprite.texture.width, t.y / sprite.texture.height, t.width / sprite.texture.width, t.height / sprite.texture.height));
        }
    }
}
