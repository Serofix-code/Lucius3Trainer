using UnityEngine;

namespace Lucius3Trainer
{
    internal static class Fly
    {
        // Shared by the free camera and noclip. Uses the movement keys set in the game's own options.
        public static Vector3 Input3D(Transform view, bool letters)
        {
            Vector3 move = Vector3.zero;
            if (InputManager.GetButton("Forward")) move += view.forward;
            if (InputManager.GetButton("Backward")) move -= view.forward;
            if (InputManager.GetButton("Right")) move += view.right;
            if (InputManager.GetButton("Left")) move -= view.right;
            if (Input.GetKey(KeyCode.Space) || (letters && Input.GetKey(KeyCode.E))) move += Vector3.up;
            if (Input.GetKey(KeyCode.LeftControl) || (letters && Input.GetKey(KeyCode.Q))) move += Vector3.down;
            if (move.sqrMagnitude > 1f) move.Normalize();
            if (Input.GetKey(KeyCode.LeftShift)) move *= 4f;
            if (Input.GetKey(KeyCode.LeftAlt)) move *= 0.2f;
            return move;
        }

        public static float Scroll(float speed)
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) < 0.01f) return speed;
            return Mathf.Clamp(speed * (scroll > 0 ? 1.2f : 1f / 1.2f), 0.5f, 200f);
        }
    }

    // Lucius himself flies, so you can stop anywhere and keep playing from there
    internal static class Noclip
    {
        public static bool Active { get; private set; }
        static Player _player;

        public static void Toggle()
        {
            if (Active) Disable(); else Enable();
        }

        public static void Enable()
        {
            if (!Util.InGame || Util.InCutscene) { TrainerBehaviour.Toast("Noclip works once you can walk around"); return; }
            if (Player.Get.BirdPlayer) { TrainerBehaviour.Toast("Land the raven first"); return; }
            if (Freecam.Active) Freecam.Disable();
            _player = Player.Get;
            if (_player.movement.m_Climbing) _player.movement.DetachClimb();
            _player.movement.m_Grabbing = false;
            Active = true;
            Travel.DetachFromGround(_player);
            TrainerBehaviour.Toast("Noclip on");
        }

        public static void Disable()
        {
            if (!Active) return;
            Active = false;
            if (_player)
            {
                Cheats.SafeFall = true;
                // the place you flew to may still be loading
                Travel.HoldUntilLoaded(false);
            }
            _player = null;
            TrainerBehaviour.Toast("Noclip off");
        }

        public static void Update()
        {
            if (!Active) return;
            if (!Util.InGame || Player.Get != _player) { Active = false; _player = null; return; }
            if (Util.InCutscene) { Disable(); return; }
            if (CameraManager.Get.CameraState != CameraStates.PlayerCamera || TrainerBehaviour.MenuOpen) return;

            Travel.DetachFromGround(_player);
            Plugin.NoclipSpeed.Value = Fly.Scroll(Plugin.NoclipSpeed.Value);

            var view = PlayerCamera.Get.transform;
            Vector3 step = Fly.Input3D(view, false) * Plugin.NoclipSpeed.Value * Time.unscaledDeltaTime;
            _player.transform.position += step;
            view.position += step; // the follow camera is too slow to keep up on its own
            _player.transform.rotation = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
            _player.movement.jumpStartHeight = _player.transform.position.y;
        }
    }

    // Moves the game's own camera, so its effects and the loading of the town around it keep working
    internal static class Freecam
    {
        public static bool Active { get; private set; }

        static Camera _cam;
        static Vector3 _homePos;
        static Quaternion _homeRot;
        static CameraStates _before;
        static Vector3 _pos;
        static float _yaw, _pitch;
        public static float Fov = 60f;

        public static void Toggle()
        {
            if (Active) Disable(); else Enable();
        }

        public static void Enable()
        {
            if (Active) return;
            var state = CameraManager.Get ? CameraManager.Get.CameraState : CameraStates.None;
            if (!Util.InGame || Util.InCutscene || !Camera.main || (state != CameraStates.PlayerCamera && state != CameraStates.BirdCamera))
            {
                TrainerBehaviour.Toast("The free camera works once you can walk around");
                return;
            }
            if (Noclip.Active) Noclip.Disable();

            _cam = Camera.main;
            _homePos = _cam.transform.localPosition;
            _homeRot = _cam.transform.localRotation;
            _pos = _cam.transform.position;
            _yaw = _cam.transform.eulerAngles.y;
            _pitch = Mathf.DeltaAngle(0f, _cam.transform.eulerAngles.x);
            Fov = _cam.fieldOfView;
            _before = state;

            // set the field, not SetState: that one would move the camera back to Lucius
            CameraManager.Get.StopAllCoroutines();
            CameraManager.Get.CameraState = CameraStates.FlyCam;
            PlayerCamera.Get.enabled = false;
            var bird = PlayerCamera.Get.GetComponent<BirdCam>();
            if (bird) bird.enabled = false;
            if (state == CameraStates.PlayerCamera && !Photo.Active)
            {
                Player.Get.myAnimator.SetFloat("Forward", 0f);
                Player.Get.myAnimator.SetFloat("Turn", 0f);
            }
            MainHUD.Get.DisableCrosshairs();
            Active = true;
            if (!Photo.Active) TrainerBehaviour.Toast("Free camera on");
        }

        public static void Disable()
        {
            if (!Active) return;
            string name = Photo.Active ? "Photo mode" : "Free camera";
            Release();
            // gives the camera, the mouse and the crosshair back the way the game does it
            if (CameraManager.Get)
            {
                CameraManager.Get.SetState(_before == CameraStates.BirdCamera && Player.Get && Player.Get.BirdPlayer ? CameraStates.BirdCamera : CameraStates.PlayerCamera);
                if (_before == CameraStates.PlayerCamera && Player.Get)
                {
                    PlayerCamera.Get.transform.position = Player.Get.transform.position + Vector3.up;
                    Cheats.SafeFall = true;
                    Travel.HoldUntilLoaded(false);
                }
            }
            TrainerBehaviour.Toast(name + " off");
        }

        static void Release()
        {
            Active = false;
            if (_cam)
            {
                _cam.transform.localPosition = _homePos;
                _cam.transform.localRotation = _homeRot;
            }
            if (PlayerCamera.Get) PlayerCamera.Get.enabled = true;
            Photo.Closed();
            _cam = null;
        }

        public static void TeleportHere()
        {
            if (!Active) return;
            if (_before == CameraStates.BirdCamera) { TrainerBehaviour.Toast("Land the raven first"); return; }
            Vector3 to = _pos;
            Disable();
            Travel.To(to, true);
        }

        public static void Update()
        {
            if (!Active) return;
            // a cutscene, a loading screen or the pause menu took over
            if (!_cam || !Util.InGame || Util.InCutscene || CameraManager.Get.CameraState != CameraStates.FlyCam) { Release(); return; }
            if (Photo.Active) Photo.Update(_cam);
            if (TrainerBehaviour.MenuOpen || DevView.Pointer) return;

            if (Input.GetKeyDown(KeyCode.T) && !Photo.Active) { TeleportHere(); return; }

            if (Photo.Active) Photo.Speed = Fly.Scroll(Photo.Speed);
            else Plugin.FreecamSpeed.Value = Fly.Scroll(Plugin.FreecamSpeed.Value);
            float sens = Mathf.Max(0.2f, PlayerCamera.Get.sensitivityX) * Mathf.Clamp(Fov / 60f, 0.1f, 1f);
            _yaw += Input.GetAxis("Mouse X") * sens;
            _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * PlayerCamera.Get.invert * sens, -89f, 89f);
            _pos += Fly.Input3D(_cam.transform, true) * (Photo.Active ? Photo.Speed : Plugin.FreecamSpeed.Value) * Time.unscaledDeltaTime;
            if (Input.GetKey(KeyCode.Z)) Fov -= 40f * Time.unscaledDeltaTime;
            if (Input.GetKey(KeyCode.X)) Fov += 40f * Time.unscaledDeltaTime;
            Fov = Mathf.Clamp(Fov, 5f, 120f);
        }

        public static void LateUpdate()
        {
            if (!Active || !_cam) return;
            _cam.transform.position = _pos;
            _cam.transform.rotation = Quaternion.Euler(_pitch, _yaw, Photo.Roll);
            _cam.fieldOfView = Fov;
            if (!TrainerBehaviour.MenuOpen && !DevView.Pointer)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
}
