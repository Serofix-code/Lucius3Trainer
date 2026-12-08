using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Lucius3Trainer
{
    // The free camera with the mouse free: click on anything to see what it is and change it
    internal static class DevView
    {
        public static bool Active { get; private set; }
        static bool _flying; // the right mouse button is held
        public static bool Pointer => Active && !_flying;

        static GameObject _sel;       // what the window shows and changes
        static Renderer _part;        // what was clicked
        static int _slot;
        static Rect _rect;
        static float _scale = 1f;

        public static void Toggle()
        {
            if (Active) { Close(); return; }
            if (Photo.Active) Freecam.Disable();
            if (!Freecam.Active) Freecam.Enable();
            if (!Freecam.Active) return;
            TrainerBehaviour.SetOpen(false);
            Active = true;
            TrainerBehaviour.Toast("Dev view on");
        }

        static void Close()
        {
            Stop();
            if (Freecam.Active) Freecam.Disable();
        }

        static void Stop()
        {
            Active = _flying = false;
            if (_placing != null) Drop();
            GUIUtility.keyboardControl = 0;
        }

        static bool OverWindow => _rect.Contains(new Vector2(Input.mousePosition.x / _scale, (Screen.height - Input.mousePosition.y) / _scale));

        public static void Update()
        {
            if (Util.InGame) DevEdits.Update();
            TakeItems();
            if (!Active) return;
            if (!Freecam.Active || Photo.Active) { Stop(); return; }
            if (TrainerBehaviour.MenuOpen) { _flying = false; return; }

            if (Input.GetMouseButtonDown(1) && !OverWindow) { _flying = true; GUIUtility.keyboardControl = 0; }
            if (!Input.GetMouseButton(1)) _flying = false;
            var cam = Camera.main;
            if (_flying || !cam) return;

            bool click = Input.GetMouseButtonDown(0) && !OverWindow;
            if (click) GUIUtility.keyboardControl = 0;
            if (_placing != null) MovePlaced(cam, click);
            else if (click) Util.Try("Pick", () => Pick(cam, Input.mousePosition));
            if (_sel && GUIUtility.keyboardControl == 0 && Input.GetKeyDown(KeyCode.Delete)) Util.Try("Delete", Delete);
        }

        // ---- putting things down ----

        static DevEdits.Thing _placing;
        static List<Collider> _placingColliders;
        static float _turn;

        static void MovePlaced(Camera cam, bool click)
        {
            if (!_placing.Go) { _placing = null; return; }
            if (!OverWindow)
            {
                _turn += Input.mouseScrollDelta.y * 15f;
                var ray = cam.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                _placing.Go.transform.position = Physics.Raycast(ray, out hit, 300f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : ray.GetPoint(12f);
            }
            _placing.Go.transform.rotation = Quaternion.Euler(0f, _turn, 0f);
            if (click) Drop();
        }

        static void Place(DevEdits.Thing t)
        {
            if (_placing != null) Drop();
            _placing = t;
            _turn = t.Go.transform.eulerAngles.y;
            // or it would be put on top of itself
            _placingColliders = t.Go.GetComponentsInChildren<Collider>(true).Where(c => c.enabled).ToList();
            foreach (var c in _placingColliders) c.enabled = false;
            Select(t.Go, null, 0);
        }

        static void Drop()
        {
            foreach (var c in _placingColliders) if (c) c.enabled = true;
            _placing = null;
        }

        static void Spawned(DevEdits.Thing t)
        {
            var cam = Camera.main.transform;
            t.Go.transform.position = cam.position + cam.forward * 5f;
            t.Go.transform.rotation = Quaternion.Euler(0f, cam.eulerAngles.y + (t.Person ? 180f : 0f), 0f);
            Place(t);
            TrainerBehaviour.Toast("Click where " + t.Name + " should go");
        }

        // ---- items you spawned can be picked up ----

        static DevEdits.Thing _near;

        static void TakeItems()
        {
            _near = null;
            if (Active || DevEdits.Spawned.Count == 0 || !Util.InGame || Util.InCutscene || TrainerBehaviour.MenuOpen || CameraManager.Get.CameraState != CameraStates.PlayerCamera) return;
            // something of the game itself goes first
            if (Player.Get.targetItem && Player.Get.targetItem.targeted) return;
            float best = 1.6f;
            foreach (var t in DevEdits.Spawned)
            {
                if (t.Item == null || !t.Go) continue;
                float d = Vector3.Distance(Player.Get.transform.position, t.Go.transform.position);
                if (d < best) { best = d; _near = t; }
            }
            if (_near == null || !InputManager.GetButtonDown("Use")) return;
            var take = _near;
            _near = null;
            if (Items.Give(take.Item)) DevEdits.Remove(take);
        }

        // ---- finding out what is under the mouse ----

        static Material _flat;

        // Most things have no collider of their own shape. So this draws everything on the line under the mouse into a few
        // pixels, one after the other with the same depth, and takes the last one that was in front of all before it.
        static void Pick(Camera cam, Vector3 mouse)
        {
            var ray = cam.ScreenPointToRay(mouse);
            float wall = cam.farClipPlane;
            foreach (var h in Physics.RaycastAll(ray, wall, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider is TerrainCollider) wall = Mathf.Min(wall, h.distance + 1f);

            var found = new List<KeyValuePair<float, Renderer>>();
            foreach (var r in Object.FindObjectsOfType<Renderer>())
            {
                float d;
                if (!r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer) || (cam.cullingMask & (1 << r.gameObject.layer)) == 0) continue;
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !DevEdits.CanSee(r)) continue;
                if (r.bounds.IntersectRay(ray, out d) && d < wall) found.Add(new KeyValuePair<float, Renderer>(d, r));
            }
            found.Sort((a, b) => a.Key.CompareTo(b.Key));

            if (!_flat)
            {
                _flat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                _flat.SetInt("_SrcBlend", (int)BlendMode.One);
                _flat.SetInt("_DstBlend", (int)BlendMode.Zero);
                _flat.SetInt("_Cull", (int)CullMode.Back);
                _flat.SetInt("_ZWrite", 1);
                _flat.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            }

            var depth = RenderTexture.GetTemporary(4, 4, 24, RenderTextureFormat.ARGB32);
            var draws = new List<KeyValuePair<Renderer, int>>();
            var targets = new List<RenderTexture>();
            var cb = new CommandBuffer { name = "Trainer pick" };
            cb.SetRenderTarget(depth);
            cb.ClearRenderTarget(true, true, Color.magenta);
            foreach (var f in found.Take(200))
                for (int i = 0; i < f.Value.sharedMaterials.Length && draws.Count < 400; i++)
                {
                    var rt = RenderTexture.GetTemporary(4, 4, 0, RenderTextureFormat.ARGB32);
                    cb.SetRenderTarget(new RenderTargetIdentifier(rt), new RenderTargetIdentifier(depth));
                    cb.ClearRenderTarget(false, true, Color.magenta);
                    cb.DrawRenderer(f.Value, _flat, i, 0);
                    draws.Add(new KeyValuePair<Renderer, int>(f.Value, i));
                    targets.Add(rt);
                }

            var go = new GameObject("TrainerPick");
            var eye = go.AddComponent<Camera>();
            eye.enabled = false;
            eye.transform.position = cam.transform.position;
            eye.transform.rotation = Quaternion.LookRotation(ray.direction, cam.transform.up);
            eye.fieldOfView = 0.1f;
            eye.aspect = 1f;
            eye.nearClipPlane = cam.nearClipPlane;
            eye.farClipPlane = cam.farClipPlane;
            eye.cullingMask = 0;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.renderingPath = RenderingPath.Forward;
            eye.targetTexture = depth;
            eye.AddCommandBuffer(CameraEvent.AfterForwardOpaque, cb);
            eye.Render();

            int hit = -1;
            var old = RenderTexture.active;
            var read = new Texture2D(4, 4, TextureFormat.ARGB32, false);
            for (int i = draws.Count - 1; i >= 0 && hit < 0; i--)
            {
                RenderTexture.active = targets[i];
                read.ReadPixels(new Rect(0, 0, 4, 4), 0, 0);
                Color32 c = read.GetPixels32()[10];
                if (c.r < 250 || c.g > 5 || c.b < 250) hit = i;
            }
            RenderTexture.active = old;
            eye.targetTexture = null;
            Object.Destroy(read);
            Object.Destroy(go);
            cb.Release();
            foreach (var t in targets) RenderTexture.ReleaseTemporary(t);
            RenderTexture.ReleaseTemporary(depth);

            if (hit < 0) { Select(null, null, 0); return; }
            // people and things you spawned come as a whole
            var part = draws[hit].Key;
            Component who = DevEdits.Up<Player>(part.transform);
            if (!who) who = DevEdits.Up<Character>(part.transform);
            var mine = DevEdits.SpawnedBy(part.gameObject);
            Select(who ? who.gameObject : mine != null ? mine.Go : part.gameObject, part, draws[hit].Value);
        }

        static void Select(GameObject go, Renderer part, int slot)
        {
            _sel = go;
            _part = part;
            _slot = slot;
            _wide = !part;
            _versions = null;
            _newTextures = true;
            _tab = 0;
            _scroll = Vector2.zero;
        }

        static void Delete()
        {
            if (_sel.GetComponent<Player>()) { TrainerBehaviour.Toast("Lucius has to stay"); return; }
            var mine = DevEdits.SpawnedBy(_sel);
            if (mine != null) Remove(mine); else DevEdits.SetShown(_sel, false);
            _sel = null;
            TrainerBehaviour.Toast(mine != null ? "Deleted" : "Deleted, you can undo it under Changes");
        }

        static void Remove(DevEdits.Thing t)
        {
            if (_placing == t) _placing = null;
            DevEdits.Remove(t);
        }

        // ---- textures ----

        static List<Material> _textures = new List<Material>();
        static string _texSearch = "";
        static bool _wide, _newTextures = true;
        static int _from;
        static List<string> _bundles;

        static readonly Regex Surface = new Regex("standard|uber|diffuse|bumped|specular|skin|cloth", RegexOptions.IgnoreCase);
        static readonly Regex Bare = new Regex("naked|nude|underwear|torso|boxers", RegexOptions.IgnoreCase);
        // clothes only get cloth, not somebody's skin
        static readonly Regex Skin = new Regex("head|face|hand|skin|eye|hair|lash|teeth|skull|williams_body|green_body|samanthamorgan_body|corpse|dead", RegexOptions.IgnoreCase);

        static readonly Regex Body = new Regex("(head|face|body|hands?|hair|eyeswet|eyes|eye_?lash(es)?|skull)([ _]dead)?$", RegexOptions.IgnoreCase);

        static void AddTextures(IEnumerable<Material> mats)
        {
            _textures.RemoveAll(t => !t);
            var known = new HashSet<string>(_textures.Select(t => t.name));
            foreach (var m in mats)
            {
                if (!m || !m.shader || m.name.Contains("(Instance)") || !m.HasProperty("_MainTex") || !m.mainTexture) continue;
                if (!Surface.IsMatch(m.shader.name) || m.shader.name.StartsWith("Hidden") || Bare.IsMatch(m.name) || Bare.IsMatch(m.mainTexture.name)) continue;
                if (known.Add(m.name)) _textures.Add(m);
            }
            _textures = _textures.OrderBy(t => t.name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        static void AddLoaded() => AddTextures(Resources.FindObjectsOfTypeAll<Material>());

        static void AddFrom(string building)
        {
            AssetBundle b;
            if (!Game.Get.buildingbundles.TryGetValue(building, out b)) return;
            foreach (var path in b.GetAllAssetNames().Where(n => n.EndsWith(".prefab")))
                AddTextures(b.LoadAsset<GameObject>(path).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials));
        }

        static DevEdits.Look Worn(GameObject go, int slot) => DevEdits.All.OfType<DevEdits.Look>().FirstOrDefault(l => l.Slot == slot && l.Target.Get() == go);

        // without a name it goes back to the original
        static void Wear(GameObject go, int slot, string name, Func<Material, Material> swap)
        {
            var old = Worn(go, slot);
            if (old != null) DevEdits.Undo(old);
            if (name != null) DevEdits.Add(new DevEdits.Look { Slot = slot, Swap = swap }, go, Util.Pretty(go.name) + ": " + name);
        }

        const string Burned = "burned down";

        static readonly Dictionary<Material, Material> Charred = new Dictionary<Material, Material>();

        // Dante Manor is the one building the game has as a burned ruin. Others get its walls, and the rest of them turns to charcoal.
        static void Burn(GameObject go)
        {
            AddFrom("building_dantemanor");
            var walls = _textures.Find(t => t.name == "Buildings_DanteManor_BurnedWalls01_Concrete");
            Wear(go, -1, Burned, m => walls && Regex.IsMatch(m.name, "wall|brick|concrete|plaster|paint", RegexOptions.IgnoreCase) ? walls : Char(m));
        }

        static Material Char(Material m)
        {
            Material c;
            if (Charred.TryGetValue(m, out c) && c) return c;
            if (!m.HasProperty("_Color")) return m;
            c = new Material(m) { name = m.name + " (Instance)" };
            Color was = m.color;
            c.color = new Color(was.r * 0.2f, was.g * 0.18f, was.b * 0.165f, was.a);
            if (c.HasProperty("_GlossMapScale")) c.SetFloat("_GlossMapScale", 0.15f);
            if (c.HasProperty("_Glossiness")) c.SetFloat("_Glossiness", 0.15f);
            return Charred[m] = c;
        }

        // ---- window ----

        static int _tab, _spawnTab;
        static Vector2 _scroll;
        static string _spawnSearch = "", _versionSearch = "";
        static readonly string[] TabNames = { "Selected", "Spawn", "Changes" };
        static readonly string[] SpawnNames = { "Items", "People", "Buildings" };
        static readonly string[] ChapterNames = { "Prologue", "1", "2", "3", "4", "5", "6", "7", "8" };

        public static void Draw(float w, float h, float scale)
        {
            _scale = scale;
            if (_near != null && _near.Go) Overlay.Bar(h * 0.62f, "Press Use to take: " + _near.Name);
            if (!Active || !Util.InGame) { _rect = new Rect(); return; }
            if (Event.current.type == EventType.Repaint && _sel) Util.Try("Box", () => Box(Camera.main));
            Overlay.Bar(h - 36, _placing != null
                ? "Click to put it down   wheel turns it   hold the right mouse button to look and fly"
                : "Dev view   click on something   hold the right mouse button to look and fly with your move keys   Del deletes   " + Plugin.DevKey.Value + " stop");
            _rect = new Rect(w - 462, 12, 450, h - 60);
            GUI.Window(0x4C34, _rect, id => Window(), "", Ui.Window);
        }

        static void Window()
        {
            GUI.Label(new Rect(16, 0, 300, 40), "Dev view", Ui.Title);
            if (GUI.Button(new Rect(_rect.width - 112, 8, 100, 24), "Close  " + Plugin.DevKey.Value, Ui.Button)) { Util.Try("Dev view", Close); GUIUtility.ExitGUI(); }
            Ui.Fill(new Rect(0, 40, _rect.width, 2), Ui.Red);
            GUILayout.BeginArea(new Rect(10, 50, _rect.width - 20, _rect.height - 58));
            int tab = GUILayout.SelectionGrid(_tab, TabNames, 3, Ui.Choice);
            if (tab != _tab) { _tab = tab; _scroll = Vector2.zero; GUIUtility.keyboardControl = 0; GUIUtility.ExitGUI(); }
            GUILayout.Space(6);
            _scroll = GUILayout.BeginScrollView(_scroll, false, true);
            if (_tab == 0) SelectedPage(); else if (_tab == 1) SpawnPage(); else ChangesPage();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // Changes what the window shows, so the rest of it has to wait for the next time it is drawn
        static void Do(string what, Action action)
        {
            Util.Try(what, action);
            GUIUtility.ExitGUI();
        }

        static string Search(string text)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", Ui.Label, GUILayout.Width(60));
            text = GUILayout.TextField(text, 40, Ui.Field);
            GUILayout.EndHorizontal();
            return text;
        }

        static bool Has(string text, string search) => search.Length == 0 || text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        static void SelectedPage()
        {
            if (!_sel)
            {
                GUILayout.Label("Click on a person, a thing or a building.", Ui.Label);
                GUILayout.Label("Nothing you change here ends up in your save. It lasts until you load a game or go to another level.", Ui.Small);
                return;
            }
            var world = DevEdits.Up<WorldObject>(_sel.transform);
            var mine = DevEdits.SpawnedBy(_sel);
            bool whole = world && _sel == world.gameObject;
            bool lucius = _sel.GetComponent<Player>();
            bool person = lucius || _sel.GetComponent<Character>() || (mine != null && mine.Person);

            GUILayout.Label(Util.Pretty(_sel.name), Ui.Mission);
            string kind = mine != null ? "Spawned by you" : person ? "Person" : whole ? "Building or place" : world ? "Part of " + Util.Pretty(world.name) : "Part of the world";
            GUILayout.Label(kind + ", " + Vector3.Distance(Camera.main.transform.position, _sel.transform.position).ToString("0.0") + " m away", Ui.Label);

            GUILayout.BeginHorizontal();
            if (!lucius && Ui.Btn("Delete")) Do("Delete", Delete);
            if (!lucius && !whole && Ui.Btn("Copy")) Do("Copy", () =>
            {
                var t = DevEdits.Spawn(_sel, Util.Pretty(_sel.name), person);
                t.Item = mine?.Item;
                Spawned(t);
            });
            if (mine != null && _placing != mine && Ui.Btn("Move")) Do("Move", () => Place(mine));
            var up = _sel.transform.parent;
            if (mine == null && !person && !whole && up && (!world || up != world.transform) && Ui.Btn("One level up")) Do("Select", () => Select(up.gameObject, null, 0));
            if (world && !whole && Ui.Btn("Whole building")) Do("Select", () => Select(world.gameObject, null, 0));
            GUILayout.EndHorizontal();
            Inspect(_sel);

            if (mine != null)
            {
                float size = Ui.Slider("Size", mine.Size, 0.1f, 5f, 1f);
                if (Mathf.Abs(size - mine.Size) > 0.001f) { mine.Size = size; mine.Go.transform.localScale = mine.Scale * size; }
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label("Height " + mine.Go.transform.position.y.ToString("0.00"), Ui.Label);
                foreach (float step in new[] { -1f, -0.1f, 0.1f, 1f })
                    if (Ui.Btn((step > 0 ? "+" : "") + step.ToString("0.#"), 50)) mine.Go.transform.position += Vector3.up * step;
                GUILayout.EndHorizontal();
            }
            if (person) OutfitPart(lucius);
            if (whole) VersionPart(world);
            TexturePart(person);
        }

        static bool _details;

        static void Inspect(GameObject go)
        {
            if (GUILayout.Button(_details ? "Hide details" : "Show details", Ui.Off)) _details = !_details;
            if (!_details) return;
            var path = new List<string>();
            for (var t = go.transform; t; t = t.parent) path.Insert(0, t.name);
            GUILayout.Label("Path: " + string.Join(" / ", path.ToArray()), Ui.Small);
            GUILayout.Label("Position " + go.transform.position.ToString("0.00") + ", rotation " + go.transform.eulerAngles.ToString("0") + ", layer " + LayerMask.LayerToName(go.layer), Ui.Small);
            GUILayout.Label("Made of: " + string.Join(", ", go.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name).Distinct().ToArray()), Ui.Small);
            GUILayout.Label("Things inside: " + go.transform.childCount, Ui.Small);
            var item = go.GetComponent<Item>();
            if (item) GUILayout.Label("You can use this in the game" + (item.itemUsed ? ", and you already did" : ""), Ui.Small);
            var anim = go.GetComponent<Animator>();
            if (anim && anim.isActiveAndEnabled && anim.runtimeAnimatorController)
                GUILayout.Label("Animation: " + string.Join(", ", anim.GetCurrentAnimatorClipInfo(0).Where(c => c.clip).Select(c => c.clip.name).ToArray()), Ui.Small);
        }

        // ---- outfits ----

        static void OutfitPart(bool lucius)
        {
            Ui.Header("Outfit");
            var c = _sel.GetComponent<ClothChanger>();
            bool any = c && OutfitRow("Body", c, true, lucius);
            if (c && OutfitRow("Head", c, false, lucius)) any = true;
            if (!any) GUILayout.Label("The game has only one outfit for this person. You can still change the textures.", Ui.Small);
        }

        static bool OutfitRow(string label, ClothChanger c, bool body, bool lucius)
        {
            var sets = body ? c.BodySets : c.HeadSets;
            // without clothes there is only a head and two hands in the air
            var names = sets.Where(s => !(body && s == "NONE") && !Bare.IsMatch(s)).ToList();
            if (names.Count < 2) return false;
            var worn = (body ? c.Body : c.Head).FirstOrDefault(r => r && r.enabled && !r.name.ToLower().Contains("hair"));
            int at = names.IndexOf(worn ? sets.Find(s => s != "NONE" && worn.name.Contains(s)) : "NONE");
            GUILayout.Label(label, Ui.Small);
            int next = GUILayout.SelectionGrid(at, names.Select(n => n == "NONE" ? "Nothing" : n == "Hatsor" ? "Hat" : Util.Pretty(n)).ToArray(), 3, Ui.Choice);
            if (next == at || next < 0) return true;
            // the number is what the game saves, so for everybody else it goes back to what it was
            int set = sets.IndexOf(names[next]), was = body ? c.CurrentBody : c.CurrentHead;
            Util.Try("Outfit", () =>
            {
                if (body) { c.CurrentBody = set; c.ChangeBody(); if (!lucius) c.CurrentBody = was; }
                else { c.CurrentHead = set; c.ChangeHead(); if (!lucius) c.CurrentHead = was; }
            });
            return true;
        }

        // ---- versions of a building ----

        static List<DevEdits.Version> _versions;

        static void VersionPart(WorldObject w)
        {
            Ui.Header("Versions");
            var worn = Worn(w.gameObject, -1);
            bool burned = worn != null && worn.Text.EndsWith(Burned);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Normal", burned ? Ui.Off : Ui.On) && burned) Do("Burn", () => Wear(w.gameObject, -1, null, null));
            if (GUILayout.Button("Burned down", burned ? Ui.On : Ui.Off) && !burned) Do("Burn", () => Burn(w.gameObject));
            GUILayout.EndHorizontal();
            if (!w.HighPoly) { GUILayout.Label("Fly closer to load the rest of this place.", Ui.Small); return; }
            if (_versions == null || _versions.Any(v => !v.Go))
            {
                if (Event.current.type != EventType.Layout) GUIUtility.ExitGUI();
                _versions = DevEdits.Versions(w);
            }

            if (DevEdits.ChapterParts(w).Count > 0)
            {
                GUILayout.Label("The way it is in another chapter", Ui.Small);
                int pick = GUILayout.SelectionGrid(-1, ChapterNames, 5, Ui.Button);
                if (pick >= 0)
                    Do("Chapter", () =>
                    {
                        int n = DevEdits.SetChapter(w, Game.Chapter.Prologue + pick);
                        TrainerBehaviour.Toast(n == 0 ? "That looks the same as now" : n == 1 ? "1 thing changed" : n + " things changed");
                    });
            }
            if (_versions.Count == 0) return;
            GUILayout.Label("Parts the story switches on and off", Ui.Small);
            if (_versions.Count > 10) _versionSearch = Search(_versionSearch); else _versionSearch = "";
            foreach (var v in _versions)
            {
                if (!v.Go || !Has(v.Name, _versionSearch)) continue;
                bool on = DevEdits.IsShown(v.Go);
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label(v.Name, Ui.Label);
                if (GUILayout.Button(on ? "ON" : "OFF", on ? Ui.On : Ui.Off, GUILayout.Width(52))) Do("Version", () => DevEdits.SetShown(v.Go, !on));
                GUILayout.EndHorizontal();
            }
        }

        // ---- choosing a texture ----

        const int MaxShown = 60;

        static void TexturePart(bool person)
        {
            Ui.Header("Textures");
            var parts = _sel.GetComponentsInChildren<Renderer>().Where(r => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer) && r.sharedMaterials.Length > 0).ToList();
            if (parts.Count == 0) { GUILayout.Label("Nothing here has a texture.", Ui.Small); return; }
            if (person)
            {
                parts = parts.Where(r => r.sharedMaterials.Any(Cloth)).ToList();
                if (parts.Count == 0) { GUILayout.Label("Nothing here can be changed.", Ui.Small); return; }
                if (!parts.Contains(_part) || !Cloth(_part.sharedMaterials[Mathf.Min(_slot, _part.sharedMaterials.Length - 1)])) { _part = parts[0]; _slot = -1; NextPart(parts); }
                _wide = false;
            }
            else if (!parts.Contains(_part)) { _part = parts.Count == 1 ? parts[0] : null; _wide = !_part; }
            else if (parts.Count > 1) _wide = GUILayout.SelectionGrid(_wide ? 1 : 0, new[] { "What I clicked", "All of it" }, 2, Ui.Choice) == 1;

            if (!_wide)
            {
                var mats = _part.sharedMaterials;
                _slot = Mathf.Clamp(_slot, 0, mats.Length - 1);
                GUILayout.BeginHorizontal(Ui.Row);
                Rect r = GUILayoutUtility.GetRect(48, 48, GUILayout.Width(48), GUILayout.Height(48));
                if (Event.current.type == EventType.Repaint && mats[_slot] && mats[_slot].HasProperty("_MainTex") && mats[_slot].mainTexture) GUI.DrawTexture(r, Thumb(mats[_slot].mainTexture), ScaleMode.ScaleAndCrop, false);
                GUILayout.Space(8);
                GUILayout.BeginVertical();
                GUILayout.Label(Util.Pretty(_part.name), Ui.Label);
                GUILayout.Label(mats[_slot] ? mats[_slot].name : "No texture", Ui.Small);
                GUILayout.EndVertical();
                if ((mats.Length > 1 || (person && parts.Count > 1)) && Ui.Btn("Next part", 84)) Do("Part", () => NextPart(person ? parts : new List<Renderer> { _part }));
                GUILayout.EndHorizontal();
            }
            var target = _wide ? _sel : _part.gameObject;
            int slot = _wide ? -1 : _slot;
            if (Worn(target, slot) != null && Ui.Btn("Back to the original")) Do("Texture", () => Wear(target, slot, null, null));

            if (_newTextures && Event.current.type == EventType.Layout) { _newTextures = false; Util.Try("Textures", AddLoaded); }
            _texSearch = Search(_texSearch);
            if (_bundles == null || _bundles.Count == 0) _bundles = Game.Get.buildingbundles.Keys.OrderBy(k => k).ToList();
            GUILayout.BeginHorizontal();
            if (_bundles.Count > 0)
            {
                if (Ui.Btn("<", 28)) _from = (_from + _bundles.Count - 1) % _bundles.Count;
                if (Ui.Btn("Add those from " + Util.Pretty(_bundles[_from]))) Do("Textures", () => { AddFrom(_bundles[_from]); TrainerBehaviour.Toast(_textures.Count + " textures to choose from"); });
                if (Ui.Btn(">", 28)) _from = (_from + 1) % _bundles.Count;
            }
            if (Ui.Btn("Refresh", 72)) Do("Textures", AddLoaded);
            GUILayout.EndHorizontal();

            var all = _textures.Where(t => t && Has(t.name, _texSearch) && (person ? Cloth(t) : !Body.IsMatch(t.name))).ToList();
            var show = all.Take(MaxShown).ToList();
            const int columns = 5;
            const float cell = 78;
            for (int i = 0; i < show.Count; i += columns)
            {
                GUILayout.BeginHorizontal();
                for (int k = i; k < Mathf.Min(i + columns, show.Count); k++)
                {
                    var t = show[k];
                    Rect r = GUILayoutUtility.GetRect(cell, cell + 14, GUILayout.Width(cell), GUILayout.Height(cell + 14));
                    if (GUI.Button(r, "", Ui.Off)) Do("Texture", () => Wear(target, slot, t.name, m => t));
                    if (Event.current.type != EventType.Repaint) continue;
                    GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, cell - 6, cell - 6), Thumb(t.mainTexture), ScaleMode.ScaleAndCrop, false);
                    GUI.Label(new Rect(r.x + 2, r.y + cell - 2, cell - 4, 14), Short(t.name), Ui.Tiny);
                }
                GUILayout.EndHorizontal();
            }
            if (all.Count > MaxShown) GUILayout.Label(MaxShown + " of " + all.Count + " shown. Search to find the others.", Ui.Small);
        }

        static readonly Dictionary<Texture, Texture2D> Thumbs = new Dictionary<Texture, Texture2D>();

        // Most textures of this game are so dark that you could not tell them apart, so the small pictures are brighter
        static Texture Thumb(Texture t)
        {
            Texture2D small;
            if (Thumbs.TryGetValue(t, out small) && small) return small;
            var was = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(96, 96, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            small = new Texture2D(96, 96, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            small.ReadPixels(new Rect(0, 0, 96, 96), 0, 0);
            var px = small.GetPixels();
            float light = px.Average(c => c.grayscale);
            float curve = Mathf.Clamp(Mathf.Log(0.42f) / Mathf.Log(Mathf.Clamp(light, 0.01f, 0.95f)), 0.35f, 1f);
            for (int i = 0; i < px.Length; i++) px[i] = new Color(Mathf.Pow(px[i].r, curve), Mathf.Pow(px[i].g, curve), Mathf.Pow(px[i].b, curve));
            small.SetPixels(px);
            small.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            return Thumbs[t] = small;
        }

        static bool Cloth(Material m) => m && !Skin.IsMatch(m.name) && !Bare.IsMatch(m.name);

        static string Short(string name)
        {
            var p = name.Split('_').Where(x => x.Length > 0).ToArray();
            return string.Join(" ", p.Skip(Math.Max(0, p.Length - 2)).ToArray());
        }

        static void NextPart(List<Renderer> parts)
        {
            bool one = parts.Count == 1 && !parts[0].sharedMaterials.Any(Cloth);
            for (int i = 0; i < 100; i++)
            {
                if (++_slot >= _part.sharedMaterials.Length) { _slot = 0; _part = parts[(parts.IndexOf(_part) + 1) % parts.Count]; }
                if (one || Cloth(_part.sharedMaterials[_slot])) return;
            }
        }

        // ---- spawning ----

        class Place3D
        {
            public string Name, Path;
            public AssetBundle Bundle;
        }

        static List<Place3D> _places;

        static List<Place3D> Places()
        {
            if (_places != null && _places.Count > 0 && _places[0].Bundle) return _places;
            _places = new List<Place3D>();
            foreach (var b in Game.Get.buildingbundles.Values.Concat(new[] { Game.Get.highBundle }).Where(b => b))
                foreach (var path in b.GetAllAssetNames())
                {
                    string n = Path.GetFileNameWithoutExtension(path);
                    if (!path.EndsWith(".prefab") || n.EndsWith("_low") || n.StartsWith("cutscene")) continue;
                    bool inside = Regex.IsMatch(n, "_details?$");
                    n = Regex.Replace(n, "^(building|environment)_|_high|_details?$", "");
                    _places.Add(new Place3D { Name = Util.Pretty(n) + (inside ? ", inside" : ""), Path = path, Bundle = b });
                }
            return _places = _places.OrderBy(p => p.Name).ToList();
        }

        static void SpawnPage()
        {
            int tab = GUILayout.SelectionGrid(_spawnTab, SpawnNames, 3, Ui.Choice);
            if (tab != _spawnTab) { _spawnTab = tab; _spawnSearch = ""; GUIUtility.keyboardControl = 0; GUIUtility.ExitGUI(); }
            _spawnSearch = Search(_spawnSearch);
            if (_spawnTab == 0)
            {
                GUILayout.Label("Walk up to a spawned item and press Use to take it.", Ui.Small);
                foreach (var e in Items.All)
                    if (Row(e.Name)) Do("Spawn", () => SpawnItem(e));
            }
            else if (_spawnTab == 1)
            {
                GUILayout.Label("These are copies that stand where you put them. They do not talk, walk or take part in the story.", Ui.Small);
                foreach (var c in Travel.People.Concat(Travel.Away).Where(c => c).OrderBy(c => c.name).ToList())
                    if (Row(Util.Pretty(c.name))) Do("Spawn", () => Spawned(DevEdits.Spawn(c.gameObject, Util.Pretty(c.name), true)));
                if (Event.current.type == EventType.Repaint) Travel.RefreshLists(false);
            }
            else
            {
                GUILayout.Label("The outside and the inside of a building are separate. Big ones take a moment.", Ui.Small);
                foreach (var p in Places())
                    if (Row(p.Name)) Do("Spawn", () => Spawned(DevEdits.Spawn(p.Bundle.LoadAsset<GameObject>(p.Path), p.Name, false, true)));
            }
        }

        static bool Row(string name)
        {
            if (!Has(name, _spawnSearch)) return false;
            GUILayout.BeginHorizontal(Ui.Row);
            GUILayout.Label(name, Ui.Label);
            bool hit = Ui.Btn("Spawn", 64);
            GUILayout.EndHorizontal();
            return hit;
        }

        static void SpawnItem(Items.Entry e)
        {
            var prefab = Resources.Load<GameObject>("Items/" + e.Id);
            if (!prefab) { TrainerBehaviour.Toast("The game has no " + e.Name); return; }
            var t = DevEdits.Spawn(prefab, e.Name, false);
            t.Item = e;
            Spawned(t);
        }

        // ---- changes ----

        static void ChangesPage()
        {
            if (DevEdits.All.Count == 0 && DevEdits.Spawned.Count == 0) { GUILayout.Label("Nothing spawned or changed yet. Outfits are not listed here, change them back on the person.", Ui.Label); return; }
            if (Ui.Confirm("devundo", "Undo everything", 150)) Do("Undo", () => { _placing = null; _sel = null; DevEdits.UndoAll(); });
            if (DevEdits.Spawned.Count > 0) Ui.Header("Spawned");
            foreach (var t in DevEdits.Spawned.ToList())
            {
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label(t.Name, Ui.Label);
                if (t.Go && Ui.Btn("Select", 64)) Do("Select", () => Select(t.Go, null, 0));
                if (Ui.Btn("Delete", 64)) Do("Delete", () => Remove(t));
                GUILayout.EndHorizontal();
            }
            if (DevEdits.All.Count > 0) Ui.Header("Changed");
            foreach (var e in DevEdits.All.ToList())
            {
                GUILayout.BeginHorizontal(Ui.Row);
                GUILayout.Label(e.Text, Ui.Label);
                if (Ui.Btn("Undo", 64)) Do("Undo", () => DevEdits.Undo(e));
                GUILayout.EndHorizontal();
            }
        }

        // ---- the box around what is selected ----

        static Material _lines;

        static void Box(Camera cam)
        {
            var parts = _sel.GetComponentsInChildren<Renderer>().Where(r => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)).ToList();
            if (!cam || parts.Count == 0) return;
            var b = Around(parts[0]);
            foreach (var r in parts) b.Encapsulate(Around(r));
            if (!_lines)
            {
                _lines = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                _lines.SetInt("_ZTest", (int)CompareFunction.Always);
                _lines.SetInt("_Cull", (int)CullMode.Off);
            }
            _lines.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix();
            GL.Begin(GL.LINES);
            GL.Color(Ui.Orange);
            for (int i = 0; i < 8; i++)
                for (int axis = 0; axis < 3; axis++)
                    if ((i & (1 << axis)) == 0) Line(cam, Corner(b, i), Corner(b, i | (1 << axis)));
            GL.End();
            GL.PopMatrix();
        }

        // the game gives people very roomy bounds, their bones show where they really are
        static Bounds Around(Renderer r)
        {
            var skin = r as SkinnedMeshRenderer;
            var bones = skin ? skin.bones.Where(x => x).ToList() : null;
            if (bones == null || bones.Count < 3) return r.bounds;
            var b = new Bounds(bones[0].position, Vector3.zero);
            foreach (var x in bones) b.Encapsulate(x.position);
            b.Expand(0.16f);
            return b;
        }

        static Vector3 Corner(Bounds b, int i) => b.center + Vector3.Scale(b.extents, new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1));

        static void Line(Camera cam, Vector3 a, Vector3 b)
        {
            // cut off what is behind the camera
            var t = cam.transform;
            float edge = _rect.x * _scale - 4f;
            float da = Vector3.Dot(a - t.position, t.forward) - 0.1f, db = Vector3.Dot(b - t.position, t.forward) - 0.1f;
            if (da < 0f && db < 0f) return;
            if (da < 0f) a = Vector3.Lerp(a, b, da / (da - db)); else if (db < 0f) b = Vector3.Lerp(b, a, db / (db - da));
            Vector3 p = cam.WorldToScreenPoint(a), q = cam.WorldToScreenPoint(b);
            // and what would run over the window
            if (p.x > edge && q.x > edge) return;
            if (p.x > edge) p = Vector3.Lerp(q, p, (edge - q.x) / (p.x - q.x)); else if (q.x > edge) q = Vector3.Lerp(p, q, (edge - p.x) / (q.x - p.x));
            for (int o = 0; o < 2; o++)
            {
                GL.Vertex3(p.x + o, p.y + o, 0f);
                GL.Vertex3(q.x + o, q.y + o, 0f);
            }
        }
    }
}
