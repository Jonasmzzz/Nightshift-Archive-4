using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// "Quersumme", ein eigenes kleines Spiel: Zahlen fallen einzeln in den Schacht. Was nebeneinander oder
    /// übereinander genau 10 ergibt, verschwindet, und darüber rutscht alles nach.
    /// </summary>
    public class SumGameApp
    {
        public const string Key = "sum";

        readonly DesktopOS os;

        public SumGameApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow(Key, "Quersumme", 560, 590, out bool created, UISprites.Blocks, "#2f6f8a");
            if (created) window.Content.gameObject.AddComponent<SumGameView>().Build(os);
        }
    }

    public class SumGameView : MonoBehaviour
    {
        const int Columns = 6, Rows = 9, Target = 10;
        const float Cell = 52f;

        static readonly string[] Colors =
            { "#3f7fc4", "#3b9079", "#6d7a3c", "#a8802f", "#c1663f", "#a8433c", "#a64d6e", "#8a5fc0", "#5663b8" };

        DesktopOS os;
        readonly int[,] board = new int[Columns, Rows];   // 0 = leer, Zeile 0 ist oben
        readonly Image[,] tiles = new Image[Columns, Rows];
        readonly TextMeshProUGUI[,] numbers = new TextMeshProUGUI[Columns, Rows];
        readonly List<Vector2Int> flashing = new List<Vector2Int>();
        TextMeshProUGUI score, best, next, info, whisper, startText;
        Image nextTile;

        bool running, haunted;
        int column, row, value, upcoming, points, removed, chain;
        float timer, flash, message;

        public void Build(DesktopOS system)
        {
            os = system;
            var content = (RectTransform)transform;

            var well = UIFactory.Panel("Schacht", content, PcTheme.Side, false).Rounded(10);
            well.rectTransform.Place(0, 1, 16, -14, Columns * Cell + 12, Rows * Cell + 12);
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
            {
                var tile = UIFactory.Panel("Feld", well.transform, PcTheme.Card, false).Rounded(8);
                tile.rectTransform.Place(0, 1, 7 + x * Cell, -7 - y * Cell, Cell - 3, Cell - 3);
                var number = UIFactory.Text(tile.transform, "", 27, Color.white, TextAlignmentOptions.Center);
                number.rectTransform.Stretch();
                number.fontStyle = FontStyles.Bold;
                tiles[x, y] = tile;
                numbers[x, y] = number;
            }
            whisper = UIFactory.Text(well.transform, "", 58, UIFactory.Hex("#ff4a3d"), TextAlignmentOptions.Center);
            whisper.rectTransform.Stretch();
            whisper.fontStyle = FontStyles.Bold;

            Label(content, "Punkte", -14);
            score = Value(content, -36);
            Label(content, "Bestwert", -80);
            best = Value(content, -102);
            Label(content, "Als Nächstes", -146);
            nextTile = UIFactory.Panel("Naechste", content, PcTheme.Card, false).Rounded(8);
            nextTile.rectTransform.Place(1, 1, -84, -170, Cell, Cell);
            next = UIFactory.Text(nextTile.transform, "", 27, Color.white, TextAlignmentOptions.Center);
            next.rectTransform.Stretch();

            var left = Press(content, "◄", -84, () => Shift(-1));
            left.name = "Button Links";
            ((RectTransform)left.transform).Place(1, 1, -114, -234, 86, 46);
            var right = Press(content, "►", 0, () => Shift(1));
            right.name = "Button Rechts";
            ((RectTransform)right.transform).Place(1, 1, -20, -234, 86, 46);
            var drop = Press(content, "Fallen lassen", 0, Drop);
            ((RectTransform)drop.transform).Place(1, 1, -20, -288, 180, 46);
            var start = Press(content, "Start", 0, Restart);
            start.name = "Button Start";
            ((RectTransform)start.transform).Place(1, 1, -20, -342, 180, 46);
            startText = start.GetComponentInChildren<TextMeshProUGUI>();

            info = UIFactory.Text(content,
                "Genau <b>10</b> nebeneinander oder übereinander löscht die Zahlen.\n\nPfeiltasten bewegen, Leertaste lässt fallen. Jede gelöschte Zahl bringt mBTC.",
                14, PcTheme.Muted, TextAlignmentOptions.TopLeft);
            info.rectTransform.Place(1, 1, -20, -396, 180, 120);

            upcoming = Roll();
            Draw();
        }

        void Label(RectTransform parent, string text, float y)
        {
            var label = UIFactory.Text(parent, text, 14, PcTheme.Muted, TextAlignmentOptions.TopRight);
            label.rectTransform.Place(1, 1, -20, y, 180, 20);
        }

        TextMeshProUGUI Value(RectTransform parent, float y)
        {
            var text = UIFactory.Text(parent, "0", 30, PcTheme.Text, TextAlignmentOptions.TopRight);
            text.rectTransform.Place(1, 1, -20, y, 180, 38);
            return text;
        }

        static Button Press(RectTransform parent, string label, float x, System.Action action) =>
            UIFactory.Button(parent, label, PcTheme.Button, PcTheme.Text, 18, action);

        /// <summary>Kleine Zahlen kommen öfter, sonst verstopft der Schacht sofort.</summary>
        static int Roll()
        {
            int roll = Random.Range(0, 100);
            return roll < 14 ? 1 : roll < 28 ? 2 : roll < 42 ? 3 : roll < 56 ? 4 : roll < 70 ? 5
                : roll < 79 ? 6 : roll < 87 ? 7 : roll < 94 ? 8 : 9;
        }

        void Restart()
        {
            System.Array.Clear(board, 0, board.Length);
            flashing.Clear();
            points = removed = 0;
            running = true;
            Spawn();
        }

        void Spawn()
        {
            column = Columns / 2 - 1 + Random.Range(0, 2);
            row = 0;
            value = upcoming;
            upcoming = Roll();
            chain = 0;
            timer = 0;
            if (board[column, 0] != 0)
            {
                running = false;
                value = 0;
                AudioManager.Play("error", 0.4f);
            }
            Draw();
        }

        bool Falling => running && value != 0 && flashing.Count == 0;

        void Shift(int direction)
        {
            if (!Falling) return;
            int to = column + direction;
            if (to < 0 || to >= Columns || board[to, row] != 0) return;
            column = to;
            AudioManager.Play("key", 0.25f);
            Draw();
        }

        void Drop()
        {
            if (!Falling) return;
            while (row + 1 < Rows && board[column, row + 1] == 0) row++;
            Land();
        }

        void Step()
        {
            if (row + 1 < Rows && board[column, row + 1] == 0)
            {
                row++;
                Draw();
            }
            else Land();
        }

        void Land()
        {
            board[column, row] = value;
            value = 0;
            AudioManager.Play("click", 0.8f);   // nicht "tap": das ist der Finger an der Scheibe
            Resolve();
        }

        /// <summary>Sucht lückenlose Reihen und Spalten, die genau 10 ergeben.</summary>
        void Resolve()
        {
            flashing.Clear();
            var marked = new bool[Columns, Rows];
            void Scan(int x, int y, int dx, int dy)
            {
                int sum = 0, length = 0;
                while (x + dx * length < Columns && y + dy * length < Rows)
                {
                    int number = board[x + dx * length, y + dy * length];
                    if (number == 0) return;
                    sum += number;
                    length++;
                    if (sum > Target) return;
                    if (sum != Target || length < 2) continue;
                    for (int i = 0; i < length; i++) marked[x + dx * i, y + dy * i] = true;
                    return;
                }
            }
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
            {
                Scan(x, y, 1, 0);
                Scan(x, y, 0, 1);
            }
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
                if (marked[x, y]) flashing.Add(new Vector2Int(x, y));

            if (flashing.Count == 0)
            {
                Spawn();
                return;
            }
            chain++;
            flash = 0.28f;
            AudioManager.Play("coin", 0.4f, 1f + chain * 0.12f);
            Draw();
        }

        void Clear()
        {
            foreach (var p in flashing) board[p.x, p.y] = 0;
            removed += flashing.Count;
            points += flashing.Count * 10 * chain;
            os.Wallet.Earn(flashing.Count * chain);
            os.Wallet.best = Mathf.Max(os.Wallet.best, points);
            flashing.Clear();

            for (int x = 0; x < Columns; x++)
            {
                int free = Rows - 1;
                for (int y = Rows - 1; y >= 0; y--)
                {
                    if (board[x, y] == 0) continue;
                    int number = board[x, y];
                    board[x, y] = 0;
                    board[x, free--] = number;
                }
            }

            // Einmal in der Nacht steht da etwas, das nicht zum Spiel gehört.
            if (!haunted && points >= 150 && os.Story.HasFlag("act2"))
            {
                haunted = true;
                message = 1.3f;
                AudioManager.Play("whisper", 0.8f);
            }
            Resolve();
        }

        void Draw()
        {
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
            {
                bool piece = running && value != 0 && x == column && y == row;
                int number = piece ? value : board[x, y];
                tiles[x, y].color = number == 0 ? PcTheme.Card : UIFactory.Hex(Colors[number - 1]);
                numbers[x, y].text = number == 0 ? "" : number.ToString();
            }
            foreach (var p in flashing) tiles[p.x, p.y].color = Color.white;
            score.text = points.ToString();
            best.text = os.Wallet.best.ToString();
            next.text = upcoming.ToString();
            nextTile.color = UIFactory.Hex(Colors[upcoming - 1]);
            startText.text = running ? "Neu anfangen" : removed > 0 || points > 0 ? "Noch einmal" : "Start";
        }

        void Update()
        {
            if (message > 0) message -= Time.deltaTime;
            whisper.text = message > 0 ? "SIEH\nHINTER\nDICH" : "";

            // Ohne Blick auf den Bildschirm steht das Spiel.
            if (!os.Usable(transform)) return;
            var keys = Keyboard.current;
            if (keys != null && running)
            {
                // Sonst drückt die Leertaste den zuletzt angeklickten Knopf noch einmal.
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) Shift(-1);
                if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) Shift(1);
                if (keys.spaceKey.wasPressedThisFrame) Drop();
            }

            if (flashing.Count > 0)
            {
                flash -= Time.deltaTime;
                if (flash <= 0) Clear();
                return;
            }
            if (!running) return;
            bool fast = keys != null && (keys.downArrowKey.isPressed || keys.sKey.isPressed);
            timer += Time.deltaTime;
            float interval = fast ? 0.07f : Mathf.Max(0.24f, 0.75f - removed * 0.008f);
            if (timer < interval) return;
            timer = 0;
            Step();
        }
    }
}
