using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>
    /// Ein Rätsel aus der Nähe: die Kamera fährt heran, die Maus ist frei, Teile (PuzzlePart) lassen sich
    /// anklicken und ziehen. Zurück mit ESC, Rechtsklick oder der Benutzen-Taste.
    /// Wer hier steht, ist nicht sicher: der Cleaner kann einen dabei erwischen.
    /// </summary>
    public abstract class CloseView : Interactable
    {
        public static CloseView Active { get; private set; }

        /// <summary>Zeile unten im Bild, solange eine Nahansicht offen ist.</summary>
        public static string Help => Active != null ? Active.HelpText : "";

        public FirstPersonController player;
        public Transform eye;
        public float fov = 40f;
        public string prompt = "Ansehen";
        public string[] conditions;
        [TextArea] public string locked;
        public string help = "";

        bool moving;
        float closeAt;
        PuzzlePart held;

        const float Duration = 0.45f;

        /// <summary>Gelöst: danach gibt es nichts mehr zu tun.</summary>
        protected virtual bool Finished => false;

        /// <summary>Beim Tippen darf die Benutzen-Taste die Ansicht nicht schließen.</summary>
        protected virtual bool CapturesKeys => false;

        protected virtual string HelpText => help;

        protected static StoryDirector Story => StoryDirector.Instance;

        public override string Prompt => Finished ? "" : prompt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Active = null;

        protected virtual void Start()
        {
            InputRouter.RegisterBack(30, () =>
            {
                if (Active == null || Active != this || moving) return false;
                Close();
                return true;
            });
        }

        public override void Interact()
        {
            if (Active != null || Finished || GameState.Locked || GameState.Ended) return;
            if (conditions != null && conditions.Length > 0 && !Story.Met(conditions))
            {
                HUD.Instance.Think(locked, 4f);
                return;
            }
            Active = this;
            GameState.Puzzle = true;
            closeAt = 0;
            held = null;
            StartCoroutine(Enter());
        }

        IEnumerator Enter()
        {
            moving = true;
            AudioManager.Play("creak", 0.3f);
            var cam = player.playerCamera;
            yield return Blend(cam.transform.position, cam.transform.rotation, cam.fieldOfView, eye.position, eye.rotation, fov);
            CursorControl.Set("puzzle", true);
            moving = false;
            Opened();
        }

        public void Close()
        {
            if (Active != this || moving) return;
            StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            moving = true;
            held = null;
            CursorControl.Set("puzzle", false);
            Closed();
            var cam = player.playerCamera;
            yield return Blend(cam.transform.position, cam.transform.rotation, cam.fieldOfView,
                player.transform.TransformPoint(player.CameraRestLocalPosition),
                player.transform.rotation * player.CameraLookLocalRotation, GameSettings.FieldOfView.Value);
            Restore();
        }

        /// <summary>Ohne Kamerafahrt zurück, etwa wenn er einen dabei erwischt.</summary>
        void Abort()
        {
            StopAllCoroutines();
            held = null;
            CursorControl.Set("puzzle", false);
            Closed();
            Restore();
        }

        void Restore()
        {
            var cam = player.playerCamera;
            cam.transform.localPosition = player.CameraRestLocalPosition;
            cam.transform.localRotation = player.CameraLookLocalRotation;
            cam.fieldOfView = GameSettings.FieldOfView.Value;
            GameState.Puzzle = false;
            Active = null;
            moving = false;
        }

        IEnumerator Blend(Vector3 p0, Quaternion r0, float f0, Vector3 p1, Quaternion r1, float f1)
        {
            var cam = player.playerCamera;
            for (float t = 0; t < Duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / Duration);
                cam.transform.SetPositionAndRotation(Vector3.Lerp(p0, p1, k), Quaternion.Slerp(r0, r1, k));
                cam.fieldOfView = Mathf.Lerp(f0, f1, k);
                yield return null;
            }
            cam.transform.SetPositionAndRotation(p1, r1);
            cam.fieldOfView = f1;
        }

        /// <summary>Gelöst: kurz hinsehen lassen, dann geht es von selbst zurück.</summary>
        protected void CloseSoon(float seconds = 1.4f) => closeAt = Time.time + seconds;

        protected virtual void Update()
        {
            if (Active != this) return;
            if (GameState.Ended || GameState.Locked || GameState.Scare || GameState.InMenu)
            {
                Abort();
                return;
            }
            if (moving || GameState.Paused) return;
            if (closeAt > 0)
            {
                if (Time.time >= closeAt) Close();
                return;
            }
            if (!CapturesKeys && KeyBinds.Down(KeyBinds.Bind.Interact))
            {
                Close();
                return;
            }
            var mouse = Mouse.current;
            if (mouse == null) return;
            var ray = player.playerCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (mouse.leftButton.wasPressedThisFrame)
            {
                held = Pick(ray);
                if (held != null) Pressed(held, ray);
            }
            else if (held != null && mouse.leftButton.isPressed) Held(held, ray);
            if (held != null && mouse.leftButton.wasReleasedThisFrame)
            {
                var part = held;
                held = null;
                Released(part);
            }
            Tick(mouse);
        }

        PuzzlePart Pick(Ray ray)
        {
            PuzzlePart best = null;
            float nearest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(ray, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                var part = hit.collider.GetComponent<PuzzlePart>();
                if (part == null || part.owner != this || hit.distance >= nearest) continue;
                best = part;
                nearest = hit.distance;
            }
            return best;
        }

        protected virtual void Opened() { }
        protected virtual void Closed() { }
        protected virtual void Pressed(PuzzlePart part, Ray ray) { }
        protected virtual void Held(PuzzlePart part, Ray ray) { }
        protected virtual void Released(PuzzlePart part) { }
        protected virtual void Tick(Mouse mouse) { }
    }
}
