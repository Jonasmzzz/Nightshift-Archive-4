using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Der Ordner "Spiele": vier kleine Spiele, wie man sie kennt, jedes in seinem Fenster.</summary>
    public class ArcadeApp
    {
        public const string Key = "games";

        readonly DesktopOS os;

        public ArcadeApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow(Key, "Spiele", 520, 420, out bool created, UISprites.Blocks, "#2f6f8a");
            if (!created) return;

            Entry(window.Content, 0, "Kistenstapel", "Fallende Teile drehen, Reihen voll machen.",
                () => Start<BlocksGame>("Kistenstapel"));
            Entry(window.Content, 1, "Kabelwurm", "Fressen, wachsen, sich nicht selbst beißen.",
                () => Start<SnakeGame>("Kabelwurm"));
            Entry(window.Content, 2, "Wanzensuche", "Zahlen lesen, keine Wanze aufdecken.",
                () => Start<BugsGame>("Wanzensuche"));
            Entry(window.Content, 3, "Mauerbrecher", "Ball halten, Steine abräumen.",
                () => Start<BrickGame>("Mauerbrecher"));
        }

        void Entry(RectTransform content, int index, string name, string text, System.Action open)
        {
            var card = UIFactory.Panel("Spiel " + name, content, PcTheme.Card, false).Rounded(10);
            card.rectTransform.Place(0.5f, 1, 0, -12 - index * 86, 488, 78);
            var title = PcTheme.Line(card.transform, $"<b>{name}</b>", 19, PcTheme.Text);
            title.rectTransform.Place(0, 1, 16, -12, 320, 28);
            var info = PcTheme.Line(card.transform, text, 14, PcTheme.Muted);
            info.rectTransform.Place(0, 1, 16, -44, 330, 22);
            var button = UIFactory.Button(card.transform, "Spielen", PcTheme.Button, PcTheme.Text, 16, open);
            button.name = "Button Spielen " + name;
            ((RectTransform)button.transform).Place(1, 0.5f, -14, 0, 120, 42);
        }

        public void Start<T>(string title) where T : ArcadeGame
        {
            var window = os.OpenWindow("game_" + title, title, 560, 590, out bool created, UISprites.Blocks, "#2f6f8a");
            if (created) window.Content.gameObject.AddComponent<T>().Build(os, title);
        }
    }

    /// <summary>
    /// Gemeinsamer Rahmen: Punkte, Bestwert, Startknopf und das Spielfeld. Das Spiel steht, solange man
    /// nicht auf den Bildschirm sieht oder ein anderes Fenster vorn liegt.
    /// </summary>
    public abstract class ArcadeGame : MonoBehaviour
    {
        protected const float FieldWidth = 528, FieldHeight = 432;

        protected DesktopOS os;
        protected RectTransform field;
        protected int Points;
        protected bool Running;

        string id;
        TextMeshProUGUI score, message, hint, startLabel;

        protected abstract string Help { get; }
        protected abstract void BuildField();
        protected abstract void NewRound();
        protected abstract void Tick(Keyboard keys);

        public void Build(DesktopOS system, string title)
        {
            os = system;
            id = title;
            var content = (RectTransform)transform;

            score = UIFactory.Text(content, "", 18, PcTheme.Text, TextAlignmentOptions.MidlineLeft);
            score.rectTransform.Place(0, 1, 18, -8, 360, 38);
            var start = UIFactory.Button(content, "Start", PcTheme.Good, Color.white, 17, Restart);
            start.name = "Button Start";
            ((RectTransform)start.transform).Place(1, 1, -16, -8, 140, 38);
            startLabel = start.GetComponentInChildren<TextMeshProUGUI>();

            var back = UIFactory.Panel("Spielfeld", content, UIFactory.Hex("#0b0f16"), false);
            back.rectTransform.Place(0.5f, 1, 0, -54, FieldWidth, FieldHeight);
            back.gameObject.AddComponent<RectMask2D>();
            field = back.rectTransform;
            hint = UIFactory.Text(content, Help, 14, PcTheme.Muted, TextAlignmentOptions.Center);
            hint.rectTransform.Place(0.5f, 0, 0, 6, 530, 40);

            BuildField();
            message = UIFactory.Text(field, "", 34, PcTheme.Text, TextAlignmentOptions.Center);
            message.rectTransform.Stretch(20, 20, 20, 20);
            message.fontStyle = FontStyles.Bold;
            Score(0);
        }

        void Restart()
        {
            Points = 0;
            Running = true;
            message.text = "";
            message.color = PcTheme.Text;
            Score(0);
            NewRound();
        }

        protected void Score(int add)
        {
            Points += add;
            int best = os.Wallet.Best(id, Points);
            score.text = $"<b>{Points}</b> Punkte     <color=#8d9bb3>Bestwert {best}</color>";
        }

        protected void Finish(string text)
        {
            Running = false;
            Say(text, PcTheme.Text);
        }

        protected void Say(string text, Color color)
        {
            message.transform.SetAsLastSibling();
            message.color = color;
            message.text = text;
        }

        protected virtual void Update()
        {
            startLabel.text = Running ? "Neu anfangen" : "Start";
            if (!Running || !os.Usable(transform)) return;
            // Sonst drücken Leertaste und Enter den zuletzt angeklickten Knopf noch einmal.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (Keyboard.current != null) Tick(Keyboard.current);
        }

        /// <summary>Ein Kästchen im Spielfeld, von oben links gezählt.</summary>
        protected Image Block(float x, float y, float width, float height, Color color, float radius = 4)
        {
            var block = UIFactory.Panel("Block", field, color, false).Rounded(radius);
            block.rectTransform.Place(0, 1, x, -y, width, height);
            return block;
        }
    }
}
