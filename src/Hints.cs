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
            public List<Items.Entry> NeedItems = new List<Items.Entry>();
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

            // same and/or order the game uses
            bool ok = true;
            foreach (var c in ev.conditions)
            {
                string need;
                Items.Entry give;
                bool pass = Passes(item, c, out need, out give);
                if (!pass && need != null) t.Needs.Add(need);
                if (!pass && give != null) t.NeedItems.Add(give);
                ok = c.type == SGConditionType.OR ? ok || pass : ok && pass;
            }
            t.Ready = ok;
            if (ok) { t.Needs.Clear(); t.NeedItems.Clear(); }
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

        static bool Passes(Item item, SGCondition c, out string need, out Items.Entry give)
        {
            need = null;
            give = null;
            var bag = Player.Get.inventory;

            var with = c as UseWithObject;
            if (with != null)
            {
                if (string.IsNullOrEmpty(with.obj.id)) { need = "an item"; return false; }
                if (bag.SelectedItem && bag.SelectedItem.name.Contains(with.obj.id)) return true;
                give = Items.Find(with.obj.id);
                string name = give != null ? give.Name : Items.NameOf(with.obj.id);
                bool have = give != null ? Items.Count(give) > 0 : bag.InventoryItems.Any(i => i && i.name.Contains(with.obj.id));
                need = have ? "select the " + name + " in your bag" : "the " + name;
                return false;
            }

            var inv = c as CheckInventory;
            if (inv != null)
            {
                bool have = bag.CheckInventory(inv.item);
                if (have != inv.reversed) return true;
                if (inv.reversed) need = "not while you carry the " + Items.NameOf(inv.item);
                else { give = Items.Find(inv.item); need = "the " + Items.NameOf(inv.item); }
                return false;
            }

            var chapter = c as CheckChapter;
            if (chapter != null)
            {
                if ((Game.Get.CurrentChapter == chapter.chapter) != chapter.ReverseCondition) return true;
                need = (chapter.ReverseCondition ? "not in " : "only in ") + Util.Pretty(chapter.chapter.ToString());
                return false;
            }

            var alive = c as CheckCharacterAlive;
            if (alive != null)
            {
                bool dead = Player.Get.killedCharacters.Contains(alive.obj.id);
                if (dead == (alive.checkType == CheckCharacterAlive.CheckType.Dead)) return true;
                need = Util.Pretty(alive.obj.id) + (dead ? " had to be alive" : " has to die first");
                return false;
            }

            var active = c as CheckGameObject;
            if (active != null)
            {
                var target = Resolve(active.obj);
                if (!target) return true; // what the game does too
                if (target.activeInHierarchy == (active.checkType == CheckGameObject.CheckType.Active)) return true;
                need = active.checkType == CheckGameObject.CheckType.Active
                    ? "the story to reach \"" + Util.Pretty(target.name) + "\""
                    : "\"" + Util.Pretty(target.name) + "\" out of the way";
                return false;
            }

            var used = c as CheckItemUsed;
            if (used != null)
            {
                var target = Resolve(used.usedItem);
                var other = target ? target.GetComponent<Item>() : null;
                if (other && other.itemUsed) return true;
                need = "use the " + Util.Pretty(used.usedItem.id) + " first";
                return false;
            }

            var area = c as CheckArea;
            if (area != null)
            {
                if (area.CheckCondition(item.gameObject)) return true;
                need = "stand in the right spot next to it";
                return false;
            }

            if (c.CheckCondition(item.gameObject)) return true;
            need = "something else first";
            return false;
        }

        static readonly Dictionary<string, GameObject> Known = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, float> RetryAt = new Dictionary<string, float>();

        // SGObject.target searches the whole town every time it finds nothing, so remember the misses
        static GameObject Resolve(SGObject obj)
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
