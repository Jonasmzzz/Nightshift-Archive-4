using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Hauptmenü, Pause und Einstellungen.</summary>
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

        static readonly string[] Tabs = { "Ton", "Steuerung", "Bild", "Grafik" };

        Transform canvas;
        CanvasGroup mainMenu, pauseMenu, settings, confirm, cover;
        RectTransform rows;
        readonly TapeButton[] tabButtons = new TapeButton[4];
        TapeButton resumeTape;
        TextMeshProUGUI pauseNote;
        Image settingsDim;
        int tab;
        bool starting, loading;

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

            var black = UIFactory.Panel("Cover", canvas, Color.black, false);
            black.rectTransform.Stretch();
            cover = black.gameObject.AddComponent<CanvasGroup>();
            cover.alpha = 0;
            cover.blocksRaycasts = false;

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

        void OnDestroy() => InputRouter.Unhandled -= Pause;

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
                stage.Interactive = GameState.InMenu && !starting && !loading && mainMenu.alpha > 0
                    && settings.alpha == 0 && confirm.alpha == 0;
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
#if UNITY_EDITOR
            SaveSystem.TestRun = false;
#endif
            if (SaveSystem.HasSave) ShowConfirm(true);
            else Begin(null);
        }

        void Continue()
        {
#if UNITY_EDITOR
            SaveSystem.TestRun = false;
#endif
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
            if (confirm.alpha > 0)
            {
                ShowConfirm(false);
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
            GameSettings.Save();
            Show(settings, false);
            mainMenu.alpha = mainMenu.gameObject.activeSelf ? 1 : 0;
            pauseMenu.alpha = pauseMenu.gameObject.activeSelf ? 1 : 0;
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
#if UNITY_EDITOR
            BuildTestPanel(root);
#endif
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
        static void Link(Transform parent, string label, float ax, float ay, float x, float y, float width, Action onClick)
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

#if UNITY_EDITOR
        /// <summary>Nur im Editor: an beliebiger Stelle der Geschichte einsteigen.</summary>
        void BuildTestPanel(Transform root)
        {
            var box = UIFactory.Panel("Testmenue", root, PanelColor).Rounded(14);
            float height = 140 + TestStart.Names.Length * 54;
            box.rectTransform.Place(1, 0.5f, -60, -30, 520, height);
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
            var note = UIFactory.Text(box.transform, "Nur im Editor. Dein Spielstand bleibt unverändert.", 17, Muted,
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
                ((RectTransform)button.transform).Place(0.5f, 1, 0, -100 - i * 54, 470, 46);
            }
        }
#endif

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
#if UNITY_EDITOR
            Link(root, "Test: anderen Start wählen", 1, 1, -30, -20, 330, () =>
            {
                GameSettings.Save();
                SaveGame.Instance.Save();
                GameSession.Restart();
            });
#endif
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

        void BuildSettings()
        {
            settings = Layer("Einstellungen");
            var root = settings.transform;
            settingsDim = Heading(root, 0.5f, 1350, "EINSTELLUNGEN", 80, "ARCHIVE 4");

            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                tabButtons[i] = MenuStyle.Tape(root, Tabs[i].ToUpper(), i, 96 + i * 300, -236, 268, 82, () => ShowTab(index));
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
            int row = 0;
            Func<float, string> percent = v => Mathf.RoundToInt(v * 100) + " %";

            if (index == 0)
            {
                SliderRow(row++, "Gesamtlautstärke", GameSettings.Master, percent);
                SliderRow(row++, "Umgebung (Regen, Lüfter)", GameSettings.Ambience, percent);
                SliderRow(row++, "Effekte (Klicks, Handy, Schritte)", GameSettings.Effects, percent);
                SliderRow(row++, "Grusel (Klopfen, Schreckmomente)", GameSettings.Tension, percent);
                SliderRow(row++, "Musik", GameSettings.Music, percent);
            }
            else if (index == 1)
            {
                SliderRow(row++, "Mausempfindlichkeit", GameSettings.MouseSensitivity, v => v.ToString("0.00") + "×");
                ToggleRow(row++, "Y-Achse umkehren", GameSettings.InvertY);
                ToggleRow(row++, "Kopfwackeln beim Gehen", GameSettings.HeadBob);
                SliderRow(row++, "Sichtfeld", GameSettings.FieldOfView, v => Mathf.RoundToInt(v) + "°");
                var keys = MenuStyle.Typed(rows,
                    "WASD gehen  ·  Shift schneller  ·  E benutzen  ·  Tab Handy\nESC / Rechtsklick zurück  ·  Q am PC: über die Schulter schauen",
                    20, MenuStyle.Muted, TextAlignmentOptions.TopLeft);
                keys.rectTransform.Place(0, 1, 16, -row * RowHeight - 36, 860, 80);
            }
            else if (index == 2)
            {
                SliderRow(row++, "Helligkeit", GameSettings.Brightness, v => (v > 0.005f ? "+" : "") + Mathf.RoundToInt(v * 100));
                ChoiceRow(row++, "Retro-Filter", GameSettings.Retro, "Aus", "Kassette", "Pixel");
                ToggleRow(row++, "Rauschen und Bandzeilen", GameSettings.Vhs);
                SliderRow(row++, "Filmkorn", GameSettings.FilmGrain, percent);
                SliderRow(row++, "Randabdunklung", GameSettings.Vignette, percent);
                ToggleRow(row++, "Farbsäume (Linsenfehler)", GameSettings.Aberration);
                ToggleRow(row++, "Bewegungsunschärfe", GameSettings.MotionBlur);
                ToggleRow(row++, "Scanlines auf dem Monitor", GameSettings.Scanlines);
            }
            else GraphicsRows();
        }

        void GraphicsRows()
        {
            int row = 0;
            ChoiceRow(row++, "Qualität", GameSettings.Quality, "Niedrig", "Mittel", "Hoch");

            var values = new List<int> { Upscaler.Off };
            var names = new List<string> { "Aus" };
            if (Upscaler.DlssAvailable)
            {
                values.Add(Upscaler.Dlss);
                names.Add("DLSS 4");
            }
            if (Upscaler.FsrAvailable)
            {
                values.Add(Upscaler.Fsr);
                names.Add("FSR 3");
            }
            ChoiceRow(row++, "Hochskalierung", GameSettings.Upscaling, values.ToArray(), names.ToArray(), Upscaler.Current,
                () => ShowTab(tab));
            if (Upscaler.Current != Upscaler.Off)
                ChoiceRow(row++, "Stufe", GameSettings.UpscaleLevel, Upscaler.Current == Upscaler.Dlss ? "DLAA" : "Voll",
                    "Qualität", "Mittel", "Schnell");

            if (HDROutputSettings.main.available)
            {
                ToggleRow(row++, "HDR", GameSettings.Hdr);
                SliderRow(row++, "HDR-Helligkeit", GameSettings.HdrBrightness, v => Mathf.RoundToInt(v) + " nit");
            }
            else
            {
                var none = MenuStyle.Typed(Row(row++, "HDR"), "Bildschirm oder Windows ohne HDR", 19, MenuStyle.Muted,
                    TextAlignmentOptions.MidlineRight);
                none.rectTransform.Place(1, 0.5f, -16, 0, 560, 40);
            }

            ToggleRow(row++, "Vollbild", GameSettings.Fullscreen);
            ToggleRow(row++, "VSync", GameSettings.VSync);
            ChoiceRow(row++, "Bildrate ohne VSync", GameSettings.FrameLimit, "60", "120", "144", "Frei");
            ToggleRow(row++, "FPS anzeigen", GameSettings.ShowFps);
        }

        const float RowHeight = 58;

        /// <summary>Eine Zeile wie auf einer getippten Liste, mit dünnem Strich darunter.</summary>
        RectTransform Row(int index, string label)
        {
            var row = UIFactory.Rect("Row", rows).Place(0, 1, 0, -index * RowHeight, 880, RowHeight);
            var line = UIFactory.Panel("Strich", row, new Color(0.89f, 0.83f, 0.66f, 0.14f), false);
            line.rectTransform.Place(0.5f, 0, 0, 0, 860, 1);
            var text = MenuStyle.Typed(row, label, 23, MenuStyle.Note);
            text.rectTransform.Place(0, 0.5f, 16, 0, 450, 50);
            return row;
        }

        void SliderRow(int index, string label, GameSettings.Option option, Func<float, string> format)
        {
            var row = Row(index, label);
            var value = MenuStyle.Hand(row, format(option.Value), 24, MenuStyle.PaperLit, TextAlignmentOptions.MidlineRight);
            value.rectTransform.Place(1, 0.5f, -16, 0, 110, 40);
            var slider = UIFactory.Slider(row, option.min, option.max, option.Value, MenuStyle.Paper, v =>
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
