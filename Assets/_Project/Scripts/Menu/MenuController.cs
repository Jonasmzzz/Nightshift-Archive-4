using System;
using System.Collections;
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

        static readonly Color Accent = new Color(0.93f, 0.66f, 0.36f);
        static readonly Color Ink = new Color(0.92f, 0.92f, 0.9f);
        static readonly Color Muted = new Color(0.62f, 0.66f, 0.72f);
        static readonly Color ButtonColor = new Color(0.12f, 0.14f, 0.18f, 0.88f);
        static readonly Color PanelColor = new Color(0.055f, 0.066f, 0.09f, 0.97f);

        static readonly string[] Tabs = { "Ton", "Steuerung", "Grafik" };

        Transform canvas;
        CanvasGroup mainMenu, pauseMenu, settings, confirm, cover;
        RectTransform rows;
        readonly Button[] tabButtons = new Button[3];
        int tab;
        bool starting;

        void Start()
        {
            var c = UIFactory.OverlayCanvas("Menu Canvas", 100, transform);
            canvas = c.transform;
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

        void LateUpdate()
        {
            if (!GameState.InMenu || menuView == null) return;
            // Ganz langsames Schwenken, damit das Bild hinter dem Menü lebt.
            float t = Time.unscaledTime;
            var sway = new Vector3(Mathf.Sin(t * 0.11f) * 0.05f, Mathf.Sin(t * 0.17f) * 0.02f, 0);
            var cam = player.playerCamera;
            cam.transform.SetPositionAndRotation(menuView.position + menuView.TransformVector(sway),
                menuView.rotation * Quaternion.Euler(Mathf.Sin(t * 0.13f) * 0.4f, Mathf.Sin(t * 0.09f) * 0.8f, 0));
            cam.fieldOfView = 58;
        }

        // ---- Ablauf ----

        /// <summary>Gibt es schon einen Spielstand, erst nachfragen.</summary>
        void NewShift()
        {
            if (starting) return;
#if UNITY_EDITOR
            SaveSystem.TestRun = false;
#endif
            if (SaveSystem.HasSave) Show(confirm, true);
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
                Show(confirm, false);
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

        void BuildMainMenu()
        {
            mainMenu = Layer("Hauptmenue");
            var root = mainMenu.transform;

            var shade = UIFactory.Panel("Shade", root, new Color(0.02f, 0.025f, 0.04f, 0.96f));
            shade.sprite = UISprites.FadeRight;
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(0, 1);
            shade.rectTransform.pivot = new Vector2(0, 0.5f);
            shade.rectTransform.sizeDelta = new Vector2(1250, 0);

            var title = UIFactory.Text(root, "NIGHTSHIFT", 94, Ink, TextAlignmentOptions.BottomLeft);
            title.rectTransform.Place(0, 0.5f, 140, 250, 1000, 120);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 6;
            title.textWrappingMode = TextWrappingModes.NoWrap;

            var line = UIFactory.Panel("Line", root, Accent, false);
            line.rectTransform.Place(0, 0.5f, 144, 178, 90, 4);

            var subtitle = UIFactory.Text(root, "ARCHIVE 4", 34, Accent, TextAlignmentOptions.MidlineLeft);
            subtitle.rectTransform.Place(0, 0.5f, 254, 178, 500, 50);
            subtitle.characterSpacing = 30;

            // Mit Spielstand steht "Fortsetzen" ganz oben.
            var save = SaveSystem.Load();
            float y = 56;
            if (save != null)
            {
                MenuButton(root, "Fortsetzen", 0, 0.5f, 140, y, true, Continue);
                y -= 84;
            }
            MenuButton(root, "Neue Schicht", 0, 0.5f, 140, y, save == null, NewShift);
            MenuButton(root, "Einstellungen", 0, 0.5f, 140, y - 84, false, OpenSettings);
            MenuButton(root, "Beenden", 0, 0.5f, 140, y - 168, false, GameSession.Quit);

            if (save != null)
            {
                int minutes = (int)save.story.minutes;
                var info = UIFactory.Text(root,
                    $"Spielstand: Akt {Mathf.Max(1, save.story.act)}, {minutes / 60 % 24:00}:{minutes % 60:00} Uhr  ·  gespeichert am {save.savedAt}",
                    19, Muted, TextAlignmentOptions.MidlineLeft);
                info.rectTransform.Place(0, 0.5f, 144, y - 236, 800, 30);
            }

            var footer = UIFactory.Text(root, "Am besten mit Kopfhörern", 20, Muted, TextAlignmentOptions.BottomLeft);
            footer.rectTransform.Place(0, 0, 144, 56, 700, 30);
#if UNITY_EDITOR
            BuildTestPanel(root);
#endif
        }

#if UNITY_EDITOR
        /// <summary>Nur im Editor: an beliebiger Stelle der Geschichte einsteigen.</summary>
        void BuildTestPanel(Transform root)
        {
            var box = UIFactory.Panel("Testmenue", root, PanelColor).Rounded(14);
            float height = 140 + TestStart.Names.Length * 54;
            box.rectTransform.Place(1, 0.5f, -60, 0, 520, height);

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
            var shade = UIFactory.Panel("Shade", pauseMenu.transform, new Color(0.01f, 0.015f, 0.025f, 0.82f));
            shade.rectTransform.Stretch();

            var title = UIFactory.Text(pauseMenu.transform, "PAUSE", 54, Ink, TextAlignmentOptions.Center);
            title.rectTransform.Place(0.5f, 0.5f, 0, 220, 600, 80);
            title.characterSpacing = 24;

            MenuButton(pauseMenu.transform, "Weiter", 0.5f, 0.5f, 0, 90, true, Resume);
            MenuButton(pauseMenu.transform, "Einstellungen", 0.5f, 0.5f, 0, 6, false, OpenSettings);
            MenuButton(pauseMenu.transform, "Speichern & Hauptmenü", 0.5f, 0.5f, 0, -78, false, () =>
            {
                GameSettings.Save();
                SaveGame.Instance.Save();
                GameSession.Restart();
            });
            MenuButton(pauseMenu.transform, "Speichern & beenden", 0.5f, 0.5f, 0, -162, false, () =>
            {
                GameSettings.Save();
                SaveGame.Instance.Save();
                GameSession.Quit();
            });

            var note = UIFactory.Text(pauseMenu.transform,
                "Das Spiel speichert auch von selbst an Checkpoints.", 20, Muted, TextAlignmentOptions.Center);
            note.rectTransform.Place(0.5f, 0.5f, 0, -240, 800, 30);
#if UNITY_EDITOR
            MenuButton(pauseMenu.transform, "Test: anderen Start wählen", 0.5f, 0.5f, 0, -320, false, () =>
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
            var shade = UIFactory.Panel("Shade", confirm.transform, new Color(0, 0, 0, 0.7f));
            shade.rectTransform.Stretch();

            var box = UIFactory.Panel("Box", confirm.transform, PanelColor).Rounded(18);
            box.rectTransform.Place(0.5f, 0.5f, 0, 0, 760, 300);
            UIFactory.DropShadow(box.rectTransform, 50, 16);

            var title = UIFactory.Text(box.transform, "<b>Neue Schicht beginnen?</b>", 34, Ink, TextAlignmentOptions.Center);
            title.rectTransform.Place(0.5f, 1, 0, -40, 700, 48);
            var text = UIFactory.Text(box.transform, "Dein gespeicherter Stand geht dabei verloren.", 23, Muted,
                TextAlignmentOptions.Center);
            text.rectTransform.Place(0.5f, 1, 0, -108, 700, 40);

            var cancel = UIFactory.Button(box.transform, "Abbrechen", ButtonColor, Ink, 25, () => Show(confirm, false));
            ((RectTransform)cancel.transform).Place(0, 0, 60, 40, 300, 64);
            var start = UIFactory.Button(box.transform, "Neu beginnen", Accent, new Color(0.09f, 0.06f, 0.03f), 25, () =>
            {
                Show(confirm, false);
                if (!starting) Begin(null);
            });
            ((RectTransform)start.transform).Place(1, 0, -60, 40, 300, 64);
        }

        static void MenuButton(Transform parent, string label, float ax, float ay, float x, float y, bool primary, Action onClick)
        {
            var button = UIFactory.Button(parent, label, primary ? Accent : ButtonColor,
                primary ? new Color(0.09f, 0.06f, 0.03f) : Ink, 28, onClick);
            ((RectTransform)button.transform).Place(ax, ay, x, y, 420, 68);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.fontStyle = primary ? FontStyles.Bold : FontStyles.Normal;
        }

        void BuildSettings()
        {
            settings = Layer("Einstellungen");
            var shade = UIFactory.Panel("Shade", settings.transform, new Color(0, 0, 0, 0.55f));
            shade.rectTransform.Stretch();

            var box = UIFactory.Panel("Box", settings.transform, PanelColor).Rounded(18);
            box.rectTransform.Place(0.5f, 0.5f, 0, 0, 1040, 900);
            UIFactory.DropShadow(box.rectTransform, 50, 16);

            var title = UIFactory.Text(box.transform, "<b>Einstellungen</b>", 38, Ink, TextAlignmentOptions.MidlineLeft);
            title.rectTransform.Place(0, 1, 50, -28, 600, 56);

            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                tabButtons[i] = UIFactory.Button(box.transform, Tabs[i], ButtonColor, Ink, 24, () => ShowTab(index));
                ((RectTransform)tabButtons[i].transform).Place(0, 1, 50 + i * 316, -104, 308, 56);
            }

            rows = UIFactory.Rect("Rows", box.transform).Place(0.5f, 1, 0, -184, 940, 600);

            var reset = UIFactory.Button(box.transform, "Standard wiederherstellen", ButtonColor, Muted, 22, () =>
            {
                GameSettings.ResetAll();
                ShowTab(tab);
            });
            ((RectTransform)reset.transform).Place(0, 0, 50, 32, 340, 60);

            var done = UIFactory.Button(box.transform, "Fertig", Accent, new Color(0.09f, 0.06f, 0.03f), 26, CloseSettings);
            ((RectTransform)done.transform).Place(1, 0, -50, 32, 240, 60);
        }

        void ShowTab(int index)
        {
            tab = index;
            for (int i = 0; i < tabButtons.Length; i++)
                tabButtons[i].image.color = i == index ? new Color(0.29f, 0.33f, 0.42f, 1f) : ButtonColor;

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
                var keys = UIFactory.Text(rows,
                    "WASD gehen  ·  Shift schneller  ·  E benutzen  ·  Tab Handy\nESC / Rechtsklick zurück  ·  Q am PC: über die Schulter schauen",
                    21, Muted, TextAlignmentOptions.Center);
                keys.rectTransform.Place(0.5f, 1, 0, -row * 66 - 40, 900, 80);
            }
            else
            {
                SliderRow(row++, "Helligkeit", GameSettings.Brightness, v => (v > 0.005f ? "+" : "") + Mathf.RoundToInt(v * 100));
                ChoiceRow(row++, "Qualität", GameSettings.Quality, "Niedrig", "Mittel", "Hoch");
                SliderRow(row++, "Filmkorn", GameSettings.FilmGrain, percent);
                SliderRow(row++, "Randabdunklung", GameSettings.Vignette, percent);
                ToggleRow(row++, "Farbsäume (Linsenfehler)", GameSettings.Aberration);
                ToggleRow(row++, "Scanlines auf dem Monitor", GameSettings.Scanlines);
                ToggleRow(row++, "VHS-Look (Rauschen und Zeilen)", GameSettings.Vhs);
                ToggleRow(row++, "Vollbild", GameSettings.Fullscreen);
                ToggleRow(row++, "VSync", GameSettings.VSync);
            }
        }

        RectTransform Row(int index, string label)
        {
            var row = UIFactory.Panel("Row", rows, new Color(1, 1, 1, index % 2 == 0 ? 0.04f : 0.018f), false).Rounded(8);
            row.rectTransform.Place(0.5f, 1, 0, -index * 66, 940, 60);
            var text = UIFactory.Text(row.transform, label, 23, Ink, TextAlignmentOptions.MidlineLeft);
            text.rectTransform.Place(0, 0.5f, 24, 0, 440, 50);
            return row.rectTransform;
        }

        void SliderRow(int index, string label, GameSettings.Option option, Func<float, string> format)
        {
            var row = Row(index, label);
            var value = UIFactory.Text(row, format(option.Value), 22, Accent, TextAlignmentOptions.MidlineRight);
            value.rectTransform.Place(1, 0.5f, -24, 0, 100, 40);
            var slider = UIFactory.Slider(row, option.min, option.max, option.Value, Accent, v =>
            {
                option.Value = v;
                value.text = format(v);
            });
            ((RectTransform)slider.transform).Place(1, 0.5f, -144, 0, 320, 40);
        }

        void ToggleRow(int index, string label, GameSettings.Option option)
        {
            var row = Row(index, label);
            Button button = null;
            button = UIFactory.Button(row, "", ButtonColor, Ink, 22, () =>
            {
                option.On = !option.On;
                Paint();
            });
            ((RectTransform)button.transform).Place(1, 0.5f, -24, 0, 150, 44);

            void Paint()
            {
                button.image.color = option.On ? new Color(0.24f, 0.48f, 0.36f) : ButtonColor;
                button.GetComponentInChildren<TextMeshProUGUI>().text = option.On ? "An" : "Aus";
            }
            Paint();
        }

        void ChoiceRow(int index, string label, GameSettings.Option option, params string[] choices)
        {
            var row = Row(index, label);
            var buttons = new Button[choices.Length];

            void Paint()
            {
                for (int i = 0; i < buttons.Length; i++)
                    buttons[i].image.color = i == Mathf.RoundToInt(option.Value) ? new Color(0.24f, 0.48f, 0.36f) : ButtonColor;
            }
            for (int i = 0; i < choices.Length; i++)
            {
                int choice = i;
                buttons[i] = UIFactory.Button(row, choices[i], ButtonColor, Ink, 21, () =>
                {
                    option.Value = choice;
                    Paint();
                });
                ((RectTransform)buttons[i].transform).Place(1, 0.5f, -24 - (choices.Length - 1 - i) * 148, 0, 140, 44);
            }
            Paint();
        }
    }
}
