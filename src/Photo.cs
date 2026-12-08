using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityStandardAssets.CinematicEffects;

namespace Lucius3Trainer
{
    // The free camera with time stopped, nothing on screen, and pictures bigger than the screen
    internal static class Photo
    {
        public static bool Active { get; private set; }
        public static bool Frozen { get; private set; }

        public static float Roll;
        public static float Speed = 2f;
        public static float Blur;
        static bool _showHelp = true, _hudWasHidden, _hudWasManual, _busy;

        public static readonly string[] Shapes = { "Screen", "Wide 16:9", "Square", "Upright 2:3" };
        static readonly float[] Aspects = { 0f, 16f / 9f, 1f, 2f / 3f };
        public static readonly int[] Sizes = { 1920, 2560, 3840, 5120 };
        public static readonly string[] SizeNames = { "HD", "1440p", "4K", "5K" };

        public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Lucius III photos");

        public static void Toggle()
        {
            if (Active) { Freecam.Disable(); return; }
            Active = true; // the free camera keeps the pose Lucius is in when it knows
            if (!Freecam.Active) Freecam.Enable();
            if (!Freecam.Active) { Active = false; return; }
            Roll = 0f;
            _hudWasHidden = !MainHUD.Get.IsVisible();
            _hudWasManual = MainHUD.Get.manualHudHide;
            MainHUD.Get.Show(false);
            MainHUD.Get.manualHudHide = true;
            Freeze(true);
            TrainerBehaviour.Toast("Photo mode on");
        }

        // The free camera calls this however it ends, so time never stays stopped
        public static void Closed()
        {
            if (!Active) return;
            Active = false;
            Freeze(false);
            Roll = 0f;
            RestoreBlur();
            if (!MainHUD.Get) return;
            MainHUD.Get.Show(!_hudWasHidden);
            MainHUD.Get.manualHudHide = _hudWasManual;
        }

        public static void Freeze(bool on)
        {
            if (Frozen == on) return;
            Frozen = on;
            if (!Game.Get) return;
            if (!on && Active && Player.Get && !Player.Get.BirdPlayer)
            {
                // nobody is holding the walk key any more
                Player.Get.myAnimator.SetFloat("Forward", 0f);
                Player.Get.myAnimator.SetFloat("Turn", 0f);
            }
            // the game's own pause menu stops time too and starts it again itself
            if (on || !Game.Get.Menu.activeInHierarchy) Game.Get.SetGameSpeed(on ? 0f : Cheats.Gamespeed);
        }

        public static void Update(Camera cam)
        {
            if (Frozen && Game.Get.GameSpeed != 0f) Game.Get.SetGameSpeed(0f);
            SetBlur(cam);
            if (TrainerBehaviour.MenuOpen) return;
            if (Input.GetMouseButtonDown(0)) Take();
            if (Input.GetKeyDown(KeyCode.F)) { Freeze(!Frozen); TrainerBehaviour.Toast(Frozen ? "Time stopped" : "Time runs"); }
            if (Input.GetKeyDown(KeyCode.L)) FaceCamera(cam);
            if (Input.GetKeyDown(KeyCode.R)) Roll = 0f;
            if (Input.GetKeyDown(KeyCode.H)) _showHelp = !_showHelp;
            if (Input.GetKey(KeyCode.C)) Roll += 30f * Time.unscaledDeltaTime;
            if (Input.GetKey(KeyCode.V)) Roll -= 30f * Time.unscaledDeltaTime;
            Roll = Mathf.Clamp(Roll, -90f, 90f);
        }

        public static void FaceCamera(Camera cam)
        {
            if (!Player.Get || !cam || Player.Get.BirdPlayer) return;
            Vector3 to = cam.transform.position - Player.Get.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) Player.Get.transform.rotation = Quaternion.LookRotation(to);
        }

        // ---- background blur, with the effect the raven camera has ----

        static DepthOfField _dof;
        static bool _dofAdded, _dofWasOn;
        static object[] _dofWas;
        static Transform _focus;

        static void SetBlur(Camera cam)
        {
            if (Blur < 0.01f) { RestoreBlur(); return; }
            if (!_dof)
            {
                _dof = cam.GetComponent<DepthOfField>();
                _dofAdded = !_dof;
                if (_dofAdded) _dof = cam.gameObject.AddComponent<DepthOfField>();
                _dofWasOn = _dof.enabled;
                _dofWas = Fields.Select(f => f.GetValue(_dof)).ToArray();
            }
            if (!_focus || !_focus.IsChildOf(Player.Get.transform))
                _focus = Player.Get.myAnimator.GetBoneTransform(HumanBodyBones.Head) ?? Player.Get.transform;
            _dof.uiMode = DepthOfField.UIMode.Basic;
            _dof.focusTransform = Player.Get.BirdPlayer ? Player.Get.BirdPlayer.transform : _focus;
            _dof.radius = Mathf.Lerp(2f, 30f, Blur);
            _dof.fStops = Mathf.Lerp(12f, 1.5f, Blur);
            _dof.enabled = true;
        }

        static readonly System.Reflection.FieldInfo[] Fields = new[] { "uiMode", "focusTransform", "radius", "fStops" }.Select(n => typeof(DepthOfField).GetField(n)).ToArray();

        static void RestoreBlur()
        {
            if (_dof)
            {
                if (_dofAdded) UnityEngine.Object.Destroy(_dof);
                else
                {
                    for (int i = 0; i < Fields.Length; i++) Fields[i].SetValue(_dof, _dofWas[i]);
                    _dof.enabled = _dofWasOn;
                }
            }
            _dof = null;
        }

        // ---- the picture ----

        static float Aspect
        {
            get
            {
                float a = Aspects[Mathf.Clamp(Plugin.PhotoShape.Value, 0, Aspects.Length - 1)];
                return a > 0f ? a : (float)Screen.width / Screen.height;
            }
        }

        public static void Size(out int w, out int h)
        {
            float a = Aspect;
            int side = Sizes[Mathf.Clamp(Plugin.PhotoSize.Value, 0, Sizes.Length - 1)];
            w = a >= 1f ? side : Mathf.RoundToInt(side * a);
            h = a >= 1f ? Mathf.RoundToInt(side / a) : side;
            w -= w % 2;
            h -= h % 2;
        }

        public static void Take()
        {
            if (!Active || _busy) return;
            TrainerBehaviour.Run(Shoot());
        }

        static IEnumerator Shoot()
        {
            _busy = true;
            yield return new WaitForEndOfFrame();
            string file = null;
            int w, h;
            Size(out w, out h);
            Util.Try("Photo", () =>
            {
                var png = Render(Camera.main, w, h).EncodeAndFree();
                Directory.CreateDirectory(Folder);
                string name = Path.Combine(Folder, "Lucius III " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"));
                file = name + ".png";
                for (int i = 2; File.Exists(file); i++) file = name + " (" + i + ").png";
                File.WriteAllBytes(file, png);
            });
            bool steam = false;
            if (file != null && Plugin.PhotoSteam.Value) Util.Try("Steam screenshot", () => steam = ToSteam(file, w, h));
            TrainerBehaviour.Toast(file == null ? "That photo did not work, try a smaller size" : "Saved " + Path.GetFileName(file) + (steam ? ", also in your Steam screenshots" : ""));
            _busy = false;
        }

        static byte[] EncodeAndFree(this Texture2D t)
        {
            var png = t.EncodeToPNG();
            UnityEngine.Object.Destroy(t);
            return png;
        }

        public static Texture2D Render(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            if (!rt.Create()) throw new Exception("No room for a " + w + "x" + h + " picture");
            float fov = cam.fieldOfView;
            var before = cam.targetTexture;
            var active = RenderTexture.active;
            try
            {
                // a frame wider than the screen cuts off the top and bottom instead of showing more at the sides
                float screen = (float)Screen.width / Screen.height, a = (float)w / h;
                if (a > screen) cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad / 2f) * screen / a) * Mathf.Rad2Deg;
                cam.targetTexture = rt;
                // the game smooths edges over eight frames, so give it those
                for (int i = 0; i < 9; i++) cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                return t;
            }
            finally
            {
                cam.targetTexture = before;
                cam.fieldOfView = fov;
                RenderTexture.active = active;
                rt.Release();
                UnityEngine.Object.Destroy(rt);
            }
        }

        // Only puts it in your own Steam screenshot list. Uploading stays up to you.
        static bool ToSteam(string file, int w, int h)
        {
            // calling Steam when the game did not connect to it would crash
            var on = AccessTools.Property(AccessTools.TypeByName("SteamManager"), "Initialized");
            return on != null && (bool)on.GetValue(null, null) && Steamworks.SteamScreenshots.AddScreenshotToLibrary(file, null, w, h) != Steamworks.ScreenshotHandle.Invalid;
        }

        public static void OpenFolder()
        {
            Directory.CreateDirectory(Folder);
            System.Diagnostics.Process.Start("explorer.exe", "\"" + Folder + "\"");
        }

        // ---- on screen, never in the picture ----

        public static void Draw(float w, float h)
        {
            float a = Aspect, screen = w / h;
            var dark = new Color(0f, 0f, 0f, 0.6f);
            if (a < screen - 0.01f)
            {
                float bar = (w - h * a) / 2f;
                Ui.Fill(new Rect(0, 0, bar, h), dark);
                Ui.Fill(new Rect(w - bar, 0, bar, h), dark);
            }
            else if (a > screen + 0.01f)
            {
                float bar = (h - w / a) / 2f;
                Ui.Fill(new Rect(0, 0, w, bar), dark);
                Ui.Fill(new Rect(0, h - bar, w, bar), dark);
            }
            if (!_showHelp || TrainerBehaviour.MenuOpen) return;
            Overlay.Bar(h - 62, "Photo mode   Click take a photo   F " + (Frozen ? "let time run" : "stop time") + "   L Lucius looks here   Z/X zoom   C/V tilt   R level   H hide this   " + Plugin.MenuKey.Value + " more   " + Plugin.PhotoKey.Value + " stop");
            Overlay.Bar(h - 36, "Move keys fly   Space/E up   Ctrl/Q down   Shift fast   Alt slow   wheel speed (" + Speed.ToString("0.#") + ")");
        }
    }
}
