using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Rike auf dem Mast: Sie folgt einem festen Weg (Treppen und Bühnen) immer dorthin, wo man gerade ist.
    /// Wer stehen bleibt, wird erreicht. Aktiv zwischen zwei Flags, der Stand wird nicht gespeichert.
    /// </summary>
    public class Pursuer : MonoBehaviour
    {
        public static Pursuer Instance { get; private set; }

        /// <summary>Sie ist gerade hinter einem her.</summary>
        public bool Active => figure.gameObject.activeSelf;

        public FirstPersonController player;
        public Transform figure, hips;
        public GameObject model;
        public AnimationClip idle, walk;
        public Vector3[] path;
        public string startFlag = "jagd", stopFlag = "mast3";
        public float speed = 0.62f, headStart = 9f;

        float along, wait, animTime;
        int frame = -1;
        bool caught;
        Vector3 hipsRest;

        void Awake()
        {
            Instance = this;
            hipsRest = figure.InverseTransformPoint(hips.position);
            figure.gameObject.SetActive(false);
        }

        /// <summary>Ein falscher Handgriff: Sie ist plötzlich ein Stück weiter.</summary>
        public void Boost(float meters)
        {
            along += meters;
            wait = 0;
        }

        void Update()
        {
            var story = StoryDirector.Instance;
            if (caught || story == null || !story.Running) return;
            bool on = story.HasFlag(startFlag) && !story.HasFlag(stopFlag) && !GameState.Ended;
            if (!on)
            {
                if (figure.gameObject.activeSelf) figure.gameObject.SetActive(false);
                return;
            }
            if (!figure.gameObject.activeSelf)
            {
                figure.gameObject.SetActive(true);
                along = 0;
                wait = headStart;
                Place();
            }
            if (GameState.Blocked || GameState.Locked || GameState.Scare) return;

            float dt = Time.deltaTime;
            if (wait > 0)
            {
                wait -= dt;
                Animate(0, dt);
                return;
            }
            float target = Nearest(player.transform.position);
            float before = along;
            along = Mathf.MoveTowards(along, target, speed * dt);
            Place();
            Animate(Mathf.Abs(along - before) > 0.0001f ? speed : 0, dt);

            var d = player.transform.position - figure.position;
            if (Mathf.Abs(d.y) > 1.3f || new Vector2(d.x, d.z).magnitude > 0.85f) return;
            caught = true;
            StartCoroutine(DeathScreen.Show(transform, "Erwischt",
                "Sie kennt jede Stufe. Nicht stehen bleiben.", "rike"));
        }

        /// <summary>Weglänge bis zu dem Punkt des Wegs, der der Stelle am nächsten liegt.</summary>
        float Nearest(Vector3 point)
        {
            float best = float.MaxValue, result = 0, run = 0;
            for (int i = 1; i < path.Length; i++)
            {
                var leg = path[i] - path[i - 1];
                float length = leg.magnitude;
                float t = Mathf.Clamp01(Vector3.Dot(point - path[i - 1], leg) / (length * length));
                var closest = path[i - 1] + leg * t;
                var d = point - closest;
                // Die Höhe zählt stark, sonst verwechselt sie die Stockwerke übereinander.
                float score = d.x * d.x + d.z * d.z + d.y * d.y * 4f;
                if (score < best)
                {
                    best = score;
                    result = run + length * t;
                }
                run += length;
            }
            return result;
        }

        void Place()
        {
            float run = 0;
            for (int i = 1; i < path.Length; i++)
            {
                var leg = path[i] - path[i - 1];
                float length = leg.magnitude;
                if (along <= run + length || i == path.Length - 1)
                {
                    figure.position = path[i - 1] + leg * Mathf.Clamp01((along - run) / length);
                    var look = player.transform.position - figure.position;
                    look.y = 0;
                    if (look.sqrMagnitude > 0.01f) figure.rotation = Quaternion.LookRotation(look);
                    return;
                }
                run += length;
            }
        }

        void Animate(float moving, float dt)
        {
            var clip = moving <= 0 ? idle : walk;
            animTime += moving <= 0 ? dt * 0.5f : moving * dt / 1.1f;
            int next = Mathf.FloorToInt(animTime * 9f);
            if (next == frame) return;
            frame = next;
            clip.SampleAnimation(model, next / 9f % clip.length);
            var local = figure.InverseTransformPoint(hips.position);
            local.x = hipsRest.x;
            local.z = hipsRest.z;
            hips.position = figure.TransformPoint(local);
        }
    }
}
