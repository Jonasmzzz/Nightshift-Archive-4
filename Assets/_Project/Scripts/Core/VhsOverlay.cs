using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Zeilen, Rauschen und ein wandernder Streifen über dem Bild, wie von einer alten Kassette.</summary>
    public class VhsOverlay : MonoBehaviour
    {
        Canvas canvas;
        RawImage lines, noise;
        Texture grain, darkGrain;
        RectTransform band;
        float nextGrain;

        void Start()
        {
            // Unter HUD (10), Handy (20) und Menü (100), damit Schrift scharf bleibt.
            canvas = UIFactory.OverlayCanvas("VHS Canvas", 5, transform);

            lines = Layer("Zeilen", LineTexture(), new Color(1, 1, 1, 1));
            grain = NoiseTexture(256, true);
            darkGrain = NoiseTexture(256, false);
            noise = Layer("Rauschen", grain, Color.white);

            var strip = Layer("Streifen", Texture2D.whiteTexture, new Color(0.7f, 0.8f, 1f, 1f / 255f));
            band = strip.rectTransform;
            band.anchorMin = new Vector2(0, 0);
            band.anchorMax = new Vector2(1, 0);
            band.sizeDelta = new Vector2(0, 46);
        }

        void Update()
        {
            bool on = GameSettings.Vhs.On && !HdrCalibration.Active;
            canvas.enabled = on;
            if (!on) return;

            // In HDR keine hellen Körner und kein Streifen: Schwarz soll bei 0 Nits bleiben (OLED).
            bool hdr = DisplaySettings.HdrActive;
            noise.texture = hdr ? darkGrain : grain;
            band.gameObject.SetActive(!hdr);

            lines.uvRect = new Rect(0, 0, 1, Screen.height / 4f);

            float t = Time.unscaledTime;
            if (t >= nextGrain)
            {
                nextGrain = t + 1f / 18f; // Das Rauschen springt, statt zu fließen.
                noise.uvRect = new Rect(Random.value, Random.value, Screen.width / 512f, Screen.height / 512f);
            }
            band.anchoredPosition = new Vector2(0, (1f - (t * 0.07f) % 1f) * ((RectTransform)canvas.transform).rect.height);
        }

        RawImage Layer(string name, Texture texture, Color color)
        {
            var rect = UIFactory.Rect(name, canvas.transform);
            rect.Stretch();
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Texture2D LineTexture()
        {
            var texture = new Texture2D(1, 4, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels32(new[] { new Color32(0, 0, 0, 34), new Color32(0, 0, 0, 14), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) });
            texture.Apply();
            return texture;
        }

        static Texture2D NoiseTexture(int size, bool bright)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var random = new System.Random(4);
            var pixels = new Color32[size * size];
            // Vor allem dunkle Körner. Helle brauchen fast keine Deckung: auf Schwarz wirkt im linearen
            // Farbraum schon 1/255 deutlich.
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = random.Next(5) == 0
                    ? new Color32(210, 220, 255, (byte)(bright ? 1 : 0))
                    : new Color32(0, 0, 0, (byte)random.Next(46));
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
