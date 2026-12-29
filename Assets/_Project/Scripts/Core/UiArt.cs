using TMPro;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Grafik von PC und Handy aus Resources (erzeugt von Editor/UiArtBuilder).</summary>
    public static class UiArt
    {
        public static Sprite Icon(string name) => Resources.Load<Sprite>("Icons/" + name);

        /// <summary>Bild eines Gegenstands (aus seinem Modell gerendert, Editor/ApartmentBuilder.Items).</summary>
        public static Sprite Item(string name) => Resources.Load<Sprite>("Items/" + name);

        public static Texture2D Wallpaper(string name) => Resources.Load<Texture2D>("Wallpapers/" + name);

        public static TMP_FontAsset Font => Resources.Load<TMP_FontAsset>("Fonts/FiraSans-Regular");
    }

    /// <summary>Alles, was UIFactory unterhalb dieses Objekts beschriftet, nimmt diese Schrift.</summary>
    public class UiFont : MonoBehaviour
    {
        public TMP_FontAsset font;

        public static void Use(GameObject root)
        {
            var mark = root.GetComponent<UiFont>();
            if (mark == null) mark = root.AddComponent<UiFont>();
            mark.font = UiArt.Font;
        }
    }
}
