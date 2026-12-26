using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Farben und wiederkehrende Bausteine der PC-Oberfläche.</summary>
    public static class PcTheme
    {
        public static readonly Color Window = UIFactory.Hex("#161d29");
        public static readonly Color TitleBar = UIFactory.Hex("#202a3a");
        public static readonly Color Side = UIFactory.Hex("#111722");
        public static readonly Color Card = UIFactory.Hex("#1e2736");
        public static readonly Color CardActive = UIFactory.Hex("#2c4466");
        public static readonly Color Button = UIFactory.Hex("#2d3a4e");
        public static readonly Color Accent = UIFactory.Hex("#4c9dff");
        public static readonly Color Good = UIFactory.Hex("#2f9366");
        public static readonly Color Warn = UIFactory.Hex("#e7a445");
        public static readonly Color Bad = UIFactory.Hex("#e0626a");
        public static readonly Color Text = UIFactory.Hex("#e8edf6");
        public static readonly Color Muted = UIFactory.Hex("#8d9bb3");

        /// <summary>Farbige Kachel mit weißem Symbol.</summary>
        public static Image Tile(Transform parent, Sprite icon, Color color, float size)
        {
            var tile = UIFactory.Panel("Tile", parent, color, false);
            tile.sprite = UISprites.Tile;
            tile.rectTransform.Place(0.5f, 0.5f, 0, 0, size, size);
            var shade = UIFactory.Icon(tile.transform, icon, new Color(0, 0, 0, 0.3f), size * 0.68f);
            shade.rectTransform.anchoredPosition = new Vector2(0, -size * 0.035f);
            UIFactory.Icon(tile.transform, icon, Color.white, size * 0.68f);
            return tile;
        }

        /// <summary>Runder Kreis mit Anfangsbuchstaben.</summary>
        public static Image Avatar(Transform parent, string name, float size)
        {
            var circle = UIFactory.Panel("Avatar", parent, ColorFor(name), false);
            circle.sprite = UISprites.Circle;
            circle.rectTransform.Place(0.5f, 0.5f, 0, 0, size, size);
            var letter = UIFactory.Text(circle.transform, string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpper(),
                size * 0.46f, Color.white, TextAlignmentOptions.Center);
            letter.rectTransform.Stretch();
            letter.fontStyle = FontStyles.Bold;
            return circle;
        }

        static readonly string[] AvatarColors = { "#3f7fc4", "#8a5fc0", "#c1663f", "#3b9079", "#a64d6e", "#6d7a3c" };

        public static Color ColorFor(string name)
        {
            int sum = 0;
            foreach (char c in name ?? "") sum = sum * 31 + c;
            return UIFactory.Hex(AvatarColors[(sum & 0x7fffffff) % AvatarColors.Length]);
        }

        public static TextMeshProUGUI Line(Transform parent, string content, float size, Color color)
        {
            var t = UIFactory.Text(parent, content, size, color, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }
    }
}
