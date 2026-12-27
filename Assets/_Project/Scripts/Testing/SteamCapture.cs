#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// Aufnahmen für die Steam-Seite: Bildvorlagen, Screenshots und Trailer (mit Ton) nach Marketing/Steam.
    /// Play drücken, dann Menü "Nachtschicht/Steam". Spielt im Testlauf, der Spielstand bleibt unberührt.
    /// </summary>
    public class SteamCapture : MonoBehaviour
    {
        const int Fps = 30, Rate = 44100;
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static bool Busy { get; private set; }

        class Shot
        {
            public float seconds;
            public float snap = 1000;                 // Screenshot nach so vielen Sekunden
            public int state = -1;                    // Teststart, -1 = weiter im laufenden Stand
            public Func<IEnumerator> setup;
            public Action<float> frame;               // Zeit seit Beginn der Einstellung
            public string en, de, name;               // Name = Screenshot davon
            public bool fadeIn, fadeOut;
            public float light = 0.45f;               // Helligkeit im Trailer
            public List<(string id, float at, float volume)> sounds = new List<(string, float, float)>();

            public Shot Sound(string id, float at, float volume)
            {
                sounds.Add((id, at, volume));
                return this;
            }
        }

        bool english, clean;
        string captionText = "";
        CanvasGroup captionGroup, black;
        TextMeshProUGUI caption;
        float fov = -1, seatFov = 50;
        bool showYou, showLurker;

        [MenuItem("Nachtschicht/Steam/Bildvorlagen rendern")]
        static void MenuArt() => Run("art", true);
        [MenuItem("Nachtschicht/Steam/Screenshots (Deutsch)")]
        static void MenuShotsDe() => Run("shots", false);
        [MenuItem("Nachtschicht/Steam/Screenshots (Englisch)")]
        static void MenuShotsEn() => Run("shots", true);
        [MenuItem("Nachtschicht/Steam/Trailer (Englisch)")]
        static void MenuTrailerEn() => Run("trailer", true);
        [MenuItem("Nachtschicht/Steam/Trailer (Deutsch)")]
        static void MenuTrailerDe() => Run("trailer", false);

        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Marketing", "Steam"));

        public static string Run(string mode, bool english)
        {
            if (!EditorApplication.isPlaying) return Say("Erst Play drücken.");
            if (Busy) return Say("Es läuft schon eine Aufnahme.");
            if (Screen.width != 1920 || Screen.height != 1080) PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Steam 1080p");
            var go = new GameObject("SteamCapture");
            DontDestroyOnLoad(go);
            var capture = go.AddComponent<SteamCapture>();
            capture.english = english;
            capture.StartCoroutine(capture.Work(mode));
            return "läuft: " + mode + (english ? " en" : " de");
        }

        static string Say(string text)
        {
            Debug.LogWarning(text);
            return text;
        }

        float language, brightness;
        bool changed;

        void Restore()
        {
            if (!changed) return;
            changed = false;
            Busy = false;
            Time.captureFramerate = 0;
            GameSettings.Language.Value = language;
            GameSettings.Brightness.Value = brightness;
        }

        void OnDestroy() => Restore();

        IEnumerator Work(string mode)
        {
            Busy = true;
            changed = true;
            language = GameSettings.Language.Value;
            brightness = GameSettings.Brightness.Value;
            // Auf kleinen Vorschaubildern säuft die Nacht sonst ab (normale Einstellung im Menü).
            GameSettings.Brightness.Value = Mathf.Max(brightness, 0.45f);
            GameSettings.Language.Value = english ? 1 : 0;
            SaveSystem.TestRun = true;
            BuildOverlay();
            yield return null;
            var work = mode == "art" ? Art() : mode == "shots" ? Screenshots() : Trailer();
            yield return Guard(work);
            Restore();
            Debug.Log("SteamCapture fertig: " + mode);
            GameSession.ContinueOnLoad = false;
            GameSession.Restart();
            Destroy(gameObject);
        }

        /// <summary>Ein Fehler mittendrin darf Sprache und Bildtakt nicht verstellt zurücklassen.</summary>
        static IEnumerator Guard(IEnumerator work)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(work);
            while (stack.Count > 0)
            {
                object step;
                try
                {
                    if (!stack.Peek().MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }
                    step = stack.Peek().Current;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    yield break;
                }
                if (step is IEnumerator inner) stack.Push(inner);
                else yield return step;
            }
        }

        // ---- Spiel steuern ----

        static object Field(object target, string name) => target.GetType().GetField(name, Hidden).GetValue(target);

        static void Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Hidden).Invoke(target, args);

        static FirstPersonController Player => FindFirstObjectByType<FirstPersonController>();
        static SeatController Seat => FindFirstObjectByType<SeatController>();

        IEnumerator Load(int state)
        {
            showYou = showLurker = false;
            fov = -1;
            GameSession.ContinueOnLoad = false;
            GameSession.Restart();
            yield return null;
            yield return new WaitForSecondsRealtime(2f);
            MenuController menu;
            while ((menu = FindFirstObjectByType<MenuController>()) == null || !GameState.InMenu
                   || (bool)Field(menu, "splashing")) yield return null;
            SaveSystem.TestRun = true;
            Call(menu, "Begin", TestStart.Build(state));
            while (GameState.InMenu) yield return null;
            yield return new WaitForSeconds(2f);
            // Weder Besuch noch Schreckmomente dazwischen.
            if (Stalker.Instance != null) Stalker.Instance.enabled = false;
            var scares = FindFirstObjectByType<JumpscareDirector>();
            if (scares != null) scares.enabled = false;
            yield return new WaitForSeconds(5f);
        }

        /// <summary>Näher an den Bildschirm: 1 = wie man sitzt, kleiner = näher.</summary>
        void Zoom(float from, float to, float k) => fov = seatFov * Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, k));

        /// <summary>Wartet auf den Unbekannten und schlägt seinen Chat auf.</summary>
        IEnumerator OpenChat()
        {
            var phone = PhoneController.Instance;
            var thread = ((IDictionary)Field(phone, "threads"))["unknown"];
            for (float waited = 0; Field(thread, "pending") == null && waited < 60; waited += Time.deltaTime) yield return null;
            phone.Open();
            phone.GetType().GetField("current", Hidden).SetValue(phone, thread);
            phone.GetType().GetField("app", Hidden).SetValue(phone, "messages");
            phone.GetType().GetField("dirty", Hidden).SetValue(phone, true);
            phone.GetType().GetField("scrollDown", Hidden).SetValue(phone, true);
            yield return new WaitForSeconds(1.5f);
        }

        static void Press(string button)
        {
            foreach (var b in DesktopOS.Instance.GetComponentsInChildren<Button>(true))
                if (b.name == button)
                {
                    b.onClick.Invoke();
                    return;
                }
            Debug.LogWarning("Knopf fehlt: " + button);
        }

        static void OpenApp(string field)
        {
            DesktopOS.Instance.CloseAllWindows();
            Call(Field(DesktopOS.Instance, field), "Open");
        }

        static void Visitor(int spot)
        {
            var stalker = Stalker.Instance;
            stalker.figure.gameObject.SetActive(true);
            stalker.figure.SetPositionAndRotation(stalker.spots[spot].position, stalker.spots[spot].rotation);
        }

        static void Feed(int feed)
        {
            var view = FindFirstObjectByType<CameraView>();
            if (view != null) Call(view, "Show", feed);
        }

        static void Walk(Vector3 from, Vector3 to, float yawFrom, float yawTo, float pitchFrom, float pitchTo, float k)
        {
            k = Mathf.SmoothStep(0, 1, k);
            Player.SetPose(Vector3.Lerp(from, to, k), Mathf.LerpAngle(yawFrom, yawTo, k), Mathf.Lerp(pitchFrom, pitchTo, k));
        }

        IEnumerator Stand()
        {
            Seat.Stand();
            yield return new WaitForSeconds(2.5f);
        }

        // ---- Die Einstellungen ----

        List<Shot> Shots()
        {
            var list = new List<Shot>();
            Vector3 roomA = new Vector3(1.35f, 0.02f, -1.6f), roomB = new Vector3(0.65f, 0.02f, -0.55f);

            var room = new Shot
            {
                seconds = 4.5f, state = 4, name = "06_zimmer", fadeIn = true,
                en = "Night shift. Home office.", de = "Nachtschicht im Homeoffice.",
                setup = Stand, frame = t => Walk(roomA, roomB, 328, 336, 6, 10, t / 4.5f)
            };
            list.Add(room.Sound("click", 3.9f, 0.5f));

            var files = new Shot
            {
                seconds = 4f, state = 4, name = "08_dateien",
                en = "You sort through other people's files.", de = "Du sichtest die Dateien fremder Leute.",
                setup = () => Do(() =>
                {
                    DesktopOS.Instance.CloseAllWindows();
                    seatFov = Camera.main.fieldOfView;
                }),
                frame = t =>
                {
                    if (Once("explorer", t, 0.5f)) OpenApp("explorer");
                    Zoom(1f, 0.92f, t / 4f);
                }
            };
            list.Add(files.Sound("click", 0.5f, 0.6f));

            var photo = new Shot
            {
                seconds = 4.5f, name = "07_foto",
                en = "Some of them are about you.", de = "Manche davon handeln von dir.",
                setup = () => Do(() =>
                {
                    DesktopOS.Instance.CloseAllWindows();
                    DesktopOS.Instance.OpenFile("strasse");
                }),
                frame = t => Zoom(0.95f, 0.82f, (t - 0.6f) / 3.9f)
            };
            list.Add(photo.Sound("click", 0f, 0.6f).Sound("sting", 2.2f, 0.5f));

            var phone = new Shot
            {
                seconds = 8f, state = 4, name = "05_handy",
                en = "Someone knows you're awake.", de = "Jemand weiß, dass du wach bist.",
                setup = OpenChat,
                frame = t =>
                {
                    if (Once("reply", t, 0.5f) && clean) PhoneController.Instance.Choose(0);
                }
            };
            list.Add(phone.Sound("vibrate", 0f, 0.8f).Sound("click", 0.5f, 0.6f).Sound("notify", 3.6f, 0.6f)
                .Sound("notify", 6f, 0.6f));

            var cameras = new Shot
            {
                seconds = 7.5f, snap = 4.2f, state = 4, name = "01_kameras",
                en = "Watch your cameras.", de = "Behalte die Kameras im Blick.",
                setup = () => Do(() =>
                {
                    seatFov = Camera.main.fieldOfView;
                    OpenApp("cameras");
                    Visitor(0);
                }),
                frame = t =>
                {
                    Zoom(0.94f, 0.8f, t / 7.5f);
                    if (Once("cam1", t, 0.05f)) { Visitor(0); Feed(0); }
                    if (Once("cam3", t, 2.6f)) { Visitor(2); Feed(2); }
                    if (Once("cam4", t, 5.2f)) { Visitor(3); Feed(3); }
                }
            };
            list.Add(cameras.Sound("click", 0f, 0.6f).Sound("click", 2.6f, 0.6f).Sound("steps_hall", 2.8f, 0.7f)
                .Sound("click", 5.2f, 0.6f).Sound("sting", 5.3f, 0.7f));

            Vector3 doorA = new Vector3(1.05f, 0.02f, -1.7f), doorB = new Vector3(1.4f, 0.02f, -3.2f);
            var walk = new Shot
            {
                seconds = 3f, state = 4, light = 1f,
                setup = Stand, frame = t => Walk(doorA, doorB, 172, 180, 4, 2, t / 3f)
            };
            list.Add(walk.Sound("creak", 0.3f, 0.7f).Sound("creak", 1.6f, 0.7f).Sound("knock", 2.2f, 0.9f));

            var peep = new Shot
            {
                seconds = 3.8f, name = "02_tuerspion",
                setup = () => Do(() => FindFirstObjectByType<Peephole>().Interact()),
                frame = t =>
                {
                    if (Once("face", t, 2.2f)) HUD.Instance.ShowPeepholeVisitor();
                }
            };
            list.Add(peep.Sound("riser", 0.2f, 0.45f).Sound("screech", 2.2f, 0.75f).Sound("hit", 2.2f, 0.8f));

            var live = new Shot
            {
                seconds = 6f, state = 7, name = "03_livestream",
                en = "Almost 2,000 people are watching you.", de = "Fast 2.000 Leute sehen dir zu.",
                setup = () => Do(() =>
                {
                    seatFov = Camera.main.fieldOfView;
                    OpenApp("net");
                    Press("Button live");
                }),
                frame = t =>
                {
                    Zoom(0.94f, 0.76f, t / 6f);
                    showLurker = t > 3.4f;
                }
            };
            list.Add(live.Sound("click", 0f, 0.6f).Sound("drop", 3.4f, 0.8f).Sound("breath", 3.8f, 0.7f));

            var auction = new Shot
            {
                seconds = 5f, name = "04_auktion",
                en = "Pick who's next. Or let him come for you.", de = "Such den Nächsten aus. Oder er holt dich.",
                setup = () => Do(() => Press("Button auktion")),
                frame = t => Zoom(0.92f, 0.86f, t / 5f)
            };
            list.Add(auction.Sound("click", 0f, 0.6f).Sound("sting", 0.2f, 0.5f));

            var drive = new Shot
            {
                seconds = 5f, state = 9, light = 0.95f,
                en = "Sooner or later, you have to go out.", de = "Irgendwann musst du raus.",
                setup = StartDrive,
                frame = t =>
                {
                    var sequence = DriveSequence.Instance;
                    sequence.GetType().GetField("speed", Hidden).SetValue(sequence, 13f);
                }
            };
            list.Add(drive.Sound("car_pass", 2.4f, 0.8f));
            return list;
        }

        IEnumerator StartDrive()
        {
            Seat.Stand();
            yield return new WaitForSeconds(1.5f);
            DriveSequence.Instance.Drive(false);
            yield return new WaitForSeconds(4.5f);
            var sequence = DriveSequence.Instance;
            sequence.GetType().GetField("distance", Hidden).SetValue(sequence, 260f);
        }

        static IEnumerator Do(Action action)
        {
            yield return new WaitForSeconds(0.2f);
            action();
            yield return new WaitForSeconds(1.2f);
        }

        readonly HashSet<string> done = new HashSet<string>();

        bool Once(string key, float t, float at) => t >= at && done.Add(key);

        // ---- Screenshots ----

        IEnumerator Screenshots()
        {
            var folder = Path.Combine(Root, "Screenshots", english ? "en" : "de");
            Directory.CreateDirectory(folder);
            clean = false;
            foreach (var shot in Shots())
            {
                if (shot.state >= 0) yield return Load(shot.state);
                done.Clear();
                if (shot.setup != null) yield return shot.setup();
                for (float t = 0; t < Mathf.Min(shot.seconds, shot.snap); t += Time.deltaTime)
                {
                    shot.frame?.Invoke(t);
                    yield return null;
                }
                if (shot.name == null) continue;
                // Gedanken am unteren Rand erst verklingen lassen.
                yield return new WaitForSeconds(shot.name == "02_tuerspion" ? 1f : 5f);
                yield return new WaitForEndOfFrame();
                var picture = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, shot.name + ".png"), picture.EncodeToPNG());
                Destroy(picture);
            }
        }

        // ---- Trailer ----

        const float TitleSeconds = 6f;

        IEnumerator Trailer()
        {
            var folder = Path.Combine(Root, "Trailer");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, english ? "Nightshift_Trailer_EN.mp4" : "Nightshift_Trailer_DE.mp4");
            var shots = Shots();
            var mix = Mix(shots);
            yield return null;

            var h264 = new H264EncoderAttributes { gopSize = Fps, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High };
            var video = new VideoTrackEncoderAttributes(h264)
            {
                frameRate = new MediaRational(Fps), width = 1920, height = 1080, targetBitRate = 16000000
            };
            var audio = new AudioTrackAttributes { sampleRate = new MediaRational(Rate), channelCount = 2 };
            int frames = 0, perFrame = Rate / Fps * 2;
            using (var encoder = new MediaEncoder(path, video, audio))
            {
                clean = true;
                foreach (var shot in shots)
                {
                    black.alpha = 1;
                    if (shot.state >= 0) yield return Load(shot.state);
                    done.Clear();
                    if (shot.setup != null) yield return shot.setup();
                    shot.frame?.Invoke(0);
                    yield return new WaitForSeconds(0.2f);

                    GameSettings.Brightness.Value = Mathf.Max(brightness, shot.light);
                    captionText = english ? shot.en : shot.de;
                    caption.text = captionText ?? "";
                    Time.captureFramerate = Fps;
                    int count = Mathf.RoundToInt(shot.seconds * Fps);
                    for (int i = 0; i < count; i++)
                    {
                        float t = i / (float)Fps;
                        shot.frame?.Invoke(t);
                        captionGroup.alpha = string.IsNullOrEmpty(captionText) ? 0
                            : Mathf.Clamp01((t - 0.35f) * 2.5f) * Mathf.Clamp01((shot.seconds - t) * 4f);
                        float dark = 0;
                        if (shot.fadeIn) dark = Mathf.Clamp01(1 - t / 1.2f);
                        if (shot.fadeOut) dark = Mathf.Max(dark, Mathf.Clamp01(1 - (shot.seconds - t) / 0.6f));
                        black.alpha = dark;
                        yield return new WaitForEndOfFrame();
                        Write(encoder, mix, frames++, perFrame);
                        yield return null;
                    }
                    Time.captureFramerate = 0;
                    captionGroup.alpha = 0;
                }

                // Titelkarte
                black.alpha = 1;
                var card = TitleCard();
                yield return new WaitForSeconds(0.3f);
                Time.captureFramerate = Fps;
                for (int i = 0; i < TitleSeconds * Fps; i++)
                {
                    float t = i / (float)Fps;
                    black.alpha = 1; // die Karte liegt darüber, die Fahrt bleibt dahinter verborgen
                    card.alpha = Mathf.Clamp01(t * 3f) * Mathf.Clamp01((TitleSeconds - t) * 2f);
                    yield return new WaitForEndOfFrame();
                    Write(encoder, mix, frames++, perFrame);
                    yield return null;
                }
                Time.captureFramerate = 0;
            }
            Debug.Log($"Trailer: {path}  ({frames / (float)Fps:0.0} s)");
        }

        static void Write(MediaEncoder encoder, float[] mix, int frame, int perFrame)
        {
            var picture = ScreenCapture.CaptureScreenshotAsTexture();
            if (picture.format != TextureFormat.RGBA32)
            {
                var copy = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false);
                copy.SetPixels32(picture.GetPixels32());
                copy.Apply();
                Destroy(picture);
                picture = copy;
            }
            encoder.AddFrame(picture);
            Destroy(picture);

            using (var samples = new NativeArray<float>(perFrame, Allocator.Temp))
            {
                var slice = samples;
                int start = frame * perFrame;
                for (int i = 0; i < perFrame && start + i < mix.Length; i++) slice[i] = mix[start + i];
                encoder.AddSamples(slice);
            }
        }

        // ---- Ton: offline aus den Klängen des Spiels gemischt ----

        float[] Mix(List<Shot> shots)
        {
            float total = TitleSeconds;
            foreach (var shot in shots) total += shot.seconds;
            var mix = new float[(int)(total * Rate) * 2 + Rate];

            float at = 0;
            var starts = new List<float>();
            foreach (var shot in shots)
            {
                starts.Add(at);
                foreach (var sound in shot.sounds) Add(mix, sound.id, at + sound.at, sound.volume);
                at += shot.seconds;
            }
            float title = at;
            // Betten: Regen durchgehend, darunter Musik, die sich steigert.
            Bed(mix, "rain", 0, title, 0.3f, 1.5f, 0.3f);
            Bed(mix, "fan", 0, starts[5], 0.18f, 1f, 0.3f);
            Bed(mix, "music_dread", starts[1], starts[5], 0.4f, 4f, 0.4f);
            Bed(mix, "music_tension", starts[4], starts[6] + 2.1f, 0.4f, 2f, 0.05f);
            Bed(mix, "music_panic", starts[7] + 3.4f, title, 0.45f, 1f, 0.05f);
            Bed(mix, "engine", starts[9], title, 0.45f, 0.5f, 0.05f);
            Add(mix, "hit", title, 0.9f);
            Bed(mix, "drone", title, total, 0.4f, 0.5f, 2f);
            Add(mix, "knock", title + 3.6f, 0.8f);

            float peak = 0.001f;
            foreach (var v in mix) peak = Mathf.Max(peak, Mathf.Abs(v));
            float gain = 0.93f / peak;
            for (int i = 0; i < mix.Length; i++) mix[i] *= gain;
            return mix;
        }

        static float[] Samples(string id)
        {
            var clip = ProceduralAudio.Create(id);
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            if (clip.channels == 1) return data;
            var mono = new float[clip.samples];
            for (int i = 0; i < mono.Length; i++) mono[i] = data[i * clip.channels];
            return mono;
        }

        static void Add(float[] mix, string id, float at, float volume)
        {
            var data = Samples(id);
            int start = (int)(at * Rate);
            for (int i = 0; i < data.Length && (start + i) * 2 + 1 < mix.Length; i++)
            {
                mix[(start + i) * 2] += data[i] * volume;
                mix[(start + i) * 2 + 1] += data[i] * volume;
            }
        }

        static void Bed(float[] mix, string id, float from, float to, float volume, float fadeIn, float fadeOut)
        {
            var data = Samples(id);
            int start = (int)(from * Rate), end = (int)(to * Rate);
            for (int i = start; i < end && i * 2 + 1 < mix.Length; i++)
            {
                float level = volume * Mathf.Clamp01((i - start) / (fadeIn * Rate)) * Mathf.Clamp01((end - i) / (fadeOut * Rate));
                float v = data[(i - start) % data.Length] * level;
                mix[i * 2] += v;
                mix[i * 2 + 1] += v;
            }
        }

        // ---- Schrift im Trailer ----

        static TMP_FontAsset Font(string name) =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"Assets/_Project/Art/Fonts/{name}.asset");

        static TextMeshProUGUI Label(Transform parent, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject("Schrift", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        void BuildOverlay()
        {
            var canvas = UIFactory.OverlayCanvas("Trailer Canvas", 300, transform);

            var blackRect = UIFactory.Rect("Schwarz", canvas.transform);
            Fill(blackRect);
            var image = blackRect.gameObject.AddComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            black = blackRect.gameObject.AddComponent<CanvasGroup>();
            black.alpha = 0;

            var bar = UIFactory.Rect("Zeile", canvas.transform);
            bar.anchorMin = new Vector2(0, 0);
            bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(0.5f, 0);
            bar.anchoredPosition = new Vector2(0, 16);
            bar.sizeDelta = new Vector2(0, 108);
            var shade = bar.gameObject.AddComponent<Image>();
            shade.color = new Color(0, 0, 0, 0.9f);
            shade.raycastTarget = false;
            captionGroup = bar.gameObject.AddComponent<CanvasGroup>();
            captionGroup.alpha = 0;
            caption = Label(bar, Font("SpecialElite-Regular"), 58, new Color(0.93f, 0.91f, 0.86f));
            Fill(caption.rectTransform);
        }

        CanvasGroup TitleCard()
        {
            var canvas = UIFactory.OverlayCanvas("Titel Canvas", 310, transform);
            var rect = UIFactory.Rect("Titel", canvas.transform);
            Fill(rect);
            var back = rect.gameObject.AddComponent<Image>();
            back.color = Color.black;
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;

            var art = Path.Combine(Root, "Grafiken", "trailer_vorschaubild_1920x1080.png"); // schon retuschiert
            if (File.Exists(art))
            {
                var texture = new Texture2D(2, 2);
                texture.LoadImage(File.ReadAllBytes(art));
                var picture = UIFactory.Rect("Bild", rect);
                Fill(picture);
                var raw = picture.gameObject.AddComponent<RawImage>();
                raw.texture = texture;
                raw.color = new Color(0.8f, 0.8f, 0.8f);
            }

            void Line(string text, string font, float size, float y, Color color)
            {
                var label = Label(rect, Font(font), size, color);
                label.text = text;
                label.rectTransform.anchoredPosition = new Vector2(0, y);
                label.rectTransform.sizeDelta = new Vector2(1900, size * 1.4f);
            }

            var pale = new Color(0.94f, 0.92f, 0.87f);
            Line("NIGHTSHIFT", "PermanentMarker-Regular", 210, -80, pale);
            Line("ARCHIVE 4", "SpecialElite-Regular", 92, -250, new Color(0.86f, 0.2f, 0.16f));
            Line(english ? "WISHLIST NOW ON STEAM" : "JETZT AUF DIE WUNSCHLISTE", "SpecialElite-Regular", 46, -420, pale);
            return group;
        }

        // ---- Bildvorlagen für Kapseln und Banner ----

        IEnumerator Art()
        {
            var folder = Path.Combine(Root, "Grafiken", "Vorlagen");
            Directory.CreateDirectory(folder);
            yield return Load(4);
            yield return Stand();
            showYou = showLurker = true;

            // Vom Schreibtisch aus zurück: vorne du im Licht des Bildschirms, hinter dir er.
            var eye = new Vector3(0.42f, 1.42f, 2.05f);
            yield return Render(folder, "quer", 3840, 2160, eye, new Vector3(-0.45f, 1.28f, 0.6f), 46);
            yield return Render(folder, "breit", 3840, 1240, eye, new Vector3(-0.47f, 1.38f, 0.6f), 37);
            yield return Render(folder, "hoch", 1600, 2400, new Vector3(0.2f, 1.45f, 2.1f), new Vector3(-0.45f, 1.3f, 0.65f), 52);
        }

        IEnumerator Render(string folder, string name, int width, int height, Vector3 eye, Vector3 target, float view)
        {
            var go = new GameObject("Kunstkamera");
            var camera = go.AddComponent<Camera>();
            camera.CopyFrom(Player.playerCamera);
            camera.cullingMask = ~(1 << 29);
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = view;
            go.transform.position = eye;
            go.transform.rotation = Quaternion.LookRotation(target - eye);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // Zwei leise Lichter, damit beide Gesichter auch klein noch zu lesen sind.
            var face = Lamp("Gesicht", new Vector3(-0.2f, 1.15f, 1.75f), new Color(0.55f, 0.7f, 1f), 0.9f, 1.8f);
            var rim = Lamp("Kante", new Vector3(-1.4f, 1.35f, -0.15f), new Color(1f, 0.25f, 0.18f), 1.8f, 2.6f);

            var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = texture;
            yield return new WaitForSeconds(0.6f);
            yield return new WaitForEndOfFrame();

            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());

            camera.targetTexture = null;
            Destroy(picture);
            texture.Release();
            Destroy(texture);
            Destroy(face);
            Destroy(rim);
            Destroy(go);
        }

        static GameObject Lamp(string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            return go;
        }

        // Läuft nach allen anderen: blendet für den Trailer die Anzeigen aus und hält Zoom und Figuren.
        void LateUpdate()
        {
            if (!Busy) return;
            var room = StreamRoom.Instance;
            if (room != null)
            {
                if (showYou) room.you.SetActive(true);
                if (showLurker) room.lurker.SetActive(true);
            }
            if (clean && fov > 0 && Camera.main != null) Camera.main.fieldOfView = fov;
            if (!clean) return;

            var hud = HUD.Instance;
            if (hud != null) ((CanvasGroup)Field(hud, "content")).alpha = 0;
            var phone = PhoneController.Instance;
            if (phone != null && Field(phone, "badge") is TextMeshProUGUI badge && badge != null)
            {
                var card = badge.transform.parent.gameObject;
                var group = card.GetComponent<CanvasGroup>();
                if (group == null) group = card.AddComponent<CanvasGroup>();
                group.alpha = 0;
            }
            var inventory = GameObject.Find("Inventar Canvas");
            if (inventory != null) inventory.GetComponent<Canvas>().enabled = false;
        }
    }
}
#endif
