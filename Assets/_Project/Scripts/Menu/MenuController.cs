using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Hauptmenü, Pause, Einstellungen und Lizenzen.</summary>
    public class MenuController : MonoBehaviour
    {
        public FirstPersonController player;
        [Tooltip("Kameraposition hinter dem Hauptmenü.")]
        public Transform menuView;
        [Tooltip("Der Tisch mit den Kassetten.")]
        public MenuStage stage;
        [Tooltip("Schreibmaschinenschrift für die kleinen Texte.")]
        public TMP_FontAsset typewriter;
        [Tooltip("Filzstift für die Kassettenetiketten.")]
        public TMP_FontAsset marker;

        static readonly Color Accent = new Color(0.93f, 0.66f, 0.36f);
        static readonly Color Ink = MenuStyle.Ink;
        static readonly Color Muted = new Color(0.62f, 0.66f, 0.72f);
        static readonly Color ButtonColor = new Color(0.12f, 0.14f, 0.18f, 0.88f);
        static readonly Color PanelColor = new Color(0.055f, 0.066f, 0.09f, 0.97f);

        static readonly string[] Tabs = { "Ton", "Spiel", "Tasten", "Anzeige", "Grafik", "Bild", "HDR" };

        Transform canvas;
        CanvasGroup mainMenu, pauseMenu, settings, confirm, licenses, cover;
        ScrollRect licenseScroll;
        RectTransform rows;
        readonly TapeButton[] tabButtons = new TapeButton[7];
        TapeButton resumeTape;
        TextMeshProUGUI pauseNote;
        Image settingsDim;
        int tab;
        int listening = -1; // welche Taste gerade neu belegt wird
        bool starting, loading, splashing;
        static bool splashShown; // nur beim Programmstart, nicht bei jeder Rückkehr ins Menü

        // Im Editor bleiben statische Werte sonst vom letzten Testlauf stehen.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetSplash() => splashShown = false;


        void Start()
        {
            var c = UIFactory.OverlayCanvas("Menu Canvas", 100, transform);
            canvas = c.transform;
            MenuStyle.Marker = marker;
            MenuStyle.Typewriter = typewriter;
            BuildMainMenu();
            BuildPauseMenu();
            BuildSettings();
            BuildConfirm();
            BuildLicenses();

            var black = UIFactory.Panel("Cover", canvas, Color.black, false);
            black.rectTransform.Stretch();
            cover = black.gameObject.AddComponent<CanvasGroup>();
            cover.alpha = 0;
            cover.blocksRaycasts = false;

            if (!splashShown) StartCoroutine(Splash());
            splashShown = true;

            InputRouter.RegisterBack(100, Back);
            InputRouter.Unhandled += Pause;

            GameState.InMenu = true;
            CursorControl.Set("menu", true);
            Show(mainMenu, true);
            AudioManager.Instance.SetLoop("music_tension", 0.35f, 4f);
            if (stage != null)
            {
                stage.gameObject.SetActive(true);
                stage.Chosen += Choose;
                var save = SaveSystem.Load();
                stage.Arrange(save == null ? null
                    : $"Akt {Mathf.Max(1, save.story.act)}  ·  {(int)save.story.minutes / 60 % 24:00}:{(int)save.story.minutes % 60:00} Uhr");
            }

            if (GameSession.ContinueOnLoad)
            {
                GameSession.ContinueOnLoad = false;
                cover.alpha = 1;
                StartCoroutine(ContinueNextFrame());
            }
        }

        IEnumerator ContinueNextFrame()
        {
            yield return null; // erst müssen alle Systeme gestartet sein
            yield return null;
            Continue();
            if (!starting) cover.alpha = 0; // kein Spielstand: im Menü bleiben
        }

        void OnDestroy()
        {
            InputRouter.Unhandled -= Pause;
            AudioListener.volume = 1;
        }

        // Wer wegklickt, soll nichts verpassen und niemanden stören. Im Editor wäre das nur lästig.
        void OnApplicationFocus(bool focus)
        {
            if (Application.isEditor) return;
            bool quiet = GameSettings.BackgroundPause.On;
            AudioListener.volume = focus || !quiet ? 1 : 0;
            if (!focus && quiet && pauseMenu != null && !GameState.InMenu && !GameState.Paused) Pause();
        }

        void Update()
        {
            if (listening < 0) return;
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys == null) return;
            foreach (var key in keys.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame || !KeyBinds.Allowed(key.keyCode)) continue;
                KeyBinds.Set((KeyBinds.Bind)listening, key.keyCode);
                listening = -1;
                ShowTab(tab);
                break;
            }
        }

        /// <summary>Eine Kassette wurde gewählt: 0 Fortsetzen, 1 Neue Schicht, 2 Einstellungen, 3 Beenden.</summary>
        void Choose(int index)
        {
            if (starting || loading) return;
            switch (index)
            {
                case 0: Load(0, Continue); break;
                case 1:
                    if (SaveSystem.HasSave) ShowConfirm(true);
                    else Load(1, NewShift);
                    break;
                case 2: OpenSettings(); break;
                default: Load(3, GameSession.Quit); break;
            }
        }

        /// <summary>Erst läuft die Kassette an, dann geschieht es.</summary>
        void Load(int index, Action then)
        {
            if (stage == null)
            {
                then();
                return;
            }
            loading = true;
            stage.Insert(index, () =>
            {
                loading = false;
                then();
            });
        }

        void LateUpdate()
        {
            if (stage != null)
                stage.Interactive = GameState.InMenu && !starting && !loading && !splashing && mainMenu.alpha > 0
                    && settings.alpha == 0 && confirm.alpha == 0 && licenses.alpha == 0;
            if (!GameState.InMenu) return;
            var at = stage != null ? stage.view : menuView;
            if (at == null) return;

            // Die Kamera atmet und folgt der Maus ein wenig, als beuge man sich über den Tisch.
            float t = Time.unscaledTime;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var look = mouse == null ? Vector2.zero
                : new Vector2(Mathf.Clamp01(mouse.position.ReadValue().x / Screen.width) - 0.5f,
                    Mathf.Clamp01(mouse.position.ReadValue().y / Screen.height) - 0.5f);
            var sway = new Vector3(Mathf.Sin(t * 0.21f) * 0.006f + look.x * 0.03f, Mathf.Sin(t * 0.33f) * 0.004f + look.y * 0.02f, 0);
            var cam = player.playerCamera;
            cam.transform.SetPositionAndRotation(at.position + at.TransformVector(sway),
                at.rotation * Quaternion.Euler(-look.y * 1.6f + Mathf.Sin(t * 0.13f) * 0.25f, look.x * 2.2f + Mathf.Sin(t * 0.09f) * 0.4f,
                    Mathf.Sin(t * 0.07f) * 0.3f));
            cam.fieldOfView = 50;
        }

        // ---- Ablauf ----

        /// <summary>Gibt es schon einen Spielstand, erst nachfragen.</summary>
        void NewShift()
        {
            if (starting) return;
            SaveSystem.TestRun = false;
            if (SaveSystem.HasSave) ShowConfirm(true);
            else Begin(null);
        }

        void Continue()
        {
            SaveSystem.TestRun = false;
            var save = SaveSystem.Load();
            if (!starting && save != null) Begin(save);
        }

        void Begin(SaveData save)
        {
            if (save == null) SaveSystem.Delete();
            StartCoroutine(StartRoutine(save));
        }

        IEnumerator StartRoutine(SaveData save)
        {
            starting = true;
            yield return Fade(cover, 1, 0.9f);
            Show(mainMenu, false);
            if (stage != null) stage.gameObject.SetActive(false);
            AudioManager.Instance.StopMusic(1.5f);
            SaveSystem.Pending = save; // der StoryDirector stellt ihn her, während das Bild noch schwarz ist

            var cam = player.playerCamera;
            cam.transform.localPosition = player.CameraRestLocalPosition;
            cam.transform.localRotation = player.CameraLookLocalRotation;
            cam.fieldOfView = GameSettings.FieldOfView.Value;
            GameState.InMenu = false;
            CursorControl.Set("menu", false);

            yield return new WaitForSecondsRealtime(0.4f);
            yield return Fade(cover, 0, 1.6f);
            starting = false;
        }

        void Pause()
        {
            if (GameState.Blocked || GameState.Ended || starting) return;
            GameState.Paused = true;
            Time.timeScale = 0;
            CursorControl.Set("menu", true);
            var story = StoryDirector.Instance;
            resumeTape.text.text = $"WEITER\n<size=55%>Akt {Mathf.Max(1, story.Act)}  ·  {story.TimeString} Uhr</size>";
            pauseNote.text = $"Bei dir ist es {DateTime.Now:HH:mm}. Das Band wartet.";
            Show(pauseMenu, true);
        }

        void Resume()
        {
            GameState.Paused = false;
            Time.timeScale = 1;
            CursorControl.Set("menu", false);
            Show(pauseMenu, false);
            GameSettings.Save();
        }

        bool Back()
        {
            if (HdrCalibration.Active)
            {
                calibration.Close();
                return true;
            }
            if (listening >= 0)
            {
                listening = -1;
                ShowTab(tab);
                return true;
            }
            if (confirm.alpha > 0)
            {
                ShowConfirm(false);
                return true;
            }
            if (licenses.alpha > 0)
            {
                ShowLicenses(false);
                return true;
            }
            if (settings.alpha > 0)
            {
                CloseSettings();
                return true;
            }
            if (GameState.Paused)
            {
                Resume();
                return true;
            }
            return GameState.InMenu; // im Hauptmenü verpufft ESC
        }

        void OpenSettings()
        {
            Show(settings, true);
            ShowTab(tab);
            // Aus der Pause heraus liegt oft der helle Monitor dahinter.
            var dim = settingsDim.color;
            dim.a = GameState.Paused ? 0.95f : 0.5f;
            settingsDim.color = dim;
            // Das Menü dahinter würde durch die Box schimmern.
            mainMenu.alpha = pauseMenu.alpha = 0;
        }

        void CloseSettings()
        {
            listening = -1;
            GameSettings.Save();
            Show(settings, false);
            mainMenu.alpha = mainMenu.gameObject.activeSelf ? 1 : 0;
            pauseMenu.alpha = pauseMenu.gameObject.activeSelf ? 1 : 0;
        }

        /// <summary>Wie die Rückfrage an der Stelle des Hauptmenüs.</summary>
        void ShowLicenses(bool visible)
        {
            Show(licenses, visible);
            mainMenu.alpha = visible ? 0 : 1;
            if (visible) licenseScroll.verticalNormalizedPosition = 1;
        }

        /// <summary>Die Rückfrage steht an der Stelle des Hauptmenüs, nicht darüber.</summary>
        void ShowConfirm(bool visible)
        {
            Show(confirm, visible);
            mainMenu.alpha = visible || !mainMenu.gameObject.activeSelf ? 0 : 1;
        }

        static void Show(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1 : 0;
            group.blocksRaycasts = visible;
            group.interactable = visible;
            group.gameObject.SetActive(visible);
        }

        static IEnumerator Fade(CanvasGroup group, float target, float seconds)
        {
            group.gameObject.SetActive(true);
            float start = group.alpha;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            group.alpha = target;
        }

        // ---- Ladebildschirm ----

        /// <summary>Beim Programmstart, nach "Made with Unity": Bild und Titel, unten läuft das Band an.
        /// Die Szene ist da schon geladen, der Balken ist reine Stimmung. Jede Taste überspringt.</summary>
        IEnumerator Splash()
        {
            splashing = true;
            var back = Layer("Ladebildschirm");
            Show(back, true);
            UIFactory.Panel("Schwarz", back.transform, Color.black).rectTransform.Stretch();
            var content = UIFactory.Rect("Inhalt", back.transform).Stretch().gameObject.AddComponent<CanvasGroup>();
            var root = content.transform;

            // Die Texte hier sind absichtlich immer englisch, auch bei deutscher Spielsprache.
            var art = Resources.Load<Texture2D>("Brand/Ladebild");
            if (art != null)
            {
                var picture = UIFactory.Rect("Bild", root).Stretch().gameObject.AddComponent<RawImage>();
                picture.texture = art;
                picture.raycastTarget = false;
                var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = 16f / 9f;
            }
            Heading(root, 0, 900, "NIGHTSHIFT", 104, "ARCHIVE 4");

            var label = MenuStyle.Typed(root, "LOADING", 24, MenuStyle.Ink, TextAlignmentOptions.BottomLeft);
            label.rectTransform.Place(0, 0, 98, 112, 500, 32);
            label.characterSpacing = 20;
            var track = UIFactory.Panel("Balken", root, new Color(1, 1, 1, 0.14f), false);
            track.rectTransform.Place(0, 0, 98, 92, 520, 6);
            var fill = UIFactory.Panel("Stand", track.transform, MenuStyle.Red, false).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0, 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            Footer(root, "Best played with headphones, in the dark.");

            // Solange Unitys eigenes Startbild läuft, bleibt alles schwarz.
            content.alpha = 0;
            while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;

            const float In = 0.6f, Load = 3f;
            // Gedeckelt: das erste Bild nach dem Laden dauert lange und würde das Einblenden verschlucken.
            for (float t = 0; t < Load; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                content.alpha = Mathf.SmoothStep(0, 1, t / In);
                float part = t / Load;
                // Ruckt wie ein Band, das erst anlaufen muss.
                fill.anchorMax = new Vector2(Mathf.Clamp01(part + 0.06f * Mathf.Sin(part * Mathf.PI * 4)), 1);
                label.text = "LOADING" + new string('.', (int)(t * 3) % 4);
                if (t > 0.4f && Skipped()) break;
                yield return null;
            }
            fill.anchorMax = Vector2.one;
            yield return Fade(content, 0, 0.5f);
            yield return Fade(back, 0, 0.3f);
            Destroy(back.gameObject);
            splashing = false;
        }

        static bool Skipped()
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            return keys != null && keys.anyKey.wasPressedThisFrame || mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        // ---- Aufbau ----

        CanvasGroup Layer(string name)
        {
            var rt = UIFactory.Rect(name, canvas).Stretch();
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            Show(group, false);
            return group;
        }

        /// <summary>Nur Titel und Kleingedrucktes: die Menüpunkte liegen als Kassetten auf dem Tisch.</summary>
        void BuildMainMenu()
        {
            mainMenu = Layer("Hauptmenue");
            var root = mainMenu.transform;

            Heading(root, 0, 820, "NIGHTSHIFT", 104, "ARCHIVE 4");

            var footer = MenuStyle.Typed(root, Greeting(), 22, new Color(0.75f, 0.76f, 0.8f), TextAlignmentOptions.BottomLeft);
            footer.rectTransform.Place(0, 0, 98, 92, 900, 30);
            Footer(root, "Kassette anklicken  ·  Pfeiltasten und Enter  ·  am besten mit Kopfhörern");

            // Gleich auf der ersten Seite, damit niemand erst deutsche Menüs lesen muss.
            TextMeshProUGUI language = null;
            string Spoken() => Loc.English ? "Language: English" : "Sprache: Deutsch";
            language = Link(root, Spoken(), 1, 0, -60, 30, 260, () =>
            {
                GameSettings.Language.Value = Loc.English ? 0 : 1;
                GameSettings.Save();
                language.text = "<u>" + Spoken() + "</u>";
            });
            GameSettings.Changed += () => language.text = "<u>" + Spoken() + "</u>";
            Link(root, "Lizenzen", 1, 0, -340, 30, 180, () => ShowLicenses(true));
            BuildTestPanel(root);
        }

        /// <summary>Kopf jeder Menüseite: Schatten von links, Titel mit Bildstörungen, rote Zeile.</summary>
        static Image Heading(Transform root, float dim, float shadeWidth, string title, float size, string subtitle)
        {
            Image all = null;
            if (dim > 0)
            {
                // Fängt Klicks ab, damit nichts dahinter reagiert.
                all = UIFactory.Panel("Dunkel", root, new Color(0.004f, 0.006f, 0.012f, dim));
                all.rectTransform.Stretch();
            }
            var shade = UIFactory.Panel("Shade", root, new Color(0, 0, 0, dim > 0 ? 0.92f : 0.8f), false);
            shade.sprite = UISprites.FadeRight;
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(0, 1);
            shade.rectTransform.pivot = new Vector2(0, 0.5f);
            shade.rectTransform.sizeDelta = new Vector2(shadeWidth, 0);

            GlitchTitle.Create(root, title, size, 96, -64);
            var line = MenuStyle.Typed(root, subtitle, 30, MenuStyle.Red, TextAlignmentOptions.TopLeft);
            line.rectTransform.Place(0, 1, 102, -76 - size * 1.12f, 900, 44);
            line.characterSpacing = 40;
            return all;
        }

        static void Footer(Transform root, string text)
        {
            var hint = MenuStyle.Typed(root, text, 18, MenuStyle.Muted, TextAlignmentOptions.BottomLeft);
            hint.rectTransform.Place(0, 0, 98, 36, 1000, 26);
        }

        /// <summary>Unauffälliger Knopf aus Schreibmaschinenschrift.</summary>
        static TextMeshProUGUI Link(Transform parent, string label, float ax, float ay, float x, float y, float width, Action onClick)
        {
            var area = UIFactory.Panel("Link " + label, parent, new Color(1, 1, 1, 0.001f));
            area.rectTransform.Place(ax, ay, x, y, width, 40);
            var text = MenuStyle.Typed(area.transform, "<u>" + label + "</u>", 20, MenuStyle.Muted);
            text.rectTransform.Stretch();
            var button = MenuStyle.Plain(area.gameObject, onClick);
            button.transition = Selectable.Transition.ColorTint;
            button.targetGraphic = text;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.5f, 1.5f, 1.4f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            return text;
        }

        /// <summary>Das Menü weiß, wie spät es bei dir ist.</summary>
        static string Greeting()
        {
            var now = DateTime.Now;
            string time = now.ToString("HH:mm");
            if (now.Hour < 5) return $"Es ist {time}. Genau die richtige Zeit.";
            if (now.Hour < 12) return $"Es ist {time}. Du hast nicht geschlafen, oder?";
            if (now.Hour < 18) return $"Es ist {time}. Noch ist es hell.";
            return $"Es ist {time}. Deine Schicht fängt gleich an.";
        }

        /// <summary>An beliebiger Stelle der Geschichte einsteigen.</summary>
        void BuildTestPanel(Transform root)
        {
            var box = UIFactory.Panel("Testmenue", root, PanelColor).Rounded(14);
            int rows = (TestStart.Names.Length + 1) / 2;
            float height = 140 + rows * 54;
            box.rectTransform.Place(1, 0.5f, -60, -30, 1000, height);
            var fold = box.gameObject.AddComponent<CanvasGroup>();
            void Open(bool open)
            {
                fold.alpha = open ? 1 : 0;
                fold.blocksRaycasts = fold.interactable = open;
            }
            Open(false);
            var toggle = UIFactory.Button(root, "TEST", ButtonColor, Muted, 18, () => Open(fold.alpha < 0.5f));
            ((RectTransform)toggle.transform).Place(1, 1, -24, -20, 90, 36);

            var title = UIFactory.Text(box.transform, "<b>TEST: Start wählen</b>", 27, Accent, TextAlignmentOptions.Center);
            title.rectTransform.Place(0.5f, 1, 0, -16, 480, 40);
            var note = UIFactory.Text(box.transform, "Zum Ausprobieren. Dein Spielstand bleibt unverändert.", 17, Muted,
                TextAlignmentOptions.Center);
            note.rectTransform.Place(0.5f, 1, 0, -56, 480, 30);

            for (int i = 0; i < TestStart.Names.Length; i++)
            {
                int index = i;
                var button = UIFactory.Button(box.transform, TestStart.Names[i], ButtonColor, Ink, 21, () =>
                {
                    if (starting) return;
                    SaveSystem.TestRun = true;
                    Begin(TestStart.Build(index));
                });
                ((RectTransform)button.transform).Place(0.5f, 1, i < rows ? -244 : 244, -100 - i % rows * 54, 470, 46);
            }
        }

        void BuildPauseMenu()
        {
            pauseMenu = Layer("Pause");
            var root = pauseMenu.transform;
            Heading(root, 0.95f, 1100, "PAUSE", 104, "DAS BAND STEHT");

            var list = pauseMenu.gameObject.AddComponent<TapeList>();
            resumeTape = MenuStyle.Tape(root, "WEITER", 0, 96, -290, 440, 104, Resume, list);
            MenuStyle.Tape(root, "EINSTELLUNGEN", 2, 96, -408, 440, 104, OpenSettings, list);
            MenuStyle.Tape(root, "HAUPTMENÜ\n<size=55%>wird gespeichert</size>", 3, 96, -526, 440, 104, () =>
            {
                GameSettings.Save();
                SaveGame.Instance.Save();
                GameSession.Restart();
            }, list);
            MenuStyle.Tape(root, "BEENDEN\n<size=55%>wird gespeichert</size>", 1, 96, -644, 440, 104, () =>
            {
                GameSettings.Save();
                SaveGame.Instance.Save();
                GameSession.Quit();
            }, list);

            pauseNote = MenuStyle.Typed(root, "", 22, new Color(0.75f, 0.76f, 0.8f), TextAlignmentOptions.BottomLeft);
            pauseNote.rectTransform.Place(0, 0, 98, 110, 900, 30);
            var saved = MenuStyle.Typed(root, "Gespeichert wird auch von selbst an Checkpoints.", 18, MenuStyle.Muted,
                TextAlignmentOptions.BottomLeft);
            saved.rectTransform.Place(0, 0, 98, 76, 900, 26);
            Footer(root, "Pfeiltasten und Enter  ·  ESC weiter");
            Link(root, "Test: anderen Start wählen", 1, 1, -30, -20, 330, () =>
            {
                GameSettings.Save();
                SaveGame.Instance.Save();
                GameSession.Restart();
            });
        }

        /// <summary>Rückfrage, bevor "Neue Schicht" den Spielstand überschreibt.</summary>
        void BuildConfirm()
        {
            confirm = Layer("Nachfrage");
            var root = confirm.transform;
            Heading(root, 0.5f, 1100, "NEUE SCHICHT?", 84, "DER ALTE STAND GEHT VERLOREN");

            var list = confirm.gameObject.AddComponent<TapeList>();
            MenuStyle.Tape(root, "DOCH NICHT", 0, 96, -300, 440, 104, () => ShowConfirm(false), list);
            MenuStyle.Tape(root, "NEU BEGINNEN\n<size=55%>alles von vorn</size>", 1, 96, -418, 440, 104, () =>
            {
                ShowConfirm(false);
                if (!starting && !loading) Load(1, () => Begin(null));
            }, list);
            Footer(root, "Pfeiltasten und Enter  ·  ESC zurück");
        }

        /// <summary>Wessen Arbeit im Spiel steckt. Der Text liegt in Resources/Licenses.txt und wird
        /// beim Bauen auch neben das fertige Spiel gelegt.</summary>
        void BuildLicenses()
        {
            licenses = Layer("Lizenzen");
            var root = licenses.transform;
            Heading(root, 0.97f, 1920, "LIZENZEN", 80, "FREMDE TEILE IM SPIEL");

            var area = UIFactory.Rect("Text", root).Place(0, 1, 96, -250, 1240, 640);
            var content = UIFactory.ScrollList(area, out var scroll, 10, 8);
            scroll.Stretch();
            licenseScroll = scroll.GetComponent<ScrollRect>();
            licenseScroll.scrollSensitivity = 60;

            var file = Resources.Load<TextAsset>("Licenses");
            var block = new System.Text.StringBuilder();
            // Ein einzelnes Textfeld fasst nur rund 16.000 Zeichen, deshalb in Stücken.
            void Flush()
            {
                var text = block.ToString().Trim('\n');
                block.Length = 0;
                if (text.Length > 0) Plain(UIFactory.Text(content, text, 18, MenuStyle.Note));
            }
            foreach (var line in (file != null ? file.text : "").Replace("\r", "").Split('\n'))
            {
                if (line.StartsWith("## "))
                {
                    Flush();
                    Plain(UIFactory.Text(content, "\n" + line.Substring(3), 27, MenuStyle.PaperLit));
                    continue;
                }
                block.Append(line).Append('\n');
                if (block.Length > 2500) Flush();
            }
            Flush();

            var list = licenses.gameObject.AddComponent<TapeList>();
            MenuStyle.Tape(root, "ZURÜCK", 1, 96, 0, 268, 82, () => ShowLicenses(false), list)
                .GetComponent<RectTransform>().Place(0, 0, 96, 74, 268, 82);
            Footer(root, "Mausrad zum Blättern  ·  ESC zurück");

            // Lizenztexte bleiben wörtlich: weder übersetzen noch spitze Klammern als Formatierung lesen.
            static void Plain(TextMeshProUGUI text)
            {
                text.textPreprocessor = null;
                text.richText = false;
            }
        }

        void BuildSettings()
        {
            settings = Layer("Einstellungen");
            var root = settings.transform;
            settingsDim = Heading(root, 0.5f, 1350, "EINSTELLUNGEN", 80, "ARCHIVE 4");

            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                tabButtons[i] = MenuStyle.Tape(root, Tabs[i].ToUpper(), i, 96 + i * 188, -236, 178, 82, () =>
                {
                    listening = -1;
                    ShowTab(index);
                });
                tabButtons[i].push = new Vector2(0, 10);
            }

            rows = UIFactory.Rect("Rows", root).Place(0, 1, 96, -344, 880, 540);

            MenuStyle.Tape(root, "FERTIG", 1, 96, 0, 268, 82, CloseSettings)
                .GetComponent<RectTransform>().Place(0, 0, 96, 74, 268, 82);
            Link(root, "Standard wiederherstellen", 0, 0, 420, 94, 330, () =>
            {
                GameSettings.ResetAll();
                ShowTab(tab);
            });
            Footer(root, "ESC zurück");
        }

        void ShowTab(int index)
        {
            tab = index;
            for (int i = 0; i < tabButtons.Length; i++) tabButtons[i].Marked = i == index;

            UIFactory.Clear(rows);
            if (index == 0) SoundRows();
            else if (index == 1) GameRows();
            else if (index == 2) KeyRows();
            else if (index == 3) ScreenRows();
            else if (index == 4) GraphicsRows();
            else if (index == 5) PictureRows();
            else HdrRows();
        }

        static string Percent(float v) => Mathf.RoundToInt(v * 100) + " %";
        static string Signed(float v) => (v > 0.005f ? "+" : "") + Mathf.RoundToInt(v * 100);

        void SoundRows()
        {
            int row = 0;
            SliderRow(row++, "Gesamtlautstärke", GameSettings.Master, Percent);
            SliderRow(row++, "Umgebung (Regen, Lüfter)", GameSettings.Ambience, Percent);
            SliderRow(row++, "Effekte (Klicks, Handy, Schritte)", GameSettings.Effects, Percent);
            SliderRow(row++, "Grusel (Klopfen, Schreckmomente)", GameSettings.Tension, Percent);
            SliderRow(row++, "Musik", GameSettings.Music, Percent);
            ToggleRow(row++, "Im Hintergrund pausieren", GameSettings.BackgroundPause);
        }

        void GameRows()
        {
            int row = 0;
            ChoiceRow(row++, "Sprache / Language", GameSettings.Language, new[] { 0, 1 }, new[] { "Deutsch", "English" },
                Loc.English ? 1 : 0, null);
            SliderRow(row++, "Mausempfindlichkeit", GameSettings.MouseSensitivity, v => v.ToString("0.00") + "×");
            ToggleRow(row++, "Y-Achse umkehren", GameSettings.InvertY);
            SliderRow(row++, "Sichtfeld", GameSettings.FieldOfView, v => Mathf.RoundToInt(v) + "°");
            ToggleRow(row++, "Kopfwackeln beim Gehen", GameSettings.HeadBob);
            ChoiceRow(row++, "Rennen", GameSettings.RunToggle, "Halten", "Tippen");
            ToggleRow(row++, "Fadenkreuz", GameSettings.Crosshair);
            ToggleRow(row++, "Tastenhinweise unten", GameSettings.Hints);
            ToggleRow(row++, "Aufgabe anzeigen", GameSettings.Objective);
        }

        void KeyRows()
        {
            int row = 0;
            for (; row < KeyBinds.Labels.Length; row++)
            {
                int bind = row;
                var line = Row(row, KeyBinds.Labels[row], KeyRowHeight);
                var button = Label(line, -16, 270, () =>
                {
                    listening = bind;
                    ShowTab(tab);
                });
                Paint(button, listening == bind ? "TASTE DRÜCKEN …" : KeyBinds.Name((KeyBinds.Bind)bind), listening == bind);
            }
            var note = MenuStyle.Typed(rows, "Anklicken, dann die neue Taste drücken. ESC bricht ab.", 19, MenuStyle.Muted,
                TextAlignmentOptions.TopLeft);
            note.rectTransform.Place(0, 1, 16, -row * KeyRowHeight - 14, 860, 30);
        }

        void ScreenRows()
        {
            int row = 0;
            var monitors = DisplayModes.Monitors();
            if (monitors.Count > 1)
            {
                int now = DisplayModes.CurrentMonitor(monitors);
                var names = new string[monitors.Count];
                for (int i = 0; i < names.Length; i++)
                    names[i] = $"{i + 1}: {monitors[i].name} ({Mathf.RoundToInt((float)monitors[i].refreshRate.value)} Hz)";
                Selector(row++, "Monitor", names, now, i =>
                {
                    DisplayModes.MoveTo(monitors[i]);
                    StartCoroutine(Refresh());
                });
            }
            ChoiceRow(row++, "Fenstermodus", GameSettings.WindowMode, new[] { 0, 1, 2 },
                new[] { "Randlos", "Vollbild", "Fenster" }, DisplayModes.Mode, () => ShowTab(tab));

            if (DisplayModes.Mode == DisplayModes.Borderless)
                Note(row++, "Auflösung", $"wie Windows ({DisplayModes.Native.x} × {DisplayModes.Native.y})");
            else
            {
                var sizes = DisplayModes.Sizes();
                Selector(row++, "Auflösung", sizes.ConvertAll(v => v.x + " × " + v.y).ToArray(), sizes.IndexOf(DisplayModes.Size), i =>
                {
                    GameSettings.Height.Value = sizes[i].y;
                    GameSettings.Width.Value = sizes[i].x;
                });
            }
            if (DisplayModes.Mode != DisplayModes.Exclusive)
                Note(row++, "Bildwiederholrate", $"wie Windows ({DisplayModes.DesktopHertz} Hz)");
            else
            {
                var rates = DisplayModes.Rates();
                Selector(row++, "Bildwiederholrate", rates.ConvertAll(r => r + " Hz").ToArray(), rates.IndexOf(DisplayModes.Hertz),
                    i => GameSettings.RefreshRate.Value = rates[i]);
            }

            ToggleRow(row++, "VSync", GameSettings.VSync);
            int[] caps = { 0, 30, 60, 90, 120, 144, 165, 200, 240, -1 };
            var capNames = Array.ConvertAll(caps, c => c == 0 ? "Wie Monitor" : c < 0 ? "Unbegrenzt" : c + " FPS");
            Selector(row++, "Bildrate (ohne VSync)", capNames,
                Mathf.Max(0, Array.IndexOf(caps, Mathf.RoundToInt(GameSettings.FrameCap.Value))), i => GameSettings.FrameCap.Value = caps[i]);
            ToggleRow(row++, "FPS anzeigen", GameSettings.ShowFps);
        }

        HdrCalibration calibration;

        void HdrRows()
        {
            int row = 0;
            // Ganz unten, was das Spiel sieht: davon ein Foto hilft, wenn HDR nicht erkannt wird.
            var report = MenuStyle.Typed(rows, DisplaySettings.HdrReport(), 15, MenuStyle.Muted, TextAlignmentOptions.TopLeft);
            report.rectTransform.Place(0, 1, 16, -500, 860, 26);
            if (!HDROutputSettings.main.available)
            {
                Note(row++, "HDR", "Nicht erkannt");
                var help = MenuStyle.Typed(rows, "In Windows bei den Anzeigeeinstellungen „HDR verwenden“ einschalten.\nDer HDR-Bildschirm muss in Windows der Hauptbildschirm sein.\nDanach das Spiel neu starten.",
                    19, MenuStyle.Muted, TextAlignmentOptions.TopLeft);
                help.rectTransform.Place(0, 1, 16, -row * RowHeight - 14, 860, 100);
                return;
            }
            string Nits(float v) => Mathf.RoundToInt(v) + " nit";
            ToggleRow(row++, "HDR", GameSettings.Hdr);
            SliderRow(row++, "Spitzenhelligkeit", GameSettings.HdrPeak, Nits, 400, DisplaySettings.PeakNits);
            SliderRow(row++, "Spielhelligkeit", GameSettings.HdrGame, Nits);
            SliderRow(row++, "Menühelligkeit", GameSettings.HdrUi, Nits);

            var line = Row(row++, "Kalibrieren");
            Button start = null;
            start = Label(line, -16, 270, () =>
            {
                if (DisplaySettings.HdrActive) Calibrate();
                else Paint(start, "ERST HDR AN", false);
            });
            Paint(start, "STARTEN", true);

            var note = MenuStyle.Typed(rows, "Nur bei HDR. Standard für Spiel und Menü: 203 nit.\nOLED-Fernseher: Spiel-Modus mit HGIG einschalten.",
                19, MenuStyle.Muted, TextAlignmentOptions.TopLeft);
            note.rectTransform.Place(0, 1, 16, -row * RowHeight - 14, 860, 60);
        }

        /// <summary>Die Einstellungen machen dem Testbild Platz und kommen danach wieder.</summary>
        void Calibrate()
        {
            if (calibration == null) calibration = gameObject.AddComponent<HdrCalibration>();
            settings.alpha = 0;
            settings.blocksRaycasts = false;
            calibration.Open(() =>
            {
                settings.alpha = 1;
                settings.blocksRaycasts = true;
                ShowTab(tab);
            });
        }

        /// <summary>Nach dem Wechsel des Monitors stimmen Auflösung und Hertz erst ein paar Bilder später.</summary>
        IEnumerator Refresh()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            if (settings.alpha > 0 && tab == 3) ShowTab(tab);
        }

        void GraphicsRows()
        {
            int row = 0;
            Presets(row++);

            var values = new List<int> { Upscaler.Off };
            var names = new List<string> { "Aus" };
            if (Upscaler.FsrAvailable)
            {
                values.Add(Upscaler.Fsr);
                names.Add("FSR 3");
            }
            ChoiceRow(row++, "Hochskalierung", GameSettings.Upscaling, values.ToArray(), names.ToArray(), Upscaler.Current,
                () => ShowTab(tab));
            if (Upscaler.Current != Upscaler.Off)
                ChoiceRow(row++, "Stufe", GameSettings.UpscaleLevel, "Voll",
                    "Qualität", "Mittel", "Schnell");
            else
            {
                SliderRow(row++, "Renderauflösung", GameSettings.RenderScale, Percent);
                ChoiceRow(row++, "Kantenglättung", GameSettings.AntiAliasing, "Aus", "FXAA", "SMAA");
            }

            ChoiceRow(row++, "Schatten", GameSettings.Shadows, "Aus", "Hart", "Weich");
            ToggleRow(row++, "Umgebungsverdeckung", GameSettings.AmbientOcclusion);
            ToggleRow(row++, "Leuchteffekt (Bloom)", GameSettings.Bloom);
            ToggleRow(row++, "Scharfe Texturen (anisotrop)", GameSettings.Anisotropic);
            ToggleRow(row++, "Bewegungsunschärfe", GameSettings.MotionBlur);
        }

        /// <summary>Drei fertige Pakete; wer einzeln etwas ändert, hat keines davon mehr.</summary>
        void Presets(int index)
        {
            var packs = new[] // Schatten, Verdeckung, Kantenglättung, Renderauflösung
            {
                new[] { 0f, 0f, 1f, 0.7f }, new[] { 1f, 1f, 1f, 0.85f }, new[] { 2f, 1f, 2f, 1f }
            };
            var options = new[]
                { GameSettings.Shadows, GameSettings.AmbientOcclusion, GameSettings.AntiAliasing, GameSettings.RenderScale };
            int selected = Array.FindIndex(packs, pack =>
            {
                for (int i = 0; i < pack.Length; i++)
                    if (Mathf.Abs(options[i].Value - pack[i]) > 0.01f) return false;
                return true;
            });

            var row = Row(index, "Voreinstellung");
            var names = new[] { "NIEDRIG", "MITTEL", "HOCH" };
            for (int i = 0; i < names.Length; i++)
            {
                int choice = i;
                Paint(Label(row, -16 - (names.Length - 1 - i) * 134, 126, () =>
                {
                    for (int k = 0; k < options.Length; k++) options[k].Value = packs[choice][k];
                    ShowTab(tab);
                }), names[i], i == selected);
            }
        }

        void PictureRows()
        {
            int row = 0;
            SliderRow(row++, "Helligkeit", GameSettings.Brightness, Signed);
            SliderRow(row++, "Kontrast", GameSettings.Contrast, Signed);
            ChoiceRow(row++, "Retro-Filter", GameSettings.Retro, "Aus", "Kassette", "Pixel");
            ToggleRow(row++, "Rauschen und Bandzeilen", GameSettings.Vhs);
            SliderRow(row++, "Filmkorn", GameSettings.FilmGrain, Percent);
            SliderRow(row++, "Randabdunklung", GameSettings.Vignette, Percent);
            ToggleRow(row++, "Farbsäume (Linsenfehler)", GameSettings.Aberration);
            ToggleRow(row++, "Scanlines auf dem Monitor", GameSettings.Scanlines);
            ToggleRow(row++, "Weniger Flackern", GameSettings.CalmLight);
        }

        /// <summary>Eine Zeile, an der es gerade nichts zu wählen gibt.</summary>
        void Note(int index, string label, string text)
        {
            var note = MenuStyle.Typed(Row(index, label), text, 19, MenuStyle.Muted, TextAlignmentOptions.MidlineRight);
            note.rectTransform.Place(1, 0.5f, -16, 0, 560, 40);
        }

        /// <summary>Für lange Listen: mit den Pfeilen durchblättern.</summary>
        void Selector(int index, string label, string[] names, int current, Action<int> set)
        {
            var row = Row(index, label);
            current = Mathf.Clamp(current, 0, names.Length - 1);
            var value = MenuStyle.Hand(row, names[current].ToUpper(), 21, MenuStyle.PaperLit);
            value.rectTransform.Place(1, 0.5f, -70, 0, 292, 40);
            value.enableAutoSizing = true;
            value.fontSizeMin = 13;
            value.fontSizeMax = 21;
            value.textWrappingMode = TextWrappingModes.NoWrap;

            void Step(int by)
            {
                current = (current + by + names.Length) % names.Length;
                value.text = names[current].ToUpper();
                set(current);
            }
            Paint(Label(row, -368, 46, () => Step(-1)), "<", true);
            Paint(Label(row, -16, 46, () => Step(1)), ">", true);
        }

        const float RowHeight = 58, KeyRowHeight = 48;   // die Tastenliste ist länger und rückt enger

        /// <summary>Eine Zeile wie auf einer getippten Liste, mit dünnem Strich darunter.</summary>
        RectTransform Row(int index, string label, float height = RowHeight)
        {
            var row = UIFactory.Rect("Row", rows).Place(0, 1, 0, -index * height, 880, height);
            var line = UIFactory.Panel("Strich", row, new Color(0.89f, 0.83f, 0.66f, 0.14f), false);
            line.rectTransform.Place(0.5f, 0, 0, 0, 860, 1);
            var text = MenuStyle.Typed(row, label, 23, MenuStyle.Note);
            text.rectTransform.Place(0, 0.5f, 16, 0, 450, 50);
            return row;
        }

        void SliderRow(int index, string label, GameSettings.Option option, Func<float, string> format,
            float? min = null, float? start = null)
        {
            var row = Row(index, label);
            float now = start ?? option.Value;
            var value = MenuStyle.Hand(row, format(now), 24, MenuStyle.PaperLit, TextAlignmentOptions.MidlineRight);
            value.rectTransform.Place(1, 0.5f, -16, 0, 110, 40);
            var slider = UIFactory.Slider(row, min ?? option.min, option.max, now, MenuStyle.Paper, v =>
            {
                option.Value = v;
                value.text = format(v);
            });
            ((RectTransform)slider.transform).Place(1, 0.5f, -144, 0, 270, 40);
            // Der Griff sieht aus wie eine Bandspule.
            var handle = slider.handleRect.GetComponent<Image>();
            handle.color = MenuStyle.PaperLit;
            UIFactory.Icon(handle.transform, UISprites.Circle, MenuStyle.Dark, 9);
        }

        /// <summary>Ein kleines Etikett zum Anklicken; hell heißt gewählt.</summary>
        Button Label(RectTransform row, float x, float width, Action onClick)
        {
            var paper = UIFactory.Panel("Etikett", row, MenuStyle.Paper).Rounded(5);
            paper.rectTransform.Place(1, 0.5f, x, 0, width, 40);
            var text = MenuStyle.Hand(paper.transform, "", 21, MenuStyle.PenInk);
            text.rectTransform.Stretch(4, 4, 0, 0);
            return MenuStyle.Plain(paper.gameObject, onClick);
        }

        static void Paint(Button label, string text, bool on)
        {
            label.GetComponent<Image>().color = on ? MenuStyle.PaperLit : new Color(1, 1, 1, 0.07f);
            var caption = label.GetComponentInChildren<TextMeshProUGUI>();
            caption.text = text;
            caption.color = on ? MenuStyle.PenInk : MenuStyle.Muted;
        }

        void ToggleRow(int index, string label, GameSettings.Option option)
        {
            var row = Row(index, label);
            Button button = null;
            button = Label(row, -16, 130, () =>
            {
                option.On = !option.On;
                Paint(button, option.On ? "AN" : "AUS", option.On);
            });
            Paint(button, option.On ? "AN" : "AUS", option.On);
        }

        void ChoiceRow(int index, string label, GameSettings.Option option, params string[] choices)
        {
            var values = new int[choices.Length];
            for (int i = 0; i < values.Length; i++) values[i] = i;
            ChoiceRow(index, label, option, values, choices, Mathf.RoundToInt(option.Value), null);
        }

        void ChoiceRow(int index, string label, GameSettings.Option option, int[] values, string[] choices, int selected,
            Action changed)
        {
            var row = Row(index, label);
            var buttons = new Button[choices.Length];

            void PaintAll()
            {
                for (int i = 0; i < buttons.Length; i++) Paint(buttons[i], choices[i].ToUpper(), values[i] == selected);
            }
            for (int i = 0; i < choices.Length; i++)
            {
                int choice = i;
                buttons[i] = Label(row, -16 - (choices.Length - 1 - i) * 134, 126, () =>
                {
                    selected = values[choice];
                    option.Value = selected;
                    PaintAll();
                    changed?.Invoke();
                });
            }
            PaintAll();
        }
    }
}
