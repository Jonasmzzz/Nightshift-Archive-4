using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// Die Jumpscares. Keiner platzt aus dem Nichts herein: Ein Ereignis der Geschichte legt ihn auf die Lauer
    /// (Aktion "jumpscare", id = Name der Falle), und erst eine eigene Handlung löst ihn aus – nachdem es vorher
    /// so aussah, als wäre da niemand. Jede Falle schnappt nur einmal zu und steckt in Flags (wird gespeichert).
    /// id "screen" ist für Stellen, an denen er ohnehin vor einem steht (text = Gestalt, value = Verzögerung).
    /// </summary>
    public class JumpscareDirector : MonoBehaviour
    {
        // spion: zweiter Blick durch den Türspion. fenster: wegsehen und wieder hinsehen. stuhl: beim Aufstehen.
        // treppe: nach der Sicherung rennt er los. video: während Rikes Aufnahme läuft.
        static readonly string[] Traps = { "spion", "fenster", "stuhl", "treppe", "video" };
        const string Lurking = "lauert_", Done = "erschreckt_";

        public static bool IsTrap(string id) => System.Array.IndexOf(Traps, id) >= 0;
        public static string LurkFlag(string id) => Lurking + id;

        public FirstPersonController player;
        public ScareFigure[] figures;
        [Tooltip("Wo das Gesicht hinter der Scheibe auftaucht (Augenhöhe).")]
        public Transform windowSpot;

        const float StageDepth = -60f;
        /// <summary>So lange ist nach einem Schreck mindestens Ruhe.</summary>
        const float Calm = 60f;

        Camera view, stage;
        RenderTexture stageImage;
        CanvasGroup stageGroup, blackGroup;
        RectTransform stageRect;
        FuseBox fuseBox;

        float calmUntil, ambientAt = -1;
        bool busy, stoodUp, windowChecked;

        int peeks;                          // Blicke durch den Spion, seit er lauert
        float peekTime;
        int windowStep;                     // 0 noch nicht hingesehen, 1 hingesehen, 2 wieder weggesehen
        float windowTime, windowGaze, windowDelay;
        float stairsTime;
        float videoTime, videoDelay;

        public static JumpscareDirector Instance { get; private set; }

        static StoryDirector Story => StoryDirector.Instance;

        void Awake()
        {
            Instance = this;
            view = player.playerCamera;
            BuildStage();
        }

        void Start()
        {
            fuseBox = FindAnyObjectByType<FuseBox>();
            GameEvents.Raised += OnSignal;
            Story.RegisterAction("jumpscare", a =>
            {
                if (IsTrap(a.id))
                {
                    if (!Story.HasFlag(Done + a.id)) Story.SetFlag(Lurking + a.id);
                }
                else StartCoroutine(Sudden(a.text, a.value));
            });
        }

        void OnDestroy()
        {
            GameEvents.Raised -= OnSignal;
            if (stageImage != null) stageImage.Release();
        }

        void OnSignal(string type, string id)
        {
            if (type == "stoodUp") stoodUp = true;
            else if (type == "inspect" && id == "window") windowChecked = true;
            else if (type == "peephole") Peeked();
        }

        /// <summary>Er ist in der Wohnung: sofort, ohne Falle und ohne Ruhepause davor.</summary>
        public IEnumerator Attack(string who = "aussendienst")
        {
            while (busy) yield return null;
            busy = true;
            yield return Run(ScreenScare(Pick(who)));
        }

        // ---- Fallen ----

        static bool Lurks(string trap) => Story.HasFlag(Lurking + trap);

        bool Free => !GameState.Seated && !GameState.Overlay && !GameState.PhoneOpen && !GameState.Puzzle;

        bool Quiet()
        {
            if (Story == null || !Story.Running || !Story.HasFlag("knocked")) return true;
            if (GameState.Blocked || GameState.Ended || GameState.Locked || GameState.Hidden) return true;
            if (Story.HasFlag("visitor") || Story.HasFlag("fled")) return true;
            return Story.Countdown > 0 && Story.Countdown < 25f;
        }

        void Update()
        {
            if (busy || Quiet())
            {
                stoodUp = windowChecked = false;
                return;
            }
            Expire();
            Ambient();
            if (Time.time >= calmUntil)
            {
                if (!busy) Chair();
                if (!busy) Window();
                if (!busy) Stairs();
                if (!busy) Video();
            }
            stoodUp = windowChecked = false;
        }

        /// <summary>Was zu seinem Akt nicht mehr passt, wird nicht nachgeholt.</summary>
        void Expire()
        {
            foreach (var trap in Traps)
                if (Lurks(trap) && (Story.Act >= 4 || Story.Act >= 3 && (trap == "spion" || trap == "fenster")))
                    Story.SetFlag(Lurking + trap, false);
        }

        void Spring(string trap, IEnumerator scare)
        {
            Story.SetFlag(Lurking + trap, false);
            Story.SetFlag(Done + trap);
            Fire(scare);
        }

        /// <summary>Erster Blick: niemand. Dann klopft es. Zweiter Blick: ...</summary>
        void Peeked()
        {
            if (busy || Quiet() || !Lurks("spion") || Time.time < calmUntil) return;
            if (peeks > 0 && Time.time - peekTime < 2f) return;
            peekTime = Time.time;
            if (++peeks == 1) StartCoroutine(Lure());
            else Spring("spion", PeepholeScare(Pick("aussendienst")));
        }

        /// <summary>Lockt einen zurück an die Tür.</summary>
        IEnumerator Lure()
        {
            yield return new WaitForSeconds(Random.Range(5f, 8f));
            if (Quiet() || !Lurks("spion") || peeks != 1 || GameState.Overlay) yield break;
            AudioManager.Instance.PlayAtAnchor("knock", "door", 0.7f);
            yield return new WaitForSeconds(1.6f);
            if (Lurks("spion") && peeks == 1) HUD.Instance.Think("Das kam von der Tür.", 2.5f);
        }

        void Chair()
        {
            if (Lurks("stuhl") && stoodUp) Spring("stuhl", StandUpScare(Pick("verfolger")));
        }

        /// <summary>Hinsehen (nichts), wegsehen, wieder hinsehen.</summary>
        void Window()
        {
            if (!Lurks("fenster"))
            {
                windowStep = 0;
                windowGaze = 0;
                return;
            }
            bool looking = Free && LooksAtWindow();
            if (windowStep == 0)
            {
                windowGaze = looking ? windowGaze + Time.deltaTime : 0;
                if (!windowChecked && windowGaze < 1.2f) return;
                windowStep = 1;
                windowTime = Time.time;
                windowGaze = 0;
                windowDelay = Random.Range(0.25f, 0.9f);
            }
            else if (windowStep == 1)
            {
                var to = windowSpot.position - view.transform.position;
                if (!InRoom() || Vector3.Angle(view.transform.forward, to) > 70f) windowStep = 2;
            }
            else if (Time.time - windowTime > 4f)
            {
                windowGaze = looking ? windowGaze + Time.deltaTime : 0;
                if (windowGaze > windowDelay) Spring("fenster", WindowScare(Pick("rike")));
            }
        }

        /// <summary>Die Sicherung ist drin, alles gut. Bis man sich umdreht.</summary>
        void Stairs()
        {
            if (!Lurks("treppe"))
            {
                stairsTime = 0;
                return;
            }
            stairsTime += Time.deltaTime;
            if (stairsTime < 2.5f || !Free) return;
            // Am liebsten im Flur oder Treppenhaus; wer schnell zurück ist, den erwischt es im Zimmer.
            if (InRoom() && stairsTime < 25f) return;
            if (fuseBox != null)
            {
                var box = fuseBox.transform.position - view.transform.position;
                if (box.magnitude < 2f && Vector3.Angle(view.transform.forward, box) < 70f) return;
            }
            if (RushSpot(out var from, 2.4f)) Spring("treppe", RushScare(Pick("verfolger"), from));
        }

        void Video()
        {
            if (!Lurks("video"))
            {
                videoTime = videoDelay = 0;
                return;
            }
            if (!GameState.Seated || GameState.PhoneOpen || !DesktopOS.Instance.IsWindowOpen("file_s_video")) return;
            if (videoDelay <= 0) videoDelay = Random.Range(8f, 13f);
            videoTime += Time.deltaTime;
            if (videoTime >= videoDelay) Spring("video", ScreenScare(Pick("rike")));
        }

        /// <summary>Leise Kleinigkeiten dazwischen, die nichts ankündigen.</summary>
        void Ambient()
        {
            if (ambientAt < 0) ambientAt = Time.time + Random.Range(45f, 100f);
            if (Time.time < ambientAt) return;
            ambientAt = Time.time + Random.Range(70f, 180f);
            string[] sounds = { "whisper", "creak", "tap", "knock", "steps_hall", "breath" };
            string[] places = { "door", "hallway", "window", "stairs", "desk" };
            int pick = Random.Range(0, sounds.Length);
            string place = sounds[pick] == "tap" ? "window" : places[Random.Range(0, places.Length)];
            if (sounds[pick] == "knock") place = "stairs";
            AudioManager.Instance.PlayAtAnchor(sounds[pick], place, Random.Range(0.25f, 0.55f));
        }

        void Fire(IEnumerator scare)
        {
            busy = true;
            StartCoroutine(Run(scare));
        }

        IEnumerator Run(IEnumerator scare)
        {
            yield return scare;
            GameState.Scare = false;
            HUD.Instance.ClosePeephole();
            blackGroup.alpha = stageGroup.alpha = 0;
            stage.enabled = false;
            foreach (var f in figures) f.Hide();
            busy = false;
            calmUntil = Time.time + Calm;
            ambientAt = Mathf.Max(ambientAt, Time.time + 30f);
        }

        /// <summary>Ohne Falle: Er steht laut Geschichte gerade wirklich vor einem.</summary>
        IEnumerator Sudden(string figureId, float maxDelay)
        {
            yield return new WaitForSeconds(Random.Range(0.4f, Mathf.Max(0.5f, maxDelay)));
            float giveUp = Time.time + 25f;
            while ((busy || GameState.Blocked) && Time.time < giveUp) yield return null;
            if (busy || GameState.Ended || GameState.Hidden) yield break;
            Fire(ScreenScare(string.IsNullOrEmpty(figureId) ? Pick() : Pick(figureId)));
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

        /// <summary>Durch den Spion: erst die leere Treppe, dann steht er da, dann ist er im Gesicht.</summary>
        IEnumerator PeepholeScare(ScareFigure figure)
        {
            GameState.Scare = true; // wegschauen geht jetzt nicht mehr
            yield return new WaitForSeconds(Random.Range(0.8f, 1.6f));
            HUD.Instance.ShowPeepholeVisitor();
            AudioManager.Play("breath", 0.9f);
            yield return new WaitForSeconds(Random.Range(0.6f, 0.9f));
            yield return ScreenScare(figure);
        }

        /// <summary>Sie steht unmittelbar vor einem und der Blick wird zu ihr gerissen.</summary>
        IEnumerator FaceScare(ScareFigure figure, Vector3 side, float turnSeconds)
        {
            GameState.Scare = true;
            var cam = view.transform;
            var eye = cam.position;
            side = Flat(side);
            float distance = 0.47f;
            if (Physics.Raycast(eye, side, out var wall, distance + 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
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
            if (Physics.Linecast(eye, head, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (!Physics.Raycast(head, Vector3.down, out var ground, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (ground.distance < 1.1f) return false;
            feet = ground.point;
            return !Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.4f, 0.16f, Physics.DefaultRaycastLayers,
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
            if (Physics.SphereCast(eye, 0.18f, ahead, out var hit, free, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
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
