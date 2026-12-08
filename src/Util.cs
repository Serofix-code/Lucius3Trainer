using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Lucius3Trainer
{
    internal static class Util
    {
        static readonly Dictionary<string, float> LastError = new Dictionary<string, float>();

        // Runs something that touches the game. Errors go to the log, at most once every 10 seconds per name.
        public static void Try(string what, Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                float last;
                if (LastError.TryGetValue(what, out last) && Time.unscaledTime - last < 10f) return;
                LastError[what] = Time.unscaledTime;
                Plugin.Log.LogError(what + ": " + e);
            }
        }

        // A level with Lucius in it, not the main menu or a loading screen
        public static bool InGame => Game.Get && Player.Get && CameraManager.Get && PlayerCamera.Get && !Game.Get.mainMenuLoaded && !Game.Get.LoadingScreen;

        // A cutscene that takes the camera away. Some "cutscenes" are only people talking while you play.
        public static bool InCutscene => Game.Get && Game.Get.CutsceneRef && Game.Get.Cutscene && !Game.Get.Cutscene.usePlayerCamera;

        static readonly Dictionary<string, string> Translated = new Dictionary<string, string>();
        static string _language;

        // The game's own translation, or the text itself when it has none
        public static string Tr(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var loc = Localizator.Get;
            if (!loc) return text;
            if (_language != loc.CurrentLanguage) { _language = loc.CurrentLanguage; Translated.Clear(); }
            string result;
            if (Translated.TryGetValue(text, out result)) return result;
            try { result = loc.GetTranslation(text); } catch { result = null; }
            if (string.IsNullOrEmpty(result) || result == "Missing translation") result = text;
            return Translated[text] = result.Replace("<br>", "\n").Trim();
        }

        // Notebook texts mark important words like *this+
        public static string Highlight(string text) => text.Replace("*", "<color=#ff7a66>").Replace("+", "</color>");

        static readonly Dictionary<string, string> Pretties = new Dictionary<string, string>();

        // Item_Jackson_Notepad -> Jackson Notepad, Cutscene044_GivingMayorTheNote -> Giving Mayor The Note
        public static string Pretty(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string result;
            if (Pretties.TryGetValue(name, out result)) return result;

            string s = name.Replace("(Clone)", "").Trim();
            string lower = s.ToLowerInvariant();
            foreach (var prefix in new[] { "itemhelper_", "item_", "cutscene", "ico_", "building_" })
                if (lower.StartsWith(prefix) && s.Length > prefix.Length) { s = s.Substring(prefix.Length); break; }
            if (lower.StartsWith("cutscene"))
            {
                int us = s.IndexOf('_');
                if (us >= 0 && us < s.Length - 1) s = s.Substring(us + 1);
            }

            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '_' || c == ' ') { if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' '); continue; }
                bool word = i > 0 && sb.Length > 0 && sb[sb.Length - 1] != ' ' &&
                            ((char.IsUpper(c) && !char.IsUpper(s[i - 1])) || (char.IsDigit(c) && !char.IsDigit(s[i - 1])));
                if (word) sb.Append(' ');
                sb.Append(sb.Length == 0 || sb[sb.Length - 1] == ' ' ? char.ToUpperInvariant(c) : c);
            }
            return Pretties[name] = sb.ToString().Trim();
        }
    }
}
