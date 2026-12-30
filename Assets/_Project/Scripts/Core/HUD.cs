using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Crosshair, Interaktionshinweis, Gedanken, Aufgabe, Benachrichtigungen, Türspion, Abblende.</summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        [Tooltip("Bild hinter dem Türspion (wird vom Szenen-Builder gerendert).")]
        public Texture2D peepholeImage;
        [Tooltip("Dasselbe, wenn jemand davorsteht (Flag \"visitor\").")]
        public Texture2D peepholeVisitor;

        static readonly Color Accent = new Color(0.93f, 0.66f, 0.36f);
        static readonly Color Glass = new Color(0.05f, 0.065f, 0.09f, 0.86f);

        Image crosshair;
        TextMeshProUGUI prompt, thought, objective, toast, hint;
        CanvasGroup content, promptGroup, thoughtHost, thoughtGroup, toastGroup, objectiveGroup, fade, savedGroup;
        RectTransform promptBox;
        Coroutine thoughtRoutine, toastRoutine, savedRoutine;
        CanvasGroup countdownGroup, hiding, epilogue;
        CanvasGroup hidingLow;
        TextMeshProUGUI countdownText, epilogueText, promptKey;
        PeepholeView peephole;
        float objectiveSince;

        public string CurrentObjective { get; private set; } = "";

        void Awake()
        {
            Instance = this;
            var canvas = UIFactory.OverlayCanvas("HUD Canvas", 10, transform).transform;

            var contentRect = UIFactory.Rect("Content", canvas).Stretch();
            content = contentRect.gameObject.AddComponent<CanvasGroup>();

            crosshair = UIFactory.Panel("Crosshair", contentRect, new Color(1, 1, 1, 0.6f), false);
            crosshair.sprite = UISprites.Circle;
            crosshair.rectTransform.Place(0.5f, 0.5f, 0, 0, 7, 7);

            BuildPrompt(contentRect);
            BuildObjective(contentRect);
            BuildToast(contentRect);

            hint = UIFactory.Text(contentRect, "", 19, new Color(1, 1, 1, 0.42f), TextAlignmentOptions.BottomLeft);
            hint.rectTransform.Place(0, 0, 36, 24, 1000, 40);

            var saved = UIFactory.Text(contentRect, "<color=#eda85c>●</color>  Checkpoint gespeichert", 18,
                new Color(1, 1, 1, 0.6f), TextAlignmentOptions.BottomRight);
            saved.rectTransform.Place(1, 0, -36, 84, 420, 30);
            savedGroup = saved.gameObject.AddComponent<CanvasGroup>();
            savedGroup.alpha = 0;

            var timer = Card(contentRect, "Countdown", out countdownGroup);
            timer.Place(0.5f, 1, 0, -20, 340, 74);
            countdownText = UIFactory.Text(timer, "", 30, new Color(1f, 0.55f, 0.45f), TextAlignmentOptions.Center);
            countdownText.rectTransform.Stretch();

            hiding = BuildHiding(canvas);
            hidingLow = BuildHidingLow(canvas);
            hiding.transform.SetAsFirstSibling(); // Texte und Countdown bleiben lesbar
            peephole = PeepholeView.Create(canvas);
            fade = BuildFull(canvas, "Fade", Color.black);

            // Gedanken liegen über der Blende: bei Ortswechseln wird im Schwarzen weitererzählt.
            var thoughtRect = UIFactory.Rect("Gedanken", canvas.transform).Stretch();
            thoughtHost = thoughtRect.gameObject.AddComponent<CanvasGroup>();
            thoughtHost.blocksRaycasts = false;
            BuildThought(thoughtRect);

            epilogue = BuildFull(canvas, "Nachsatz", new Color(0, 0, 0, 0));
            epilogueText = UIFactory.Text(epilogue.transform, "", 27, new Color(0.78f, 0.79f, 0.8f), TextAlignmentOptions.Center);
            epilogueText.rectTransform.Place(0.5f, 0.5f, 0, 0, 1300, 800);
            epilogueText.lineSpacing = 12;
            // Manche Enden haben viele Zeilen: dann wird die Schrift kleiner statt abgeschnitten.
            epilogueText.enableAutoSizing = true;
            epilogueText.fontSizeMin = 17;
            epilogueText.fontSizeMax = 27;

            CursorControl.Apply();
        }

        void Start()
        {
            fade.alpha = 1;
            StartCoroutine(FadeTo(fade, 0, 2.5f));
            InputRouter.RegisterBack(80, ClosePeephole);
        }

        // ---- Aufbau ----

        static RectTransform Card(Transform parent, string name, out CanvasGroup group)
        {
            var card = UIFactory.Panel(name, parent, Glass, false).Rounded(14);
            UIFactory.DropShadow(card.rectTransform, 24, 6, 0.45f);
            group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            return card.rectTransform;
        }

        void BuildPrompt(Transform parent)
        {
            promptBox = Card(parent, "Prompt", out promptGroup);
            promptBox.Place(0.5f, 0.5f, 0, -76, 320, 52);

            var key = UIFactory.Panel("Key", promptBox, Accent, false).Rounded(7);
            key.rectTransform.Place(0, 0.5f, 10, 0, 36, 34);
            promptKey = UIFactory.Text(key.transform, "<b>E</b>", 22, new Color(0.1f, 0.07f, 0.03f), TextAlignmentOptions.Center);
            promptKey.rectTransform.Stretch(2, 2, 0, 0);
            // "LEERTASTE" und Co. müssen auch in das Kästchen passen.
            promptKey.enableAutoSizing = true;
            promptKey.fontSizeMin = 7;
            promptKey.fontSizeMax = 22;
            promptKey.textWrappingMode = TextWrappingModes.NoWrap;

            prompt = UIFactory.Text(promptBox, "", 23, Color.white, TextAlignmentOptions.MidlineLeft);
            prompt.rectTransform.Stretch(60, 16, 0, 0);
            prompt.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void BuildObjective(Transform parent)
        {
            // Bewusst unauffällig: keine Karte, keine Überschrift, nur eine leise Notiz.
            var card = UIFactory.Rect("Objective", parent).Place(0, 1, 32, -30, 520, 72);
            objectiveGroup = card.gameObject.AddComponent<CanvasGroup>();
            objectiveGroup.alpha = 0;
            var shade = UIFactory.Panel("Shade", card, new Color(0, 0, 0, 0.4f), false);
            shade.sprite = UISprites.Shadow;
            shade.type = Image.Type.Sliced;
            shade.rectTransform.Stretch(-22, -22, -14, -14);
            objective = UIFactory.Text(card, "", 20, new Color(0.8f, 0.79f, 0.76f), TextAlignmentOptions.TopLeft);
            objective.rectTransform.Stretch();
            objective.fontStyle = FontStyles.Italic;
        }

        void BuildToast(Transform parent)
        {
            var card = Card(parent, "Toast", out toastGroup);
            card.Place(1, 1, -32, -30, 460, 92);
            var dot = UIFactory.Panel("Dot", card, new Color(0.42f, 0.78f, 1f), false);
            dot.sprite = UISprites.Circle;
            dot.rectTransform.Place(0, 0.5f, 20, 0, 14, 14);
            toast = UIFactory.Text(card, "", 21, Color.white, TextAlignmentOptions.MidlineLeft);
            toast.rectTransform.Stretch(50, 16, 8, 8);
            toast.overflowMode = TextOverflowModes.Ellipsis;
        }

        void BuildThought(Transform parent)
        {
            var box = UIFactory.Rect("Thought", parent).Place(0.5f, 0, 0, 176, 1100, 120);
            thoughtGroup = box.gameObject.AddComponent<CanvasGroup>();
            thoughtGroup.alpha = 0;
            var shade = UIFactory.Panel("Shade", box, new Color(0, 0, 0, 0.55f), false);
            shade.sprite = UISprites.Shadow;
            shade.type = Image.Type.Sliced;
            shade.rectTransform.Stretch(-40, -40, -20, -20);
            thought = UIFactory.Text(box, "", 29, new Color(0.96f, 0.93f, 0.85f), TextAlignmentOptions.Center);
            thought.rectTransform.Stretch(20, 20, 0, 0);
            thought.fontStyle = FontStyles.Italic;
        }

        static CanvasGroup BuildFull(Transform canvas, string name, Color color)
        {
            var img = UIFactory.Panel(name, canvas, color, false);
            img.rectTransform.Stretch();
            var group = img.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            return group;
        }

        /// <summary>Blick unter einem Bett oder hinter etwas hervor: nur ein flacher Streifen.</summary>
        static CanvasGroup BuildHidingLow(Transform canvas)
        {
            var group = BuildFull(canvas, "Versteck unten", new Color(0, 0, 0, 0));
            void Dark(float y0, float y1, float alpha)
            {
                var panel = UIFactory.Panel("Kante", group.transform, new Color(0.004f, 0.003f, 0.003f, alpha), false);
                panel.rectTransform.anchorMin = new Vector2(0, y0);
                panel.rectTransform.anchorMax = new Vector2(1, y1);
                panel.rectTransform.offsetMin = panel.rectTransform.offsetMax = Vector2.zero;
            }
            Dark(0f, 0.3f, 1f);
            Dark(0.3f, 0.32f, 0.7f);
            Dark(0.66f, 0.68f, 0.7f);
            Dark(0.68f, 1f, 1f);
            return group;
        }

        /// <summary>Blick durch den Türspalt des Schranks.</summary>
        CanvasGroup BuildHiding(Transform canvas)
        {
            var group = BuildFull(canvas, "Versteck", new Color(0, 0, 0, 0));
            void Dark(float x0, float x1, float alpha)
            {
                var panel = UIFactory.Panel("Tuer", group.transform, new Color(0.004f, 0.003f, 0.003f, alpha), false);
                panel.rectTransform.anchorMin = new Vector2(x0, 0);
                panel.rectTransform.anchorMax = new Vector2(x1, 1);
                panel.rectTransform.offsetMin = panel.rectTransform.offsetMax = Vector2.zero;
            }
            Dark(0f, 0.4f, 1f);
            Dark(0.4f, 0.41f, 0.7f);
            Dark(0.59f, 0.6f, 0.7f);
            Dark(0.6f, 1f, 1f);
            return group;
        }

        public void SetHiding(bool value, bool low = false)
        {
            hiding.alpha = value && !low ? 1 : 0;
            hidingLow.alpha = value && low ? 1 : 0;
        }

        public IEnumerator FadeIn(float seconds) => FadeTo(fade, 0, seconds);

        /// <summary>Die Zeilen nach dem Ende, eine nach der anderen. Mit [E] geht es schneller.</summary>
        public IEnumerator Epilogue(string[] lines)
        {
            epilogue.alpha = 1;
            var all = string.Join("\n\n", lines);
            epilogueText.text = all;
            for (int shown = 0; shown <= lines.Length; shown++)
            {
                // Alles steht schon unsichtbar da, damit beim Einblenden nichts springt.
                var parts = new string[lines.Length];
                for (int i = 0; i < lines.Length; i++) parts[i] = i < shown ? lines[i] : "<alpha=#00>" + lines[i] + "<alpha=#FF>";
                epilogueText.text = string.Join("\n\n", parts);
                yield return Pause(shown < lines.Length ? (shown == 0 ? 0.3f : 1.2f + lines[shown - 1].Length * 0.035f) : 6f);
            }
            yield return FadeTo(epilogue, 0, 2f);
        }

        static IEnumerator Pause(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                if (t > 0.25f && KeyBinds.Down(KeyBinds.Bind.Interact)) yield break;
                yield return null;
            }
        }

        // ---- Laufzeit ----

        void Update()
        {
            content.alpha = thoughtHost.alpha = GameState.Blocked || GameState.Overlay ? 0 : 1;
            crosshair.enabled = GameSettings.Crosshair.On && !GameState.Seated && !GameState.PhoneOpen && !GameState.Ended
                && !GameState.Hidden && !GameState.Driving && !GameState.Puzzle;
            promptKey.text = $"<b>{KeyBinds.Name(KeyBinds.Bind.Interact)}</b>";

            var story = StoryDirector.Instance;
            float left = story != null ? story.Countdown : 0;
            bool ticking = left > 0 && !GameState.Ended;
            countdownGroup.alpha = ticking ? 1 : 0;
            if (ticking)
            {
                int seconds = Mathf.CeilToInt(left);
                countdownText.text = $"<size=15><color=#c9ced8>CLEANER TRIFFT EIN IN</color></size>\n<b>{seconds / 60:00}:{seconds % 60:00}</b>";
            }

            string use = KeyBinds.Name(KeyBinds.Bind.Interact), phoneKey = KeyBinds.Name(KeyBinds.Bind.Phone);
            // Bei einem Rätsel steht die Bedienung immer da, auch ohne Hinweise.
            if (GameState.Puzzle && CloseView.Active != null) hint.text = CloseView.Help + "     ESC  Zurück";
            else if (GameState.Puzzle) hint.text = "";
            else if (GameState.Ended || GameState.Locked || !GameSettings.Hints.On) hint.text = "";
            else if (GameState.Driving)
                hint.text = $"{KeyBinds.Name(KeyBinds.Bind.Forward)}  Gas     {KeyBinds.Name(KeyBinds.Bind.Back)}  Bremse     {KeyBinds.Name(KeyBinds.Bind.Left)} / {KeyBinds.Name(KeyBinds.Bind.Right)}  Lenken     {phoneKey}  Handy     ESC  Pause";
            else if (GameState.Hidden) hint.text = $"{use}  Herauskommen     {phoneKey}  Handy";
            else if (GameState.Seated)
                hint.text = $"ESC  Aufstehen     {KeyBinds.Name(KeyBinds.Bind.LookBack)}  Über die Schulter schauen     {phoneKey}  Handy";
            else if (!GameState.PhoneOpen)
            {
                var lamp = Flashlight.Instance;
                string torch = lamp != null && lamp.Usable ? $"{KeyBinds.Name(KeyBinds.Bind.Torch)}  Lampe     " : "";
                hint.text = $"{KeyBinds.Walk()}  Gehen     {KeyBinds.Name(KeyBinds.Bind.Sneak)}  Schleichen     {torch}{use}  Benutzen     {phoneKey}  Handy     ESC  Pause";
            }
            else hint.text = $"1 – 3  Antworten     {phoneKey}  Handy weglegen";

            bool hasObjective = GameSettings.Objective.On && !string.IsNullOrEmpty(CurrentObjective) && !GameState.Ended;
            // Neue Notiz kurz deutlich, danach bleibt sie nur blass stehen.
            float wanted = !hasObjective ? 0f : Time.time - objectiveSince < 8f ? 0.95f : 0.38f;
            objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha, wanted, Time.deltaTime * 1.2f);
            hint.alpha = GameState.Seated ? 0.6f : 1f;
            Layout(GameState.Seated);
        }

        /// <summary>Am PC rücken Karten und Gedanken in die schmalen Ränder, damit der Bildschirm frei bleibt.</summary>
        void Layout(bool seated)
        {
            var card = (RectTransform)objectiveGroup.transform;
            card.anchoredPosition = seated ? new Vector2(16, -6) : new Vector2(32, -30);
            card.sizeDelta = new Vector2(520, 72);
            var note = (RectTransform)toastGroup.transform;
            note.anchoredPosition = seated ? new Vector2(-16, -6) : new Vector2(-32, -30);
            note.sizeDelta = new Vector2(460, seated ? 76 : 92);
            ((RectTransform)thoughtGroup.transform).anchoredPosition = new Vector2(0, seated ? -16 : 110);
        }

        public void SetPrompt(string text)
        {
            bool visible = !string.IsNullOrEmpty(text);
            promptGroup.alpha = visible ? 1 : 0;
            if (!visible || prompt.text == text) return;
            prompt.text = text;
            promptBox.sizeDelta = new Vector2(prompt.GetPreferredValues(text).x + 86, 52);
        }

        public void SetObjective(string text)
        {
            if (CurrentObjective != (text ?? "")) objectiveSince = Time.time;
            CurrentObjective = text ?? "";
            objective.text = CurrentObjective;
        }

        public void Think(string text, float seconds = 0)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (thoughtRoutine != null) StopCoroutine(thoughtRoutine);
            if (seconds <= 0) seconds = 2.2f + text.Length * 0.05f;
            thought.text = text;
            thoughtRoutine = StartCoroutine(ShowFor(thoughtGroup, seconds));
        }

        public void Toast(string text)
        {
            if (GameState.Ended) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toast.text = text;
            toastRoutine = StartCoroutine(ShowFor(toastGroup, 4.5f));
        }

        /// <summary>Kleiner Hinweis unten rechts nach einem Checkpoint.</summary>
        public void ShowSaved()
        {
            if (savedRoutine != null) StopCoroutine(savedRoutine);
            savedRoutine = StartCoroutine(ShowFor(savedGroup, 2.2f));
        }

        /// <summary>Man beugt sich zur Linse; "looked" läuft, sobald man hindurchsieht.</summary>
        public void OpenPeephole(Transform lens, System.Action looked)
        {
            var story = StoryDirector.Instance;
            bool someone = story != null && story.HasFlag("visitor") || Stalker.Instance != null && Stalker.Instance.IsAtDoor;
            var picture = someone && peepholeVisitor != null ? peepholeVisitor : peepholeImage;
            peephole.Show(picture != null ? (Texture)picture : ProceduralImages.Get("spion"));
            var player = FindAnyObjectByType<FirstPersonController>();
            peephole.Open(lens, player.playerCamera, looked);
        }

        /// <summary>Jetzt steht doch jemand davor (Schreckmoment, während man noch schaut).</summary>
        public void ShowPeepholeVisitor()
        {
            if (peepholeVisitor != null) peephole.Show(peepholeVisitor);
        }

        public bool ClosePeephole()
        {
            if (!GameState.Overlay) return false;
            if (GameState.Scare) return true;
            peephole.Close(false);
            return true;
        }

        /// <summary>Räumt Hinweise weg, bevor die Schicht endet.</summary>
        public void HideForEnding()
        {
            peephole.Close(true);
            if (thoughtRoutine != null) StopCoroutine(thoughtRoutine);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            thoughtGroup.alpha = toastGroup.alpha = promptGroup.alpha = countdownGroup.alpha = hiding.alpha = hidingLow.alpha = 0;
        }

        public IEnumerator FadeOut(float seconds) => FadeTo(fade, 1, seconds);

        static IEnumerator ShowFor(CanvasGroup group, float seconds)
        {
            yield return FadeTo(group, 1, 0.25f);
            yield return new WaitForSeconds(seconds);
            yield return FadeTo(group, 0, 0.6f);
        }

        static IEnumerator FadeTo(CanvasGroup group, float target, float duration)
        {
            float start = group.alpha;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / duration);
                yield return null;
            }
            group.alpha = target;
        }
    }
}
