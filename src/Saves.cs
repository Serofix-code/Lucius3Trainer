using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using UnityEngine;

namespace Lucius3Trainer
{
    // Starting a new game deletes every folder next to the game's saves, so copies live with BepInEx instead
    internal static class Saves
    {
        public static string Root => Path.Combine(Paths.ConfigPath, "Lucius3Trainer");
        static string Folder => Path.Combine(Root, "saves");
        static string GameFolder => Path.Combine(Application.persistentDataPath, "Game");

        static List<DirectoryInfo> _list;
        public static List<DirectoryInfo> List => _list ?? (_list = Read());

        static List<DirectoryInfo> Read()
        {
            if (!Directory.Exists(Folder)) return new List<DirectoryInfo>();
            return new DirectoryInfo(Folder).GetDirectories().OrderByDescending(d => d.CreationTime).ToList();
        }

        public static bool InMainMenu => Game.Get && Game.Get.mainMenuLoaded && !Game.Get.LoadingScreen;

        public static bool Busy => SaveManager.Get && (SaveManager.Get.saveRunning || SaveManager.Get.loadRunning);

        public static bool Copy(string name)
        {
            bool done = false;
            if (Busy) { TrainerBehaviour.Toast("The game is saving, try again in a second"); return false; }
            Util.Try("Copy save", () =>
            {
                if (!Directory.Exists(GameFolder)) { TrainerBehaviour.Toast("There is no save yet"); return; }
                foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, ' ');
                name = name.Trim().TrimEnd('.');
                if (name.Length == 0) name = "Save";
                string stamp = DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss");
                CopyFolder(GameFolder, Path.Combine(Folder, name + " " + stamp));
                done = true;
                TrainerBehaviour.Toast("Saved a copy: " + name);
            });
            if (!done && !Busy) TrainerBehaviour.Toast("Could not copy the save, see BepInEx/LogOutput.log");
            _list = null;
            return done;
        }

        public static void Restore(DirectoryInfo from)
        {
            if (!InMainMenu || Busy) { TrainerBehaviour.Toast("Go to the main menu first"); return; }
            // never replace a save that could not be backed up
            if (Directory.Exists(GameFolder) && !Copy("Before restore")) return;
            Util.Try("Restore save", () =>
            {
                if (Directory.Exists(GameFolder))
                    foreach (var f in Directory.GetFiles(GameFolder)) File.Delete(f);
                CopyFolder(from.FullName, GameFolder);
                if (Game.Get.ContinueGameButton) Game.Get.ContinueGameButton.SetActive(true);
                TrainerBehaviour.Toast("Restored. Press Continue and pick the autosave");
            });
        }

        public static void Delete(DirectoryInfo d)
        {
            Util.Try("Delete copy", () => d.Delete(true));
            _list = null;
        }

        static void CopyFolder(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        }
    }
}
