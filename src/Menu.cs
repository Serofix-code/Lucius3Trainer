using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Lucius3Trainer
{
    internal static class Menu
    {
        public const float Width = 780;

        static readonly string[] Tabs = { "Cheats", "Items", "Hints", "Story", "People", "Travel", "Photo", "World", "Cutscenes", "Achievements", "Saves", "Keys" };
        static readonly Action[] Pages = { CheatsPage, ItemsPage, HintsPage, StoryPage, PeoplePage, TravelPage, PhotoPage, WorldPage, CutscenesPage, AchievementsPage, SavesPage, KeysPage };
        static readonly Vector2[] Scrolls = new Vector2[Tabs.Length];
        static int _tab;

        public static bool ShowsHints => Pages[_tab] == HintsPage;

        public static void Update()
        {
            if (Pages[_tab] == ItemsPage) Items.LoadNext();
            if (Pages[_tab] == TravelPage || Pages[_tab] == PeoplePage) Travel.RefreshLists(false);
            if (Pages[_tab] == AchievementsPage) Achieve.Refresh();
            if (Pages[_tab] == StoryPage || Pages[_tab] == PeoplePage) Story.RefreshSpots();
        }

        public static void Draw(float height)
        {
            GUI.Label(new Rect(16, 0, 500, 40), "Lucius III Trainer   <size=12><color=#a0948c>" + Plugin.Version + "</color></size>", Ui.Title);
            if (GUI.Button(new Rect(Width - 112, 8, 100, 24), "Close  " + Plugin.MenuKey.Value, Ui.Button)) TrainerBehaviour.SetOpen(false);
            Ui.Fill(new Rect(0, 40, Width, 2), Ui.Red);

            for (int i = 0; i < Tabs.Length; i++)
                if (GUI.Button(new Rect(0, 42 + i * 38, 130, 36), Tabs[i], i == _tab ? Ui.TabOn : Ui.Tab))
                {
                    _tab = i;
                    _rebind = null;
                    GUIUtility.keyboardControl = 0;
                    Hints.Rescan();
                    GUIUtility.ExitGUI();
                }

            GUILayout.BeginArea(new Rect(142, 50, Width - 152, height - 58));
            Scrolls[_tab] = GUILayout.BeginScrollView(Scrolls[_tab], false, true);
            Pages[_tab]();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.DragWindow(new Rect(0, 0, Width - 120, 40));
        }

        static bool NeedGame()
        {
            if (Util.InGame) return true;
            GUILayout.Label("Load a game first.", Ui.Label);
            return false;
        }

        static bool Has(string text, string search) => search.Length == 0 || text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        static string Search(string text)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", Ui.Label, GUILayout.Width(60));
            text = GUILayout.TextField(text, 40, Ui.Field);
            GUILayout.EndHorizontal();
            return text;
        }

        static void Set(ConfigEntry<float> entry, float value)
        {
            if (Mathf.Abs(entry.Value - value) > 0.001f) entry.Value = value;
        }

        static void Set(ConfigEntry<bool> entry, bool value)
        {
            if (entry.Value != value) entry.Value = value;
        }

        // ---- cheats ----

        static void CheatsPage()
        {
            Ui.Header("Lucius");
            Cheats.God = Ui.Toggle("God mode", "Nothing kills you: enemies, fire, falls.", Cheats.God, Plugin.GodKey.Value);
            Cheats.Unseen = Ui.Toggle("Unseen", "People do not notice you or come after you.", Cheats.Unseen);
            Cheats.SuperSpeed = Ui.Toggle("Super speed", "", Cheats.SuperSpeed, Plugin.SpeedKey.Value);
            Set(Plugin.SpeedMult, Ui.Slider("Speed", Plugin.SpeedMult.Value, 1.5f, 10f, 4f));
            Set(Plugin.JumpMult, Ui.Slider("Jump", Plugin.JumpMult.Value, 1f, 4f, 1f));

            Ui.Header("Raven");
            Cheats.InfiniteRaven = Ui.Toggle("Infinite raven", "Turn into the raven any time, without using up feathers.", Cheats.InfiniteRaven, Plugin.RavenKey.Value);
            Cheats.RavenIndoors = Ui.Toggle("Raven indoors", "Also lets you turn into the raven inside buildings.", Cheats.RavenIndoors);
            Set(Plugin.RavenSpeed, Ui.Slider("Raven speed", Plugin.RavenSpeed.Value, 1f, 6f, 1f));

            Ui.Header("Fly");
            if (Ui.Toggle("Noclip", "Lucius flies through walls.", Noclip.Active, Plugin.NoclipKey.Value) != Noclip.Active) Util.Try("Noclip", Noclip.Toggle);
            Set(Plugin.NoclipSpeed, Ui.Slider("Noclip speed", Plugin.NoclipSpeed.Value, 1f, 60f, 10f, "0"));
            if (Ui.Toggle("Free camera", "The camera flies, Lucius stays where he is. T brings him to the camera.", Freecam.Active, Plugin.FreecamKey.Value) != Freecam.Active) Util.Try("Freecam", Freecam.Toggle);
            Set(Plugin.FreecamSpeed, Ui.Slider("Camera speed", Plugin.FreecamSpeed.Value, 1f, 60f, 10f, "0"));

            Ui.Header("Puzzles and achievements");
            Cheats.SolveTelekinesis = Ui.Toggle("Solve telekinesis", "Objects you have to move into place count as done once you grab them.", Cheats.SolveTelekinesis);
            Set(Plugin.BlockAchievements, Ui.Toggle("Block achievements", "Keeps Steam achievements from unlocking while you cheat.", Plugin.BlockAchievements.Value));
        }

        // ---- items ----

        static string _itemSearch = "";

        static void ItemsPage()
        {
            if (!NeedGame()) return;
            _itemSearch = Search(_itemSearch);
            GUILayout.BeginHorizontal();
            if (Ui.Btn("Give everything I don't have")) Util.Try("Give all", Items.GiveMissing);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            foreach (var e in Items.All.ToList())
            {
                if (!Has(e.Name + " " + e.Id, _itemSearch)) continue;
                int n = Items.Count(e);
                GUILayout.BeginHorizontal(Ui.Row);
                Ui.Icon(e.Icon, 40);
                GUILayout.Space(10);
                GUILayout.BeginVertical();
                GUILayout.Label(n > 0 ? e.Name + "  <color=#7ed378>x" + n + "</color>" : e.Name, Ui.Label);
                GUILayout.Label(e.Info ?? "", Ui.Small);
                GUILayout.EndVertical();
                if (n > 0 && Ui.Btn("Hold", 54)) Items.Select(e);
                if (n > 0 && Ui.Btn("Remove", 68)) Util.Try("Take item", () => Items.Take(e));
                if (Ui.Btn("Give", 54)) Util.Try("Give item", () => Items.Give(e));
                GUILayout.EndHorizontal();
            }
        }

        // ---- hints ----

        static void HintsPage()
        {
            Set(Plugin.HintsPanel, Ui.Toggle("Hint panel", "Your mission and what you can use nearby, while you play.", Plugin.HintsPanel.Value, Plugin.HintsKey.Value));
            Set(Plugin.HintsNext, Ui.Toggle("Show later steps", "Spoilers for the rest of the mission.", Plugin.HintsNext.Value));
            Set(Plugin.Esp, Ui.Toggle("Markers", "Marks things you can use, through walls.", Plugin.Esp.Value, Plugin.EspKey.Value));
            Set(Plugin.EspBlocked, Ui.Toggle("Mark locked things", "Also marks things that need something else first.", Plugin.EspBlocked.Value));
            Set(Plugin.EspPeople, Ui.Toggle("Mark people", "", Plugin.EspPeople.Value));
            Set(Plugin.HintRange, Ui.Slider("Range", Plugin.HintRange.Value, 5f, 200f, 40f, "0 m"));

            Ui.Header("Right now");
            if (!NeedGame()) return;
            string mission = Hints.Mission;
            GUILayout.Label(mission.Length > 0 ? mission : "No mission in the notebook.", Ui.Mission);
            foreach (var t in Hints.Tasks.ToList()) GUILayout.Label("- " + t, Ui.Label);
            if (Game.Get.currentTarget != Vector3.zero && Ui.Btn("Teleport to the objective")) Travel.To(Game.Get.currentTarget, true);
            if (Plugin.HintsNext.Value)
                foreach (var t in Hints.Next(8)) GUILayout.Label("Later: " + t, Ui.Small);

            Ui.Header("Around you");
            if (Hints.Things.Count == 0) GUILayout.Label("Nothing to use in range.", Ui.Small);
            foreach (var t in Hints.Things.ToList())
            {
                if (!t.Item) continue;
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label(Overlay.Line(t), Ui.Label);
                FixButton("thing" + t.Item.GetInstanceID(), t.Name, t.Fixes);
                if (Ui.Btn("Go", 44) && t.Item) Travel.To(t.Item.transform.position, true);
                GUILayout.EndHorizontal();
            }
        }

        // Does what a locked thing needs. Changes to the story ask for a second click.
        static void FixButton(string id, string name, List<Story.Fix> fixes)
        {
            if (fixes == null || fixes.Count == 0) return;
            string text = fixes.Count == 1 ? fixes[0].Text : "Do all " + fixes.Count;
            if (fixes.Any(f => f.Changes) ? Ui.Confirm(id, text, 190) : Ui.Btn(text, 190)) Util.Try("Unlock", () => Story.Run(name, fixes));
        }

        // ---- story ----

        static string _storySearch = "";

        static void StoryPage()
        {
            if (!NeedGame()) return;
            GUILayout.Label("Spoilers. This is how the game remembers what happened. Skipping ahead can leave a mission in a strange state, so the trainer copies your save first (see Saves).", Ui.Label);
            GUILayout.Space(4);
            _storySearch = Search(_storySearch);

            Ui.Header("What can happen in this chapter");
            GUILayout.Label("Scenes that start when you walk to a place. Go takes you there.", Ui.Small);
            foreach (var s in Story.Spots.ToList())
            {
                if (!s.Trigger || !s.Scene || !Has(s.Name + " " + string.Join(" ", s.Needs.ToArray()), _storySearch)) continue;
                GUILayout.BeginHorizontal(Ui.Row);
                string text = (s.Ready ? "<color=#7ed378>" : "<color=#f0a854>") + s.Name + "</color>";
                if (!s.Ready) text += "  <color=#a0948c>needs " + string.Join(" and ", s.Needs.ToArray()) + "</color>";
                GUILayout.Label(text, Ui.Label);
                if (!s.Ready) FixButton("spot" + s.Trigger.GetInstanceID(), s.Name, s.Fixes);
                if (Ui.Btn("Go", 44)) Travel.To(s.Pos, true);
                GUILayout.EndHorizontal();
            }

            string group = null;
            foreach (var s in Story.Steps.ToList())
            {
                if (!s.Object || !Has(s.Name + " " + s.Group, _storySearch)) continue;
                if (group != s.Group) Ui.Header(group = s.Group);
                bool on = s.Object.activeSelf;
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label(s.Name + (on ? "  <color=#7ed378>done</color>" : ""), Ui.Label);
                if (Ui.Confirm("step" + s.Group + s.Name, on ? "Undo" : "Mark as done", 110)) Util.Try("Story step", () => Story.Run(s.Name, new List<Story.Fix> { Story.SwitchFix(s.Object, !on) }));
                GUILayout.EndHorizontal();
            }
        }

        // ---- people ----

        static string _peopleSearch = "";

        static void PeoplePage()
        {
            if (!NeedGame()) return;
            GUILayout.Label("Teleport to a person. You land in front of them.", Ui.Label);
            GUILayout.Space(4);
            _peopleSearch = Search(_peopleSearch);
            GUILayout.Space(6);
            foreach (var c in Travel.People.ToList())
            {
                if (!c || !Has(Util.Pretty(c.name), _peopleSearch)) continue;
                GUILayout.BeginHorizontal(Ui.Row);
                string dead = Player.Get.killedCharacters.Contains(c.name) ? "  <color=#f0a854>dead</color>" : "";
                GUILayout.Label(Util.Pretty(c.name) + "  <color=#a0948c>" + Vector3.Distance(Player.Get.transform.position, c.transform.position).ToString("0") + " m</color>" + dead, Ui.Label);
                if (Ui.Btn("Teleport", 80)) Util.Try("Teleport", () => Travel.ToPerson(c));
                GUILayout.EndHorizontal();
            }
            var away = Travel.Away.Where(c => c && Has(Util.Pretty(c.name), _peopleSearch)).ToList();
            var coming = away.Select(c => new { Who = c, Spot = Story.WhereIs(c.name) }).Where(x => x.Spot != null).ToList();
            if (coming.Count > 0)
            {
                Ui.Header("Not there until you come near");
                GUILayout.Label("The game puts these people in place when you get close. That can also start their scene.", Ui.Small);
                foreach (var x in coming)
                {
                    GUILayout.BeginHorizontal(Ui.Row);
                    GUILayout.Label(Util.Pretty(x.Who.name) + "  <color=#a0948c>" + Vector3.Distance(Player.Get.transform.position, x.Spot.Pos).ToString("0") + " m</color>", Ui.Label);
                    if (Ui.Btn("Teleport", 80)) Util.Try("Teleport", () => Travel.Meet(x.Who, x.Spot));
                    GUILayout.EndHorizontal();
                }
            }
            var gone = away.Where(c => coming.All(x => x.Who != c)).Select(c => Util.Pretty(c.name) + (Player.Get.killedCharacters.Contains(c.name) ? " (dead)" : "")).ToArray();
            if (gone.Length == 0) return;
            Ui.Header("Not in town right now");
            GUILayout.Label("The story has no place for them at this point: " + string.Join(", ", gone) + ".", Ui.Small);
        }

        // ---- photo ----

        static void PhotoPage()
        {
            if (Ui.Toggle("Photo mode", "Stops time, hides everything on screen and lets the camera fly. Click to take a photo.", Photo.Active, Plugin.PhotoKey.Value) != Photo.Active) Util.Try("Photo mode", Photo.Toggle);
            if (Photo.Active)
            {
                if (Ui.Toggle("Stop time", "Places and people far away only load while time runs.", Photo.Frozen) != Photo.Frozen) Photo.Freeze(!Photo.Frozen);
                Freecam.Fov = Ui.Slider("Zoom (field of view)", Freecam.Fov, 5f, 120f, 60f, "0");
                Photo.Roll = Ui.Slider("Tilt", Photo.Roll, -90f, 90f, 0f, "0");
                if (Ui.Btn("Turn Lucius to the camera")) Photo.FaceCamera(Camera.main);
            }
            Photo.Blur = Ui.Slider("Background blur", Photo.Blur, 0f, 1f, 0f, "0.00");

            Ui.Header("Shape");
            int shape = GUILayout.SelectionGrid(Plugin.PhotoShape.Value, Photo.Shapes, 4, Ui.Choice);
            if (shape != Plugin.PhotoShape.Value) Plugin.PhotoShape.Value = shape;
            Ui.Header("Size");
            int size = GUILayout.SelectionGrid(Plugin.PhotoSize.Value, Photo.SizeNames, 4, Ui.Choice);
            if (size != Plugin.PhotoSize.Value) Plugin.PhotoSize.Value = size;
            int w, h;
            Photo.Size(out w, out h);
            GUILayout.Label("Photos will be " + w + " x " + h + " pixels.", Ui.Small);

            Ui.Header("Where they go");
            Set(Plugin.PhotoSteam, Ui.Toggle("Add to my Steam screenshots", "Puts them in Steam's screenshot list for this game. Nothing is uploaded until you do that in Steam.", Plugin.PhotoSteam.Value));
            GUILayout.Label("Every photo is also a PNG in " + Photo.Folder, Ui.Small);
            if (Ui.Btn("Open the photo folder")) Util.Try("Photo folder", Photo.OpenFolder);
            GUILayout.Label("Outfits and time of day are in the World tab.", Ui.Small);
        }

        // ---- travel ----

        static string _spotName = "", _travelSearch = "";

        static void TravelPage()
        {
            if (!NeedGame()) return;
            GUILayout.BeginHorizontal();
            if (Game.Get.currentTarget != Vector3.zero && Ui.Btn("Go to the objective")) Travel.To(Game.Get.currentTarget, true);
            if (Travel.HasSafeSpot && Ui.Btn("Back to where I last stood")) Travel.BackToSafety();
            if (Ui.Btn("Unlock the whole map")) { Util.Try("Map", Travel.DiscoverAll); TrainerBehaviour.Toast("Every place is on the map now"); }
            GUILayout.EndHorizontal();

            Ui.Header("My spots");
            GUILayout.BeginHorizontal();
            _spotName = GUILayout.TextField(_spotName, 40, Ui.Field);
            if (Ui.Btn("Save this spot", 130))
            {
                string name = _spotName.Trim();
                Travel.AddSpot(name.Length > 0 ? name : "Spot " + (Travel.Spots.Count + 1), Player.Get.transform.position);
                _spotName = "";
            }
            GUILayout.EndHorizontal();
            foreach (var s in Travel.Spots.Where(s => s.Scene == Travel.Scene).ToList())
            {
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label(s.Name, Ui.Label);
                if (Ui.Confirm("spot" + s.Name + s.Pos, "Delete", 64)) Travel.RemoveSpot(s);
                if (Ui.Btn("Go", 44)) Travel.To(s.Pos, false);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            _travelSearch = Search(_travelSearch);
            Ui.Header("Places");
            foreach (var p in Travel.Places.ToList())
                if (p) Target(Util.Pretty(p.building.ToString()), p.transform);
        }

        static void Target(string name, Transform t)
        {
            if (!Has(name, _travelSearch)) return;
            GUILayout.BeginHorizontal(Ui.Row);
            GUILayout.Label(name + "  <color=#a0948c>" + Vector3.Distance(Player.Get.transform.position, t.position).ToString("0") + " m</color>", Ui.Label);
            if (Ui.Btn("Go", 44)) Travel.To(t.position, true);
            GUILayout.EndHorizontal();
        }

        // ---- world ----

        static readonly string[] Lights =
        {
            "morning", "normalday", "autumnday", "sunset", "normalnight", "firsthomenight", "beginningnormalnight", "churchnight", "titlenight",
            "morningchapter2", "middaychapter2", "morningchapter3", "morningchapter4", "nightchapter5", "freemanhouse", "dantemanorlighting", "helllights", "hellicelights"
        };
        static readonly string[] LightNames =
        {
            "Morning", "Day", "Autumn day", "Sunset", "Night", "First night", "Opening night", "Church night", "Title screen night",
            "Chapter 2 morning", "Chapter 2 midday", "Chapter 3 morning", "Chapter 4 morning", "Chapter 5 night", "Freeman house", "Dante Manor", "Hell", "Frozen hell"
        };

        static void WorldPage()
        {
            float speed = Ui.Slider("Game speed", Cheats.Gamespeed, 0.1f, 4f, 1f);
            if (Mathf.Abs(speed - Cheats.Gamespeed) > 0.001f) Cheats.SetGameSpeed(speed);
            if (!NeedGame()) return;

            float fov = Freecam.Active ? Freecam.Fov : CameraManager.Get.realFov;
            float next = Ui.Slider("Field of view", fov, 30f, 120f, 68f, "0");
            if (Mathf.Abs(next - fov) > 0.01f)
            {
                if (Freecam.Active) Freecam.Fov = next;
                else
                {
                    CameraManager.Get.realFov = next;
                    if (Camera.main) Camera.main.fieldOfView = next;
                }
            }
            if (MainHUD.Get)
            {
                bool hidden = !MainHUD.Get.IsVisible();
                bool hide = Ui.Toggle("Hide the game's HUD", "For screenshots.", hidden);
                if (hide != hidden) { MainHUD.Get.Show(!hide); MainHUD.Get.manualHudHide = hide; }
            }

            Ui.Header("Outfit");
            var clothes = Player.Get.GetComponent<ClothChanger>();
            if (clothes)
            {
                Pick("Body", clothes.BodySets, clothes.CurrentBody, i => { clothes.CurrentBody = i; clothes.ChangeBody(); });
                Pick("Head", clothes.HeadSets, clothes.CurrentHead, i => { clothes.CurrentHead = i; clothes.ChangeHead(); });
            }

            Ui.Header("Time of day and light");
            GUILayout.Label("Lasts until the story changes it. Saving keeps it, so set it back if you care.", Ui.Small);
            int picked = GUILayout.SelectionGrid(-1, LightNames, 3, Ui.Button);
            if (picked >= 0 && EnvironmentManager.Get) Util.Try("Light", () => EnvironmentManager.Get.Set(Lights[picked]));

            Ui.Header("Developer tools");
            GUILayout.Label("In the dev view you click on people, things and buildings to see what they are, delete them, change their textures, outfits and versions, or spawn more.", Ui.Small);
            if (Ui.Btn("Open the dev view   " + Plugin.DevKey.Value)) Util.Try("Dev view", DevView.Toggle);
            GUILayout.Label("The game ships with its own console. Unlock it, close this menu and press the key left of 1.", Ui.Small);
            if (Ui.Btn("Unlock the console"))
                Util.Try("Console", () =>
                {
                    foreach (var c in UnityEngine.Object.FindObjectsOfType<Console>()) AccessTools.Field(typeof(Console), "cheat").SetValue(c, 5);
                    TrainerBehaviour.Toast("Console unlocked");
                });
        }

        static void Pick(string label, List<string> names, int current, Action<int> set)
        {
            if (names.Count < 2) return;
            GUILayout.BeginHorizontal(Ui.Row);
            GUILayout.Label(label, Ui.Label, GUILayout.Width(60));
            if (Ui.Btn("<", 32)) Util.Try("Outfit", () => set((current + names.Count - 1) % names.Count));
            GUILayout.Label(current >= 0 && current < names.Count ? Util.Pretty(names[current]) : "?", Ui.Label);
            if (Ui.Btn(">", 32)) Util.Try("Outfit", () => set((current + 1) % names.Count));
            GUILayout.EndHorizontal();
        }

        // ---- cutscenes ----

        static string _cutSearch = "";
        static List<string> _cutscenes;

        static void CutscenesPage()
        {
            if (!NeedGame()) return;
            GUILayout.Label("Cutscenes move the story: playing one can jump you to another chapter or break the mission you are on. The trainer copies your save first (see Saves).", Ui.Label);
            GUILayout.Space(4);
            _cutSearch = Search(_cutSearch);
            if (_cutscenes == null && Game.Get.cutscenesBundle)
                _cutscenes = Game.Get.cutscenesBundle.GetAllAssetNames().Where(n => n.EndsWith(".prefab")).Select(n => Path.GetFileNameWithoutExtension(n)).OrderBy(n => n).ToList();
            if (_cutscenes == null) return;
            foreach (var c in _cutscenes)
            {
                if (!Has(c, _cutSearch)) continue;
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label(c.Replace('_', ' '), Ui.Label);
                if (Ui.Confirm("cut" + c, "Play", 64) && Saves.Copy("Before " + c))
                {
                    if (Freecam.Active) Util.Try("Freecam", Freecam.Disable);
                    if (Noclip.Active) Util.Try("Noclip", Noclip.Disable);
                    TrainerBehaviour.SetOpen(false);
                    Util.Try("Cutscene", () => Game.Get.RunCutscene(c));
                }
                GUILayout.EndHorizontal();
            }
        }

        // ---- achievements ----

        static void AchievementsPage()
        {
            GUILayout.Label("Unlock gives it to you on Steam right away, and the trainer can not take it back. Start sets up the part of the game that earns it. That can jump the story to another chapter, so your save is copied first (see Saves).", Ui.Label);
            GUILayout.Space(4);
            var left = Achieve.Goals.Where(g => !g.Done).ToList();
            if (!Achieve.Connected) GUILayout.Label("<color=#f0a854>The game is not connected to Steam, so nothing can unlock right now.</color>", Ui.Label);
            else
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label((Achieve.Goals.Count - left.Count) + " of " + Achieve.Goals.Count + " unlocked", Ui.Mission);
                if (left.Count > 0 && Ui.Confirm("achall", "Unlock all", 110)) Util.Try("Unlock", () => Achieve.Unlock(left));
                GUILayout.EndHorizontal();
            }
            if (Plugin.BlockAchievements.Value) Set(Plugin.BlockAchievements, Ui.Toggle("Block achievements", "This is on, so Start will not unlock anything. Unlock still works.", true));
            GUILayout.Space(4);
            foreach (var g in Achieve.Goals)
            {
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.BeginVertical();
                string state = g.Done ? "  <color=#7ed378>unlocked</color>" : g.Progress != null && Util.InGame && Statistics.Get ? "  <color=#f0a854>" + g.Progress() + "</color>" : "";
                GUILayout.Label(g.Name + state, Ui.Label);
                GUILayout.Label(g.Info + ". " + g.How + ".", Ui.Small);
                GUILayout.EndVertical();
                if (Util.InGame && Ui.Confirm("start" + g.Id, "Start", 64)) Util.Try("Achievement", () => Achieve.Begin(g));
                if (Achieve.Connected && !g.Done && Ui.Confirm("ach" + g.Id, "Unlock", 70)) Util.Try("Unlock", () => Achieve.Unlock(new List<Achieve.Goal> { g }));
                GUILayout.EndHorizontal();
            }
        }

        // ---- saves ----

        static string _saveName = "";

        static void SavesPage()
        {
            GUILayout.Label("Keep copies of your save and go back to them. Restoring works from the main menu and copies your current save first.", Ui.Label);
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            _saveName = GUILayout.TextField(_saveName, 40, Ui.Field);
            if (Ui.Btn("Copy my save", 130)) { Saves.Copy(_saveName); _saveName = ""; }
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            foreach (var d in Saves.List.ToList())
            {
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label(d.Name, Ui.Label);
                if (Ui.Confirm("del" + d.Name, "Delete", 64)) Saves.Delete(d);
                if (Saves.InMainMenu && Ui.Confirm("res" + d.Name, "Restore", 72)) Saves.Restore(d);
                GUILayout.EndHorizontal();
            }
        }

        // ---- keys ----

        static ConfigEntry<KeyCode> _rebind;
        public static bool Rebinding => _rebind != null;

        static void KeysPage()
        {
            var e = Event.current;
            if (_rebind != null && e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
            {
                if (e.keyCode != KeyCode.Escape) _rebind.Value = e.keyCode;
                _rebind = null;
                e.Use();
            }
            GUILayout.Label("Click a key and press the new one. Escape cancels. The game itself uses F9 (HUD) and F12 (screenshot).", Ui.Small);
            Key("Trainer menu", Plugin.MenuKey);
            Key("Free camera", Plugin.FreecamKey);
            Key("Photo mode", Plugin.PhotoKey);
            Key("Dev view", Plugin.DevKey);
            Key("Noclip", Plugin.NoclipKey);
            Key("Super speed", Plugin.SpeedKey);
            Key("God mode", Plugin.GodKey);
            Key("Infinite raven", Plugin.RavenKey);
            Key("Hint panel", Plugin.HintsKey);
            Key("Markers", Plugin.EspKey);

            Ui.Header("Flying");
            GUILayout.Label("Your normal move keys fly. Space goes up, Ctrl down, Shift is fast, Alt is slow and the mouse wheel changes the speed. The free camera also has E and Q for up and down, Z and X to zoom, and T to bring Lucius to the camera.", Ui.Label);

            Ui.Header("Menu size");
            GUILayout.BeginHorizontal();
            foreach (float s in new[] { 0f, 0.75f, 1f, 1.25f, 1.5f, 2f })
                if (GUILayout.Button(s == 0f ? "Auto" : s.ToString("0.##") + "x", Mathf.Approximately(Plugin.MenuScale.Value, s) ? Ui.On : Ui.Off)) Set(Plugin.MenuScale, s);
            GUILayout.EndHorizontal();
        }

        static void Key(string name, ConfigEntry<KeyCode> entry)
        {
            GUILayout.BeginHorizontal(Ui.Row);
            GUILayout.Label(name, Ui.Label);
            if (GUILayout.Button(_rebind == entry ? "Press a key" : entry.Value.ToString(), _rebind == entry ? Ui.On : Ui.Button, GUILayout.Width(120))) _rebind = entry;
            GUILayout.EndHorizontal();
        }
    }
}
