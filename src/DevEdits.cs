using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lucius3Trainer
{
    // Everything the dev view changes is only a layer on top of the game. Originals are never switched on or off, moved or
    // destroyed, because the game writes that into the save and the story depends on it. Deleting something makes it invisible
    // and lets you walk through it, and showing a hidden version of a building puts a copy without any scripts in its place.
    internal static class DevEdits
    {
        // ---- finding a thing again after its building was unloaded and came back ----

        public class Ref
        {
            GameObject _go;
            readonly WorldObject _world;
            readonly SaveGameObject.ObjectType _part;
            readonly int[] _path;
            readonly string _name;

            public Ref(GameObject go)
            {
                _go = go;
                _name = go.name;
                _world = Up<WorldObject>(go.transform);
                if (!_world || go == _world.gameObject) return;
                var path = new List<int>();
                for (var t = go.transform; t; t = t.parent)
                {
                    if (_world.HighPoly && t == _world.HighPoly.transform) _part = SaveGameObject.ObjectType.HighPoly;
                    else if (_world.DetailObject && t == _world.DetailObject.transform) _part = SaveGameObject.ObjectType.DetailObject;
                    else { path.Insert(0, t.GetSiblingIndex()); continue; }
                    _path = path.ToArray();
                    return;
                }
            }

            public bool Gone => !_go && (!_world || _path == null);

            public GameObject Get()
            {
                if (_go || !_world || _path == null) return _go;
                var root = _part == SaveGameObject.ObjectType.HighPoly ? _world.HighPoly : _world.DetailObject;
                var loaded = root ? root.GetComponent<SaveGameObject>() : null;
                if (!loaded || !loaded.fullyLoaded) return null;
                var t = root.transform;
                foreach (int i in _path)
                {
                    if (i >= t.childCount) return null;
                    t = t.GetChild(i);
                }
                return t.name == _name ? _go = t.gameObject : null;
            }
        }

        // like GetComponentInParent, but that one skips things that are switched off
        public static T Up<T>(Transform t) where T : Component
        {
            for (; t; t = t.parent)
            {
                var c = t.GetComponent<T>();
                if (c) return c;
            }
            return null;
        }

        // ---- changes ----

        public abstract class Edit
        {
            public Ref Target;
            public string Text;
            public object Group; // changes that belong to one click
            public abstract void Apply(GameObject go);
            public abstract void Undo();
            public virtual void EveryFrame() { }
        }

        public class Hide : Edit
        {
            readonly List<Renderer> _renderers = new List<Renderer>();
            readonly List<Light> _lights = new List<Light>();
            readonly List<Collider> _colliders = new List<Collider>();
            readonly List<AudioSource> _sounds = new List<AudioSource>();
            readonly HashSet<Object> _on = new HashSet<Object>(), _known = new HashSet<Object>();
            Collider _body;

            public override void Apply(GameObject go)
            {
                var who = go.GetComponent<Character>();
                // people need their body to stand on the ground, so only Lucius walks through it
                _body = who ? go.GetComponent<CapsuleCollider>() : null;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (_known.Add(r)) _renderers.Add(r);
                foreach (var l in go.GetComponentsInChildren<Light>(true)) if (_known.Add(l)) _lights.Add(l);
                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    // triggers belong to the story, but things you can pick up or use have to go
                    if (c != _body && (!c.isTrigger || c.GetComponent<Item>()) && _known.Add(c)) _colliders.Add(c);
                foreach (var s in go.GetComponentsInChildren<AudioSource>(true))
                    if (_known.Add(s)) { _sounds.Add(s); if (!s.mute) _on.Add(s); s.mute = true; }
                Through(true);
                EveryFrame();
            }

            void Through(bool on)
            {
                if (!_body || !Player.Get || !_body.gameObject.activeInHierarchy) return;
                foreach (var c in Player.Get.GetComponents<Collider>()) if (c.enabled) Physics.IgnoreCollision(_body, c, on);
            }

            // the game switches some of these back on by itself
            public override void EveryFrame()
            {
                foreach (var r in _renderers) if (r && r.enabled) { r.enabled = false; _on.Add(r); }
                foreach (var l in _lights) if (l && l.enabled) { l.enabled = false; _on.Add(l); }
                foreach (var c in _colliders) if (c && c.enabled) { c.enabled = false; _on.Add(c); }
            }

            public override void Undo()
            {
                foreach (var r in _renderers) if (r && _on.Contains(r)) r.enabled = true;
                foreach (var l in _lights) if (l && _on.Contains(l)) l.enabled = true;
                foreach (var c in _colliders) if (c && _on.Contains(c)) c.enabled = true;
                foreach (var s in _sounds) if (s && _on.Contains(s)) s.mute = false;
                Through(false);
            }
        }

        public class Show : Edit
        {
            GameObject _copy;

            public override void Apply(GameObject go)
            {
                if (_copy) return;
                _copy = Copy(go, go.name);
                _copy.transform.position = go.transform.position;
                _copy.transform.rotation = go.transform.rotation;
            }

            // the building it belongs to can unload
            public override void EveryFrame()
            {
                if (_copy && !Target.Get()) Object.Destroy(_copy);
            }

            public override void Undo()
            {
                if (_copy) Object.Destroy(_copy);
            }
        }

        public class Look : Edit
        {
            public Func<Material, Material> Swap;
            public int Slot = -1; // all of them
            readonly Dictionary<Renderer, Material[]> _was = new Dictionary<Renderer, Material[]>();

            public override void Apply(GameObject go)
            {
                foreach (var r in Slot >= 0 ? go.GetComponents<Renderer>() : go.GetComponentsInChildren<Renderer>(true))
                {
                    if (_was.ContainsKey(r) || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                    var was = r.sharedMaterials;
                    var now = (Material[])was.Clone();
                    for (int i = 0; i < now.Length; i++)
                        // a whole building keeps its windows, plants and stains
                        if (Slot == i || (Slot < 0 && now[i] && now[i].renderQueue < 2450)) now[i] = Swap(now[i]) ?? now[i];
                    _was[r] = was;
                    r.sharedMaterials = now;
                }
            }

            public override void Undo()
            {
                foreach (var p in _was) if (p.Key) p.Key.sharedMaterials = p.Value;
                _was.Clear();
            }
        }

        public static readonly List<Edit> All = new List<Edit>();
        static float _next;

        public static void Add(Edit e, GameObject go, string text)
        {
            e.Target = new Ref(go);
            e.Text = text;
            All.Add(e);
            e.Apply(go);
        }

        public static void Undo(Edit e)
        {
            int at = All.IndexOf(e);
            if (at < 0) return;
            // textures can lie on top of each other, so later ones come off first and go back on after
            var later = e is Look ? All.Skip(at + 1).OfType<Look>().ToList() : new List<Look>();
            for (int i = later.Count - 1; i >= 0; i--) later[i].Undo();
            All.RemoveAt(at);
            Util.Try("Undo", e.Undo);
            foreach (var l in later)
            {
                var go = l.Target.Get();
                if (go) l.Apply(go);
            }
        }

        public static void UndoAll()
        {
            for (int i = All.Count - 1; i >= 0; i--) Util.Try("Undo", All[i].Undo);
            All.Clear();
            foreach (var s in Spawned) if (s.Go) Object.Destroy(s.Go);
            Spawned.Clear();
        }

        public static void Update()
        {
            if (All.Count > 0)
            {
                foreach (var e in All) e.EveryFrame();
                if (Time.unscaledTime > _next)
                {
                    _next = Time.unscaledTime + 0.5f;
                    All.RemoveAll(e => e.Target.Gone); // another level
                    foreach (var e in All)
                    {
                        var go = e.Target.Get();
                        if (go) Util.Try("Dev view change", () => e.Apply(go));
                    }
                }
            }
            if (Spawned.Count > 0) Spawned.RemoveAll(s => !s.Go);
        }

        // ---- copies ----

        public class Thing
        {
            public GameObject Go;
            public string Name;
            public Items.Entry Item;
            public bool Person;
            public Vector3 Scale;
            public float Size = 1f;
        }

        public static readonly List<Thing> Spawned = new List<Thing>();
        static GameObject _vault, _root;

        // Only what makes it look right. Everything else could start scenes, change the save or hurt you.
        static readonly HashSet<string> KeepScripts = new HashSet<string>
        {
            "ClothChanger", "ClothHelper", "HatScript", "HairRenderer", "CharacterFaceAnims",
            "LightOptimizer", "LightOccluder", "HxVolumetricLight", "FoggyLight",
            "RFX4_ShaderColorGradient", "RFX4_ShaderFloatCurve", "RFX4_LightCurves", "RFX4_ParticleLight", "RFX4_MaterialQueue", "RFX4_Turbulence",
            "FadeInOutParticles", "FadeInOutLight", "WireBetweenObjects",
        };

        static bool Keep(Component c)
        {
            if (c is MonoBehaviour) return KeepScripts.Contains(c.GetType().Name);
            var col = c as Collider;
            if (col) return !col.isTrigger && !(col is CharacterController);
            return c is Transform || c is Renderer || c is MeshFilter || c is Light || c is ParticleSystem || c is Animator || c is Animation
                || c is Cloth || c is LODGroup || c is ReflectionProbe || c is Projector || c is TextMesh;
        }

        static bool Needed(Component c)
        {
            foreach (var other in c.GetComponents<Component>())
            {
                if (!other || other == c) continue;
                foreach (RequireComponent r in other.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                    foreach (var t in new[] { r.m_Type0, r.m_Type1, r.m_Type2 })
                        if (t != null && t.IsInstanceOfType(c)) return true;
            }
            return false;
        }

        static void Strip(GameObject go)
        {
            for (int pass = 0; pass < 8; pass++)
            {
                bool left = false;
                foreach (var c in go.GetComponentsInChildren<Component>(true))
                {
                    if (!c || Keep(c)) continue;
                    if (Needed(c)) left = true; else Object.DestroyImmediate(c);
                }
                if (!left) return;
            }
        }

        static GameObject Copy(GameObject from, string name, bool building = false)
        {
            if (!_vault)
            {
                // inside something that is switched off, no script of the copy ever wakes up
                _vault = new GameObject("TrainerDevVault");
                _vault.SetActive(false);
            }
            if (!_root) _root = new GameObject("TrainerDev");
            var go = (GameObject)Object.Instantiate(from, _vault.transform);
            go.name = name;
            go.transform.localScale = from.transform.lossyScale;
            Strip(go);
            // the game switches the rooms of a building on one by one after loading it
            if (building) foreach (Transform t in go.transform) t.gameObject.SetActive(true);
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) a.fireEvents = false;
            go.SetActive(true);
            go.transform.SetParent(_root.transform, true);
            return go;
        }

        public static Thing Spawn(GameObject from, string name, bool person, bool building = false)
        {
            var go = Copy(from, name, building);
            if (person)
            {
                var a = go.GetComponent<Animator>();
                a.applyRootMotion = false;
                if (a.HasState(0, Animator.StringToHash("Idle"))) a.Play("Idle");
                int layer = LayerMask.NameToLayer("Enemy");
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            }
            var thing = new Thing { Go = go, Name = name, Person = person, Scale = go.transform.localScale };
            Spawned.Add(thing);
            return thing;
        }

        public static Thing SpawnedBy(GameObject go) => go ? Spawned.Find(s => s.Go && go.transform.IsChildOf(s.Go.transform)) : null;

        public static void Remove(Thing t)
        {
            if (t.Go) Object.Destroy(t.Go);
            Spawned.Remove(t);
        }

        // ---- the versions of a building ----

        public class Version
        {
            public GameObject Go;
            public string Name;
        }

        static readonly Regex StateWords = new Regex("burn|fire|broken|damag|destroy|wreck|ruin|crash|blood|dead|fallen|upsidedown|chapter|prologue|effect", RegexOptions.IgnoreCase);

        static IEnumerable<GameObject> Parts(WorldObject w) => new[] { w.HighPoly, w.DetailObject }.Where(g => g);

        // Every lamp has an invisible box the game uses to see if it is on screen
        public static bool CanSee(Renderer r) => !r.GetComponent<LightOccluder>();

        static bool Visible(GameObject go) => go.GetComponentsInChildren<Renderer>(true).Any(CanSee);

        public static List<Version> Versions(WorldObject w)
        {
            var list = new List<Version>();
            foreach (var part in Parts(w)) Collect(part.transform, list, 0);
            return list.OrderBy(v => v.Name).ToList();
        }

        static void Collect(Transform t, List<Version> list, int depth)
        {
            // these switch rooms off while you can not see them, that is not another version
            bool culled = t.GetComponent("CullChildObjectsByRadius") || t.Cast<Transform>().Any(c => c.GetComponent("CullSiblingsByPlane"));
            bool chapter = t.GetComponent<ActivateChildrenOnChapter>();
            foreach (Transform c in t)
            {
                bool on = c.gameObject.activeSelf;
                if (!on && culled) continue;
                bool group = c.GetComponent<ActivateChildrenOnChapter>(); // what is inside it changes, not the group
                if (depth > 0 && !(on && group) && (!on || chapter || StateWords.IsMatch(c.name)) && Visible(c.gameObject))
                    list.Add(new Version { Go = c.gameObject, Name = Util.Pretty(c.name) });
                else if (on) Collect(c, list, depth + 1);
            }
        }

        public static List<ActivateChildrenOnChapter> ChapterParts(WorldObject w) =>
            Parts(w).SelectMany(p => p.GetComponentsInChildren<ActivateChildrenOnChapter>(true)).Where(a => a.chapters.Count > 0 && a.transform.childCount > 0).ToList();

        static Edit ChangeOf(GameObject go) => All.Find(e => !(e is Look) && e.Target.Get() == go);

        public static void SetShown(GameObject go, bool shown, object group = null)
        {
            var e = ChangeOf(go);
            if (e != null) Undo(e);
            if (go.activeInHierarchy == shown) return;
            Add(shown ? (Edit)new Show { Group = group } : new Hide { Group = group }, go, (shown ? "Shown: " : "Deleted: ") + Util.Pretty(go.name));
        }

        public static bool IsShown(GameObject go)
        {
            var e = ChangeOf(go);
            return e == null ? go.activeInHierarchy : e is Show;
        }

        public static int SetChapter(WorldObject w, Game.Chapter chapter)
        {
            foreach (var e in All.Where(e => ReferenceEquals(e.Group, w)).ToList()) Undo(e);
            int n = 0;
            foreach (var a in ChapterParts(w))
            {
                bool want = a.chapters.Contains(chapter);
                if (want == a.chapters.Contains(Game.Get.CurrentChapter)) continue;
                foreach (Transform t in a.transform)
                {
                    if (!Visible(t.gameObject)) continue;
                    SetShown(t.gameObject, want, w);
                    n++;
                }
            }
            return n;
        }
    }
}
