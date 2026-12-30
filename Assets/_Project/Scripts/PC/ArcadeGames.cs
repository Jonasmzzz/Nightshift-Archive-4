using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    // ================================================================ Fallende Teile

    /// <summary>"Blocks": Teile fallen, man dreht und schiebt sie, volle Reihen verschwinden.</summary>
    public class BlocksGame : ArcadeGame
    {
        const int Columns = 9, Rows = 15;
        const float Cell = 28f, Left = 98f, Top = 6f;

        /// <summary>Eigener Satz von Teilen: auch Zweier, Dreier und ein U.</summary>
        static readonly Vector2Int[][] Shapes =
        {
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) },
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) },
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) },
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1) },
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(1, 1) },
            new[] { new Vector2Int(0, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) },
        };

        static readonly string[] Colors = { "#c98f3f", "#3f9d8a", "#b5524a", "#7a6bc4", "#5a8a3c", "#3f7fc4", "#a64d80" };

        readonly int[,] board = new int[Columns, Rows];   // 0 = leer
        readonly Image[,] tiles = new Image[Columns, Rows];
        readonly Image[] preview = new Image[6];
        Vector2Int[] piece;
        Vector2Int at;
        int kind, next, lines;
        float timer, flash;
        bool haunted;

        protected override string Help => "← → schieben   ↑ drehen   ↓ schneller   Leertaste fallen lassen";

        protected override void BuildField()
        {
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
                tiles[x, y] = Block(Left + x * Cell, Top + y * Cell, Cell - 2, Cell - 2, PcTheme.Card);
            var label = UIFactory.Text(field, "Als Nächstes", 14, PcTheme.Muted, TextAlignmentOptions.TopLeft);
            label.rectTransform.Place(0, 1, 378, -16, 130, 22);
            for (int i = 0; i < preview.Length; i++) preview[i] = Block(0, 0, 22, 22, Color.white);
            next = Random.Range(0, Shapes.Length);
            foreach (var p in preview) p.enabled = false;
        }

        protected override void NewRound()
        {
            System.Array.Clear(board, 0, board.Length);
            lines = 0;
            Spawn();
        }

        void Spawn()
        {
            kind = next;
            next = Random.Range(0, Shapes.Length);
            piece = (Vector2Int[])Shapes[kind].Clone();
            at = new Vector2Int(Columns / 2 - 1, 0);
            timer = 0;
            bool fits = Fits(piece, at);
            Draw();
            if (!fits) Finish("Voll.");
        }

        bool Fits(Vector2Int[] shape, Vector2Int position)
        {
            foreach (var c in shape)
            {
                var p = c + position;
                if (p.x < 0 || p.x >= Columns || p.y < 0 || p.y >= Rows || board[p.x, p.y] != 0) return false;
            }
            return true;
        }

        bool Shift(int dx, int dy)
        {
            var to = at + new Vector2Int(dx, dy);
            if (!Fits(piece, to)) return false;
            at = to;
            Draw();
            return true;
        }

        void Rotate()
        {
            var turned = new Vector2Int[piece.Length];
            int minX = int.MaxValue, minY = int.MaxValue;
            for (int i = 0; i < piece.Length; i++)
            {
                turned[i] = new Vector2Int(-piece[i].y, piece[i].x);
                minX = Mathf.Min(minX, turned[i].x);
                minY = Mathf.Min(minY, turned[i].y);
            }
            for (int i = 0; i < turned.Length; i++) turned[i] -= new Vector2Int(minX, minY);
            // An der Wand ein Stück zur Seite rücken.
            foreach (int kick in new[] { 0, -1, 1, -2 })
            {
                if (!Fits(turned, at + new Vector2Int(kick, 0))) continue;
                piece = turned;
                at.x += kick;
                AudioManager.Play("key", 0.25f);
                Draw();
                return;
            }
        }

        void Land()
        {
            foreach (var c in piece) board[c.x + at.x, c.y + at.y] = kind + 1;
            AudioManager.Play("click", 0.8f);   // nicht "tap": das ist der Finger an der Scheibe

            int full = 0;
            for (int y = Rows - 1; y >= 0; y--)
            {
                bool all = true;
                for (int x = 0; x < Columns; x++) all &= board[x, y] != 0;
                if (!all) continue;
                full++;
                for (int row = y; row >= 0; row--)
                for (int x = 0; x < Columns; x++)
                    board[x, row] = row > 0 ? board[x, row - 1] : 0;
                y++;   // dieselbe Zeile noch einmal prüfen
            }
            if (full > 0)
            {
                lines += full;
                os.Wallet.Earn(full * 2);
                Score(full == 1 ? 100 : full == 2 ? 300 : full == 3 ? 600 : 1000);
                AudioManager.Play("coin", 0.5f);
                // Einmal in der Nacht steht da etwas, das nicht zum Spiel gehört.
                if (!haunted && lines >= 3 && os.Story.HasFlag("act2"))
                {
                    haunted = true;
                    flash = 1.3f;
                    AudioManager.Play("whisper", 0.8f);
                    Say("SIEH\nHINTER\nDICH", PcTheme.Bad);
                }
            }
            Spawn();
        }

        void Draw()
        {
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
                tiles[x, y].color = board[x, y] == 0 ? PcTheme.Card : UIFactory.Hex(Colors[board[x, y] - 1]);
            foreach (var c in piece)
            {
                var p = c + at;
                if (p.x >= 0 && p.x < Columns && p.y >= 0 && p.y < Rows && board[p.x, p.y] == 0)
                    tiles[p.x, p.y].color = UIFactory.Hex(Colors[kind]);
            }
            for (int i = 0; i < preview.Length; i++)
            {
                preview[i].enabled = i < Shapes[next].Length;
                if (!preview[i].enabled) continue;
                preview[i].color = UIFactory.Hex(Colors[next]);
                preview[i].rectTransform.anchoredPosition = new Vector2(382 + Shapes[next][i].x * 24, -44 - Shapes[next][i].y * 24);
            }
        }

        protected override void Update()
        {
            if (flash > 0)
            {
                flash -= Time.deltaTime;
                if (flash <= 0 && Running) Say("", PcTheme.Text);
            }
            base.Update();
        }

        protected override void Tick(Keyboard keys)
        {
            if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) Shift(-1, 0);
            if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) Shift(1, 0);
            if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) Rotate();
            if (keys.spaceKey.wasPressedThisFrame)
            {
                while (Shift(0, 1)) { }
                Land();
                return;
            }
            bool fast = keys.downArrowKey.isPressed || keys.sKey.isPressed;
            timer += Time.deltaTime;
            if (timer < (fast ? 0.05f : Mathf.Max(0.16f, 0.7f - lines * 0.025f))) return;
            timer = 0;
            if (!Shift(0, 1)) Land();
        }
    }

    // ================================================================ Schlange

    /// <summary>"Snake": die Schlange, die mit jedem Bissen länger wird.</summary>
    public class SnakeGame : ArcadeGame
    {
        const int Columns = 22, Rows = 18;
        const float Cell = 24f;

        readonly Image[,] tiles = new Image[Columns, Rows];
        readonly List<Vector2Int> body = new List<Vector2Int>();
        Vector2Int heading, wanted, food;
        float timer;

        static readonly Color Ground = UIFactory.Hex("#172131");

        protected override string Help => "Pfeiltasten oder WASD steuern. Nicht an den Rand und nicht in dich selbst.";

        protected override void BuildField()
        {
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
                tiles[x, y] = Block(x * Cell + 1, y * Cell + 1, Cell - 2, Cell - 2, Ground);
        }

        protected override void NewRound()
        {
            body.Clear();
            for (int i = 0; i < 3; i++) body.Add(new Vector2Int(6 - i, Rows / 2));
            heading = wanted = Vector2Int.right;
            timer = 0;
            Feed();
            Draw();
        }

        void Feed()
        {
            do food = new Vector2Int(Random.Range(0, Columns), Random.Range(0, Rows));
            while (body.Contains(food));
        }

        void Draw()
        {
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
                tiles[x, y].color = Ground;
            for (int i = 0; i < body.Count; i++)
                tiles[body[i].x, body[i].y].color = i == 0 ? UIFactory.Hex("#b8f27a") : UIFactory.Hex("#5da83c");
            tiles[food.x, food.y].color = UIFactory.Hex("#e0626a");
        }

        protected override void Tick(Keyboard keys)
        {
            Turn(keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame, Vector2Int.down);
            Turn(keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame, Vector2Int.up);
            Turn(keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame, Vector2Int.left);
            Turn(keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame, Vector2Int.right);

            timer += Time.deltaTime;
            if (timer < Mathf.Max(0.07f, 0.15f - body.Count * 0.0015f)) return;
            timer = 0;
            heading = wanted;
            var head = body[0] + heading;
            bool eats = head == food;
            if (!eats) body.RemoveAt(body.Count - 1);
            if (head.x < 0 || head.y < 0 || head.x >= Columns || head.y >= Rows || body.Contains(head))
            {
                AudioManager.Play("error", 0.4f);
                Finish("Vorbei.");
                return;
            }
            body.Insert(0, head);
            if (eats)
            {
                os.Wallet.Earn(1);
                Score(10);
                AudioManager.Play("coin", 0.35f);
                Feed();
            }
            Draw();
        }

        /// <summary>Nie direkt umkehren.</summary>
        void Turn(bool pressed, Vector2Int direction)
        {
            if (pressed && direction != -heading) wanted = direction;
        }
    }

    // ================================================================ Minensuchen

    /// <summary>"Minesweeper": Die Zahl sagt, wie viele Minen angrenzen. Linksklick deckt auf, Rechtsklick merkt vor.</summary>
    public class MinesGame : ArcadeGame
    {
        class Spot : MonoBehaviour, IPointerClickHandler
        {
            public System.Action<bool> clicked;

            public void OnPointerClick(PointerEventData e) => clicked(e.button == PointerEventData.InputButton.Right);
        }

        const int Size = 10, Bugs = 14;
        const float Cell = 42f, Left = 54f, Top = 6f;

        static readonly string[] Inks =
            { "#7fb8ff", "#7fe09a", "#ffb347", "#d89cff", "#ff7a70", "#7fe0e0", "#ffffff", "#ffffff" };

        readonly Image[,] tiles = new Image[Size, Size];
        readonly TextMeshProUGUI[,] marks = new TextMeshProUGUI[Size, Size];
        readonly bool[,] bug = new bool[Size, Size], open = new bool[Size, Size], flag = new bool[Size, Size];
        bool planted;
        int opened;

        protected override string Help => "Linksklick deckt auf, Rechtsklick setzt eine Markierung. 14 Minen sind versteckt.";

        protected override void BuildField()
        {
            // Im ganzen Fenster merkt der Rechtsklick vor, statt vom Stuhl aufzustehen.
            var window = GetComponentInParent<DesktopWindow>();
            (window != null ? window.gameObject : gameObject).AddComponent<RightClickArea>();

            for (int x = 0; x < Size; x++)
            for (int y = 0; y < Size; y++)
            {
                int cx = x, cy = y;
                var tile = Block(Left + x * Cell, Top + y * Cell, Cell - 2, Cell - 2, PcTheme.Button);
                tile.raycastTarget = true;
                tile.name = $"Feld {x} {y}";
                tile.gameObject.AddComponent<Spot>().clicked = right => Click(cx, cy, right);
                var mark = UIFactory.Text(tile.transform, "", 22, Color.white, TextAlignmentOptions.Center);
                mark.rectTransform.Stretch();
                mark.fontStyle = FontStyles.Bold;
                tiles[x, y] = tile;
                marks[x, y] = mark;
            }
        }

        protected override void NewRound()
        {
            System.Array.Clear(bug, 0, bug.Length);
            System.Array.Clear(open, 0, open.Length);
            System.Array.Clear(flag, 0, flag.Length);
            planted = false;
            opened = 0;
            Draw(false);
        }

        /// <summary>Erst nach dem ersten Klick verstecken, damit der nie trifft.</summary>
        void Plant(int safeX, int safeY)
        {
            int left = Bugs;
            while (left > 0)
            {
                int x = Random.Range(0, Size), y = Random.Range(0, Size);
                if (bug[x, y] || Mathf.Abs(x - safeX) <= 1 && Mathf.Abs(y - safeY) <= 1) continue;
                bug[x, y] = true;
                left--;
            }
            planted = true;
        }

        int Around(int x, int y)
        {
            int n = 0;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (x + dx >= 0 && x + dx < Size && y + dy >= 0 && y + dy < Size && bug[x + dx, y + dy]) n++;
            return n;
        }

        void Click(int x, int y, bool right)
        {
            if (!Running || open[x, y] || !os.Usable(transform)) return;
            if (right)
            {
                flag[x, y] = !flag[x, y];
                AudioManager.Play("key", 0.3f);
                Draw(false);
                return;
            }
            if (flag[x, y]) return;
            if (!planted) Plant(x, y);
            if (bug[x, y])
            {
                Draw(true);
                AudioManager.Play("error", 0.5f);
                Finish("Bumm.");
                return;
            }
            int before = opened;
            Open(x, y);
            AudioManager.Play("click", 0.8f);
            Score((opened - before) * 5);
            Draw(false);
            if (opened < Size * Size - Bugs) return;
            os.Wallet.Earn(25);
            Score(100);
            AudioManager.Play("coin", 0.6f);
            Finish("Sauber.");
        }

        void Open(int x, int y)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size || open[x, y] || bug[x, y]) return;
            open[x, y] = true;
            flag[x, y] = false;
            opened++;
            if (Around(x, y) != 0) return;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                Open(x + dx, y + dy);
        }

        void Draw(bool reveal)
        {
            for (int x = 0; x < Size; x++)
            for (int y = 0; y < Size; y++)
            {
                tiles[x, y].color = open[x, y] ? UIFactory.Hex("#111722") : PcTheme.Button;
                int n = open[x, y] ? Around(x, y) : 0;
                marks[x, y].text = n > 0 ? n.ToString() : flag[x, y] ? "!" : "";
                marks[x, y].color = n > 0 ? UIFactory.Hex(Inks[n - 1]) : PcTheme.Warn;
                if (!reveal || !bug[x, y]) continue;
                marks[x, y].text = "●";
                marks[x, y].color = PcTheme.Bad;
            }
        }

        protected override void Tick(Keyboard keys) { }
    }

    // ================================================================ Steine abräumen

    /// <summary>"Breaker": Schläger unten, Ball, eine Wand aus Steinen.</summary>
    public class BrickGame : ArcadeGame
    {
        const int Columns = 8, Rows = 5;
        const float Paddle = 92f, PaddleY = 404f, Ball = 12f;

        static readonly string[] Colors = { "#e0626a", "#e7a445", "#c9c24a", "#5da83c", "#4c9dff" };

        readonly Image[,] bricks = new Image[Columns, Rows];
        Image paddle, ball;
        TextMeshProUGUI lives;
        Vector2 position, velocity;   // Koordinaten von oben links, y nach unten
        float paddleX;
        Vector2 lastMouse;
        int left, balls, broken, wave;
        float wait;

        protected override string Help => "Maus oder ← → bewegt den Schläger. Drei Bälle.";

        protected override void BuildField()
        {
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
                bricks[x, y] = Block(8 + x * 64, 40 + y * 26, 60, 22, UIFactory.Hex(Colors[y]));
            paddle = Block((FieldWidth - Paddle) * 0.5f, PaddleY, Paddle, 12, PcTheme.Text, 6);
            ball = Block(FieldWidth * 0.5f, PaddleY - 20, Ball, Ball, Color.white, 6);
            lives = UIFactory.Text(field, "", 14, PcTheme.Muted, TextAlignmentOptions.TopRight);
            lives.rectTransform.Place(1, 1, -10, -10, 120, 22);
            paddleX = FieldWidth * 0.5f;
        }

        protected override void NewRound()
        {
            balls = 3;
            wave = 0;
            broken = 0;
            Wall();
            Serve();
        }

        void Wall()
        {
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
                bricks[x, y].gameObject.SetActive(true);
            left = Columns * Rows;
        }

        void Serve()
        {
            position = new Vector2(paddleX, PaddleY - Ball);
            velocity = new Vector2(Random.Range(-0.6f, 0.6f), -1f).normalized * (270f + wave * 35f);
            wait = 0.8f;
            lives.text = $"Bälle: {balls}";
            Place();
        }

        void Place()
        {
            paddle.rectTransform.anchoredPosition = new Vector2(paddleX - Paddle * 0.5f, -PaddleY);
            ball.rectTransform.anchoredPosition = new Vector2(position.x - Ball * 0.5f, -(position.y - Ball * 0.5f));
        }

        void Steer(Keyboard keys)
        {
            var mouse = Mouse.current;
            var canvas = field.GetComponentInParent<Canvas>().rootCanvas;
            if (mouse != null)
            {
                var screen = mouse.position.ReadValue();
                if ((screen - lastMouse).sqrMagnitude > 1f &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(field, screen, canvas.worldCamera, out var local))
                    paddleX = local.x - field.rect.xMin;
                lastMouse = screen;
            }
            if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) paddleX -= 430f * Time.deltaTime;
            if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) paddleX += 430f * Time.deltaTime;
            paddleX = Mathf.Clamp(paddleX, Paddle * 0.5f, FieldWidth - Paddle * 0.5f);
        }

        protected override void Tick(Keyboard keys)
        {
            Steer(keys);
            if (wait > 0)
            {
                wait -= Time.deltaTime;
                position.x = paddleX;
                Place();
                return;
            }
            // In kleinen Schritten, damit der Ball nichts überspringt.
            float time = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = 0; i < 4 && Running && wait <= 0; i++) Step(time / 4f);
            Place();
        }

        void Step(float time)
        {
            position += velocity * time;
            float r = Ball * 0.5f;
            if (position.x < r) { position.x = r; velocity.x = Mathf.Abs(velocity.x); }
            if (position.x > FieldWidth - r) { position.x = FieldWidth - r; velocity.x = -Mathf.Abs(velocity.x); }
            if (position.y < r) { position.y = r; velocity.y = Mathf.Abs(velocity.y); }

            // Am Schläger bestimmt die Trefferstelle den Winkel.
            if (velocity.y > 0 && position.y + r >= PaddleY && position.y + r <= PaddleY + 16
                && Mathf.Abs(position.x - paddleX) <= Paddle * 0.5f + r)
            {
                float offset = Mathf.Clamp((position.x - paddleX) / (Paddle * 0.5f), -1f, 1f);
                velocity = new Vector2(offset * 0.95f, -1f).normalized * velocity.magnitude;
                AudioManager.Play("click", 0.6f);
            }

            if (position.y > FieldHeight)
            {
                balls--;
                AudioManager.Play("error", 0.3f);
                if (balls <= 0) Finish("Vorbei.");
                else Serve();
                return;
            }

            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
            {
                if (!bricks[x, y].gameObject.activeSelf) continue;
                float bx = 8 + x * 64 + 30, by = 40 + y * 26 + 11;
                float dx = position.x - bx, dy = position.y - by;
                if (Mathf.Abs(dx) > 30 + r || Mathf.Abs(dy) > 11 + r) continue;
                // Dort abprallen, wo er am wenigsten tief drinsteckt.
                if ((30 + r - Mathf.Abs(dx)) < (11 + r - Mathf.Abs(dy))) velocity.x = Mathf.Sign(dx) * Mathf.Abs(velocity.x);
                else velocity.y = Mathf.Sign(dy) * Mathf.Abs(velocity.y);
                bricks[x, y].gameObject.SetActive(false);
                if (++broken % 3 == 0) os.Wallet.Earn(1);
                Score(10);
                AudioManager.Play("key", 0.4f);
                if (--left == 0)
                {
                    wave++;
                    AudioManager.Play("coin", 0.6f);
                    Wall();
                    Serve();
                }
                return;
            }
        }
    }
}
