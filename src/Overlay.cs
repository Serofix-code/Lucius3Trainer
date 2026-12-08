using System.Linq;
using UnityEngine;

namespace Lucius3Trainer
{
    // What shows while you play: the hint panel, the markers and the line with what is switched on
    internal static class Overlay
    {
        public static void Draw(float w, float h, float scale)
        {
            if (!Util.InGame || Util.InCutscene || Game.Get.Menu.activeInHierarchy) return;
            if (Photo.Active) { Photo.Draw(w, h); return; }
            if (Event.current.type == EventType.Repaint) Util.Try("Markers", () => Markers(scale));
            if (Plugin.HintsPanel.Value && !TrainerBehaviour.MenuOpen) Panel(w);
            Status(h);
        }

        static void Status(float h)
        {
            if (DevView.Active) return;
            string text = null;
            if (Freecam.Active)
                text = "Free camera   move keys fly   Space/E up   Ctrl/Q down   Shift fast   Alt slow   wheel speed (" + Plugin.FreecamSpeed.Value.ToString("0.#") + ")   Z/X zoom   T bring Lucius here   " + Plugin.FreecamKey.Value + " stop";
            else if (Noclip.Active)
                text = "Noclip   move keys fly   Space up   Ctrl down   Shift fast   Alt slow   wheel speed (" + Plugin.NoclipSpeed.Value.ToString("0.#") + ")   " + Plugin.NoclipKey.Value + " stop";
            else if (Travel.Holding)
                text = "Loading the area...";
            if (text != null && !TrainerBehaviour.MenuOpen) Bar(h - 36, text);
        }

        public static void Bar(float y, string text)
        {
            var size = Ui.Line.CalcSize(new GUIContent(text));
            var r = new Rect(12, y, Mathf.Min(size.x, 1100) + 18, 24);
            Ui.Fill(r, new Color(0.05f, 0.04f, 0.04f, 0.75f));
            GUI.Label(new Rect(r.x + 8, r.y, r.width, r.height), text, Ui.Line);
        }

        static void Panel(float w)
        {
            GUILayout.BeginArea(new Rect(w - 372, 60, 360, 900));
            GUILayout.BeginVertical(Ui.Panel);
            string mission = Hints.Mission;
            GUILayout.Label(mission.Length > 0 ? mission : "No mission in the notebook right now", Ui.Mission);
            foreach (var task in Hints.Tasks.ToList()) GUILayout.Label("- " + task, Ui.Label);

            if (Plugin.HintsNext.Value)
            {
                var next = Hints.Next(3);
                if (next.Count > 0) GUILayout.Label("Later", Ui.Head);
                foreach (var n in next) GUILayout.Label("- " + n, Ui.Small);
            }

            var ready = Hints.Things.Where(t => t.Ready).Take(6).ToList();
            var locked = Hints.Things.Where(t => !t.Ready && t.Needs.Count > 0).Take(4).ToList();
            if (ready.Count > 0)
            {
                GUILayout.Label("You can do now", Ui.Head);
                foreach (var t in ready) GUILayout.Label(Line(t), Ui.Label);
            }
            if (locked.Count > 0)
            {
                GUILayout.Label("Needs something first", Ui.Head);
                foreach (var t in locked) GUILayout.Label(Line(t), Ui.Label);
            }
            if (ready.Count == 0 && locked.Count == 0) GUILayout.Label("Nothing to use within " + Plugin.HintRange.Value.ToString("0") + " m", Ui.Small);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        public static string Line(Hints.Thing t)
        {
            string s = (t.Ready ? "<color=#7ed378>" : "<color=#f0a854>") + t.Name + "</color>  " + t.Dist.ToString("0") + " m";
            if (t.Ready) s += "  <color=#a0948c>" + t.Action + (string.IsNullOrEmpty(t.Leads) ? "" : ", " + t.Leads) + "</color>";
            else s += "  <color=#a0948c>needs " + string.Join(" and ", t.Needs.ToArray()) + "</color>";
            if (t.Order != null) s += "  <color=#78bef0>order: " + t.Order + "</color>";
            return s;
        }

        static void Markers(float scale)
        {
            var cam = Camera.main;
            if (!cam) return;

            bool hints = Plugin.Esp.Value || Plugin.HintsPanel.Value;
            if (hints && Game.Get.currentTarget != Vector3.zero)
                Mark(cam, scale, Game.Get.currentTarget + Vector3.up, "Objective", Ui.Blue, 9f);

            if (Plugin.Esp.Value)
                foreach (var t in Hints.Things)
                {
                    if (!t.Item || (!t.Ready && !Plugin.EspBlocked.Value)) continue;
                    string text = t.Order != null ? t.Name + " (" + t.Order + ")" : t.Name;
                    Mark(cam, scale, t.Item.transform.position, text, t.Ready ? Ui.Green : Ui.Orange, 6f);
                }

            if (Plugin.EspPeople.Value)
            {
                Travel.RefreshLists(false);
                Vector3 eye = Hints.Eye;
                foreach (var c in Travel.People)
                    if (c && (c.transform.position - eye).sqrMagnitude < 150f * 150f)
                        Mark(cam, scale, c.transform.position + Vector3.up * 1.9f, Util.Pretty(c.name), Ui.Text, 5f);
            }
        }

        static void Mark(Camera cam, float scale, Vector3 world, string text, Color color, float size)
        {
            Vector3 p = cam.WorldToScreenPoint(world);
            if (p.z < 0.3f) return;
            float x = p.x / scale, y = (Screen.height - p.y) / scale;
            Ui.Fill(new Rect(x - size / 2 - 1, y - size / 2 - 1, size + 2, size + 2), Color.black);
            Ui.Fill(new Rect(x - size / 2, y - size / 2, size, size), color);
            text += "  " + Vector3.Distance(Hints.Eye, world).ToString("0") + " m";
            var r = new Rect(x - 150, y + size / 2 + 2, 300, 18);
            Ui.Mark.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, Ui.Mark);
            Ui.Mark.normal.textColor = color;
            GUI.Label(r, text, Ui.Mark);
        }
    }
}
