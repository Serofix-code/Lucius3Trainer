using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Lucius3Trainer
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInProcess("Lucius3.exe")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "serofix.lucius3trainer";
        public const string Name = "Lucius III Trainer";
        public const string Version = "1.2.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<KeyCode> MenuKey, FreecamKey, NoclipKey, SpeedKey, GodKey, RavenKey, HintsKey, EspKey, PhotoKey, DevKey;
        internal static ConfigEntry<float> MenuScale, SpeedMult, JumpMult, RavenSpeed, FreecamSpeed, NoclipSpeed, HintRange;
        internal static ConfigEntry<bool> HintsPanel, HintsNext, Esp, EspBlocked, EspPeople, BlockAchievements, PhotoSteam;
        internal static ConfigEntry<int> PhotoShape, PhotoSize;

        void Awake()
        {
            Log = Logger;

            MenuKey = Config.Bind("Keys", "Menu", KeyCode.F1, "Open or close the trainer");
            FreecamKey = Config.Bind("Keys", "Freecam", KeyCode.F2, "Free camera on or off");
            NoclipKey = Config.Bind("Keys", "Noclip", KeyCode.F3, "Noclip on or off");
            SpeedKey = Config.Bind("Keys", "SuperSpeed", KeyCode.F4, "Super speed on or off");
            GodKey = Config.Bind("Keys", "GodMode", KeyCode.F5, "God mode on or off");
            RavenKey = Config.Bind("Keys", "InfiniteRaven", KeyCode.F6, "Infinite raven on or off");
            HintsKey = Config.Bind("Keys", "Hints", KeyCode.F7, "Hint panel on or off");
            EspKey = Config.Bind("Keys", "Markers", KeyCode.F8, "Markers on things you can use, on or off");
            PhotoKey = Config.Bind("Keys", "PhotoMode", KeyCode.F10, "Photo mode on or off");
            DevKey = Config.Bind("Keys", "DevView", KeyCode.F11, "Dev view on or off");

            MenuScale = Config.Bind("General", "MenuScale", 0f, "Size of the menu. 0 picks one that fits your resolution, 1 is normal, 2 is double");
            BlockAchievements = Config.Bind("General", "BlockAchievements", false, "Stop the game from unlocking any Steam achievement. Items the trainer gives never count towards them either way");

            SpeedMult = Config.Bind("Movement", "SpeedMultiplier", 4f, "How fast super speed is");
            JumpMult = Config.Bind("Movement", "JumpMultiplier", 1f, "How hard Lucius jumps, 1 is normal");
            RavenSpeed = Config.Bind("Movement", "RavenSpeed", 1f, "How fast the raven flies, 1 is normal");
            FreecamSpeed = Config.Bind("Movement", "FreecamSpeed", 10f, "Free camera speed in meters per second");
            NoclipSpeed = Config.Bind("Movement", "NoclipSpeed", 10f, "Noclip speed in meters per second");

            HintsPanel = Config.Bind("Hints", "Panel", false, "Show the hint panel");
            HintsNext = Config.Bind("Hints", "ShowNextSteps", false, "The hint panel also shows the next steps of the mission. Spoilers");
            Esp = Config.Bind("Hints", "Markers", false, "Mark things you can use on screen, through walls");
            EspBlocked = Config.Bind("Hints", "MarkLocked", true, "Also mark things that need something else first");
            EspPeople = Config.Bind("Hints", "MarkPeople", false, "Mark the people around you");
            HintRange = Config.Bind("Hints", "Range", 40f, "How far (in meters) hints and markers look");

            PhotoShape = Config.Bind("Photo", "Shape", 1, "0 like the screen, 1 wide 16:9, 2 square, 3 upright 2:3");
            PhotoSize = Config.Bind("Photo", "Size", 2, "Longest side of a photo: 0 is 1920, 1 is 2560, 2 is 3840, 3 is 5120 pixels");
            PhotoSteam = Config.Bind("Photo", "AddToSteam", true, "Also add photos to your own Steam screenshots for this game. Nothing is uploaded");

            var harmony = new Harmony(Guid);
            foreach (var type in typeof(Patches).GetNestedTypes(AccessTools.all))
            {
                // one broken patch must not take the rest of the trainer down with it
                try { harmony.CreateClassProcessor(type).Patch(); }
                catch (Exception e) { Log.LogError("Patch " + type.Name + " failed: " + e); }
            }

            var go = new GameObject("Lucius3Trainer") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<TrainerBehaviour>();
            Log.LogInfo(Name + " " + Version + " loaded, press " + MenuKey.Value + " in game");
        }
    }
}
