using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Etwas aus dem Shop. "needs" ist ein Story-Flag, ab dem es angeboten wird.</summary>
    public class ShopItem
    {
        public string id, name, text, needs;
        public int price;
        public bool consumable;
    }

    /// <summary>
    /// Spielgeld (mBTC), Miner und Einkäufe auf dem PC. Alles hier steht im Spielstand (DesktopSave).
    /// Die Oberfläche liegt in MinerApp, HackApp und den Spielen (ArcadeApp).
    /// </summary>
    public class Wallet
    {
        public const float Ambient = 38f, Critical = 95f, Restart = 60f;

        public static readonly ShopItem[] Items =
        {
            new ShopItem { id = "alarm", price = 80, needs = "cameras", name = "Bewegungsalarm",
                text = "Piept, sobald er auf einer Kamera auftaucht, auch wenn kein Fenster offen ist." },
            new ShopItem { id = "automatik", price = 90, needs = "cameras", consumable = true, name = "Treppenlicht-Automatik",
                text = "Schaltet einmal das Licht ein, wenn er auf der Treppe steht. Verbraucht sich." },
            new ShopItem { id = "scharf", price = 50, needs = "cameras", name = "Bildverbesserung",
                text = "Doppelte Auflösung und weniger Rauschen auf den Kameras." },
            new ShopItem { id = "kamera", price = 90, needs = "cameras", name = "Eigene Kamera",
                text = "Zum Selbst-Aufstellen. Liegt danach in deiner Leiste: in die Hand nehmen, auf eine Fläche zeigen." },
            new ShopItem { id = "kuehler", price = 60, name = "Lüfterprofil",
                text = "Der Rechner wird beim Mining nur halb so schnell heiß." },
            new ShopItem { id = "rechenzeit", price = 120, name = "Gemietete Rechenzeit",
                text = "Doppelter Ertrag beim Mining. Läuft auf fremden Rechnern." },
            new ShopItem { id = "woerterbuch", price = 70, needs = "act2", name = "Umleitung",
                text = "Im Hack-Tool folgt dir die Rückverfolgung deutlich langsamer." },
        };

        public float coins;
        public bool mining;
        public float heat = Ambient;
        public int charges;                 // Ladungen der Treppenlicht-Automatik
        readonly Dictionary<string, int> scores = new Dictionary<string, int>();
        public readonly HashSet<string> Owned = new HashSet<string>();

        /// <summary>Nach Überhitzung läuft der Miner erst wieder, wenn der Rechner abgekühlt ist.</summary>
        public bool Throttled { get; private set; }

        public int Coins => (int)coins;

        public bool Has(string id) => Owned.Contains(id);

        public float PerSecond => Has("rechenzeit") ? 1.6f : 0.8f;

        public void Earn(float amount) => coins += amount;

        /// <summary>Merkt sich den Bestwert eines Spiels und gibt ihn zurück.</summary>
        public int Best(string game, int points)
        {
            scores.TryGetValue(game, out var best);
            if (points > best) scores[game] = best = points;
            return best;
        }

        public bool Buy(ShopItem item)
        {
            if (coins < item.price || !item.consumable && Has(item.id)) return false;
            coins -= item.price;
            if (item.id == "automatik") charges++;
            else Owned.Add(item.id);
            if (item.id == OwnCamera.Item) Inventory.Instance.Add(OwnCamera.Item);
            return true;
        }

        public bool SetMining(bool on)
        {
            if (on && Throttled) return false;
            mining = on;
            return true;
        }

        /// <summary>Gibt true zurück, wenn der Rechner gerade eben überhitzt ist.</summary>
        public bool Tick(float seconds)
        {
            float heating = (Has("rechenzeit") ? 1.25f : 1f) * (Has("kuehler") ? 0.5f : 1f);
            heat = Mathf.Clamp(heat + (mining ? heating : -2f) * seconds, Ambient, 100f);
            if (Throttled && heat <= Restart) Throttled = false;
            if (!mining) return false;
            coins += PerSecond * seconds;
            if (heat < Critical) return false;
            mining = false;
            Throttled = true;
            return true;
        }

        public void Capture(DesktopSave save)
        {
            save.coins = coins;
            save.mining = mining;
            save.heat = heat;
            save.charges = charges;
            foreach (var pair in scores) save.scores.Add(new ScoreSave { game = pair.Key, points = pair.Value });
            save.owned.AddRange(Owned);
        }

        public void Restore(DesktopSave save)
        {
            coins = save.coins;
            mining = save.mining;
            heat = Mathf.Max(Ambient, save.heat);
            charges = save.charges;
            scores.Clear();
            foreach (var s in save.scores) scores[s.game] = s.points;
            Owned.Clear();
            Owned.UnionWith(save.owned);
        }
    }
}
