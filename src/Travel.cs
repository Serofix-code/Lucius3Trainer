using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lucius3Trainer
{
    internal static class Travel
    {
        // ---- holding Lucius in place while the town loads around him ----

        public static bool Holding { get; private set; }
        static float _holdStart;
        static bool _snap;
        static Player _held;

        public static bool HasSafeSpot { get; private set; }
        public static Vector3 SafeSpot { get; private set; }
        static Player _safeFor;

        public static void DetachFromGround(Player p)
        {
            if (p.transform.parent) p.transform.parent = null;
            p.GetComponent<CharacterController>().enabled = false;
            p.GetComponent<CapsuleCollider>().enabled = false;
            var body = p.GetComponent<Rigidbody>();
            if (!body.isKinematic) body.velocity = Vector3.zero;
            body.isKinematic = true;
            p.movement.m_IsGrounded = true;
            p.myAnimator.SetFloat("Forward", 0f);
            p.myAnimator.SetFloat("Turn", 0f);
            p.myAnimator.SetBool("OnGround", true);
        }

        public static void HoldUntilLoaded(bool snapToGround)
        {
            if (!Util.InGame) return;
            Holding = true;
            _holdStart = Time.unscaledTime;
            _snap = snapToGround;
            _held = Player.Get;
            DetachFromGround(_held);
            if (WorldManager.Get) WorldManager.Get.refreshArea = true;
        }

        static void Release()
        {
            Holding = false;
            if (!_held) return;
            var p = _held;
            if (_snap)
            {
                RaycastHit hit;
                if (Physics.SphereCast(p.transform.position + Vector3.up * 1.2f, 0.25f, Vector3.down, out hit, 300f, p.movement.collisionMask, QueryTriggerInteraction.Ignore))
                    p.transform.position = hit.point + Vector3.up * 0.05f;
            }
            p.GetComponent<CapsuleCollider>().enabled = false;
            p.GetComponent<CharacterController>().enabled = true;
            p.movement.m_jumping = false;
            p.ResetMovement();
            Cheats.SafeFall = true;
        }

        public static void Update()
        {
            if (!Util.InGame) { Holding = false; HasSafeSpot = false; return; }
            var p = Player.Get;
            if (_safeFor != p) { _safeFor = p; HasSafeSpot = false; }

            if (Holding)
            {
                if (_held != p) { Holding = false; return; }
                float t = Time.unscaledTime - _holdStart;
                bool loading = WorldManager.Get && (WorldManager.Get.populating || WorldManager.Get.refreshArea);
                if ((t > 0.3f && !loading) || t > 10f) Release();
                return;
            }

            if (!Noclip.Active && !Freecam.Active && !Cheats.SafeFall && !p.BirdPlayer && !Util.InCutscene && p.movement.m_IsGrounded && p.movement.m_groundHitInfo.collider)
            {
                SafeSpot = p.transform.position;
                HasSafeSpot = true;
            }
        }

        // ---- going places ----

        public static void To(Vector3 pos, bool snapToGround)
        {
            if (!Util.InGame || Util.InCutscene) { TrainerBehaviour.Toast("Not during a cutscene"); return; }
            if (Player.Get.BirdPlayer) { TrainerBehaviour.Toast("Land the raven first"); return; }
            if (Freecam.Active) Freecam.Disable();
            var p = Player.Get;
            if (p.movement.m_Climbing) p.movement.DetachClimb();
            p.movement.m_Grabbing = false;
            MainHUD.Get.FadeOut();
            p.isInside = false; // the room you arrive in switches it back on
            p.transform.position = pos;
            PlayerCamera.Get.transform.position = pos + Vector3.up;
            p.movement.jumpStartHeight = pos.y;
            if (!Noclip.Active) HoldUntilLoaded(snapToGround);
        }

        public static void BackToSafety()
        {
            if (HasSafeSpot) To(SafeSpot, false);
            else if (Player.Get) Player.Get.Respawn();
        }

        // ---- saved spots ----

        public class Spot
        {
            public string Name, Scene;
            public Vector3 Pos;
        }

        static string FilePath => Path.Combine(Saves.Root, "spots.txt");
        static List<Spot> _spots;

        public static List<Spot> Spots
        {
            get
            {
                if (_spots != null) return _spots;
                _spots = new List<Spot>();
                Util.Try("Read spots", () =>
                {
                    if (!File.Exists(FilePath)) return;
                    foreach (var line in File.ReadAllLines(FilePath))
                    {
                        var part = line.Split('|');
                        if (part.Length != 5) continue;
                        var inv = CultureInfo.InvariantCulture;
                        _spots.Add(new Spot { Name = part[0], Scene = part[1], Pos = new Vector3(float.Parse(part[2], inv), float.Parse(part[3], inv), float.Parse(part[4], inv)) });
                    }
                });
                return _spots;
            }
        }

        public static string Scene => SceneManager.GetActiveScene().name;

        public static void AddSpot(string name, Vector3 pos)
        {
            name = (name ?? "").Replace("|", " ").Trim();
            if (name.Length == 0) name = "Spot " + (Spots.Count + 1);
            Spots.Add(new Spot { Name = name, Scene = Scene, Pos = pos });
            WriteSpots();
        }

        public static void RemoveSpot(Spot spot)
        {
            Spots.Remove(spot);
            WriteSpots();
        }

        static void WriteSpots() => Util.Try("Write spots", () =>
        {
            Directory.CreateDirectory(Saves.Root);
            var inv = CultureInfo.InvariantCulture;
            File.WriteAllLines(FilePath, Spots.Select(s => string.Join("|", new[] { s.Name, s.Scene, s.Pos.x.ToString("R", inv), s.Pos.y.ToString("R", inv), s.Pos.z.ToString("R", inv) })).ToArray());
        });

        // ---- places and people ----

        public static List<MapTarget> Places = new List<MapTarget>();
        public static List<Character> People = new List<Character>();
        static float _nextList;

        public static void RefreshLists(bool force)
        {
            if (!force && Time.unscaledTime < _nextList) return;
            _nextList = Time.unscaledTime + 2f;
            Places.Clear();
            People.Clear();
            if (!Util.InGame) return;
            foreach (var t in UnityEngine.Object.FindObjectsOfType<MapTarget>())
                if (t.building != Game.GameBuilding.None && !t.GetComponent<Player>() && !t.GetComponent<BirdMovement>()) Places.Add(t);
            Places.Sort((a, b) => string.Compare(a.building.ToString(), b.building.ToString(), StringComparison.Ordinal));

            // far away people are switched off but keep their place, the ones the story is not using sit at zero
            var parent = UnityEngine.Object.FindObjectOfType<OptimizeCharacters>();
            if (parent)
                foreach (Transform t in parent.transform)
                {
                    var c = t.GetComponent<Character>();
                    if (c && t.position.sqrMagnitude > 1f && t.localPosition.sqrMagnitude > 1f) People.Add(c);
                }
            Vector3 me = Player.Get.transform.position;
            People.Sort((a, b) => (a.transform.position - me).sqrMagnitude.CompareTo((b.transform.position - me).sqrMagnitude));
        }

        public static void DiscoverAll()
        {
            RefreshLists(true);
            foreach (var t in Places)
            {
                t.TargetActivated = true;
                var b = Notebook.Get ? Notebook.Get.NotebookSaveData.buildinglist.Find(o => o.id == t.building) : null;
                if (b != null) b.active = true;
            }
        }
    }
}
