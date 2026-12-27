using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Der Cleaner in Haus Waldruh. Sobald der Strom wieder da ist, geht er durchs Haus: Er hört Schritte,
    /// Rennen und Rätselgeräusche, sieht in einem Kegel vor sich und rennt los, wenn er dich erkennt.
    /// Verstecke helfen, solange er nicht zusieht. Spiegelgang und Regie betritt er nie.
    /// Sein Zustand wird nicht gespeichert: Nach dem Laden kommt er erst nach einer Schonfrist wieder.
    /// </summary>
    public class Cleaner : MonoBehaviour
    {
        public static Cleaner Instance { get; private set; }

        [Serializable]
        public struct Link
        {
            public int a, b;
            public string requires;   // Flag, ohne das der Weg zu ist (Tür)
            public bool unseen;       // Weg, den man nicht sieht: er verschwindet und taucht am anderen Ende auf
        }

        public FirstPersonController player;
        public Transform figure, hips;
        public GameObject model;
        public AnimationClip idle, walk, run;
        public Light torch;           // Taschenlampe der Spielfigur: mit Licht sieht er dich weiter

        public Vector3[] nodes;
        public Link[] links;
        public int entrance, cellar;  // hier taucht er auf
        public Bounds[] safe;         // dorthin folgt er nie

        public float walkSpeed = 1.0f, searchSpeed = 1.4f, chaseSpeed = 2.35f;
        public float firstVisit = 30f;

        enum Mood { Away, Patrol, Search, Chase }

        /// <summary>Höhe, ab der ein Punkt zum Obergeschoss zählt.</summary>
        const float UpperFrom = 2.4f;

        Mood mood;
        float timer = -1, pause, alert, lostFor, seenAt = -99, repath, travel, noiseAt, animTime, stride;
        int rounds, frame = -1, at;
        bool caught, dragOut, wasHidden, locked;
        Vector3 goal, lastSeen, lastPlayer, hipsRest;
        readonly List<int> path = new List<int>();

        static StoryDirector Story => StoryDirector.Instance;

        /// <summary>Er ist im Haus unterwegs oder kann jederzeit kommen.</summary>
        public bool Haunting =>
            Story != null && Story.Running && Story.HasFlag("hausStrom") && !Story.HasFlag("ausgang")
            && !Story.HasFlag("ausgang_sendeturm") && !Story.HasFlag("ausgang_ueberfahrt") && !Story.HasFlag("ausgang_kino");

        /// <summary>So nah, dass nicht gespeichert wird.</summary>
        public bool Alarmed =>
            Haunting && figure.gameObject.activeSelf && !InSafe(player.transform.position)
            && (mood == Mood.Chase || Distance(player.transform.position) < 5f);

        public bool Present => figure.gameObject.activeSelf;

        void Awake()
        {
            Instance = this;
            hipsRest = figure.InverseTransformPoint(hips.position);
            figure.gameObject.SetActive(false);
        }

        void Start() => GameEvents.Raised += OnSignal;

        void OnDestroy() => GameEvents.Raised -= OnSignal;

        static bool Frozen => GameState.Blocked || GameState.Ended || GameState.Locked || GameState.Scare || GameState.Driving;

        void Update()
        {
            if (caught) return;
            if (!Haunting)
            {
                if (mood != Mood.Away || Present) Vanish(0);
                timer = -1;
                return;
            }
            if (Frozen) return;
            float dt = Time.deltaTime;

            // Am Ende kommt er sofort die Kellertreppe hoch und geht nicht mehr.
            if (!locked && Story.HasFlag("abriegelung"))
            {
                locked = true;
                Vanish(3f);
            }
            if (timer < 0 && mood == Mood.Away && !Present) timer = locked ? 6f : firstVisit;

            if (mood == Mood.Away)
            {
                wasHidden = GameState.Hidden;
                timer -= dt;
                if (timer <= 0) Appear(locked ? cellar : entrance);
                lastPlayer = player.transform.position;
                return;
            }

            if (travel > 0)
            {
                Travel(dt);
                return;
            }

            bool sees = Sees(out float range);
            Listen(dt);
            Hiding();

            if (sees)
            {
                alert += dt / Mathf.Lerp(0.3f, 1.2f, range);
                lastSeen = player.transform.position;
                if (alert >= 1f || mood == Mood.Chase) Chase();
            }
            else alert = Mathf.Max(0, alert - dt * 0.4f);

            float speed = 0;
            if (mood != Mood.Chase && sees && alert > 0.25f) Face(player.transform.position - figure.position, dt); // er stutzt
            else if (mood == Mood.Chase) speed = Hunt(sees, dt);
            else speed = Wander(dt);

            Animate(speed, dt);
            TryCatch();
            lastPlayer = player.transform.position;
        }

        // ---- Sinne ----

        bool InSafe(Vector3 position)
        {
            var point = position + Vector3.up * 0.5f;
            foreach (var area in safe)
                if (area.Contains(point)) return true;
            return false;
        }

        /// <summary>Entfernung, wobei ein Stockwerk dazwischen viel zählt.</summary>
        float Distance(Vector3 position)
        {
            var d = position - figure.position;
            float height = Mathf.Abs(d.y);
            d.y = 0;
            return d.magnitude + height * 2.5f;
        }

        static bool Clear(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from, to, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        /// <summary>"range": 0 = direkt vor ihm, 1 = am Rand der Sichtweite.</summary>
        bool Sees(out float range)
        {
            range = 1;
            if (!Present || GameState.Hidden || InSafe(player.transform.position)) return false;
            var head = figure.position + Vector3.up * 1.65f;
            var eye = player.playerCamera.transform.position;
            var d = eye - head;
            float far = torch != null && torch.enabled ? 10f : 8f;
            float length = d.magnitude;
            if (length > far) return false;
            var flat = new Vector3(d.x, 0, d.z);
            if (length > 1.3f && Vector3.Angle(figure.forward, flat) > 62f) return false;
            if (!Clear(head, eye)) return false;
            range = length / far;
            if (mood != Mood.Chase && Distance(player.transform.position) < 6f && !Story.HasFlag("cleanerNah"))
            {
                Story.SetFlag("cleanerNah");
                HUD.Instance.Think("Wenn er mich sieht, war es das. Verstecken, Abstand halten, nicht rennen.", 5f);
            }
            seenAt = Time.time;
            return true;
        }

        /// <summary>Schritte verraten: Gehen ein paar Meter weit, Rennen durchs halbe Haus.</summary>
        void Listen(float dt)
        {
            var moved = player.transform.position - lastPlayer;
            moved.y = 0;
            if (dt <= 0 || moved.magnitude > 1.5f || GameState.Hidden || Time.time < noiseAt) return;
            float speed = moved.magnitude / dt;
            if (speed < 0.5f) return;
            float radius = speed > 2.2f ? 9f : 3.5f;
            if (player.transform.position.y < -1f) radius *= 0.75f; // Beton im Keller statt Dielen
            if (Distance(player.transform.position) > radius) return;
            noiseAt = Time.time + 0.8f;
            Hear(player.transform.position);
        }

        void OnSignal(string type, string id)
        {
            // Türen, Sicherungen, Rätsel: alles, was man anfasst und was Krach macht.
            if (type != "use" || caught || !Haunting) return;
            if (Present && Distance(player.transform.position) < 8f) Hear(player.transform.position);
            else if (mood == Mood.Away && timer > 8f) timer = 8f;
        }

        void Hear(Vector3 where)
        {
            if (mood == Mood.Chase || mood == Mood.Away || InSafe(where)) return;
            mood = Mood.Search;
            pause = 0;
            SetGoal(where);
        }

        /// <summary>Versteckt man sich vor seinen Augen, holt er einen heraus.</summary>
        void Hiding()
        {
            if (GameState.Hidden && !wasHidden) dragOut = mood == Mood.Chase && Time.time - seenAt < 0.5f;
            if (!GameState.Hidden) dragOut = false;
            wasHidden = GameState.Hidden;
        }

        // ---- Verhalten ----

        void Appear(int node)
        {
            at = node;
            figure.position = nodes[node];
            figure.gameObject.SetActive(true);
            mood = Mood.Patrol;
            rounds = UnityEngine.Random.Range(4, 8);
            alert = 0;
            path.Clear();
            pause = 0.5f;
            NextRound();
            AudioManager.PlayAt("door_open", nodes[node] + Vector3.up, 1f);
            if (!Story.HasFlag("cleanerDa"))
            {
                Story.SetFlag("cleanerDa");
                HUD.Instance.Think("Eine Tür fällt ins Schloss. Ich bin nicht mehr allein.", 5f);
            }
        }

        void Vanish(float back)
        {
            mood = Mood.Away;
            figure.gameObject.SetActive(false);
            path.Clear();
            alert = travel = 0;
            timer = back;
            Calm();
        }

        void Chase()
        {
            if (mood == Mood.Chase) return;
            mood = Mood.Chase;
            lostFor = repath = 0;
            AudioManager.Play("sting", 0.9f);
            AudioManager.Instance.SetLoop("music_panic", 0.55f, 0.6f, true);
        }

        static void Calm()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetLoop("music_panic", 0, 3f, true);
        }

        float Hunt(bool sees, float dt)
        {
            if (dragOut) lastSeen = player.transform.position;
            else if (sees) lostFor = 0;
            else lostFor += dt;

            if (lostFor > 4f || InSafe(player.transform.position))
            {
                // Aus den Augen verloren: an der letzten Stelle nachsehen.
                Calm();
                mood = Mood.Search;
                alert = 0;
                SetGoal(lastSeen);
                return 0;
            }

            var target = player.transform.position;
            if (sees && Direct(target))
            {
                path.Clear();
                Step(target, chaseSpeed, dt);
                return chaseSpeed;
            }
            repath -= dt;
            if (repath <= 0)
            {
                repath = 0.6f;
                SetGoal(sees || dragOut ? target : lastSeen);
            }
            if (Follow(chaseSpeed, dt)) return chaseSpeed;
            if (dragOut && Distance(target) < 2.2f) Drag();
            return 0;
        }

        /// <summary>Auf gleicher Höhe und nichts dazwischen: geradewegs hin.</summary>
        bool Direct(Vector3 target)
        {
            if (Mathf.Abs(target.y - figure.position.y) > 0.5f) return false;
            var d = target - figure.position;
            d.y = 0;
            float length = d.magnitude;
            return length < 0.5f || !Physics.CapsuleCast(figure.position + Vector3.up * 0.5f, figure.position + Vector3.up * 1.5f,
                0.18f, d / length, length - 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        float Wander(float dt)
        {
            if (pause > 0)
            {
                pause -= dt;
                figure.Rotate(0, Mathf.Sin(Time.time * 1.3f) * 70f * dt, 0); // er sieht sich um
                return 0;
            }
            float speed = mood == Mood.Search ? searchSpeed : walkSpeed;
            if (Follow(speed, dt)) return speed;

            // Angekommen.
            pause = mood == Mood.Search ? 4f : UnityEngine.Random.Range(1.5f, 4f);
            mood = Mood.Patrol;
            rounds--;
            // Ab und zu geht er wieder, damit man Luft holen kann; am Ende nicht mehr.
            if (rounds <= 0 && !locked && Distance(player.transform.position) > 6f && !Watched(figure.position))
                Vanish(UnityEngine.Random.Range(25f, 50f));
            else NextRound();
            return 0;
        }

        /// <summary>Nächstes Ziel: meistens auf dem Stockwerk, auf dem man selbst ist.</summary>
        void NextRound()
        {
            var me = player.transform.position;
            bool auction = Story.HasFlag("hausAuktion") && !locked;
            var near = new List<int>();
            var all = new List<int>();
            for (int i = 0; i < nodes.Length; i++)
            {
                if (auction && nodes[i].y > UpperFrom) continue;
                if (Vector3.Distance(nodes[i], me) < 2.5f) continue;
                all.Add(i);
                if (Mathf.Abs(nodes[i].y - me.y) < 1.5f) near.Add(i);
            }
            var pool = near.Count > 0 && UnityEngine.Random.value < 0.65f ? near : all;
            if (pool.Count == 0) return;
            SetGoal(nodes[pool[UnityEngine.Random.Range(0, pool.Count)]]);
        }

        bool Watched(Vector3 position)
        {
            var eye = player.playerCamera.transform;
            var d = position + Vector3.up - eye.position;
            return !GameState.Hidden && Vector3.Angle(eye.forward, d) < 55f && Clear(eye.position, position + Vector3.up);
        }

        // ---- Wege ----

        bool Usable(Link link) => string.IsNullOrEmpty(link.requires) || Story.HasFlag(link.requires);

        /// <summary>Der nächste Wegpunkt, den man von hier aus auf gerader Strecke erreicht.</summary>
        int Nearest(Vector3 position)
        {
            int best = 0, clear = -1;
            float bestScore = float.MaxValue, clearScore = float.MaxValue;
            for (int i = 0; i < nodes.Length; i++)
            {
                var d = nodes[i] - position;
                float score = new Vector2(d.x, d.z).magnitude + Mathf.Abs(d.y) * 3f;
                if (score < bestScore)
                {
                    best = i;
                    bestScore = score;
                }
                if (score >= clearScore || Mathf.Abs(d.y) > 1.6f) continue;
                if (!Clear(position + Vector3.up, nodes[i] + Vector3.up)) continue;
                clear = i;
                clearScore = score;
            }
            return clear >= 0 ? clear : best;
        }

        /// <summary>Weg über die Wegpunkte bis zum Ziel (Dijkstra, das Netz ist klein).</summary>
        void SetGoal(Vector3 target)
        {
            goal = target;
            int from = Nearest(figure.position), to = Nearest(target);
            var cost = new float[nodes.Length];
            var back = new int[nodes.Length];
            var done = new bool[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                cost[i] = float.MaxValue;
                back[i] = -1;
            }
            cost[from] = 0;
            while (true)
            {
                int next = -1;
                for (int i = 0; i < nodes.Length; i++)
                    if (!done[i] && cost[i] < float.MaxValue && (next < 0 || cost[i] < cost[next])) next = i;
                if (next < 0 || next == to) break;
                done[next] = true;
                foreach (var link in links)
                {
                    if (link.a != next && link.b != next || !Usable(link)) continue;
                    int other = link.a == next ? link.b : link.a;
                    float step = cost[next] + (link.unseen ? 8f : Vector3.Distance(nodes[next], nodes[other]));
                    if (step >= cost[other]) continue;
                    cost[other] = step;
                    back[other] = next;
                }
            }
            path.Clear();
            if (cost[to] >= float.MaxValue) return; // Tür zu: er bleibt, wo er ist
            for (int i = to; i >= 0; i = back[i]) path.Insert(0, i);
            // Liegt man schon auf der Strecke zum zweiten Punkt, nicht erst zurücklaufen.
            if (path.Count > 1 && Vector3.Distance(figure.position, nodes[path[1]]) < Vector3.Distance(nodes[path[0]], nodes[path[1]]))
                path.RemoveAt(0);
        }

        /// <summary>Geht den Weg weiter; false, wenn er am Ende ist.</summary>
        bool Follow(float speed, float dt)
        {
            if (path.Count > 0)
            {
                int next = path[0];
                if (Unseen(at, next))
                {
                    travel = 6f;
                    AudioManager.PlayAt("creak", figure.position + Vector3.up, 1f);
                    figure.gameObject.SetActive(false);
                    return true;
                }
                if (Step(nodes[next], speed, dt))
                {
                    at = next;
                    path.RemoveAt(0);
                }
                return true;
            }
            // Das letzte Stück bis genau dorthin, wenn nichts im Weg ist.
            var d = goal - figure.position;
            if (Mathf.Abs(d.y) > 0.5f || new Vector2(d.x, d.z).magnitude < 0.9f || !Direct(goal)) return false;
            Step(goal, speed, dt);
            return true;
        }

        bool Unseen(int a, int b)
        {
            foreach (var link in links)
                if (link.unseen && (link.a == a && link.b == b || link.a == b && link.b == a)) return true;
            return false;
        }

        /// <summary>Unsichtbar unterwegs (die Leiter): Er taucht erst auf, wenn niemand hinsieht.</summary>
        void Travel(float dt)
        {
            travel -= dt;
            if (travel > 0 || path.Count == 0) return;
            var target = nodes[path[0]];
            if (Vector3.Distance(target, player.transform.position) < 3f || Watched(target))
            {
                travel = 1f;
                return;
            }
            travel = 0;
            at = path[0];
            path.RemoveAt(0);
            figure.position = target;
            figure.gameObject.SetActive(true);
            AudioManager.PlayAt("creak", target + Vector3.up, 1f);
        }

        bool Step(Vector3 target, float speed, float dt)
        {
            var d = target - figure.position;
            float length = d.magnitude;
            if (length < 0.05f) return true;
            float move = Mathf.Min(speed * dt, length);
            figure.position += d / length * move;
            Face(d, dt);

            // Schwere Schritte: damit hört man, wo er ist.
            stride += move;
            if (stride > (speed > 2f ? 0.95f : 0.68f))
            {
                stride = 0;
                AudioManager.PlayAt("step" + UnityEngine.Random.Range(0, 4), figure.position, speed > 2f ? 1f : 0.75f);
            }
            return move >= length;
        }

        void Face(Vector3 direction, float dt)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < 0.0004f) return;
            figure.rotation = Quaternion.RotateTowards(figure.rotation, Quaternion.LookRotation(direction), 300f * dt);
        }

        /// <summary>Ruckelig wie auf einer alten Kassette.</summary>
        void Animate(float speed, float dt)
        {
            var clip = speed <= 0 ? idle : speed > 2f ? run : walk;
            animTime += speed <= 0 ? dt * 0.5f : speed * dt / (speed > 2f ? 3.4f : 1.35f);
            int next = Mathf.FloorToInt(animTime * 11f);
            if (next == frame && clip != null) return;
            frame = next;
            clip.SampleAnimation(model, next / 11f % clip.length);
            // Die Bewegung trägt die Figur fort: die Hüfte bleibt über den Füßen.
            var local = figure.InverseTransformPoint(hips.position);
            local.x = hipsRest.x;
            local.z = hipsRest.z;
            hips.position = figure.TransformPoint(local);
        }

        // ---- Erwischt ----

        void TryCatch()
        {
            if (!Present || GameState.Hidden || InSafe(player.transform.position)) return;
            var d = player.transform.position - figure.position;
            if (Mathf.Abs(d.y) > 1.1f || new Vector2(d.x, d.z).magnitude > 0.75f) return;
            if (!Clear(figure.position + Vector3.up, player.transform.position + Vector3.up)) return;
            Catch(mood == Mood.Chase
                ? "Er hat dich gesehen und war schneller. Versteck dich, bevor er dich entdeckt."
                : "Du bist ihm in die Arme gelaufen. Achte auf seine Schritte.");
        }

        void Drag()
        {
            HideSpot.Leave();
            Catch("Er hat gesehen, wo du dich versteckt hast.");
        }

        void Catch(string reason)
        {
            if (caught) return;
            caught = true;
            var towards = player.transform.position - figure.position;
            towards.y = 0;
            if (towards.sqrMagnitude > 0.01f) figure.rotation = Quaternion.LookRotation(towards);
            Calm();
            StartCoroutine(DeathScreen.Show(transform, "Er hat dich gefunden.", reason));
        }
    }
}
