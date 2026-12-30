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
        public float lookSensitivity = 0.09f;

        [Header("Headbobbing")]
        public float bobAmplitude = 0.03f;
        public float stepsPerSecond = 1.8f;

        CharacterController controller;
        float yaw, pitch, bobPhase, verticalVelocity;
        Vector3 cameraRest;
        int skipLook = 3;
        bool running;

        public Vector3 CameraRestLocalPosition => cameraRest;
        public Quaternion CameraLookLocalRotation => Quaternion.Euler(pitch, 0, 0);
        public float Yaw => yaw;
        public float Pitch => pitch;

        /// <summary>Setzt Standort und Blick (Spielstand laden).</summary>
        public void SetPose(Vector3 position, float newYaw, float newPitch)
        {
            // Der CharacterController würde das Versetzen sonst zurücknehmen.
            controller.enabled = false;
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
                return;
            }
            if (GameState.Hidden)
            {
                skipLook = 3;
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
            float speed = running ? runSpeed : walkSpeed;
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
            if (speed < 0.2f)
            {
                bobPhase = 0;
                cam.localPosition = Vector3.Lerp(cam.localPosition, cameraRest, Time.deltaTime * 8f);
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
                AudioManager.Play("step" + Random.Range(0, 4), stone ? 0.34f : 0.2f, stone ? pitch * 1.25f : pitch);
                // Nicht bei jedem Schritt knarrt eine Diele: in der Wohnung oft, im Haus Waldruh nur
                // ab und zu, an den anderen Orten (Schnee, Deck, Kino) gar nicht.
                float squeak = stone || at.x > 1200f ? 0f : at.x > 700f ? 0.06f : 0.55f;
                if (Random.value < squeak)
                    AudioManager.Play("knarz" + Random.Range(0, 6), Random.Range(0.14f, 0.28f), pitch);
            }

            float amount = GameSettings.HeadBob.On ? bobAmplitude : 0;
            float y = Mathf.Sin(bobPhase * Mathf.PI * 2f) * amount;
            float x = Mathf.Sin(bobPhase * Mathf.PI) * amount * 0.5f;
            cam.localPosition = cameraRest + new Vector3(x, y, 0);
        }
    }
}
