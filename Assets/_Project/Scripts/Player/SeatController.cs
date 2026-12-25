using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>Setzt den Spieler an den PC: weiche Kamerafahrt zum Monitor, Maus frei.</summary>
    public class SeatController : MonoBehaviour
    {
        public FirstPersonController player;
        [Tooltip("Mitte des Bildschirms; +Z zeigt in den Monitor hinein.")]
        public Transform screen;
        public Vector2 screenSize = new Vector2(0.72f, 0.405f);
        [Tooltip("Ziel beim Blick über die Schulter.")]
        public Transform overShoulderTarget;

        public float seatedFov = 45f;
        public float screenFill = 0.86f;
        public float transitionTime = 0.8f;

        bool moving;
        float lookBack;

        public bool Busy => moving;

        /// <summary>Sitzt ruhig und schaut auf den Monitor (kein Kameraschwenk).</summary>
        public bool Focused => GameState.Seated && !moving && lookBack == 0;

        static float standingFov => GameSettings.FieldOfView.Value;

        void Start()
        {
            InputRouter.RegisterBack(20, () =>
            {
                if (!GameState.Seated || moving || GameState.Locked || GameState.Scare) return false;
                Stand();
                return true;
            });
        }

        public void Sit()
        {
            if (GameState.Seated || moving || GameState.Ended || GameState.Locked) return;
            StartCoroutine(SitRoutine());
        }

        /// <summary>Ohne Kamerafahrt und ohne Signal "sat" (Spielstand laden).</summary>
        public void SitInstantly()
        {
            StopAllCoroutines();
            moving = false;
            lookBack = 0;
            GameState.Seated = true;
            var cam = player.playerCamera;
            cam.transform.SetPositionAndRotation(SeatPosition(), screen.rotation);
            cam.fieldOfView = seatedFov;
            CursorControl.Set("pc", true);
        }

        public void Stand()
        {
            if (!GameState.Seated || moving) return;
            StartCoroutine(StandRoutine());
        }

        Vector3 SeatPosition()
        {
            var cam = player.playerCamera;
            float tan = Mathf.Tan(seatedFov * 0.5f * Mathf.Deg2Rad);
            float byHeight = screenSize.y * 0.5f / (tan * screenFill);
            float byWidth = screenSize.x * 0.5f / (tan * cam.aspect * screenFill);
            return screen.position - screen.forward * Mathf.Max(byHeight, byWidth);
        }

        IEnumerator SitRoutine()
        {
            moving = true;
            GameState.Seated = true;
            AudioManager.Play("creak", 0.4f);

            var cam = player.playerCamera;
            yield return Blend(cam.transform.position, cam.transform.rotation, cam.fieldOfView,
                SeatPosition(), screen.rotation, seatedFov);

            CursorControl.Set("pc", true);
            moving = false;
            GameEvents.Raise("sat");
        }

        IEnumerator StandRoutine()
        {
            moving = true;
            CursorControl.Set("pc", false);
            AudioManager.Play("creak", 0.4f);

            var cam = player.playerCamera;
            Vector3 targetPos = player.transform.TransformPoint(player.CameraRestLocalPosition);
            Quaternion targetRot = player.transform.rotation * player.CameraLookLocalRotation;
            yield return Blend(cam.transform.position, cam.transform.rotation, cam.fieldOfView,
                targetPos, targetRot, standingFov);

            cam.transform.localPosition = player.CameraRestLocalPosition;
            cam.transform.localRotation = player.CameraLookLocalRotation;
            GameState.Seated = false;
            lookBack = 0;
            moving = false;
            GameEvents.Raise("stoodUp");
        }

        IEnumerator Blend(Vector3 p0, Quaternion r0, float f0, Vector3 p1, Quaternion r1, float f1)
        {
            var cam = player.playerCamera;
            for (float t = 0; t < transitionTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / transitionTime);
                cam.transform.SetPositionAndRotation(Vector3.Lerp(p0, p1, k), Quaternion.Slerp(r0, r1, k));
                cam.fieldOfView = Mathf.Lerp(f0, f1, k);
                yield return null;
            }
            cam.transform.SetPositionAndRotation(p1, r1);
            cam.fieldOfView = f1;
        }

        void Update()
        {
            if (!GameState.Seated || moving || GameState.Blocked || GameState.Ended || overShoulderTarget == null) return;

            var kb = Keyboard.current;
            bool wantsLook = kb != null && kb.qKey.isPressed && !GameState.TextEntry;
            float before = lookBack;
            lookBack = Mathf.MoveTowards(lookBack, wantsLook ? 1 : 0, Time.deltaTime * 2.5f);
            if (before == 0 && lookBack == 0) return;
            if (before == 0) GameEvents.Raise("lookBack");

            var cam = player.playerCamera;
            Vector3 seat = SeatPosition();
            float k = Mathf.SmoothStep(0, 1, lookBack);
            var back = Quaternion.LookRotation(overShoulderTarget.position - seat);
            cam.transform.SetPositionAndRotation(seat, Quaternion.Slerp(screen.rotation, back, k));
            cam.fieldOfView = Mathf.Lerp(seatedFov, standingFov, k);
        }
    }
}
