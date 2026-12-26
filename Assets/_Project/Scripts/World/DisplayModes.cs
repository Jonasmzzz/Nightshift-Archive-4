using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Monitor, Fenstermodus, Auflösung und Bildwiederholrate. Wirkt nur im fertigen Spiel: im Editor gehört
    /// das Bild dem Game-Fenster.
    /// </summary>
    public static class DisplayModes
    {
        public const int Borderless = 0, Exclusive = 1, Window = 2;

        public static int Mode => Mathf.RoundToInt(GameSettings.WindowMode.Value);

        /// <summary>Auflösung des Bildschirms, auf dem das Fenster gerade liegt.</summary>
        public static Vector2Int Native
        {
            get
            {
                var screen = Screen.mainWindowDisplayInfo;
                return screen.width > 0 ? new Vector2Int(screen.width, screen.height)
                    : new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
            }
        }

        /// <summary>Was Windows für diesen Bildschirm eingestellt hat.</summary>
        public static int DesktopHertz
        {
            get
            {
                var rate = Screen.mainWindowDisplayInfo.refreshRate;
                if (rate.denominator == 0 || rate.numerator == 0) rate = Screen.currentResolution.refreshRateRatio;
                return Mathf.RoundToInt((float)rate.value);
            }
        }

        public static List<Vector2Int> Sizes()
        {
            var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height))
                .Where(s => s.x >= 1280 && s.y >= 720).Distinct().ToList();
            if (!sizes.Contains(Native)) sizes.Add(Native);
            return sizes.OrderBy(s => s.x * 10000 + s.y).ToList();
        }

        public static Vector2Int Size
        {
            get
            {
                var saved = new Vector2Int(Mathf.RoundToInt(GameSettings.Width.Value), Mathf.RoundToInt(GameSettings.Height.Value));
                return Sizes().Contains(saved) ? saved : Native;
            }
        }

        /// <summary>Die Bildwiederholraten, die der Bildschirm bei der gewählten Auflösung kann.</summary>
        public static List<int> Rates()
        {
            var size = Size;
            var rates = Screen.resolutions.Where(r => r.width == size.x && r.height == size.y)
                .Select(r => Mathf.RoundToInt((float)r.refreshRateRatio.value)).Distinct().OrderBy(r => r).ToList();
            if (rates.Count == 0) rates.Add(DesktopHertz);
            return rates;
        }

        /// <summary>Ohne eigene Wahl die höchste.</summary>
        public static int Hertz
        {
            get
            {
                var rates = Rates();
                int saved = Mathf.RoundToInt(GameSettings.RefreshRate.Value);
                return rates.Contains(saved) ? saved : rates[rates.Count - 1];
            }
        }

        public static List<DisplayInfo> Monitors()
        {
            var list = new List<DisplayInfo>();
            Screen.GetDisplayLayout(list);
            return list;
        }

        public static int CurrentMonitor(List<DisplayInfo> monitors)
        {
            var now = Screen.mainWindowDisplayInfo;
            int index = monitors.FindIndex(m => m.name == now.name && m.workArea.Equals(now.workArea));
            return Mathf.Max(0, index);
        }

        public static void MoveTo(DisplayInfo monitor)
        {
            if (Application.isEditor) return;
            var move = Screen.MoveMainWindowTo(monitor, Vector2Int.zero);
            if (move != null) move.completed += _ => Apply();
        }

        public static void Apply()
        {
            if (Application.isEditor) return;
            var mode = Mode == Exclusive ? FullScreenMode.ExclusiveFullScreen
                : Mode == Window ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            var size = Mode == Borderless ? Native : Size;
            var rate = Screen.currentResolution.refreshRateRatio;
            if (Mode == Exclusive)
            {
                int wanted = Hertz;
                foreach (var r in Screen.resolutions)
                    if (r.width == size.x && r.height == size.y && Mathf.RoundToInt((float)r.refreshRateRatio.value) == wanted)
                        rate = r.refreshRateRatio;
            }

            bool same = Screen.width == size.x && Screen.height == size.y && Screen.fullScreenMode == mode
                && (Mode != Exclusive || Mathf.Approximately((float)rate.value, (float)Screen.currentResolution.refreshRateRatio.value));
            if (!same) Screen.SetResolution(size.x, size.y, mode, rate);
        }
    }
}
