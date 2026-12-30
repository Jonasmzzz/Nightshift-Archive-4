using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// Die Fahrt durch die Nacht zum Haus Waldruh. Der Wagen steht still (in einer Kulisse weit
    /// neben der Wohnung), die Welt zieht an ihm vorbei. Unterwegs meldet er Wegmarken an die Story
    /// (Signal "drive"), die dort die Nachrichten und Schreckmomente auslösen.
    /// </summary>
    public class DriveSequence : MonoBehaviour
    {
        public static DriveSequence Instance { get; private set; }

        public FirstPersonController player;
        public Transform stage;         // alles, was zur Fahrt gehört
        public Transform seat, world, pieces, wheel, follower, ghost, intruder;
        public Transform[] wipers;
        public Transform arrivalSpawn, homeSpawn;
        public Camera mirror;
        public Renderer mirrorGlass;
        public TextMeshPro speedo, clock, radio;

        const float Lane = 1.75f, Loop = 200f, TopSpeed = 25f;
        const float OutLength = 2400f, BackLength = 1600f;

        static readonly (string id, float at)[] Outward =
            { ("los", 0.005f), ("hin1", 0.16f), ("hin2", 0.38f), ("hin3", 0.6f), ("hin4", 0.82f) };
        static readonly (string id, float at)[] Homeward = { ("zur1", 0.18f), ("zur2", 0.55f), ("zur3", 0.82f) };

        bool active;
        float distance, speed, lateral, steering, yaw, pitch, shake, ghostZ, feedTime, rumble;
        int mark;
        bool homeward, ghostThere, ghostDone;
        Quaternion wheelRest;
        RenderTexture mirrorImage, feedImage;
        CanvasGroup feedGroup;
        RawImage feed, noise;
        TextMeshProUGUI feedLabel;
        Texture2D grain;

        static StoryDirector Story => StoryDirector.Instance;

        void Awake()
        {
            Instance = this;
            wheelRest = wheel.localRotation;
            mirror.enabled = false;
            stage.gameObject.SetActive(false);
            intruder.gameObject.SetActive(false);
        }

        public void Drive(bool back)
        {
            if (active || GameState.Driving) return;
            StartCoroutine(Run(back));
        }

        IEnumerator Run(bool back)
        {
            GameState.Driving = true;
            PhoneController.Instance.Close();
            HUD.Instance.SetPrompt(null);
            yield return HUD.Instance.FadeOut(1.2f);

            homeward = back;
            distance = speed = lateral = steering = yaw = shake = feedTime = 0;
            pitch = 9f; // leicht nach unten, damit Lenkrad und Anzeigen im Bild sind
            mark = 0;
            ghostThere = ghostDone = false;
            stage.gameObject.SetActive(true);
            follower.gameObject.SetActive(false);
            ghost.gameObject.SetActive(false);
            Mirror();
            radio.text = "FM 88,4  ·  Rauschen";
            player.GetComponent<CharacterController>().enabled = false;
            active = true;
            AudioManager.Instance.SetLoop("engine", 0.5f, 1f);
            AudioManager.Play("door_lock", 0.8f);
            yield return HUD.Instance.FadeIn(1.6f);

            float length = back ? BackLength : OutLength;
            while (distance < length) yield return null;

            yield return HUD.Instance.FadeOut(2.2f);
            End();
            var spawn = back ? homeSpawn : arrivalSpawn;
            player.SetPose(spawn.position, spawn.eulerAngles.y, 0);
            player.playerCamera.fieldOfView = GameSettings.FieldOfView.Value;
            GameState.Driving = false;
            AudioManager.Play("door_lock", 0.8f);
            GameEvents.Raise("drive", back ? "zur_da" : "hin_da");
            yield return HUD.Instance.FadeIn(1.8f);
        }

        void End()
        {
            active = false;
            AudioManager.Instance.SetLoop("engine", 0, 1f);
            mirror.enabled = false;
            stage.gameObject.SetActive(false);
            ShowFeed(false);
        }

        void Mirror()
        {
            if (mirrorImage == null)
            {
                mirrorImage = new RenderTexture(320, 96, 24) { filterMode = FilterMode.Point };
                var material = mirrorGlass.material;
                material.SetTexture("_BaseMap", mirrorImage);
                // Ein Spiegel vertauscht links und rechts.
                material.SetTextureScale("_BaseMap", new Vector2(-1, 1));
                material.SetTextureOffset("_BaseMap", new Vector2(1, 0));
            }
            mirror.targetTexture = mirrorImage;
            mirror.enabled = true;
        }

        void Update()
        {
            if (!active) return;
            float dt = Time.deltaTime;
            bool paused = GameState.Blocked;
            if (!paused && dt > 0) Steer(dt);
            View();
        }

        void Steer(float dt)
        {
            bool gas = KeyBinds.Held(KeyBinds.Bind.Forward), brake = KeyBinds.Held(KeyBinds.Bind.Back);
            float turn = (KeyBinds.Held(KeyBinds.Bind.Right) ? 1 : 0) - (KeyBinds.Held(KeyBinds.Bind.Left) ? 1 : 0);
            speed += (gas ? 5.5f : brake ? -13f : -0.9f) * dt;
            speed = Mathf.Clamp(speed, 0, TopSpeed);
            steering = Mathf.MoveTowards(steering, turn, dt * 4f);

            // Die Straße zieht in Kurven nach außen: Ohne Gegenlenken landet man im Graben.
            float curve = Mathf.Sin(distance * 0.011f) * 0.6f + Mathf.Sin(distance * 0.027f) * 0.35f;
            lateral += (steering * 3.4f * Mathf.Clamp01(speed / 8f) + curve * speed / TopSpeed * 0.7f) * dt;
            lateral = Mathf.Clamp(lateral, -6f, 2.6f);

            bool offRoad = lateral < -4.7f || lateral > 1.2f;
            if (offRoad && speed > 4f)
            {
                speed = Mathf.Max(4f, speed - 9f * dt);
                shake = Mathf.Max(shake, 0.12f);
                rumble -= dt;
                if (rumble <= 0)
                {
                    rumble = 0.35f;
                    AudioManager.Play("knarz" + Random.Range(0, 6), 0.7f, 0.5f);
                }
            }

            distance += speed * dt;
            world.localPosition = new Vector3(-(Lane + lateral), 0, 0);
            foreach (Transform piece in pieces)
            {
                var at = piece.localPosition;
                at.z -= speed * dt;
                if (at.z < -30f) at.z += Loop;
                piece.localPosition = at;
            }

            var marks = homeward ? Homeward : Outward;
            float length = homeward ? BackLength : OutLength;
            while (mark < marks.Length && distance / length >= marks[mark].at) GameEvents.Raise("drive", marks[mark++].id);

            bool followed = !homeward && Story.HasFlag("verfolger");
            if (followed != follower.gameObject.activeSelf) follower.gameObject.SetActive(followed);
            if (followed) follower.localPosition = new Vector3(Mathf.Sin(Time.time * 0.4f) * 0.35f - steering * 0.6f, 0, 0);

            Ghost(dt);
        }

        /// <summary>Jemand steht auf der Fahrbahn. Wer anhält, zu dem kommt er.</summary>
        void Ghost(float dt)
        {
            if (homeward || ghostDone || !Story.HasFlag("gestalt")) return;
            if (!ghostThere)
            {
                ghostThere = true;
                ghostZ = 75f;
                ghost.gameObject.SetActive(true);
                AudioManager.Play("sting", 0.6f);
            }
            ghostZ -= Mathf.Max(speed, 1.4f) * dt;
            ghost.localPosition = new Vector3(Lane, 0, ghostZ);
            if (ghostZ > 2.4f) return;

            bool hit = Mathf.Abs(lateral) < 1.25f;
            if (hit)
            {
                AudioManager.Play("hit", 0.9f);
                AudioManager.Play("glass", 0.8f);
                shake = 0.8f;
                speed *= 0.35f;
                HUD.Instance.Think("Ich hab ihn erwischt. Da war ein Schlag. Im Spiegel liegt nichts.", 4.5f);
            }
            else
            {
                AudioManager.Play("tap", 0.8f);
                HUD.Instance.Think("Er stand mitten auf der Straße. Als ich vorbei war, hat er gewunken.", 4.5f);
            }
            ghostDone = true;
            ghost.gameObject.SetActive(false);
        }

        /// <summary>Blick, Lenkrad, Wischer, Anzeigen und das Bild der eigenen Kamera.</summary>
        void View()
        {
            var camera = player.playerCamera;
            if (!GameState.Blocked && !CursorControl.IsFree && !GameState.PhoneOpen && Mouse.current != null)
            {
                var delta = Mouse.current.delta.ReadValue() * (player.lookSensitivity * GameSettings.MouseSensitivity.Value);
                yaw = Mathf.Clamp(yaw + delta.x, -95f, 95f);
                pitch = Mathf.Clamp(pitch + (GameSettings.InvertY.On ? delta.y : -delta.y), -35f, 45f);
            }
            shake = Mathf.Max(0, shake - Time.deltaTime);
            var jitter = shake > 0 ? Random.insideUnitSphere * shake * 0.05f : Vector3.zero;
            jitter.y += Mathf.Sin(distance * 2.1f) * 0.0025f * Mathf.Clamp01(speed / 10f);
            camera.transform.SetPositionAndRotation(seat.position + jitter, seat.rotation * Quaternion.Euler(pitch, yaw, 0));
            camera.fieldOfView = GameSettings.FieldOfView.Value;

            wheel.localRotation = wheelRest * Quaternion.Euler(0, 0, -steering * 85f);
            float wipe = Mathf.SmoothStep(0, 1, Mathf.PingPong(Time.time * 1.15f, 1f));
            foreach (var wiper in wipers) wiper.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(78f, -40f, wipe));
            speedo.text = $"{speed * 3.6f:0}\n<size=45%>km/h</size>";
            clock.text = Story.TimeString;
            AudioManager.Instance.Tune("engine", 0.7f + speed / TopSpeed * 0.9f);

            var own = OwnCamera.Instance;
            bool watching = own != null && own.AtHome && Story.HasFlag("zeigKamera");
            ShowFeed(watching);
            if (watching) Intrude();
        }

        void ShowFeed(bool on)
        {
            var own = OwnCamera.Instance;
            if (!on)
            {
                if (feedGroup != null) feedGroup.alpha = 0;
                if (own != null && own.lens.targetTexture == feedImage && feedImage != null)
                {
                    own.lens.targetTexture = null;
                    own.lens.enabled = false;
                }
                intruder.gameObject.SetActive(false);
                feedTime = 0;
                return;
            }
            if (feedGroup == null) BuildFeed();
            feedGroup.alpha = 1;
        }

        /// <summary>Er kommt ins Bild, immer näher. Am Ende greift er nach der Linse.</summary>
        void Intrude()
        {
            var own = OwnCamera.Instance;
            feedTime += Time.deltaTime;
            bool dead = Story.HasFlag("kameraAus") || feedTime > 17f;
            own.lens.targetTexture = feedImage;
            own.lens.enabled = !dead;
            intruder.gameObject.SetActive(!dead && feedTime > 2.5f);

            var lens = own.lens.transform;
            var flat = Vector3.ProjectOnPlane(lens.forward, Vector3.up).normalized;
            float far = 1.9f;
            if (Physics.Raycast(lens.position, flat, out var wall, far + 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                far = Mathf.Max(0.55f, wall.distance - 0.3f);
            float near = Mathf.Lerp(far, 0.45f, Mathf.InverseLerp(5f, 15f, feedTime));
            var at = lens.position + flat * near;
            intruder.SetPositionAndRotation(new Vector3(at.x, 0, at.z), Quaternion.LookRotation(-flat));

            feed.color = dead ? Color.black : new Color(0.8f, 1f, 0.86f);
            noise.color = new Color(1, 1, 1, dead ? 0.75f : 0.08f);
            noise.uvRect = new Rect(Random.value, Random.value, 3f, dead ? 0.6f : 1.7f);
            feedLabel.text = dead ? "DEINE KAMERA  ·  <color=#ff4a3d>SIGNAL VERLOREN</color>"
                : "DEINE KAMERA  ·  <color=#ff4a3d>●</color> LIVE";
        }

        void BuildFeed()
        {
            feedImage = new RenderTexture(480, 270, 24) { filterMode = FilterMode.Point };
            var canvas = UIFactory.OverlayCanvas("Kamerabild Canvas", 12, transform).transform;
            var frame = UIFactory.Panel("Rahmen", canvas, Color.black, false).Rounded(10);
            frame.rectTransform.Place(1, 0, -36, 90, 500, 310);
            feedGroup = frame.gameObject.AddComponent<CanvasGroup>();
            feedGroup.blocksRaycasts = false;

            feed = UIFactory.Rect("Bild", frame.transform).Place(0.5f, 0, 0, 10, 480, 270).gameObject.AddComponent<RawImage>();
            feed.texture = feedImage;
            grain = new Texture2D(160, 90, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            var random = new System.Random(11);
            var pixels = new Color32[160 * 90];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)random.Next(256);
                pixels[i] = new Color32(v, v, v, 255);
            }
            grain.SetPixels32(pixels);
            grain.Apply();
            noise = UIFactory.Rect("Rauschen", frame.transform).Place(0.5f, 0, 0, 10, 480, 270).gameObject.AddComponent<RawImage>();
            noise.texture = grain;
            feedLabel = UIFactory.Text(frame.transform, "", 17, Color.white, TextAlignmentOptions.Center);
            feedLabel.rectTransform.Place(0.5f, 1, 0, -4, 480, 24);
        }

        void OnDestroy()
        {
            if (mirrorImage != null) mirrorImage.Release();
            if (feedImage != null) feedImage.Release();
            if (grain != null) Destroy(grain);
        }
    }
}
