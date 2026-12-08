using UnityEngine;
using UnityEngine.EventSystems;

namespace Lucius3Trainer
{
    public class TrainerBehaviour : MonoBehaviour
    {
        public static bool MenuOpen { get; private set; }

        static string _toast;
        static float _toastUntil;
        Rect _window = new Rect(40, 40, Menu.Width, 640);
        static bool _blockedInput;
        static readonly System.Collections.Generic.List<BaseInputModule> _clicks = new System.Collections.Generic.List<BaseInputModule>();
        static TrainerBehaviour _self;

        void Awake() => _self = this;

        public static void Run(System.Collections.IEnumerator routine) => _self.StartCoroutine(routine);

        public static void Toast(string text)
        {
            _toast = text;
            _toastUntil = Time.unscaledTime + 3f;
        }

        static float Scale
        {
            get
            {
                float s = Plugin.MenuScale.Value;
                return s > 0.1f ? Mathf.Clamp(s, 0.5f, 4f) : Mathf.Clamp(Screen.height / 1080f, 0.75f, 3f);
            }
        }

        void Update()
        {
            if (!Menu.Rebinding || !MenuOpen) Hotkeys();

            Util.Try("Freecam", Freecam.Update);
            Util.Try("Noclip", Noclip.Update);
            Util.Try("Travel", Travel.Update);
            Util.Try("Cheats", Cheats.Update);
            Util.Try("Dev view", DevView.Update);
            Hints.Update(Plugin.HintsPanel.Value || Plugin.Esp.Value || (MenuOpen && Menu.ShowsHints));
            if (MenuOpen) Util.Try("Menu", Menu.Update);
        }

        static void Hotkeys()
        {
            if (Input.GetKeyDown(Plugin.MenuKey.Value)) SetOpen(!MenuOpen);
            else if (MenuOpen && Input.GetKeyDown(KeyCode.Escape)) SetOpen(false);

            if (Input.GetKeyDown(Plugin.FreecamKey.Value)) Util.Try("Freecam", Freecam.Toggle);
            if (Input.GetKeyDown(Plugin.PhotoKey.Value)) Util.Try("Photo mode", Photo.Toggle);
            if (Input.GetKeyDown(Plugin.DevKey.Value)) Util.Try("Dev view", DevView.Toggle);
            if (Input.GetKeyDown(Plugin.NoclipKey.Value)) Util.Try("Noclip", Noclip.Toggle);
            if (Input.GetKeyDown(Plugin.SpeedKey.Value)) Flip(ref Cheats.SuperSpeed, "Super speed");
            if (Input.GetKeyDown(Plugin.GodKey.Value)) Flip(ref Cheats.God, "God mode");
            if (Input.GetKeyDown(Plugin.RavenKey.Value)) Flip(ref Cheats.InfiniteRaven, "Infinite raven");
            if (Input.GetKeyDown(Plugin.HintsKey.Value)) { Plugin.HintsPanel.Value = !Plugin.HintsPanel.Value; Hints.Rescan(); }
            if (Input.GetKeyDown(Plugin.EspKey.Value)) { Plugin.Esp.Value = !Plugin.Esp.Value; Hints.Rescan(); Toast("Markers " + (Plugin.Esp.Value ? "on" : "off")); }
        }

        static void Flip(ref bool value, string name)
        {
            value = !value;
            Toast(name + (value ? " on" : " off"));
        }

        void LateUpdate()
        {
            Util.Try("Freecam camera", Freecam.LateUpdate);
            if (!MenuOpen && !DevView.Pointer) { Unblock(); return; }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Keep clicks from reaching the game's own buttons underneath. The event system itself has to stay on,
            // without it Game.Update stops halfway and the lamps around you no longer switch on.
            if (EventSystem.current)
                foreach (var m in EventSystem.current.GetComponents<BaseInputModule>())
                    if (m.enabled) { m.enabled = false; _clicks.Add(m); }
            // a level change makes a new Game object
            if (Game.Get && !Game.Get.inputOccupied) { Game.Get.inputOccupied = true; _blockedInput = true; }
        }

        static void Unblock()
        {
            if (_blockedInput && Game.Get) Game.Get.inputOccupied = false;
            _blockedInput = false;
            foreach (var m in _clicks) if (m) m.enabled = true;
            _clicks.Clear();
        }

        public static void SetOpen(bool open)
        {
            if (open == MenuOpen) return;
            MenuOpen = open;
            if (open) { Hints.Rescan(); return; }

            GUIUtility.keyboardControl = 0;
            Unblock();
            // keep the pointer when a menu of the game itself is open
            bool pointer = !CameraManager.Get || CameraManager.Get.CameraState == CameraStates.MenuCamera || CameraManager.Get.CameraState == CameraStates.ActionCamera;
            Cursor.lockState = pointer ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = pointer;
            Input.ResetInputAxes();
        }

        void OnGUI()
        {
            Ui.Init();
            GUI.depth = -1000;
            float s = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;

            Overlay.Draw(w, h, s);
            DevView.Draw(w, h, s);

            if (MenuOpen)
            {
                _window.height = Mathf.Min(640, h - 20);
                _window.x = Mathf.Clamp(_window.x, 100 - _window.width, w - 100);
                _window.y = Mathf.Clamp(_window.y, 0, h - 40);
                _window = GUI.Window(0x4C33, _window, id => Menu.Draw(_window.height), "", Ui.Window);
            }

            if (_toast != null && Time.unscaledTime < _toastUntil)
            {
                float tw = Ui.Line.CalcSize(new GUIContent(_toast)).x + 32;
                var r = new Rect((w - tw) / 2, 24, tw, 32);
                Ui.Fill(r, new Color(0.06f, 0.04f, 0.04f, 0.92f));
                Ui.Fill(new Rect(r.x, r.y, 3, r.height), Ui.Red);
                GUI.Label(new Rect(r.x + 16, r.y, r.width, r.height), _toast, Ui.Line);
            }
        }
    }
}
