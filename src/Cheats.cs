using HarmonyLib;
using UnityEngine;

namespace Lucius3Trainer
{
    // The on and off switches the patches look at, plus the parts that need to run every frame
    internal static class Cheats
    {
        public static bool God, SuperSpeed, InfiniteRaven, RavenIndoors, Unseen;

        // Solves the telekinesis puzzle that is open right now
        public static bool SolveTelekinesis;

        // Set after noclip and teleports so the drop to the ground can't kill you
        public static bool SafeFall;

        // The game kills you for any height change over 4 meters, also when you land higher up
        public static bool NoFallDeath => God || SafeFall || SuperSpeed || Plugin.JumpMult.Value > 1.01f;

        static readonly AccessTools.FieldRef<PlayerMovement, float> AirTime = AccessTools.FieldRefAccess<PlayerMovement, float>("airTime");

        public static float Gamespeed = 1f;

        public static void Update()
        {
            if (!Util.InGame) return;
            var move = Player.Get.movement;
            if (!move) return;

            // With fall deaths off, falling out of the world would never end
            if (NoFallDeath && !Noclip.Active && !Travel.Holding && !move.m_IsGrounded && AirTime(move) > 5f &&
                !Physics.Raycast(Player.Get.transform.position, Vector3.down, 2000f, move.collisionMask))
            {
                Travel.BackToSafety();
                TrainerBehaviour.Toast("You fell out of the world, back to the last safe spot");
            }

            if (SolveTelekinesis && CameraManager.Get.CameraState != CameraStates.TelekCamera) SolveTelekinesis = false;

            // The game resets its speed to 1 whenever the camera changes, so keep putting ours back
            if (Gamespeed != 1f && !Photo.Frozen && !Util.InCutscene && !Game.Get.Menu.activeInHierarchy)
            {
                var state = CameraManager.Get.CameraState;
                if (state == CameraStates.PlayerCamera || state == CameraStates.BirdCamera || state == CameraStates.FlyCam)
                    if (Game.Get.GameSpeed != Gamespeed) Game.Get.SetGameSpeed(Gamespeed);
            }
        }

        public static void SetGameSpeed(float speed)
        {
            Gamespeed = speed;
            if (Game.Get && !Photo.Frozen && !Game.Get.Menu.activeInHierarchy) Game.Get.SetGameSpeed(speed);
        }
    }
}
