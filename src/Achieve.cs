using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Steamworks;
using UnityEngine;

namespace Lucius3Trainer
{
    // The 36 Steam achievements: unlock one directly, or start the part of the game that earns it.
    // Most come from one cutscene. The rest are counters in the save, which Start brings to one short of the goal.
    internal static class Achieve
    {
        public class Goal
        {
            public string Id, Name, Info;
            public string How;            // what Start does
            public Func<string> Progress;
            public Action Start;
            public bool NotInChapter6;    // the game does not count it there, everybody dies in that one
            public bool Done;
        }

        static Statistics.StatsObject Stats => Statistics.Get.statsObject;

        public static readonly List<Goal> Goals = new List<Goal>
        {
            Scene(1, "Student of the game", "Finish the tutorial", "Cutscene008_TitleSequence"),
            Scene(2, "Meet & Greet", "Finish the introduction", "Cutscene019_LeavingTheParty"),
            Scene(3, "Crowned horseman", "Finish chapter 1", "Cutscene049_Chapter1Ends"),
            Scene(4, "Thy sword, thy preach", "Finish chapter 2", "Cutscene063_TheyHangUpThePreacher"),
            Scene(5, "The scale is even", "Finish chapter 3", "Cutscene076_HangingThirdHorseman"),
            Scene(6, "Death is a game we all play", "Finish chapter 4", "Cutscene103_HangingBanter"),
            Scene(8, "Punished by the devil", "Finish chapter 5", "Cutscene145_AshesToAshes"),
            Scene(9, "From home to home", "Finish chapter 6", "Cutscene152_ElevatorRide"),
            Scene(10, "No sympathy for the devil", "Finish chapter 7", "Cutscene154_StabTheDevil"),
            Bobbleheads(11, "What! These things again?", 1),
            Bobbleheads(12, "There better be cake after these", 12),
            Bobbleheads(13, "Is there any point to these?", 30),
            Bobbleheads(14, "Last one! Where's the cake?", 66),
            Deaths(15, "True Grit", "2 deaths by hanging", () => Stats.hung, 2,
                new Part("Cutscene075_KillingTheJudge", "Judge"), new Part("Cutscene086_KillingGary", "GaryFreeman")),
            new Goal { Id = "ACH_16", Name = "Burn mother... Burn", Info = "Incinerate 8 people", How = "Starts the fight in the church", Progress = () => Math.Min(8, Stats.incinirated.Count) + " of 8",
                Start = () => { Trim(Stats.incinirated, 0); Play("Cutscene144_InsideTheChurch"); } },
            new Goal { Id = "ACH_17", Name = "Okay. Enough with the monologues!", Info = "Skip Gabriel's long monologue", How = "Plays the scene. Skip it yourself", Start = Monologue },
            new Goal { Id = "ACH_18", Name = "...and they say magicians don't tip!", Info = "Get 4 tips from the Sultan", How = "Takes you to the Sultan for the last tip", Progress = () => Math.Min(4, Stats.tips) + " of 4", Start = () => Sultan(3) },
            new Goal { Id = "ACH_19", Name = "I wish I was big", Info = "Get a tip from the Sultan", How = "Takes you to the Sultan, who gives you one", Start = () => Sultan(0) },
            new Goal { Id = "ACH_20", Name = "The language shall remain dead", Info = "Get 3 Latin hints", How = "Plays the next hint", Progress = () => Math.Min(3, Stats.latinHints) + " of 3", Start = Latin },
            new Goal { Id = "ACH_21", Name = "Run Lola, Run!", Info = "Make Samantha run for 30 seconds", How = "Takes you to her. Touch her to start playing tag, then keep running. Rounds add up", Start = Tag },
            Deaths(22, "No child's play", "The five children", () => Stats.children, 5,
                new Part("Cutscene118_KillingTheFreemanKids", "JamieFreeman", "WilliamFreeman", "DaveFreeman"), new Part("Cutscene124_SheFallsDownTheWell", "SamanthaMorgan"), new Part("Cutscene127_KillingDerek", "DerekMorgan")),
            new Goal { Id = "ACH_23", Name = "You're my heart, you're my soul", Info = "Eat 5 hearts", How = "Gives you a heart with one to go. Turn into the raven and back", Progress = () => Math.Min(5, Stats.hearts) + " of 5", Start = Hearts },
            Scene(24, "...or the angel", "Kill an angel", "Cutscene155_TheEndA", "Gabriel"),
            new Goal { Id = "ACH_25", Name = "I have it all", Info = "Collect all main items", How = "Gives you the items you never had, and lets them count", Progress = () => Math.Min(32, Stats.items.Count) + " of 32", Start = AllItems },
            Sixless(Scene(26, "Killing the sailor man. Poop, poop", "Kill somebody at sea", "Cutscene110B_KillingFergusonB", "LarryFerguson")),
            Scene(27, "The Machinist", "Help Ceefor build his machine", "Cutscene119_KillingCeeforA"),
            Sixless(Scene(29, "Birth of Samara", "Make somebody fall into the well", "Cutscene124_SheFallsDownTheWell", "SamanthaMorgan")),
            Scene(30, "There can be only one", "Kill your father", "Cutscene154_StabTheDevil", "Lucifer"),
            Scene(31, "The Doc could not make 88 mph", "Kill the doctor", "Cutscene095B_KillingDrGreenB"),
            new Goal { Id = "ACH_32", Name = "Why can't they think of something new?", Info = "Turn 5 crosses", How = "Turns the next cross in the church", Progress = () => Math.Min(5, Stats.crosses) + " of 5", Start = Cross },
            new Goal { Id = "ACH_33", Name = "Cliffhanger", Info = "Hang from a ledge 5 times", How = "Takes you to a ledge with one to go. Jump at it", Progress = () => Math.Min(5, Stats.grabs) + " of 5", Start = () => { Stats.grabs = 4; After(Game.GameBuilding.WaterTower, Ledge); } },
            new Goal { Id = "ACH_34", Name = "I keep on fallin'", Info = "Die by a fall 5 times", How = "Drops you from high up with one to go", Progress = () => Math.Min(5, Stats.deathByFall) + " of 5", Start = Fall },
            new Goal { Id = "ACH_35", Name = "Master of disguises", Info = "Wear 5 sets of clothes", How = "Puts on the next outfit", Progress = () => Math.Min(5, Stats.clothes.Count) + " of 5", Start = Outfit },
            new Goal { Id = "ACH_37", Name = "Mile long club", Info = "Take a thousand steps", How = "Sets you to 990 steps. Walk the last ten", Progress = () => Math.Min(1000, Stats.steps) + " of 1000", Start = () => { Stats.steps = 990; Tell("Ten steps to go"); } },
            Scene(38, "Enter the pearly gates", "The ending at the gates", "Cutscene155_TheEndB"),
            Scene(39, "Take the throne", "The ending on the throne", "Cutscene155_TheEndA"),
        };

        // ---- Steam ----

        static PropertyInfo _steam;

        // Calling Steam when the game did not connect to it would crash
        public static bool SteamOn
        {
            get
            {
                if (_steam == null) _steam = AccessTools.Property(AccessTools.TypeByName("SteamManager"), "Initialized");
                return _steam != null && (bool)_steam.GetValue(null, null);
            }
        }

        static float _next;
        static bool _asked;
        public static bool Connected { get; private set; }

        public static void Refresh()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            Connected = false;
            Util.Try("Achievements", () =>
            {
                if (!SteamOn) return;
                foreach (var g in Goals)
                {
                    bool done;
                    if (SteamUserStats.GetAchievement(g.Id, out done)) { g.Done = done; Connected = true; }
                }
                if (Connected || _asked) return;
                _asked = true;
                SteamUserStats.RequestCurrentStats();
            });
        }

        // Straight to Steam: you asked for this one, so "Block achievements" does not stop it
        public static void Unlock(List<Goal> goals)
        {
            if (!SteamOn) { TrainerBehaviour.Toast("The game is not connected to Steam"); return; }
            int n = 0;
            foreach (var g in goals)
            {
                bool done;
                if (!SteamUserStats.GetAchievement(g.Id, out done) || done || !SteamUserStats.SetAchievement(g.Id)) continue;
                if (Statistics.Get) Stats.achievements++;
                n++;
            }
            bool sent = n > 0 && SteamUserStats.StoreStats();
            _next = 0f;
            TrainerBehaviour.Toast(!sent ? "Steam did not take it, try again" : n == 1 ? "Unlocked " + goals[0].Name : "Unlocked " + n + " achievements");
        }

        // ---- starting ----

        public static void Begin(Goal g)
        {
            if (!Util.InGame || Util.InCutscene || Travel.Holding) { TrainerBehaviour.Toast("Not right now, wait until you can walk"); return; }
            if (Player.Get.BirdPlayer) { TrainerBehaviour.Toast("Land the raven first"); return; }
            if (g.NotInChapter6 && Game.Get.CurrentChapter == Game.Chapter.Chapter06) { TrainerBehaviour.Toast("The game does not count this one in chapter 6"); return; }
            if (!Saves.Copy("Before " + g.Name)) return;
            if (Freecam.Active) Freecam.Disable();
            if (Noclip.Active) Noclip.Disable();
            TrainerBehaviour.SetOpen(false);
            g.Start();
        }

        static void Tell(string text) => TrainerBehaviour.Toast(text);

        static void Play(string scene) => Game.Get.RunCutscene(scene);

        // Some goals only unlock at exactly the right number, so a list that is already past it has to go back
        static void Trim(List<string> list, int count)
        {
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
        }

        // ---- scenes ----

        static Goal Scene(int id, string name, string info, string scene, string dies = null) => new Goal
        {
            Id = "ACH_" + id, Name = name, Info = info, How = "Plays the scene",
            Start = () =>
            {
                if (dies != null) Alive(dies);
                Play(scene);
            }
        };

        static Goal Sixless(Goal g) { g.NotInChapter6 = true; return g; }

        // The game counts everybody once
        static void Alive(string who)
        {
            Player.Get.killedCharacters.RemoveAll(n => n == who);
            Stats.children.RemoveAll(n => n == who);
            Stats.hung.RemoveAll(n => n == who);
        }

        class Part
        {
            public readonly string Scene;
            public readonly string[] Who;
            public Part(string scene, params string[] who) { Scene = scene; Who = who; }
        }

        static Goal Deaths(int id, string name, string info, Func<List<string>> list, int goal, params Part[] parts) => new Goal
        {
            Id = "ACH_" + id, Name = name, Info = info, How = "Plays the next scene, " + parts.Length + " in all", NotInChapter6 = true,
            Progress = () => Math.Min(goal, list().Count) + " of " + goal,
            Start = () =>
            {
                var next = parts.FirstOrDefault(p => p.Who.Any(w => !list().Contains(w))) ?? parts[parts.Length - 1];
                foreach (var w in next.Who) Alive(w);
                Play(next.Scene);
            }
        };

        static void Monologue()
        {
            var flag = Story.Find("Always", "Achievement17_SkipObject");
            if (flag)
            {
                // it unlocks when this is switched on, which works once
                flag.SetActive(false);
                flag.GetComponent<AchievementEnable>().enabled = true;
            }
            Play("Cutscene070_GabrielAtTheManor");
            Tell("Skip this scene to get it");
        }

        static readonly string[] Hints3 = { "LatinHintSchool", "LatinHintManor", "LatinHintChurch" };

        static void Latin()
        {
            string hint = Hints3.FirstOrDefault(h => !Stats.stats.Contains(h)) ?? Hints3[2];
            Stats.stats.Remove(hint);
            Stats.latinHints = Hints3.Count(h => Stats.stats.Contains(h));
            var flag = Story.Find("Chapter03", hint);
            if (!flag) { Tell("This part of the game has no Latin hints"); return; }
            flag.SetActive(false);
            flag.transform.parent.gameObject.SetActive(true);
            if (hint == Hints3[0]) Play("Cutscene069_SecondLatinHintC");
            else if (hint == Hints3[1]) Play("Cutscene070_GabrielAtTheManor");
            else flag.SetActive(true); // in the church you only read it
        }

        static void Cross()
        {
            var turned = Stats.cutscenes.Where(c => c.ToLower().Contains("cross")).ToList();
            string next = null;
            for (int i = 1; i <= 6 && next == null; i++)
                if (!turned.Any(c => c.ToLower().Contains("crossturn0" + i))) next = "Item_CrossTurn0" + i;
            if (next == null) { next = "Item_CrossTurn01"; Stats.cutscenes.RemoveAll(c => c.ToLower().Contains("crossturn01")); }
            After(Game.GameBuilding.Church, () => Play(next));
        }

        // ---- places ----

        static void After(Game.GameBuilding place, Action then)
        {
            Travel.RefreshLists(true);
            var spot = Travel.Places.Find(p => p.building == place);
            if (!spot) { Tell("That place is not in this part of the game"); return; }
            if ((spot.transform.position - Player.Get.transform.position).sqrMagnitude < 40f * 40f) { then(); return; }
            Travel.To(spot.transform.position, true);
            TrainerBehaviour.Run(Wait(then));
        }

        static System.Collections.IEnumerator Wait(Action then)
        {
            while (Travel.Holding) yield return null;
            yield return new WaitForSeconds(1f);
            if (Util.InGame && !Util.InCutscene) Util.Try("Achievement", then);
        }

        static void Tag()
        {
            Alive("SamanthaMorgan");
            After(Game.GameBuilding.MorgansHouse, () => TrainerBehaviour.Run(TagScenes()));
        }

        static System.Collections.IEnumerator TagScenes()
        {
            foreach (string scene in new[] { "Cutscene121C_TheGirlBackdoorC", "Cutscene122A_LettingTheGirlOutA" })
            {
                Play(scene);
                yield return new WaitForSeconds(2f);
                while (Game.Get && Game.Get.CutsceneRef) yield return null;
            }
            Travel.RefreshLists(true);
            var her = Travel.People.Find(c => c.name == "SamanthaMorgan");
            if (!her) { Tell("She did not show up, try again"); yield break; }
            her.GetComponent<GirlToWellGame>().runTime = 0f;
            her.GetComponent<GirlToWellGame>().enoughRunning = false;
            Travel.ToPerson(her);
            Tell("Touch her, then keep running for 30 seconds");
        }

        static void Sultan(int tips)
        {
            if (Game.Get.CurrentChapter < Game.Chapter.Chapter01 || Game.Get.CurrentChapter > Game.Chapter.Chapter05) { Tell("The Sultan only has tips in chapters 1 to 5"); return; }
            string card = "Item_SultansCard_" + Game.Get.CurrentChapter;
            Stats.stats.Remove(card);
            Stats.tips = Math.Max(tips, Stats.stats.Count(s => s.Contains("SultansCard")));
            After(Game.GameBuilding.AmusementPark, () =>
            {
                var machine = GameObject.Find("ZoltarSpeaks");
                var old = machine ? machine.transform.root.GetComponentsInChildren<AddStatistic>(true).FirstOrDefault(a => a.name == card) : null;
                if (old) old.gameObject.SetActive(false); // it counts when it comes out of the machine
                Play("Item_ZoltarSpeaks");
            });
        }

        static void Ledge()
        {
            Vector3 me = Player.Get.transform.position;
            int ground = Player.Get.movement.collisionMask;
            foreach (var g in UnityEngine.Object.FindObjectsOfType<GrabObject>().OrderBy(g => (g.transform.position - me).sqrMagnitude))
            {
                var box = g.GetComponent<Collider>();
                if (!box) continue;
                Vector3 f = g.transform.forward;
                f.y = 0f;
                if (f.sqrMagnitude < 0.1f) continue;
                RaycastHit hit;
                f.Normalize();
                // close enough that a jump straight up already reaches it
                float edge = Mathf.Abs(Vector3.Dot(box.bounds.extents, new Vector3(Mathf.Abs(f.x), 0f, Mathf.Abs(f.z))));
                Vector3 from = new Vector3(box.bounds.center.x, box.bounds.max.y + 0.3f, box.bounds.center.z) - f * (edge + 0.4f);
                if (!Physics.Raycast(from, Vector3.down, out hit, 3f, ground, QueryTriggerInteraction.Ignore) || hit.distance < 1.2f) continue;
                Travel.To(hit.point, true);
                Player.Get.transform.rotation = Quaternion.LookRotation(f);
                Tell("Jump at the ledge in front of you");
                return;
            }
            Tell("No ledge close by. Hang from any ledge once");
        }

        static void Fall()
        {
            var p = Player.Get;
            RaycastHit hit;
            if (Physics.Raycast(p.transform.position + Vector3.up, Vector3.up, out hit, 20f, p.movement.collisionMask, QueryTriggerInteraction.Ignore)) After(Game.GameBuilding.Cemetery, Drop);
            else Drop();
        }

        static void Drop()
        {
            var p = Player.Get;
            Stats.deathByFall = 4;
            Cheats.God = Cheats.SuperSpeed = Cheats.SafeFall = false;
            Plugin.JumpMult.Value = 1f;
            p.transform.position += Vector3.up * 15f;
            p.movement.jumpStartHeight = p.transform.position.y;
            p.movement.m_IsGrounded = false;
        }

        // ---- things ----

        static Goal Bobbleheads(int id, string name, int goal) => new Goal
        {
            Id = "ACH_" + id, Name = name, Info = goal == 1 ? "Find a bobblehead" : "Find " + goal + " bobbleheads",
            How = goal == 1 ? "Gives you one" : "Fills your bag up to " + goal + " and lets the last one count",
            Progress = () => Math.Min(goal, Items.Count(Items.Find("item_bobblehead"))) + " of " + goal,
            Start = () =>
            {
                var b = Items.Find("item_bobblehead");
                for (int have = Items.Count(b); have < goal - 1; have++) Items.Give(b, true);
                // The game only looks at the exact number, so any more than that wait outside the bag for a moment
                var bag = Player.Get.inventory;
                var extra = bag.InventoryItems.Where(i => i && i.name.ToLowerInvariant() == b.Id).Skip(goal - 1).ToList();
                foreach (var i in extra) bag.InventoryItems.Remove(i);
                bag.AddToInventory(b.Id, false);
                bag.InventoryItems.AddRange(extra.Skip(1)); // the new one takes the place of the first
                if (extra.Count > 0) UnityEngine.Object.Destroy(extra[0].gameObject);
                bag.InventoryDictionary[b.Id] = bag.InventoryItems.Last(i => i && i != extra.FirstOrDefault() && i.name.ToLowerInvariant() == b.Id);
                Items.SaveBag();
            }
        };

        static void AllItems()
        {
            Trim(Stats.items, 31);
            foreach (var e in Items.All)
            {
                var prefab = Resources.Load<GameObject>("Items/" + e.Id);
                if (!prefab || Stats.items.Contains(prefab.name)) continue;
                if (Items.Count(e) == 0) Items.Give(e, true);
                Statistics.Get.AddItem(prefab.name);
            }
            Items.SaveBag();
            Tell("You have had " + Stats.items.Count + " different items");
        }

        static void Hearts()
        {
            Stats.hearts = 4;
            Cheats.InfiniteRaven = false; // that one does not use up the heart
            Items.Give(Items.Find("item_ravenheart"), true);
            Items.SaveBag();
            if (Player.Get.isInside) After(Game.GameBuilding.Cemetery, () => Tell("Turn into the raven and back"));
            else Tell("Turn into the raven and back");
        }

        static void Outfit()
        {
            var c = Player.Get.GetComponent<ClothChanger>();
            Trim(Stats.clothes, 4);
            for (int i = 0; i < c.BodySets.Count; i++)
            {
                if (c.BodySets[i] == "NONE" || c.BodySets[i] == "Tkkk" || i == c.CurrentBody || Stats.clothes.Contains("Body_" + i)) continue;
                c.ChangeClothes(0, i);
                Tell("Outfit " + Stats.clothes.Count + " of 5");
                return;
            }
        }
    }
}
