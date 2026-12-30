using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Eine Wache auf dem Schiff (Ende 2): geht ihre Runde, leuchtet mit der Lampe und kommt, wenn sie dich
    /// sieht oder hört. Deckung, Verstecke, Schleichen und eine dunkle Lampe helfen. Zurück findet sie über die eigenen Schritte.
    /// Aktiv zwischen zwei Flags; ihr Stand wird nicht gespeichert.
    /// </summary>
    public class Guard : MonoBehaviour
    {
        static readonly List<Guard> all = new List<Guard>();

        /// <summary>Irgendeine Wache ist im Einsatz: dann sichern nur die Kontrollpunkte.</summary>
        public static bool Any
        {
            get
            {
                foreach (var g in all)
                    if (g.figure.gameObject.activeSelf) return true;
                return false;
            }
        }

        /// <summary>Jemand sucht oder jagt: dann wartet auch der Kontrollpunkt.</summary>
        public static bool Alarmed
        {
            get
            {
                foreach (var g in all)
                    if (g.figure.gameObject.activeSelf && g.mood != Mood.Patrol) return true;
                return false;
            }
        }

        public FirstPersonController player;
        public Transform figure, hips;
        public GameObject model;
        public AnimationClip idle, walk;
        public Light lamp;
        [Tooltip("Durchscheinendes Material für den sichtbaren Lichtkegel.")]
        public Material beam;
        public Vector3[] route;
        public string startFlag, stopFlag;
        public float walkSpeed = 1.0f, chaseSpeed = 2.3f, sight = 9f, angle = 36f;
        [Tooltip("So lange steht sie am Anfang nur da, damit man sich umsehen kann.")]
        public float headStart = 5f;
        [Tooltip("So weit hört sie schnelle Schritte.")]
        public float hearing = 7f;
        [Tooltip("Zeilen auf dem Todesbildschirm.")]
        public string headline = "Erwischt";
        public string reason = "Die Wache hat dich gesehen. Raus aus ihrem Licht, ducken, Lampe aus, nicht rennen.";

        enum Mood { Patrol, Search, Chase, Return }

        Mood mood;
        int next, frame = -1;
        float pause, alert, lostFor, seenAt = -99, animTime, noiseAt, stuck;
        bool caught;
        Vector3 lastSeen, lastPlayer, hipsRest;
        Quaternion startRotation;
        readonly List<Vector3> trail = new List<Vector3>();
        const float BeamLength = 6.5f;
        Transform cone;
        Renderer coneView;
        MaterialPropertyBlock tint;

        static readonly Color Calm = new Color(1f, 0.93f, 0.75f), Sharp = new Color(1f, 0.28f, 0.2f);

        static StoryDirector Story => StoryDirector.Instance;

        void Awake()
        {
            hipsRest = figure.InverseTransformPoint(hips.position);
            if (beam != null && lamp != null) BuildBeam();
            figure.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            all.Add(this);
            GameEvents.Raised += OnSignal;
        }

        void OnDisable()
        {
            all.Remove(this);
            GameEvents.Raised -= OnSignal;
        }

        void Update()
        {
            if (caught || Story == null || !Story.Running) return;
            bool on = Story.HasFlag(startFlag) && !Story.HasFlag(stopFlag) && !GameState.Ended;
            if (!on)
            {
                if (figure.gameObject.activeSelf)
                {
                    if (mood == Mood.Chase) Quieten();
                    mood = Mood.Patrol;
                    figure.gameObject.SetActive(false);
                }
                return;
            }
            if (!figure.gameObject.activeSelf) Appear();
            if (GameState.Blocked || GameState.Locked || GameState.Scare) return;

            float dt = Time.deltaTime;
            bool sees = Sees(out float range);
            Listen(dt);

            if (sees)
            {
                alert += dt / Mathf.Lerp(0.35f, 1.4f, range) * player.Alertness;
                lastSeen = player.transform.position;
                if (alert >= 1f && mood != Mood.Chase) StartChase();
            }
            else alert = Mathf.Max(0, alert - dt * 0.35f);

            float speed = 0;
            if (mood != Mood.Chase && sees && alert > 0.2f) Turn(player.transform.position - figure.position, dt); // stutzt
            else
                switch (mood)
                {
                    case Mood.Patrol: speed = Patrol(dt); break;
                    case Mood.Chase: speed = Chase(sees, dt); break;
                    case Mood.Search: speed = Search(dt); break;
                    case Mood.Return: speed = Back(dt); break;
                }

            Animate(speed, dt);
            var colour = Color.Lerp(Calm, Sharp, mood == Mood.Chase ? 1 : alert);
            if (lamp != null) lamp.color = colour;
            Shine(colour);
            TryCatch();
            lastPlayer = player.transform.position;
        }

        /// <summary>Ein offener Kegel vor der Lampe, nach vorn hin blasser: so sieht man, wohin sie schaut.</summary>
        void BuildBeam()
        {
            var go = new GameObject("Kegel", typeof(MeshFilter), typeof(MeshRenderer));
            cone = go.transform;
            cone.SetParent(lamp.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh =
                ConeMesh(BeamLength, BeamLength * Mathf.Tan(lamp.spotAngle * 0.24f * Mathf.Deg2Rad));
            coneView = go.GetComponent<MeshRenderer>();
            coneView.sharedMaterial = beam;
            coneView.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            coneView.receiveShadows = false;
            tint = new MaterialPropertyBlock();
        }

        /// <summary>Offener Kegel entlang +Z, zum Ende hin durchsichtig (über die Eckenfarben).</summary>
        public static Mesh ConeMesh(float length, float radius)
        {
            const int sides = 28;
            var points = new Vector3[sides * 2];
            var colours = new Color[sides * 2];
            var triangles = new int[sides * 6];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides;
                var round = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                points[i] = round * 0.04f;
                points[sides + i] = round * radius + Vector3.forward * length;
                colours[i] = Color.white;
                colours[sides + i] = new Color(1, 1, 1, 0);
                int j = (i + 1) % sides, t = i * 6;
                triangles[t] = i; triangles[t + 1] = sides + i; triangles[t + 2] = j;
                triangles[t + 3] = j; triangles[t + 4] = sides + i; triangles[t + 5] = sides + j;
            }
            var mesh = new Mesh { name = "Lichtkegel", vertices = points, colors = colours, uv = new Vector2[points.Length], triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Der Kegel endet an der nächsten Wand.</summary>
        void Shine(Color colour)
        {
            if (cone == null) return;
            float length = Physics.Raycast(cone.position, cone.forward, out var hit, BeamLength, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.collider.gameObject.layer != player.gameObject.layer
                ? Mathf.Max(0.6f, hit.distance) : BeamLength;
            cone.localScale = Vector3.one * (length / BeamLength);
            colour.a = beam.GetColor("_BaseColor").a;
            tint.SetColor("_BaseColor", colour);
            coneView.SetPropertyBlock(tint);
        }

        void Appear()
        {
            figure.gameObject.SetActive(true);
            figure.position = route[0];
            next = 1 % route.Length;
            var first = route[next] - route[0];
            first.y = 0;
            if (first.sqrMagnitude > 0.01f) figure.rotation = Quaternion.LookRotation(first);
            mood = Mood.Patrol;
            pause = headStart;
            alert = 0;
            trail.Clear();
            lastPlayer = player.transform.position;
        }

        // ---- Sinne ----

        static bool Clear(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from, to, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        /// <summary>"range": 0 = direkt davor, 1 = am Rand der Sichtweite.</summary>
        bool Sees(out float range)
        {
            range = 1;
            if (GameState.Hidden)
            {
                // Versteckt man sich vor ihren Augen, nützt das nichts.
                range = 0;
                return mood == Mood.Chase && Time.time - seenAt < 0.4f;
            }
            var head = figure.position + Vector3.up * 1.65f;
            var eye = player.playerCamera.transform.position;
            var d = eye - head;
            float length = d.magnitude;
            float far = sight * player.Visibility(mood == Mood.Chase);
            if (length > far) return false;
            var flat = new Vector3(d.x, 0, d.z);
            if (length > player.NearSense && Vector3.Angle(figure.forward, flat) > angle) return false;
            if (!Clear(head, eye)) return false;
            range = length / far;
            seenAt = Time.time;
            return true;
        }

        /// <summary>Rennen hört man weit, Gehen nur aus der Nähe, Schleichen gar nicht.</summary>
        void Listen(float dt)
        {
            var moved = player.transform.position - lastPlayer;
            moved.y = 0;
            if (dt <= 0 || moved.magnitude > 1.5f || GameState.Hidden || Time.time < noiseAt) return;
            float speed = moved.magnitude / dt;
            if (speed < 0.5f || player.Sneaking) return;
            float reach = speed > 2.2f ? hearing : hearing * 0.35f;
            if ((player.transform.position - figure.position).magnitude > reach) return;
            noiseAt = Time.time + 1f;
            Investigate(player.transform.position);
        }

        void OnSignal(string type, string id)
        {
            // Ventile, Luken, Türen: was man anfasst, macht Krach.
            if (type != "use" || caught || figure == null || !figure.gameObject.activeSelf) return;
            if ((player.transform.position - figure.position).magnitude < 11f) Investigate(player.transform.position);
        }

        void Investigate(Vector3 where)
        {
            if (mood == Mood.Chase) return;
            mood = Mood.Search;
            lastSeen = where;
            pause = 0.6f;
            stuck = 0;
        }

        // ---- Verhalten ----

        void StartChase()
        {
            mood = Mood.Chase;
            lostFor = stuck = 0;
            AudioManager.Play("sting", 0.8f);
            AudioManager.Instance.SetLoop("music_panic", 0.5f, 0.6f, true);
        }

        static void Quieten()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetLoop("music_panic", 0, 2.5f, true);
        }

        float Patrol(float dt)
        {
            if (pause > 0)
            {
                pause -= dt;
                figure.Rotate(0, Mathf.Sin(Time.time * 1.1f) * 45f * dt, 0); // sieht sich um
                return 0;
            }
            if (!Step(route[next], walkSpeed, dt)) return walkSpeed;
            next = (next + 1) % route.Length;
            pause = Random.Range(1.2f, 3f);
            return 0;
        }

        float Chase(bool sees, float dt)
        {
            lostFor = sees ? 0 : lostFor + dt;
            bool there = Step(lastSeen, chaseSpeed, dt);
            if (lostFor > 3.5f || there && !sees || stuck > 1.2f)
            {
                Quieten();
                mood = Mood.Search;
                pause = 0;
                stuck = 0;
                alert = 0.4f;
            }
            return chaseSpeed;
        }

        float Search(float dt)
        {
            if (pause > 0)
            {
                pause -= dt;
                Turn(lastSeen - figure.position, dt);
                return 0;
            }
            if (!Step(lastSeen, walkSpeed * 1.3f, dt) && stuck < 1f) return walkSpeed * 1.3f;
            pause = 3f;
            mood = Mood.Return;
            stuck = 0;
            return 0;
        }

        /// <summary>Auf den eigenen Schritten zurück: der Weg ist sicher frei.</summary>
        float Back(float dt)
        {
            if (pause > 0)
            {
                pause -= dt;
                figure.Rotate(0, Mathf.Sin(Time.time * 1.4f) * 80f * dt, 0);
                return 0;
            }
            if (trail.Count == 0)
            {
                mood = Mood.Patrol;
                pause = 1f;
                return 0;
            }
            if (Move(trail[trail.Count - 1], walkSpeed, dt)) trail.RemoveAt(trail.Count - 1);
            return walkSpeed;
        }

        /// <summary>Ein Stück auf das Ziel zu, um Hindernisse herum. true = angekommen.</summary>
        bool Step(Vector3 target, float speed, float dt)
        {
            var to = target - figure.position;
            to.y = 0;
            if (to.magnitude < 0.15f) return true;
            var direction = to.normalized;
            foreach (float turn in new[] { 0f, 40f, -40f, 75f, -75f })
            {
                var tried = Quaternion.Euler(0, turn, 0) * direction;
                if (Physics.CapsuleCast(figure.position + Vector3.up * 0.5f, figure.position + Vector3.up * 1.5f, 0.22f,
                        tried, 0.35f, Physics.DefaultRaycastLayers & ~(1 << player.gameObject.layer), QueryTriggerInteraction.Ignore))
                    continue;
                // Abseits der Runde merkt sie sich, wo sie war.
                if (mood != Mood.Patrol && (trail.Count == 0 || (trail[trail.Count - 1] - figure.position).magnitude > 0.5f))
                    trail.Add(figure.position);
                stuck = turn == 0 ? 0 : stuck + dt * 0.5f;
                Move(figure.position + tried * to.magnitude, speed, dt);
                return false;
            }
            stuck += dt;
            Turn(direction, dt);
            return false;
        }

        bool Move(Vector3 target, float speed, float dt)
        {
            var to = target - figure.position;
            to.y = 0;
            Turn(to, dt);
            figure.position = Vector3.MoveTowards(figure.position, new Vector3(target.x, figure.position.y, target.z), speed * dt);
            return to.magnitude < 0.15f;
        }

        void Turn(Vector3 direction, float dt)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < 0.01f) return;
            figure.rotation = Quaternion.RotateTowards(figure.rotation, Quaternion.LookRotation(direction), 220f * dt);
        }

        void TryCatch()
        {
            if (mood == Mood.Return && alert < 0.5f) return;
            var d = player.transform.position - figure.position;
            if (Mathf.Abs(d.y) > 1.2f || new Vector2(d.x, d.z).magnitude > 0.95f) return;
            if (GameState.Hidden && !(mood == Mood.Chase && Time.time - seenAt < 1.5f)) return;
            caught = true;
            Quieten();
            StartCoroutine(DeathScreen.Show(transform, headline, reason));
        }

        void Animate(float moving, float dt)
        {
            var clip = moving <= 0 ? idle : walk;
            animTime += moving <= 0 ? dt * 0.5f : moving * dt / 1.1f;
            int now = Mathf.FloorToInt(animTime * 9f);
            if (now == frame) return;
            frame = now;
            clip.SampleAnimation(model, now / 9f % clip.length);
            var local = figure.InverseTransformPoint(hips.position);
            local.x = hipsRest.x;
            local.z = hipsRest.z;
            hips.position = figure.TransformPoint(local);
        }
    }
}
