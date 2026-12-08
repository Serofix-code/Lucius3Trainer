using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Lucius3Trainer
{
    // Reads the conditions on everything you can interact with, so it can say what works right now
    // and what the other things are waiting for.
    internal static class Hints
    {
        public class Thing
        {
            public Item Item;
            public string Name, Action, Leads;
            public bool Ready;
            public List<string> Needs = new List<string>();
            public List<Story.Fix> Fixes; // what would make it work, null when the trainer can't
            public string Order; // place in a "use these in the right order" lock
            public float Dist;
        }

        public static readonly List<Thing> Things = new List<Thing>();
        static float _nextScan;

        static readonly AccessTools.FieldRef<UsageLock, int> LockIndex = AccessTools.FieldRefAccess<UsageLock, int>("currentIndex");

        public static Vector3 Eye => Freecam.Active && Camera.main ? Camera.main.transform.position
            : Player.Get.BirdPlayer ? Player.Get.BirdPlayer.transform.position : Player.Get.transform.position;

        public static void Update(bool wanted)
        {
            if (!wanted || !Util.InGame) { if (Things.Count > 0) Things.Clear(); return; }
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + 1f;
            Util.Try("Hints", Scan);
        }

        public static void Rescan() => _nextScan = 0f;

        static void Scan()
        {
            Things.Clear();
            Vector3 eye = Eye;
            float range = Plugin.HintRange.Value;

            var order = new Dictionary<Item, string>();
            foreach (var l in Object.FindObjectsOfType<UsageLock>())
            {
                int done = LockIndex(l);
                for (int i = 0; i < l.usageItems.Count; i++)
                    if (l.usageItems[i] && !order.ContainsKey(l.usageItems[i]))
                        order.Add(l.usageItems[i], (i + 1) + " of " + l.usageItems.Count + (i == done ? ", use this now" : i < done ? ", done" : ""));
            }

            foreach (var item in Object.FindObjectsOfType<Item>())
            {
                if (!item.targetable || (item.itemUsed && !item.ReUsable)) continue;
                float dist = Vector3.Distance(eye, item.transform.position);
                if (dist > range) continue;

                Thing best = null;
                foreach (var ev in item.events)
                {
                    if (!ev.enabled || ev.type == TargetType.None || ev.type == TargetType.Inspect) continue;
                    var t = Check(item, ev);
                    if (best == null || (t.Ready && !best.Ready)) best = t;
                    if (best.Ready) break;
                }
                if (best == null) continue;
                best.Dist = dist;
                order.TryGetValue(item, out best.Order);
                Things.Add(best);
            }
            Things.Sort((a, b) => a.Ready != b.Ready ? (a.Ready ? -1 : 1) : a.Dist.CompareTo(b.Dist));
        }

        static Thing Check(Item item, SGEvent ev)
        {
            var t = new Thing { Item = item, Name = Items.NameOf(item.name) };
            t.Action = Util.Tr(ev.ButtonText);
            if (t.Action.Length == 0) t.Action = ActionName(ev.type);
            if (ev.result != null && ev.result.type == ResultTypes.Cutscene) t.Leads = Util.Pretty(ev.result.CutsceneName);
            else if (ev.result != null && ev.result.type == ResultTypes.Inventory) t.Leads = "goes in your bag";

            var needs = ev.conditions.Select(c => Passes(item, c)).ToList();
            t.Ready = Story.Ready(needs);
            if (t.Ready) return t;
            t.Needs = needs.Where(n => !n.Pass && n.Text != null).Select(n => n.Text).ToList();
            t.Fixes = Story.Solve(needs);
            return t;
        }

        static string ActionName(TargetType type)
        {
            switch (type)
            {
                case TargetType.Telek: return "Telekinesis";
                case TargetType.Combustion: return "Combustion";
                case TargetType.Mindcontrol: return "Mind control";
                case TargetType.UseWithObject: return "Use an item on it";
                default: return "Use";
            }
        }

        static Story.Need Passes(Item item, SGCondition c)
        {
            var n = new Story.Need { Or = c.type == SGConditionType.OR, Text = "something else first" };
            var bag = Player.Get.inventory;

            var with = c as UseWithObject;
            if (with != null)
            {
                n.Text = "an item";
                if (string.IsNullOrEmpty(with.obj.id)) return n;
                n.Pass = bag.SelectedItem && bag.SelectedItem.name.Contains(with.obj.id);
                var entry = Items.Find(with.obj.id);
                string name = entry != null ? entry.Name : Items.NameOf(with.obj.id);
                bool have = entry != null ? Items.Count(entry) > 0 : bag.InventoryItems.Any(i => i && i.name.Contains(with.obj.id));
                n.Text = have ? "you to hold the " + name : "the " + name;
                if (entry != null) n.Fix = Story.ItemFix(entry, true);
                return n;
            }

            var inv = c as CheckInventory;
            if (inv != null)
            {
                n.Pass = bag.CheckInventory(inv.item) != inv.reversed;
                n.Text = (inv.reversed ? "you not to carry the " : "the ") + Items.NameOf(inv.item);
                var entry = Items.Find(inv.item);
                if (entry != null && !inv.reversed) n.Fix = Story.ItemFix(entry, false);
                return n;
            }

            var chapter = c as CheckChapter;
            if (chapter != null)
            {
                n.Pass = (Game.Get.CurrentChapter == chapter.chapter) != chapter.ReverseCondition;
                n.Text = (chapter.ReverseCondition ? "any chapter but " : "") + Util.Pretty(chapter.chapter.ToString());
                return n;
            }

            var alive = c as CheckCharacterAlive;
            if (alive != null)
            {
                bool dead = alive.checkType == CheckCharacterAlive.CheckType.Dead;
                n.Pass = Player.Get.killedCharacters.Contains(alive.obj.id) == dead;
                n.Text = Util.Pretty(alive.obj.id) + (dead ? " to die first" : " to be alive");
                n.Fix = Story.DeathFix(alive.obj.id, dead);
                return n;
            }

            var active = c as CheckGameObject;
            if (active != null)
            {
                bool on = active.checkType == CheckGameObject.CheckType.Active;
                var target = Resolve(active.obj);
                if (!target) { n.Pass = true; return n; } // what the game does too
                n.Pass = target.activeInHierarchy == on;
                n.Text = "\"" + Util.Pretty(target.name) + "\"" + (on ? "" : " not done yet");
                n.Fix = Story.SwitchFix(target, on);
                return n;
            }

            var used = c as CheckItemUsed;
            if (used != null)
            {
                var target = Resolve(used.usedItem);
                var other = target ? target.GetComponent<Item>() : null;
                n.Pass = other && other.itemUsed;
                n.Text = "the " + Util.Pretty(used.usedItem.id) + " used first";
                if (other) n.Fix = new Story.Fix { Text = "Count " + Util.Pretty(other.name) + " as used", Changes = true, Do = () => other.itemUsed = true };
                return n;
            }

            n.Pass = c.CheckCondition(item.gameObject);
            if (c is CheckArea) n.Text = "you to stand in the right spot next to it";
            return n;
        }

        static readonly Dictionary<string, GameObject> Known = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, float> RetryAt = new Dictionary<string, float>();

        // SGObject.target searches the whole town every time it finds nothing, so remember the misses
        public static GameObject Resolve(SGObject obj)
        {
            if (obj == null) return null;
            if (obj._targ) return obj._targ;
            if (string.IsNullOrEmpty(obj.id)) return null;
            GameObject go;
            if (Known.TryGetValue(obj.id, out go) && go) return go;
            float retry;
            if (RetryAt.TryGetValue(obj.id, out retry) && Time.unscaledTime < retry) return null;
            go = obj.FindFromWorldObjects(obj.id);
            if (go) Known[obj.id] = go;
            RetryAt[obj.id] = Time.unscaledTime + 20f;
            return go;
        }

        // ---- the notebook ----

        public static string Mission => Notebook.Get ? Util.Highlight(Util.Tr(Notebook.Get.MissionTitle)) : "";

        public static IEnumerable<string> Tasks => Notebook.Get
            ? Notebook.Get.MainTasks.Select(t => Util.Highlight(Util.Tr(t)))
            : Enumerable.Empty<string>();

        // Everything the notebook will still say in this chapter: the rest of this mission, then the next ones
        public static List<string> Next(int max)
        {
            var list = new List<string>();
            var book = Notebook.Get;
            if (!book || book.NotebookSaveData == null) return list;
            var chapter = book.NotebookSaveData.chapterlist.Find(c => c.id == Game.Get.CurrentChapter.ToString());
            if (chapter == null) return list;
            int at = chapter.missions.FindIndex(m => m.text == book.MissionTitle);
            if (at < 0) return list;

            int last = chapter.missions[at].objectives.FindLastIndex(o => book.MainTasks.Contains(o.text));
            for (int i = last + 1; i < chapter.missions[at].objectives.Count; i++) list.Add(chapter.missions[at].objectives[i].text);
            for (int i = at + 1; i < chapter.missions.Count; i++)
            {
                list.Add(chapter.missions[i].text);
                list.AddRange(chapter.missions[i].objectives.Select(o => o.text));
            }
            return list.Where(s => !string.IsNullOrEmpty(s) && s.Trim().Length > 0).Take(max).Select(s => Util.Highlight(Util.Tr(s))).ToList();
        }
    }
}
