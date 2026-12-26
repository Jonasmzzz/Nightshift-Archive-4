using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Miner und Laden in einem Fenster.</summary>
    public class MinerApp
    {
        public const string Key = "miner";

        readonly DesktopOS os;

        public MinerApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow(Key, "Schürfer", 620, 580, out bool created, UISprites.Coin, "#b5852f");
            if (created) window.Content.gameObject.AddComponent<MinerView>().Build(os);
        }
    }

    public class MinerView : MonoBehaviour
    {
        class Row
        {
            public ShopItem item;
            public RectTransform card;
            public Button button;
            public TextMeshProUGUI label;
        }

        DesktopOS os;
        GameObject minePage, shopPage;
        Button mineTab, shopTab, toggle;
        TextMeshProUGUI balance, big, rate, temperature, log, toggleText;
        RectTransform heatBar;
        Image heatFill;
        readonly List<Row> rows = new List<Row>();
        readonly Queue<string> lines = new Queue<string>();
        readonly System.Random random = new System.Random();
        float nextLine;
        bool shop;

        Wallet Wallet => os.Wallet;

        public void Build(DesktopOS system)
        {
            os = system;
            var content = (RectTransform)transform;

            mineTab = UIFactory.Button(content, "Schürfen", PcTheme.CardActive, PcTheme.Text, 17, () => Show(false));
            ((RectTransform)mineTab.transform).Place(0, 1, 16, -10, 140, 38);
            shopTab = UIFactory.Button(content, "Laden", PcTheme.Button, PcTheme.Text, 17, () => Show(true));
            ((RectTransform)shopTab.transform).Place(0, 1, 164, -10, 140, 38);
            balance = UIFactory.Text(content, "", 22, PcTheme.Warn, TextAlignmentOptions.MidlineRight);
            balance.rectTransform.Place(1, 1, -18, -10, 260, 38);

            var mine = UIFactory.Rect("Mine", content).Stretch(0, 0, 58, 0);
            minePage = mine.gameObject;
            big = UIFactory.Text(mine, "", 52, PcTheme.Text, TextAlignmentOptions.Center);
            big.rectTransform.Place(0.5f, 1, 0, -6, 560, 66);
            rate = UIFactory.Text(mine, "", 17, PcTheme.Muted, TextAlignmentOptions.Center);
            rate.rectTransform.Place(0.5f, 1, 0, -72, 560, 26);

            var back = UIFactory.Panel("Hitze", mine, PcTheme.Side, false).Rounded(8);
            back.rectTransform.Place(0.5f, 1, 0, -108, 580, 18);
            heatFill = UIFactory.Panel("Stand", back.transform, PcTheme.Good, false).Rounded(8);
            heatBar = heatFill.rectTransform;
            heatBar.Place(0, 0.5f, 0, 0, 100, 18);
            temperature = UIFactory.Text(mine, "", 16, PcTheme.Muted, TextAlignmentOptions.Center);
            temperature.rectTransform.Place(0.5f, 1, 0, -130, 580, 24);

            toggle = UIFactory.Button(mine, "Start", PcTheme.Good, Color.white, 20, () =>
            {
                if (!Wallet.SetMining(!Wallet.mining)) AudioManager.Play("error", 0.5f);
            });
            toggle.name = "Button Schuerfen";
            ((RectTransform)toggle.transform).Place(0.5f, 1, 0, -162, 240, 52);
            toggleText = toggle.GetComponentInChildren<TextMeshProUGUI>();

            var box = UIFactory.Panel("Protokoll", mine, PcTheme.Side, false).Rounded(10);
            box.rectTransform.Place(0.5f, 1, 0, -228, 580, 180);
            log = UIFactory.Text(box.transform, "", 14, UIFactory.Hex("#5fbf8a"), TextAlignmentOptions.BottomLeft);
            log.rectTransform.Stretch(14, 14, 10, 10);

            var note = UIFactory.Text(mine,
                "Der Lüfter ist laut, solange er schürft: Du hörst schlechter, was im Haus passiert, und die Kameras rauschen.",
                15, PcTheme.Muted, TextAlignmentOptions.Center);
            note.rectTransform.Place(0.5f, 1, 0, -420, 560, 46);

            var store = UIFactory.Rect("Shop", content).Stretch(0, 0, 58, 0);
            shopPage = store.gameObject;
            foreach (var item in Wallet.Items)
            {
                var entry = item;
                var card = UIFactory.Panel("Ware " + entry.id, store, PcTheme.Card, false).Rounded(10);
                var title = PcTheme.Line(card.transform, $"<b>{entry.name}</b>", 17, PcTheme.Text);
                title.rectTransform.Place(0, 1, 14, -6, 420, 24);
                var text = UIFactory.Text(card.transform, entry.text, 13, PcTheme.Muted);
                text.rectTransform.Place(0, 1, 14, -31, 420, 34);
                var button = UIFactory.Button(card.transform, "", PcTheme.Button, PcTheme.Text, 16, () => Buy(entry));
                button.name = "Button Kaufen " + entry.id;
                ((RectTransform)button.transform).Place(1, 0.5f, -12, 0, 130, 40);
                rows.Add(new Row
                {
                    item = entry, card = card.rectTransform, button = button,
                    label = button.GetComponentInChildren<TextMeshProUGUI>()
                });
            }
            Show(false);
        }

        void Show(bool store)
        {
            shop = store;
            minePage.SetActive(!shop);
            shopPage.SetActive(shop);
            mineTab.GetComponent<Image>().color = shop ? PcTheme.Button : PcTheme.CardActive;
            shopTab.GetComponent<Image>().color = shop ? PcTheme.CardActive : PcTheme.Button;
        }

        void Buy(ShopItem item)
        {
            if (Wallet.Buy(item)) AudioManager.Play("coin", 0.6f);
            else AudioManager.Play("error", 0.5f);
        }

        void Update()
        {
            balance.text = $"{Wallet.Coins} mBTC";
            if (shop)
            {
                float y = -4;
                foreach (var row in rows)
                {
                    bool offered = string.IsNullOrEmpty(row.item.needs) || os.Story.HasFlag(row.item.needs);
                    row.card.gameObject.SetActive(offered);
                    if (!offered) continue;
                    row.card.Place(0.5f, 1, 0, y, 588, 70);
                    y -= 76;

                    bool owned = !row.item.consumable && Wallet.Has(row.item.id);
                    row.button.interactable = !owned && Wallet.Coins >= row.item.price;
                    row.label.text = owned ? "Gekauft"
                        : row.item.consumable && Wallet.charges > 0 ? $"{row.item.price} mBTC  ({Wallet.charges})"
                        : $"{row.item.price} mBTC";
                }
                return;
            }

            big.text = $"{Wallet.Coins} <size=45%>mBTC</size>";
            rate.text = Wallet.mining ? $"{Wallet.PerSecond * 60:0} mBTC pro Minute" : "angehalten";
            float k = Mathf.InverseLerp(Wallet.Ambient, 100f, Wallet.heat);
            heatBar.sizeDelta = new Vector2(Mathf.Max(16, 580 * k), 18);
            heatFill.color = Wallet.heat > 80 ? PcTheme.Bad : Wallet.heat > 62 ? PcTheme.Warn : PcTheme.Good;
            temperature.text = Wallet.Throttled
                ? $"Überhitzt: {Wallet.heat:0} °C. Er muss unter {Wallet.Restart:0} °C abkühlen."
                : $"{Wallet.heat:0} °C   ·   ab {Wallet.Critical:0} °C schaltet er ab";
            toggleText.text = Wallet.mining ? "Anhalten" : "Schürfen";
            toggle.GetComponent<Image>().color = Wallet.mining ? PcTheme.Bad : PcTheme.Good;
            toggle.interactable = !Wallet.Throttled;

            if (!Wallet.mining || Time.time < nextLine) return;
            nextLine = Time.time + 0.45f;
            var hash = new StringBuilder("0000");
            for (int i = 0; i < 28; i++) hash.Append("0123456789abcdef"[random.Next(16)]);
            lines.Enqueue($"{os.Story.TimeString}  block {random.Next(800000, 900000)}  {hash}");
            while (lines.Count > 8) lines.Dequeue();
            log.text = string.Join("\n", lines);
        }
    }
}
