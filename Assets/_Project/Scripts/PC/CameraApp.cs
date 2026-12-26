using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Die Hauskameras: vier Bilder, eines groß, und ein Knopf für das Licht.</summary>
    public class CameraApp
    {
        public const string Key = "cameras";

        static readonly string[] Names = { "Straße", "Hausflur", "Treppe", "Deine Etage", "Eigene" };

        readonly DesktopOS os;

        public CameraApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow(Key, "Hauskameras", 760, 596, out bool created, UISprites.Camera, "#a8433c");
            if (created) window.Content.gameObject.AddComponent<CameraView>().Build(Names);
        }
    }

    /// <summary>Inhalt des Kamerafensters. Rechnet nur, solange es offen ist und man davor sitzt.</summary>
    public class CameraView : MonoBehaviour
    {
        RawImage screen, noise;
        TextMeshProUGUI label;
        /// <summary>Das fünfte Bild ist die selbst aufgestellte Kamera.</summary>
        const int Own = 4;

        readonly Button[] tabs = new Button[5];
        string[] names;
        RenderTexture picture;
        Texture2D grain;
        int current;
        bool sharp;
        float glitch;

        public void Build(string[] feedNames)
        {
            names = feedNames;
            var content = (RectTransform)transform;

            var frame = UIFactory.Panel("Frame", content, Color.black, false);
            frame.rectTransform.Place(0.5f, 1, 0, -10, 720, 405);
            screen = UIFactory.Rect("Feed", frame.transform).Stretch().gameObject.AddComponent<RawImage>();
            screen.color = new Color(0.78f, 1f, 0.84f); // Nachtsicht-Stich
            screen.raycastTarget = false;

            grain = Grain();
            noise = UIFactory.Rect("Noise", frame.transform).Stretch().gameObject.AddComponent<RawImage>();
            noise.texture = grain;
            noise.raycastTarget = false;

            label = UIFactory.Text(frame.transform, "", 19, new Color(0.9f, 0.95f, 0.9f), TextAlignmentOptions.TopLeft);
            label.rectTransform.Stretch(14, 14, 10, 10);
            label.raycastTarget = false;

            for (int i = 0; i < names.Length; i++)
            {
                int feed = i;
                tabs[i] = UIFactory.Button(content, $"{i + 1}  {names[i]}", PcTheme.Button, PcTheme.Text, 17, () => Show(feed));
                ((RectTransform)tabs[i].transform).Place(0, 1, 20 + i * 145, -425, 139, 40);
            }

            var light = UIFactory.Button(content, "Licht an", UIFactory.Hex("#b5852f"), Color.white, 20,
                () =>
            {
                if (current != Own) Stalker.Instance.Light(current);
            });
            light.name = "Button Licht";
            ((RectTransform)light.transform).Place(0, 1, 20, -475, 200, 48);

            var help = UIFactory.Text(content,
                "Siehst du jemanden: <b>Licht an</b>. Steht er schon vor deiner Tür: Riegel vor oder in den Schrank.",
                16, PcTheme.Muted, TextAlignmentOptions.MidlineLeft);
            help.rectTransform.Place(0, 1, 236, -475, 504, 48);

            sharp = DesktopOS.Instance.Wallet.Has("scharf");
            picture = new RenderTexture(sharp ? 960 : 480, sharp ? 540 : 270, 24)
                { filterMode = sharp ? FilterMode.Bilinear : FilterMode.Point };
            screen.texture = picture;
            Stalker.Instance.Moved += OnMoved;
            Show(0);
        }

        void Show(int feed)
        {
            if (feed == Own && !OwnCamera.Instance.Placed) feed = 0;
            current = feed;
            Release();
            Feed(feed).targetTexture = picture;
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].GetComponent<Image>().color = i == feed ? PcTheme.CardActive : PcTheme.Button;
            glitch = 0.25f;
        }

        static Camera Feed(int feed) => feed == Own ? OwnCamera.Instance.lens : Stalker.Instance.feeds[feed];

        static void Release()
        {
            foreach (var camera in Stalker.Instance.feeds)
                if (camera != null) camera.targetTexture = null;
            var own = OwnCamera.Instance;
            if (own != null)
            {
                own.lens.targetTexture = null;
                own.lens.enabled = false;
            }
        }

        void OnMoved(int feed)
        {
            if (feed == current) glitch = 0.55f;
        }

        void Update()
        {
            bool live = GameState.Seated && !GameState.Blocked;
            // Ohne Ziel würde die Kamera das Spielbild übermalen.
            var own = OwnCamera.Instance;
            tabs[Own].interactable = own.Placed;
            if (current == Own && !own.Placed) Show(0);
            bool ready = live && Feed(current).targetTexture != null;
            Stalker.Instance.Watch(ready && current != Own ? current : -1);
            own.lens.enabled = ready && current == Own;

            glitch -= Time.deltaTime;
            bool broken = glitch > 0;
            // Solange der Miner läuft, kommt der Rechner kaum hinterher.
            float calm = (DesktopOS.Instance.Wallet.mining ? 0.17f : 0.035f) * (sharp ? 0.45f : 1f);
            noise.color = new Color(1, 1, 1, broken ? 0.85f : calm);
            noise.uvRect = new Rect(Random.value, Random.value, broken ? 2f : 3f, broken ? 0.5f : 1.7f);

            var blink = (int)(Time.time * 1.6f) % 2 == 0 ? "<color=#ff4a3d>●</color>" : " ";
            label.text = $"CAM {current + 1}  ·  {names[current].ToUpper()}\n{blink} REC   {StoryDirector.Instance.TimeString}";
            if (Time.time < DesktopOS.Instance.TrackUntil)
            {
                int stage = Stalker.Instance.Stage;
                label.text += $"\n<color=#ffb347>ORTUNG: {(stage == 0 ? "nicht im Haus" : names[stage - 1])}</color>";
            }
        }

        void OnDisable()
        {
            if (Stalker.Instance != null) Stalker.Instance.Watch(-1);
            if (OwnCamera.Instance != null) OwnCamera.Instance.lens.enabled = false;
        }

        void OnDestroy()
        {
            if (Stalker.Instance != null)
            {
                Stalker.Instance.Moved -= OnMoved;
                Stalker.Instance.Watch(-1);
                Release();
            }
            if (picture != null) picture.Release();
            Destroy(grain);
        }

        static Texture2D Grain()
        {
            var texture = new Texture2D(160, 90, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            var random = new System.Random(3);
            var pixels = new Color32[160 * 90];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)random.Next(256);
                pixels[i] = new Color32(v, v, v, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
