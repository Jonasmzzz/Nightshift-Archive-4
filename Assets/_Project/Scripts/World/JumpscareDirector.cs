using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// Die Jumpscares. Zeitpunkt und Art sind jedes Mal neu ausgewürfelt, nie zweimal dieselbe hintereinander.
    /// Manche lauern erst: Sie warten, bis man sich umdreht, aufsteht oder aus dem Fenster sieht.
    /// Feste Stellen der Geschichte rufen sie über die Aktion "jumpscare" auf (id = Art, text = Gestalt,
    /// value = höchste Verzögerung in Sekunden).
    /// </summary>
    public class JumpscareDirector : MonoBehaviour
    {
        public enum Kind { None, Screen, Behind, Rush, Window, Blackout, StandUp }

        public FirstPersonController player;
        public ScareFigure[] figures;
        [Tooltip("Wo das Gesicht hinter der Scheibe auftaucht (Augenhöhe).")]
        public Transform windowSpot;

        const float StageDepth = -60f;

        Camera view, stage;
        RenderTexture stageImage;
        CanvasGroup stageGroup, blackGroup;
        RectTransform stageRect;

        float nextAt = -1, armedUntil, ambientAt;
        Kind armed, last;
        bool busy, stoodUp;
        ScareFigure lurking;
        float lurkTime;
        bool whispered;

        void Awake()
        {
            view = player.playerCamera;
            BuildStage();
        }

        void Start()
        {
            GameEvents.Raised += OnSignal;
            StoryDirector.Instance.RegisterAction("jumpscare", a => StartCoroutine(Scripted(a.id, a.text, a.value)));
        }

        void OnDestroy()
        {
            GameEvents.Raised -= OnSignal;
            if (stageImage != null) stageImage.Release();
        }

        void OnSignal(string type, string id)
        {
            if (type == "stoodUp") stoodUp = true;
        }

        // ---- Zufall ----

        bool Quiet()
        {
            var story = StoryDirector.Instance;
            if (story == null || !story.Running || !story.HasFlag("knocked")) return true;
            if (GameState.Blocked || GameState.Ended || GameState.Locked || GameState.Hidden) return true;
            if (story.HasFlag("visitor") || story.HasFlag("fled")) return true;
            return story.Countdown > 0 && story.Countdown < 25f;
        }

        static float Pause()
        {
            int act = StoryDirector.Instance.Act;
            if (act >= 4) return Random.Range(35f, 90f);
            if (act == 3) return Random.Range(55f, 150f);
            return Random.Range(75f, 200f);
        }

        void Update()
        {
            stoodUp &= !busy;
            if (busy) return;
            if (Quiet())
            {
                if (lurking != null) Vanish();
                armed = Kind.None;
                if (nextAt > 0) nextAt = Mathf.Max(nextAt, Time.time + 12f);
                stoodUp = false;
                return;
            }

            if (nextAt < 0)
            {
                nextAt = Time.time + Random.Range(30f, 110f);
                ambientAt = Time.time + Random.Range(45f, 100f);
            }
            Ambient();

            if (armed == Kind.None)
            {
                if (Time.time >= nextAt) Arm();
            }
            else TryArmed();
            stoodUp = false;
        }

        /// <summary>Leise Kleinigkeiten dazwischen, die nichts ankündigen.</summary>
        void Ambient()
        {
            if (Time.time < ambientAt || armed != Kind.None) return;
            ambientAt = Time.time + Random.Range(70f, 180f);
            string[] sounds = { "whisper", "creak", "tap", "knock", "steps_hall", "breath" };
            string[] places = { "door", "hallway", "window", "stairs", "desk" };
            int pick = Random.Range(0, sounds.Length);
            string place = sounds[pick] == "tap" ? "window" : places[Random.Range(0, places.Length)];
            if (sounds[pick] == "knock") place = "stairs";
            AudioManager.Instance.PlayAtAnchor(sounds[pick], place, Random.Range(0.25f, 0.55f));
        }

        void Arm()
        {
            var options = new List<Kind>();
            void Add(Kind kind, int weight)
            {
                if (kind == last) return;
                for (int i = 0; i < weight; i++) options.Add(kind);
            }

            if (GameState.Seated)
            {
                Add(Kind.Screen, 2);
                Add(Kind.StandUp, 3);
            }
            else if (GameState.Overlay || GameState.PhoneOpen) Add(Kind.Screen, 2);
            else
            {
                Add(Kind.Behind, 4);
                Add(Kind.Rush, 3);
                Add(Kind.Blackout, 2);
                Add(Kind.Screen, 1);
                if (InRoom()) Add(Kind.Window, 3);
            }
            if (options.Count == 0) options.Add(Kind.Screen);

            armed = options[Random.Range(0, options.Count)];
            armedUntil = Time.time + Random.Range(35f, 70f);
            whispered = false;
        }

        void TryArmed()
        {
            bool free = !GameState.Seated && !GameState.Overlay && !GameState.PhoneOpen;
            if (lurking == null && Time.time > armedUntil)
            {
                // Hat nicht gepasst: bald etwas anderes.
                armed = Kind.None;
                nextAt = Time.time + Random.Range(10f, 30f);
                return;
            }

            switch (armed)
            {
                case Kind.Screen:
                    Fire(ScreenScare(Pick()));
                    break;
                case Kind.StandUp:
                    if (stoodUp) Fire(StandUpScare(Pick()));
                    break;
                case Kind.Behind:
                    Lurk(free);
                    break;
                case Kind.Rush:
                    if (free && RushSpot(out var from, 3.2f)) Fire(RushScare(Pick("aussendienst", "verfolger"), from));
                    break;
                case Kind.Window:
                    if (free && LooksAtWindow()) Fire(WindowScare(Pick("rike", "aussendienst")));
                    break;
                case Kind.Blackout:
                    if (free) Fire(BlackoutScare(Pick()));
                    break;
            }
        }

        void Fire(IEnumerator scare)
        {
            last = armed;
            armed = Kind.None;
            busy = true;
            StartCoroutine(Run(scare));
        }

        IEnumerator Run(IEnumerator scare)
        {
            yield return scare;
            GameState.Scare = false;
            blackGroup.alpha = stageGroup.alpha = 0;
            stage.enabled = false;
            foreach (var f in figures) f.Hide();
            lurking = null;
            busy = false;
            nextAt = Time.time + Pause();
            ambientAt = Mathf.Max(ambientAt, Time.time + 30f);
        }

        IEnumerator Scripted(string kindName, string figureId, float maxDelay)
        {
            yield return new WaitForSeconds(Random.Range(0.4f, Mathf.Max(0.5f, maxDelay)));
            float giveUp = Time.time + 25f;
            while ((busy || GameState.Blocked) && Time.time < giveUp) yield return null;
            if (busy || GameState.Ended || GameState.Hidden) yield break;

            if (!System.Enum.TryParse(kindName, true, out Kind kind)) kind = Kind.Screen;
            var figure = string.IsNullOrEmpty(figureId) ? Pick() : Pick(figureId);
            bool free = !GameState.Seated && !GameState.Overlay && !GameState.PhoneOpen && !GameState.Locked;
            if (lurking != null) Vanish();

            IEnumerator scare;
            Vector3 from = default;
            if (kind == Kind.Blackout && free) scare = BlackoutScare(figure);
            else if (kind == Kind.Rush && free && RushSpot(out from, 2.4f)) scare = RushScare(figure, from);
            else if (kind == Kind.Window && free && InRoom()) scare = WindowScare(figure);
            else scare = ScreenScare(figure);
            armed = kind;
            Fire(scare);
        }

        ScareFigure Pick(params string[] ids)
        {
            var pool = new List<ScareFigure>();
            foreach (var f in figures)
                if (ids.Length == 0 || System.Array.IndexOf(ids, f.id) >= 0) pool.Add(f);
            if (pool.Count == 0) pool.AddRange(figures);
            return pool[Random.Range(0, pool.Count)];
        }

        // ---- Die Schreckmomente ----

        static void Shriek()
        {
            AudioManager.Play("scream", 1f);
            AudioManager.Play("hit", 0.9f);
        }

        /// <summary>Von einem Moment auf den anderen füllt ein Gesicht den ganzen Bildschirm.</summary>
        IEnumerator ScreenScare(ScareFigure figure)
        {
            GameState.Scare = true;
            stage.enabled = true;
            figure.Show(new Vector3(0, StageDepth, 0), 180, false, Random.Range(55f, 100f));
            var eyes = stage.transform.position + Vector3.forward * 0.52f + Vector3.up * 0.02f;
            figure.PutEyesAt(eyes);
            Shriek();
            stageGroup.alpha = 1;

            float length = Random.Range(0.7f, 1.1f);
            for (float t = 0; t < length; t += Time.deltaTime)
            {
                // Er kommt ruckartig näher und zittert.
                float near = Mathf.Lerp(0.55f, 0.29f, Mathf.Clamp01(t * 9f)) - t * 0.035f;
                figure.PutEyesAt(stage.transform.position + new Vector3(Random.Range(-0.012f, 0.012f),
                    0.022f + Random.Range(-0.01f, 0.01f), near));
                stageRect.localScale = Vector3.one * Random.Range(1.0f, 1.07f);
                yield return null;
            }
            stageGroup.alpha = 0;
            yield return Black(0.14f);
        }

        /// <summary>Sie steht unmittelbar vor einem und der Blick wird zu ihr gerissen.</summary>
        IEnumerator FaceScare(ScareFigure figure, Vector3 side, float turnSeconds)
        {
            GameState.Scare = true;
            var cam = view.transform;
            var eye = cam.position;
            side = Flat(side);
            float distance = 0.47f;
            if (Physics.Raycast(eye, side, out var wall, distance + 0.2f, ~0, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0.3f, wall.distance - 0.12f);

            var target = eye + side * distance - Vector3.up * 0.03f;
            figure.Show(eye + side * distance - Vector3.up * 1.6f, Quaternion.LookRotation(-side).eulerAngles.y, false,
                Random.Range(60f, 100f));
            figure.PutEyesAt(target);
            Shriek();

            float fov = view.fieldOfView;
            var from = cam.rotation;
            float length = turnSeconds + Random.Range(0.75f, 1.05f);
            for (float t = 0; t < length; t += Time.deltaTime)
            {
                var near = target - side * Mathf.Min(0.17f, t * 0.4f)
                           + cam.right * Random.Range(-0.012f, 0.012f) + Vector3.up * Random.Range(-0.01f, 0.01f);
                figure.PutEyesAt(near);
                var aim = Quaternion.LookRotation(near - eye);
                var rotation = Quaternion.Slerp(from, aim, turnSeconds > 0 ? t / turnSeconds : 1);
                cam.rotation = rotation * Quaternion.Euler(Random.Range(-1.3f, 1.3f), Random.Range(-1.3f, 1.3f),
                    Random.Range(-2f, 2f));
                view.fieldOfView = Mathf.Lerp(fov, fov * 0.8f, t * 6f);
                yield return null;
            }

            yield return Black(0.2f, () =>
            {
                figure.Hide();
                view.fieldOfView = fov;
                var angles = Quaternion.LookRotation(side).eulerAngles;
                player.SetPose(player.transform.position, angles.y, 0);
            });
        }

        IEnumerator Black(float seconds, System.Action during = null)
        {
            blackGroup.alpha = 1;
            during?.Invoke();
            yield return new WaitForSeconds(seconds);
            blackGroup.alpha = 0;
        }

        /// <summary>Steht lautlos hinter einem und wartet, bis man sich umdreht.</summary>
        void Lurk(bool free)
        {
            if (lurking == null)
            {
                if (!free) return;
                var back = -Flat(view.transform.forward);
                if (!Standing(player.transform.position + back * 0.95f, out var feet)) return;
                lurking = Pick("aussendienst", "rike");
                lurking.Show(feet, Quaternion.LookRotation(-back).eulerAngles.y);
                lurkTime = Time.time;
                if (Random.value < 0.5f) AudioManager.PlayAt("breath", lurking.Eyes, 0.6f);
                return;
            }

            var to = lurking.Eyes - view.transform.position;
            float angle = Vector3.Angle(view.transform.forward, to);
            // Gerade eben hingestellt: erst gilt es, wenn er wirklich außer Sicht war.
            if (free && Time.time - lurkTime > 0.4f && angle < 42f)
            {
                var figure = lurking;
                lurking = null;
                Fire(FaceScare(figure, to, 0.07f));
                return;
            }
            if (!whispered && Time.time - lurkTime > 9f)
            {
                whispered = true;
                AudioManager.PlayAt("whisper", lurking.Eyes, 1f);
            }
            // Wer weggeht, ohne hinzusehen, erfährt nie, dass er da war.
            if (!free || to.magnitude > 2.4f || Time.time - lurkTime > 16f)
            {
                Vanish();
                armed = Kind.None;
                nextAt = Time.time + Random.Range(30f, 80f);
            }
        }

        void Vanish()
        {
            lurking.Hide();
            lurking = null;
        }

        IEnumerator StandUpScare(ScareFigure figure)
        {
            GameState.Scare = true;
            yield return new WaitForSeconds(Random.Range(0.15f, 1.6f));
            yield return FaceScare(figure, -view.transform.forward, 0.14f);
        }

        /// <summary>Erst steht er nur da. Dann rennt er.</summary>
        IEnumerator RushScare(ScareFigure figure, Vector3 from)
        {
            GameState.Scare = true;
            var cam = view.transform;
            var start = cam.rotation;
            var toPlayer = Flat(cam.position - from);
            float yaw = Quaternion.LookRotation(toPlayer).eulerAngles.y;
            figure.Show(from, yaw);

            float stare = Random.Range(0.45f, 0.9f);
            for (float t = 0; t < stare; t += Time.deltaTime)
            {
                cam.rotation = Quaternion.Slerp(start, Quaternion.LookRotation(figure.Eyes - cam.position), t * 4f);
                yield return null;
            }

            AudioManager.Play("scream", 1f);
            AudioManager.Play("screech", 0.8f);
            AudioManager.Instance.SetLoop("music_panic", 0.8f, 0.1f, true);
            figure.Show(figure.transform.position, yaw, true, 90f);
            float run = 0;
            while (Vector3.ProjectOnPlane(cam.position - figure.transform.position, Vector3.up).magnitude > 0.75f && run < 1.6f)
            {
                run += Time.deltaTime;
                var pos = figure.transform.position;
                var goal = player.transform.position;
                pos = Vector3.MoveTowards(pos, new Vector3(goal.x, pos.y, goal.z), 7.5f * Time.deltaTime);
                figure.transform.position = pos;
                var aim = Quaternion.LookRotation(figure.Eyes - cam.position);
                cam.rotation = aim * Quaternion.Euler(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1.5f, 1.5f));
                yield return null;
            }

            yield return FaceScare(figure, figure.transform.position - player.transform.position, 0.04f);
            AudioManager.Instance.SetLoop("music_panic", 0f, 3f, true);
        }

        IEnumerator WindowScare(ScareFigure figure)
        {
            GameState.Scare = true;
            var cam = view.transform;
            var start = cam.rotation;
            figure.Show(windowSpot.position - Vector3.up * 1.6f, windowSpot.eulerAngles.y, false, 100f);
            figure.PutEyesAt(windowSpot.position);
            AudioManager.PlayAt("glass", windowSpot.position, 1f);
            Shriek();

            float fov = view.fieldOfView;
            float length = Random.Range(0.9f, 1.3f);
            for (float t = 0; t < length; t += Time.deltaTime)
            {
                var aim = Quaternion.LookRotation(windowSpot.position - cam.position);
                cam.rotation = Quaternion.Slerp(start, aim, t * 9f)
                               * Quaternion.Euler(Random.Range(-1.1f, 1.1f), Random.Range(-1.1f, 1.1f), 0);
                view.fieldOfView = Mathf.Lerp(fov, fov * 0.46f, t * 7f);
                yield return null;
            }
            yield return Black(0.12f, () =>
            {
                figure.Hide();
                view.fieldOfView = fov;
                var angles = cam.eulerAngles;
                float pitch = angles.x > 180 ? angles.x - 360 : angles.x;
                player.SetPose(player.transform.position, angles.y, pitch);
            });
        }

        /// <summary>Alles schwarz. Schritte. Und als man wieder sieht, steht er da.</summary>
        IEnumerator BlackoutScare(ScareFigure figure)
        {
            GameState.Scare = true;
            blackGroup.alpha = 1;
            AudioManager.Play("drop", 0.8f);
            yield return new WaitForSeconds(Random.Range(0.9f, 2.2f));
            blackGroup.alpha = 0;
            yield return FaceScare(figure, view.transform.forward, 0);
        }

        // ---- Prüfungen ----

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0;
            return v.sqrMagnitude < 0.001f ? Vector3.forward : v.normalized;
        }

        bool InRoom()
        {
            var p = player.transform.position;
            return p.z > -1.9f && p.z < 2.4f && p.y > -0.5f;
        }

        bool LooksAtWindow()
        {
            var to = windowSpot.position - view.transform.position;
            return InRoom() && to.magnitude < 3.9f && Vector3.Angle(view.transform.forward, to) < 24f;
        }

        /// <summary>Passt hier jemand hin, mit Boden unter den Füßen und ohne Wand dazwischen?</summary>
        bool Standing(Vector3 spot, out Vector3 feet)
        {
            feet = spot;
            var eye = view.transform.position;
            var head = new Vector3(spot.x, eye.y - 0.1f, spot.z);
            if (Physics.Linecast(eye, head, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (!Physics.Raycast(head, Vector3.down, out var ground, 2.4f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (ground.distance < 1.1f) return false;
            feet = ground.point;
            return !Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.4f, 0.16f, ~0,
                QueryTriggerInteraction.Ignore);
        }

        /// <summary>Ein freier Platz weit vorn in Blickrichtung.</summary>
        bool RushSpot(out Vector3 feet, float minimum)
        {
            feet = default;
            var eye = view.transform.position;
            if (Mathf.Abs(view.transform.forward.y) > 0.45f) return false;
            var ahead = Flat(view.transform.forward);
            float free = 8.5f;
            if (Physics.SphereCast(eye, 0.18f, ahead, out var hit, free, ~0, QueryTriggerInteraction.Ignore))
                free = hit.distance;
            if (free < minimum) return false;
            return Standing(player.transform.position + ahead * (free - 0.35f), out feet);
        }

        // ---- Bühne für das Gesicht im Vollbild ----

        void BuildStage()
        {
            stageImage = new RenderTexture(Mathf.Max(640, Screen.width * 2 / 3), Mathf.Max(360, Screen.height * 2 / 3), 24);
            stage = new GameObject("Schreck-Kamera").AddComponent<Camera>();
            stage.transform.SetParent(transform, false);
            stage.transform.SetPositionAndRotation(new Vector3(0, StageDepth + 1.55f, -0.8f), Quaternion.identity);
            stage.clearFlags = CameraClearFlags.SolidColor;
            stage.backgroundColor = Color.black;
            stage.nearClipPlane = 0.03f;
            stage.farClipPlane = 3f;
            stage.fieldOfView = 46f;
            stage.targetTexture = stageImage;
            stage.enabled = false;
            stage.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var canvas = new GameObject("Schreck-Bild").AddComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;

            var picture = new GameObject("Gesicht").AddComponent<RawImage>();
            picture.transform.SetParent(canvas.transform, false);
            picture.texture = stageImage;
            picture.raycastTarget = false;
            stageRect = picture.rectTransform;
            Fill(stageRect);
            stageGroup = picture.gameObject.AddComponent<CanvasGroup>();

            var black = new GameObject("Schwarz").AddComponent<Image>();
            black.transform.SetParent(canvas.transform, false);
            black.color = Color.black;
            black.raycastTarget = false;
            Fill(black.rectTransform);
            blackGroup = black.gameObject.AddComponent<CanvasGroup>();

            stageGroup.alpha = blackGroup.alpha = 0;
            stageGroup.blocksRaycasts = blackGroup.blocksRaycasts = false;
        }

        static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
