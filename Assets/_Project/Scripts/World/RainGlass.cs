using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Tropfen auf der Fensterscheibe: erzeugt die Textur und lässt sie langsam ablaufen.</summary>
    [RequireComponent(typeof(Renderer))]
    public class RainGlass : MonoBehaviour
    {
        public float speed = 0.06f;

        Material material;
        float offset;

        void Start()
        {
            material = GetComponent<Renderer>().material; // Kopie, damit das Asset unverändert bleibt
            material.SetTexture("_BaseMap", Droplets(512));
        }

        void Update()
        {
            offset = (offset + speed * Time.deltaTime) % 1f;
            material.SetTextureOffset("_BaseMap", new Vector2(0, offset));
        }

        static Texture2D Droplets(int size)
        {
            var random = new System.Random(7);
            var pixels = new Color32[size * size];

            for (int i = 0; i < 620; i++)
            {
                int x = random.Next(size), y = random.Next(size);
                int length = random.Next(3, i % 9 == 0 ? 56 : 9);
                byte alpha = (byte)random.Next(20, 62);
                for (int j = 0; j < length; j++)
                {
                    // Schlieren werden nach oben hin blasser.
                    var color = new Color32(150, 175, 205, (byte)(alpha * (length - j) / length));
                    pixels[(y + j) % size * size + x] = color;
                    if (j < 2) pixels[(y + j) % size * size + (x + 1) % size] = color;
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
