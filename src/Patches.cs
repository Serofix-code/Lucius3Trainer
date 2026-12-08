using System;
using HarmonyLib;
using UnityEngine;

namespace Lucius3Trainer
{
    // Player.CanDie = false would be the easy god mode, but the map's fast travel uses the same
    // respawn code and stops working with it. So every way to die is handled on its own instead.
    internal static class Patches
    {
        // ---- movement ----

        [HarmonyPatch(typeof(PlayerControl), "MainUpdate")]
        static class Control
        {
            static bool Prefix(PlayerControl __instance, out float __state)
            {
                __state = __instance.movementSpeed;
                if (Noclip.Active || Travel.Holding || Photo.Frozen) return false;
                if (Cheats.SuperSpeed) __instance.movementSpeed *= Plugin.SpeedMult.Value;
                return true;
            }

            static void Finalizer(PlayerControl __instance, float __state) => __instance.movementSpeed = __state;
        }

        [HarmonyPatch(typeof(PlayerMovement), "Move")]
        static class FallDeath
        {
            static void Prefix(out bool __state)
            {
                __state = Player.Get.CanDie;
                if (Cheats.NoFallDeath) Player.Get.CanDie = false;
            }

            static void Finalizer(PlayerMovement __instance, bool __state)
            {
                Player.Get.CanDie = __state;
                if (__instance.m_IsGrounded && !Noclip.Active && !Travel.Holding) Cheats.SafeFall = false;
            }
        }

        [HarmonyPatch(typeof(PlayerMovement), "HandleGroundedMovement")]
        static class Jump
        {
            static void Prefix(PlayerMovement __instance, out bool __state) => __state = __instance.m_IsGrounded;

            static void Postfix(PlayerMovement __instance, bool __state)
            {
                if (!__state || __instance.m_IsGrounded) return;
                var body = __instance.GetComponent<Rigidbody>();
                var v = body.velocity;
                if (v.y < 0.5f) return; // vaulting over something low, the animation does the work
                float side = Cheats.SuperSpeed ? Mathf.Sqrt(Plugin.SpeedMult.Value) : 1f;
                body.velocity = new Vector3(v.x * side, v.y * Plugin.JumpMult.Value, v.z * side);
            }
        }

        [HarmonyPatch(typeof(Character), "CheckFalling")]
        static class PeopleWait
        {
            // after a teleport people can be there before their floor is
            static bool Prefix() => !Travel.Holding;
        }

        // ---- god mode ----

        [HarmonyPatch(typeof(KillPlayer), "OnTriggerEnter")]
        static class KillZone
        {
            static bool Prefix() => !Cheats.God;
        }

        [HarmonyPatch(typeof(ParticleCollision), "OnParticleCollision")]
        static class FallingThings
        {
            static bool Prefix() => !Cheats.God;
        }

        [HarmonyPatch(typeof(anistate_GameOver), "OnStateUpdate")]
        static class DeathAnimation
        {
            // get up again instead of respawning
            static bool Prefix(anistate_GameOver __instance, Animator animator, AnimatorStateInfo stateInfo, ref bool ___triggered)
            {
                if (!Cheats.God) return true;
                if (!___triggered && stateInfo.normalizedTime > __instance.whatTime)
                {
                    ___triggered = true;
                    animator.Play("Grounded");
                }
                return false;
            }
        }

        [HarmonyPatch(typeof(DerekAttackingWithBat), "Update")]
        static class DerekBat
        {
            static bool Prefix() => !Cheats.God;
        }

        [HarmonyPatch(typeof(CharacterDetection), "Update")]
        static class Seen
        {
            static bool Prefix() => !Cheats.God && !Cheats.Unseen;
        }

        [HarmonyPatch(typeof(CharacterAttacking), "Update")]
        static class ChurchFight
        {
            static void Prefix(CharacterAttacking __instance, ref float ___sinceEnable)
            {
                // The last attacker is left alone: his scene only continues after you win or retry it
                if (!Cheats.God || __instance.LastCharacterAlive || !Player.Get || Player.Get.isDying) return;
                var shot = __instance.killerObject._targ;
                if (!shot || !shot.activeInHierarchy) return;
                ___sinceEnable = 0f;
                shot.SetActive(false);
            }
        }

        // ---- raven ----

        [HarmonyPatch(typeof(Player), "TransformIntoBird")]
        static class Raven
        {
            // 1 while turning into the raven, 2 while turning back
            internal static int Step;

            static void Prefix(bool state, ref bool ____isInside, out bool __state)
            {
                __state = ____isInside;
                if (!Cheats.InfiniteRaven) return;
                Step = state ? 1 : 2;
                if (Cheats.RavenIndoors) ____isInside = false;
            }

            static void Finalizer(ref bool ____isInside, bool __state)
            {
                Step = 0;
                ____isInside = __state;
            }
        }

        [HarmonyPatch(typeof(Inventory), "CheckInventory")]
        static class RavenHeart
        {
            // turning into the raven asks "do you have a heart", turning back asks it again to take one away
            static void Postfix(ref bool __result)
            {
                if (Raven.Step == 1) __result = true;
                else if (Raven.Step == 2) __result = false;
            }
        }

        [HarmonyPatch(typeof(BirdMovement), "BirdUpdate")]
        static class RavenFlight
        {
            static bool Prefix(ref float ___moveSpeed)
            {
                ___moveSpeed = 75f * Plugin.RavenSpeed.Value;
                return !TrainerBehaviour.MenuOpen && !Freecam.Active;
            }
        }

        // ---- menu and camera ----

        [HarmonyPatch(typeof(CameraManager), "Update")]
        static class CameraKeys
        {
            // this is where the game locks the mouse again and where a right click leaves the free camera
            static bool Prefix() => !TrainerBehaviour.MenuOpen && !Freecam.Active;
        }

        [HarmonyPatch(typeof(PlayerCamera), "Move")]
        static class Look
        {
            static bool Prefix() => !TrainerBehaviour.MenuOpen;
        }

        // ---- the game's own F keys ----

        [HarmonyPatch(typeof(BugReporting.BugReportingMgr), "Update")]
        static class NoBugReport
        {
            // All this does is open the bug report box on F2 and F3
            static bool Prefix() => false;
        }

        [HarmonyPatch(typeof(FPSmeter), "Update")]
        static class NoFpsMeter
        {
            // F10 is also the game's frame counter
            static bool Prefix() => !Input.GetKeyDown(KeyCode.F10);
        }

        // ---- the rest ----

        [HarmonyPatch(typeof(FloatingTelekObject), "isDone")]
        static class Telekinesis
        {
            static void Postfix(ref bool __result)
            {
                if (Cheats.SolveTelekinesis) __result = true;
            }
        }

        [HarmonyPatch(typeof(CinemaDirector.SetTaskEvent), "Trigger")]
        static class NotebookInScenes
        {
            // A scene from another chapter ticks off tasks this chapter does not have. That error would leave the scene hanging forever.
            static Exception Finalizer(Exception __exception) => __exception is ArgumentOutOfRangeException ? null : __exception;
        }

        [HarmonyPatch(typeof(Achievements), "SetAchievement")]
        static class NoAchievements
        {
            static bool Prefix() => !Plugin.BlockAchievements.Value && !Story.Quiet;
        }

        [HarmonyPatch(typeof(Achievements), "SetStat")]
        static class NoStats
        {
            static bool Prefix() => !Story.Quiet;
        }

        [HarmonyPatch(typeof(Player), "Save", new Type[0])]
        static class SavePosition
        {
            // An autosave while you fly through a wall would put you inside that wall after loading
            static void Prefix(Player __instance, out Vector3 __state)
            {
                __state = __instance.transform.position;
                if ((Noclip.Active || Travel.Holding || Cheats.SafeFall) && Travel.HasSafeSpot)
                    __instance.transform.position = Travel.SafeSpot;
            }

            static void Finalizer(Player __instance, Vector3 __state) => __instance.transform.position = __state;
        }
    }
}
