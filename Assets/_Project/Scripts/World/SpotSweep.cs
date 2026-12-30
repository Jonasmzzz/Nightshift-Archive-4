using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Ein Verfolgerscheinwerfer im Kinosaal (Ende 3): wandert über die Bühne. Wer in seinem Kreis steht, wird
    /// gesehen, sobald er sich bewegt. Kulissen und Kisten werfen Schatten, dahinter ist man sicher.
    /// </summary>
    public class SpotSweep : MonoBehaviour
    {
        static readonly List<SpotSweep> all = new List<SpotSweep>();

        /// <summary>Irgendein Scheinwerfer sucht: dann sichern nur die Kontrollpunkte.</summary>
        public static bool Any
        {
            get
            {
                foreach (var s in all)
                    if (s.live) return true;
                return false;
            }
        }

        public static bool Alarmed
        {
            get
            {
                foreach (var s in all)
                    if (s.live && s.alert > 0) return true;
                return false;
            }
        }

        public FirstPersonController player;
        public Light lamp;
        public Transform cone;
        [Tooltip("Punkte auf dem Boden, die der Lichtkreis der Reihe nach anfährt.")]
        public Vector3[] path;
        public float radius = 1.9f, speed = 1.6f, pause = 2.2f;
        [Tooltip("So lange bleibt er am Anfang auf dem ersten Punkt.")]
        public float headStart = 7f;
        public string startFlag, stopFlag;

        int next;
        float wait, alert;
        bool live, caught;
        Vector3 spot, lastPlayer;

        static StoryDirector Story => StoryDirector.Instance;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Start() => Show(false);

        void Show(bool on)
        {
            lamp.enabled = on;
            if (cone != null) cone.gameObject.SetActive(on);
        }

        void Update()
        {
            if (caught || Story == null || !Story.Running) return;
            bool on = Story.HasFlag(startFlag) && !Story.HasFlag(stopFlag) && !GameState.Ended;
            if (on != live)
            {
                live = on;
                Show(on);
                if (on) Begin();
            }
            if (!live || GameState.Blocked || GameState.Locked || GameState.Scare) return;

            float dt = Time.deltaTime;
            if (wait > 0) wait -= dt;
            else
            {
                spot = Vector3.MoveTowards(spot, path[next], speed * dt);
                if ((spot - path[next]).sqrMagnitude < 0.01f)
                {
                    next = (next + 1) % path.Length;
                    wait = pause;
                }
            }
            Aim();

            var moved = player.transform.position - lastPlayer;
            moved.y = 0;
            lastPlayer = player.transform.position;
            bool moving = dt > 0 && moved.magnitude < 1.5f && moved.magnitude / dt > 0.45f;
            alert = Mathf.Clamp01(alert + (Lit() && moving ? dt * 2.6f * player.Alertness : -dt * 0.8f));
            lamp.color = Color.Lerp(new Color(1f, 0.95f, 0.82f), new Color(1f, 0.3f, 0.2f), alert);
            if (alert < 1f) return;

            caught = true;
            AudioManager.Play("sting", 0.9f);
            StartCoroutine(DeathScreen.Show(transform, "Gesehen",
                "Du hast dich im Licht bewegt. Bleib stehen, bis es weiterwandert, oder geh in Deckung."));
        }

        void Begin()
        {
            spot = path[0];
            next = 1 % path.Length;
            wait = headStart;
            alert = 0;
            lastPlayer = player.transform.position;
            Aim();
        }

        void Aim()
        {
            var towards = spot - lamp.transform.position;
            lamp.transform.rotation = Quaternion.LookRotation(towards);
            if (cone != null) cone.SetPositionAndRotation(lamp.transform.position, lamp.transform.rotation);
        }

        /// <summary>Im Lichtkreis und von der Lampe aus zu sehen.</summary>
        bool Lit()
        {
            var feet = player.transform.position;
            var d = new Vector2(feet.x - spot.x, feet.z - spot.z);
            if (d.magnitude > radius) return false;
            var eye = player.playerCamera.transform.position;
            return !Physics.Linecast(lamp.transform.position, eye, out var hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.collider.gameObject.layer == player.gameObject.layer;
        }
    }
}
