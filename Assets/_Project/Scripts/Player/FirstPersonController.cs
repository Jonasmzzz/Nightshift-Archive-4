using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Camera playerCamera;

        [Header("Bewegung")]
        public float walkSpeed = 1.8f;
        public float runSpeed = 2.8f;
        public float sneakSpeed = 0.9f;
        [Tooltip("So weit sinkt der Blick beim Schleichen.")]
        public float sneakDrop = 0.6f;
        public float lookSensitivity = 0.09f;

        [Header("Headbobbing")]
        public float bobAmplitude = 0.03f;
        public float stepsPerSecond = 1.8f;

        CharacterController controller;
        Flashlight lamp;
        float yaw, pitch, bobPhase, verticalVelocity, drop;
        Vector3 cameraRest;
        int skipLook = 3;
        bool running, sneaking;

        /// <summary>Geduckt: leise und schwerer zu sehen.</summary>
        public bool Sneaking => sneaking;

        /// <summary>Er rennt gerade wirklich.</summary>
        public bool Running { get; private set; }

        /// <summary>
        /// Wie weit ein Verfolger dich sieht, als Faktor auf seine Sichtweite. Ohne Licht immer weniger,
        /// geduckt nur, solange er dich noch nicht jagt.
        /// </summary>
        public float Visibility(bool hunted)
        {
            if (lamp == null) lamp = GetComponent<Flashlight>();
            return (lamp != null && lamp.Lit ? 1f : 0.7f) * (sneaking && !hunted ? 0.65f : 1f);
        }

        /// <summary>Wie schnell er dich erkennt.</summary>
        public float Alertness => sneaking ? 0.6f : Running ? 1.5f : 1f;

        /// <summary>So nah bemerkt er dich auch im Rücken.</summary>
        public float NearSense => sneaking ? 0.8f : 1.3f;

        public Vector3 CameraRestLocalPosition => cameraRest;
        public Quaternion CameraLookLocalRotation => Quaternion.Euler(pitch, 0, 0);
        public float Yaw => yaw;
        public float Pitch => pitch;

        /// <summary>Setzt Standort und Blick (Spielstand laden).</summary>
        public void SetPose(Vector3 position, float newYaw, float newPitch)
        {
            // Der CharacterController würde das Versetzen sonst zurücknehmen.
            controller.enabled = false;
            sneaking = Running = false;
            drop = 0;
            yaw = newYaw;
            pitch = newPitch;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            playerCamera.transform.localPosition = cameraRest;
            playerCamera.transform.localRotation = CameraLookLocalRotation;
            controller.enabled = true;
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            // Die Augen sitzen in der eigenen Kapsel: ohne diese Ebene trifft der Blick nach unten
            // den eigenen Körper statt Lichtschalter oder Riegel.
            gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            cameraRest = playerCamera.transform.localPosition;
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            if (GameState.Seated || GameState.Overlay || GameState.Ended || GameState.Blocked || GameState.Locked || GameState.Scare || GameState.Driving || GameState.Puzzle)
            {
                skipLook = 3;
                Running = false;
                // Am PC und im Wagen sitzt man; danach steht man wieder.
                if (GameState.Seated || GameState.Driving)
                {
                    sneaking = false;
                    drop = 0;
                }
                return;
            }
            if (GameState.Hidden)
            {
                skipLook = 3;
                Running = false;
                return;
            }
            Look();
            Move();
        }

        void Look()
        {
            // Beim Einfangen des Mauszeigers meldet Windows gern einen großen Sprung: die ersten Bilder ignorieren.
            if (CursorControl.IsFree || Mouse.current == null || skipLook > 0)
            {
                skipLook = CursorControl.IsFree ? 3 : skipLook - 1;
                return;
            }
            Vector2 delta = Mouse.current.delta.ReadValue() * (lookSensitivity * GameSettings.MouseSensitivity.Value);
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch + (GameSettings.InvertY.On ? delta.y : -delta.y), -80f, 80f);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            playerCamera.transform.localRotation = CameraLookLocalRotation;
        }

        void Move()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector2 input = Vector2.zero;
            if (KeyBinds.Held(KeyBinds.Bind.Forward)) input.y += 1;
            if (KeyBinds.Held(KeyBinds.Bind.Back)) input.y -= 1;
            if (KeyBinds.Held(KeyBinds.Bind.Right)) input.x += 1;
            if (KeyBinds.Held(KeyBinds.Bind.Left)) input.x -= 1;
            input = Vector2.ClampMagnitude(input, 1);

            // Rennen: halten, oder einmal drücken und beim Stehenbleiben wieder gehen.
            if (!GameSettings.RunToggle.On) running = KeyBinds.Held(KeyBinds.Bind.Run);
            else if (KeyBinds.Down(KeyBinds.Bind.Run)) running = !running;
            else if (input == Vector2.zero) running = false;
            // Schleichen: einmal drücken, nochmal zum Aufstehen. Wer losrennt, steht auf.
            if (KeyBinds.Down(KeyBinds.Bind.Sneak)) sneaking = !sneaking;
            if (KeyBinds.Down(KeyBinds.Bind.Run)) sneaking = false;
            Running = running && !sneaking && input != Vector2.zero;
            float speed = sneaking ? sneakSpeed : running ? runSpeed : walkSpeed;
            if (GameState.PhoneOpen) speed *= 0.5f;

            Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;
            // Kräftig genug nach unten, damit man auch treppab am Boden bleibt.
            verticalVelocity = controller.isGrounded ? -4f : verticalVelocity - 9.81f * Time.deltaTime;
            move.y = verticalVelocity;
            controller.Move(move * Time.deltaTime);

            Bob(input.magnitude * speed);
        }

        void Bob(float speed)
        {
            var cam = playerCamera.transform;
            drop = Mathf.MoveTowards(drop, sneaking ? sneakDrop : 0f, Time.deltaTime * 2.4f);
            var rest = cameraRest + Vector3.down * drop;
            if (speed < 0.2f)
            {
                bobPhase = 0;
                cam.localPosition = Vector3.Lerp(cam.localPosition, rest, Time.deltaTime * 8f);
                return;
            }

            float before = bobPhase;
            bobPhase += Time.deltaTime * stepsPerSecond * (speed / walkSpeed);
            // Ein Schrittgeräusch je Zyklus, am tiefsten Punkt (Phase .75).
            if (Mathf.Floor(before + 0.25f) != Mathf.Floor(bobPhase + 0.25f))
            {
                float pitch = Random.Range(0.88f, 1.08f);
                // Draußen vor der Tür ist Stein: härter, und nichts knarrt.
                var at = transform.position;
                bool stone = at.x > 700f ? at.z < 0 || at.z > 14f || at.y < -1f // Haus Waldruh: drinnen Dielen
                    : at.z < -4.1f || at.z > 2.4f || at.y < -1f || at.x > 100f || at.x < -1.75f;
                string ground = Ground(at, stone);
                // Schleichen hört man kaum, Rennen deutlich.
                float loud = sneaking ? 0.3f : Running ? 1.4f : 1f;
                AudioManager.Play(ground, (ground == "schnee" ? 0.36f : ground == "stein" ? 0.32f : 0.28f) * loud, pitch);
                // Nicht bei jedem Schritt knarrt eine Diele: in der Wohnung oft, im Haus Waldruh nur
                // ab und zu, an den anderen Orten (Schnee, Deck, Kino) gar nicht.
                float squeak = sneaking || stone || at.x > 1200f ? 0f : at.x > 700f ? 0.06f : 0.55f;
                if (Random.value < squeak)
                    AudioManager.Play("knarz", Random.Range(0.2f, 0.36f), pitch);
            }

            float amount = GameSettings.HeadBob.On ? bobAmplitude * (sneaking ? 0.5f : 1f) : 0;
            float y = Mathf.Sin(bobPhase * Mathf.PI * 2f) * amount;
            float x = Mathf.Sin(bobPhase * Mathf.PI) * amount * 0.5f;
            cam.localPosition = rest + new Vector3(x, y, 0);
        }

        /// <summary>Welche Aufnahme zum Boden passt: Holz ("step"), Stein und Stahl ("stein") oder Schnee.</summary>
        static string Ground(Vector3 at, bool stone)
        {
            if (at.x > 4200f) return "step"; // Kino: Bühnenbretter
            if (at.x > 2400f) return "stein"; // Überfahrt
            if (at.x <= 1200f) return stone ? "stein" : "step";
            // Sendeturm: draußen Schnee, in den Gebäuden und auf dem Mast Beton und Stahl.
            float x = at.x - 1600f, z = at.z;
            bool Inside(float x0, float x1, float z0, float z1) => x > x0 && x < x1 && z > z0 && z < z1;
            bool hard = Inside(-13, -4, 82, 100) || Inside(-3, 5, 100, 108) || Inside(-12, -5, 68, 76)
                        || Inside(6, 12, 66, 73) || (at.y > 1.5f && Inside(0, 10, 86, 100));
            return hard ? "stein" : "schnee";
        }
    }
}
