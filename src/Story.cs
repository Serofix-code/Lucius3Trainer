using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Lucius3Trainer
{
    // The game remembers its story as empty objects under "GameProgress" that are on or off (BoatReady, MayorIsDead, ...)
    // and as a list of people who died. Both are saved with the game, so changing them here is what the story itself does.
    internal static class Story
    {
        // One thing that makes a requirement true
        public class Fix
        {
            public string Text;
            public Action Do;
            public bool Changes; // the story, not only your bag
        }

        // ---- steps ----

        public class Step
        {
            public string Name, Group;
            public GameObject Object;
        }

        static Transform _root;
        static readonly List<Step> _steps = new List<Step>();

        static Transform Root
        {
            get
            {
                if (_root) return _root;
                var go = GameObject.Find("GameProgress");
                return _root = go ? go.transform : null;
            }
        }

        public static List<Step> Steps
        {
            get
            {
                if (_steps.Count > 0 && _steps[0].Object) return _steps;
                _steps.Clear();
                if (!Root) return _steps;
                foreach (Transform group in Root)
                    foreach (Transform t in group)
                        if (!t.name.StartsWith("Achievement"))
                            _steps.Add(new Step { Name = Util.Pretty(t.name.Replace(group.name + "_", "")), Group = group.name == "Always" ? "Any chapter" : Util.Pretty(group.name), Object = t.gameObject });
                return _steps;
            }
        }

        public static GameObject Find(string group, string name)
        {
            var t = Root ? Root.Find(group + "/" + name) : null;
            return t ? t.gameObject : null;
        }

        // True while the trainer changes something itself: that should not unlock achievements
        public static bool Quiet { get; private set; }

        static void Switch(GameObject go, bool on)
        {
            Quiet = true;
            try
            {
                if (on && Root && go.transform.IsChildOf(Root))
                    for (var t = go.transform.parent; t && t != Root; t = t.parent) t.gameObject.SetActive(true);
                go.SetActive(on);
            }
            finally { Quiet = false; }
        }

        public static Fix SwitchFix(GameObject go, bool on)
            => new Fix { Text = (on ? "Turn on " : "Turn off ") + Util.Pretty(go.name), Changes = true, Do = () => Switch(go, on) };

        public static Fix DeathFix(string id, bool dead) => new Fix
        {
            Text = "Count " + Util.Pretty(id) + (dead ? " as dead" : " as alive"),
            Changes = true,
            Do = () =>
            {
                var list = Player.Get.killedCharacters;
                list.RemoveAll(n => n == id);
                if (dead) list.Add(id);
            }
        };

        public static Fix ItemFix(Items.Entry e, bool hold)
        {
            bool have = Items.Count(e) > 0;
            return new Fix
            {
                Text = (have ? "Hold " : "Give ") + e.Name,
                Do = () =>
                {
                    if (Items.Count(e) == 0) Items.Give(e, true);
                    if (hold) Items.Select(e);
                }
            };
        }

        static float _copied = -1000f;

        public static void Run(string what, List<Fix> fixes)
        {
            if (!Util.InGame || Util.InCutscene) { TrainerBehaviour.Toast("Not during a cutscene"); return; }
            if (fixes.Any(f => f.Changes) && Time.unscaledTime - _copied > 300f)
            {
                if (!Saves.Copy("Before " + what)) return;
                _copied = Time.unscaledTime;
            }
            foreach (var f in fixes) f.Do();
            Items.SaveBag();
            Hints.Rescan();
            _nextSpots = 0f;
            TrainerBehaviour.Toast(string.Join(", ", fixes.Select(f => f.Text).ToArray()) + ": done");
        }

        // ---- requirements ----

        public class Need
        {
            public bool Pass, Or;
            public string Text;
            public Fix Fix;
        }

        public static bool Ready(List<Need> needs)
        {
            bool ok = true;
            foreach (var n in needs) ok = n.Or ? ok || n.Pass : ok && n.Pass; // the order the game uses
            return ok;
        }

        // The fewest changes that make it work, or null when one of them can't be done.
        // Everything before an "or" stops mattering once that one is true, and later ones only matter when nothing before them is.
        public static List<Fix> Solve(List<Need> needs)
        {
            List<Fix> best = null;
            for (int start = 0; start < needs.Count; start++)
            {
                if (start > 0 && !needs[start].Or) continue;
                var open = needs.Where((n, i) => i >= start && !n.Pass && (i == start || !n.Or)).ToList();
                if (open.Any(n => n.Fix == null) || (best != null && best.Count <= open.Count)) continue;
                best = open.Select(n => n.Fix).ToList();
            }
            return best;
        }

        // ---- spots ----

        // Places where the story goes on when you walk in
        public class Spot
        {
            public Trigger Trigger;
            public string Name;
            public bool Scene; // plays one, instead of only putting people in place
            public List<string> People;
            public bool Ready;
            public List<string> Needs;
            public List<Fix> Fixes;
            public Vector3 Pos;
        }

        public static readonly List<Spot> Spots = new List<Spot>();
        static float _nextSpots;

        public static void RefreshSpots()
        {
            if (Time.unscaledTime < _nextSpots) return;
            _nextSpots = Time.unscaledTime + 2f;
            Spots.Clear();
            if (!Util.InGame) return;
            foreach (var t in UnityEngine.Object.FindObjectsOfType<Trigger>())
            {
                if (t.triggered) continue;
                var scene = t.results.FirstOrDefault(r => r.type == ResultTypes.Cutscene && !string.IsNullOrEmpty(r.CutsceneName) && !r.CutsceneName.StartsWith("Environment"));
                var people = t.results.Where(r => r.type == ResultTypes.MoveObjectToTransform && r.Owner != null).Select(r => r.Owner.id).ToList();
                if (scene != null) people.AddRange(Cast.Of(scene.CutsceneName));
                if (scene == null && people.Count == 0) continue;
                if (t.conditions.Any(c => c.type == SGTriggerCondition.TriggerConditionType.CheckChapter && c.chapter != Game.Get.CurrentChapter)) continue;
                var needs = t.conditions.Select(c => Check(c)).ToList();
                var box = t.GetComponent<BoxCollider>();
                Spots.Add(new Spot
                {
                    Trigger = t,
                    Name = Util.Pretty(scene != null ? scene.CutsceneName : t.name),
                    Scene = scene != null,
                    People = people,
                    Ready = Ready(needs),
                    Needs = needs.Where(n => !n.Pass).Select(n => n.Text).ToList(),
                    Fixes = Solve(needs),
                    Pos = box ? t.transform.TransformPoint(box.center) : t.transform.position
                });
            }
            Vector3 me = Player.Get.transform.position;
            Spots.Sort((a, b) => a.Ready != b.Ready ? (a.Ready ? 1 : -1) : (a.Pos - me).sqrMagnitude.CompareTo((b.Pos - me).sqrMagnitude));
        }

        // Where the story would put someone who is not in town yet. Spots that work every time are only there to place people.
        public static Spot WhereIs(string person)
        {
            if (Player.Get.killedCharacters.Contains(person)) return null;
            return Spots.Where(s => s.Ready && s.Trigger && s.People.Contains(person)).OrderBy(s => s.Trigger.repeatable ? 0 : 1).ThenBy(s => s.Name, StringComparer.Ordinal).FirstOrDefault();
        }

        static Need Check(SGTriggerCondition c)
        {
            var need = new Need { Text = "something else first" };
            string id = c.target != null ? c.target.id : null;
            switch (c.type)
            {
                case SGTriggerCondition.TriggerConditionType.GameObjectActive:
                case SGTriggerCondition.TriggerConditionType.GameObjectUnactive:
                    bool on = c.type == SGTriggerCondition.TriggerConditionType.GameObjectActive;
                    var go = Hints.Resolve(c.target);
                    need.Text = "\"" + Util.Pretty(id) + "\"" + (on ? "" : " not done yet");
                    if (!go) break; // the game wants it to exist
                    need.Pass = go.activeInHierarchy == on;
                    need.Fix = SwitchFix(go, on);
                    break;
                case SGTriggerCondition.TriggerConditionType.CheckChapter:
                    need.Pass = Game.Get.CurrentChapter == c.chapter;
                    need.Text = Util.Pretty(c.chapter.ToString());
                    break;
                case SGTriggerCondition.TriggerConditionType.CheckInventory:
                case SGTriggerCondition.TriggerConditionType.CheckNoInventory:
                    bool want = c.type == SGTriggerCondition.TriggerConditionType.CheckInventory;
                    need.Pass = Player.Get.inventory.CheckInventory(id) == want;
                    need.Text = (want ? "the " : "you not to carry the ") + Items.NameOf(id);
                    var entry = Items.Find(id);
                    if (entry != null && want) need.Fix = ItemFix(entry, false);
                    break;
                case SGTriggerCondition.TriggerConditionType.CheckDead:
                case SGTriggerCondition.TriggerConditionType.CheckAlive:
                    bool dead = c.type == SGTriggerCondition.TriggerConditionType.CheckDead;
                    need.Pass = Player.Get.killedCharacters.Contains(id) == dead;
                    need.Text = Util.Pretty(id) + (dead ? " to die first" : " to be alive");
                    need.Fix = DeathFix(id, dead);
                    break;
                default:
                    need.Pass = true;
                    break;
            }
            return need;
        }
    }
}
