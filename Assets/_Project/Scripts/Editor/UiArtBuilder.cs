using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Erzeugt die Grafik für PC und Handy nach Resources: Symbole aus der Icon-Schrift (Phosphor, MIT),
    /// die Schrift der beiden Geräte (Fira Sans, OFL) und Hintergrundbilder aus Panoramen von Poly Haven (CC0).
    /// </summary>
    public static class UiArtBuilder
    {
        const string Root = "Assets/_Project";
        const string Out = Root + "/Resources";

        /// <summary>Name in UISprites und Zeichen in der Icon-Schrift.</summary>
        static readonly (string name, uint code)[] Icons =
        {
            ("folder", 0xe24a), ("mail", 0xe218), ("upload", 0xe1ae), ("image", 0xe2ca), ("video", 0xe792),
            ("document", 0xe23a), ("lock", 0xe308), ("send", 0xe396), ("signal", 0xe142), ("coin", 0xe618),
            ("key", 0xeae8), ("blocks", 0xe26e), ("camera", 0xeca4), ("darknet", 0xe83e), ("chat", 0xe16c),
            ("phone", 0xe3b8), ("note", 0xe63e), ("rain", 0xe1b4), ("wifi", 0xe4ea), ("speaker", 0xe44a),
            ("housekey", 0xe2d6), ("car", 0xe112), ("disk", 0xe29e)
        };

        [MenuItem("Nachtschicht/PC- und Handy-Grafik erzeugen")]
        public static void Build()
        {
            foreach (var folder in new[] { Out, Out + "/Icons", Out + "/Fonts", Out + "/Wallpapers" })
                Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            BuildIcons();
            BuildFonts();
            BuildWallpapers();
            AssetDatabase.SaveAssets();
            Debug.Log("[UI-Grafik] Symbole, Schriften und Hintergründe erzeugt.");
        }

        // ---- Symbole ----

        static void BuildIcons()
        {
            const int point = 208, size = 256;
            var source = AssetDatabase.LoadAssetAtPath<Font>(Root + "/ThirdParty/Icons/Phosphor-Fill.ttf");
            var font = TMP_FontAsset.CreateFontAsset(source, point, 6, GlyphRenderMode.SMOOTH, 2048, 2048);
            foreach (var (name, code) in Icons)
            {
                if (!font.TryAddCharacters(new[] { code }))
                {
                    Debug.LogError($"[UI-Grafik] Symbol fehlt in der Schrift: {name}");
                    continue;
                }
                var glyph = font.characterLookupTable[code].glyph;
                var atlas = font.atlasTexture;
                var rect = glyph.glyphRect;
                var pixels = atlas.GetPixels32();
                var icon = new Color32[size * size];
                for (int i = 0; i < icon.Length; i++) icon[i] = new Color32(255, 255, 255, 0);

                // Das Zeichenfeld der Schrift ist ein Quadrat; so bleiben alle Symbole gleich groß.
                var m = glyph.metrics;
                float em = font.faceInfo.ascentLine - font.faceInfo.descentLine;
                int left = Mathf.RoundToInt((size - m.horizontalAdvance) * 0.5f + m.horizontalBearingX);
                int bottom = Mathf.RoundToInt((size - em) * 0.5f + m.horizontalBearingY - m.height - font.faceInfo.descentLine);
                for (int y = 0; y < rect.height; y++)
                for (int x = 0; x < rect.width; x++)
                {
                    int px = left + x, py = bottom + y;
                    if (px < 0 || py < 0 || px >= size || py >= size) continue;
                    icon[py * size + px].a = pixels[(rect.y + y) * atlas.width + rect.x + x].a;
                }

                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.SetPixels32(icon);
                string path = $"{Out}/Icons/{name}.png";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            Object.DestroyImmediate(font.atlasTexture);
            Object.DestroyImmediate(font);
        }

        // ---- Schrift ----

        static void BuildFonts()
        {
            var regular = FontAsset("FiraSans-Regular");
            var bold = FontAsset("FiraSans-SemiBold");
            // <b> und "fett" nehmen den echten halbfetten Schnitt statt künstlich verdickter Buchstaben.
            var weights = regular.fontWeightTable;
            weights[7].regularTypeface = bold;
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            // Zeichen wie ■ oder ► hat Fira Sans nicht.
            foreach (var font in new[] { regular, bold })
            {
                font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
                EditorUtility.SetDirty(font);
            }
        }

        static TMP_FontAsset FontAsset(string file)
        {
            string target = $"{Out}/Fonts/{file}.asset";
            var known = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(target);
            if (known != null) return known;

            var font = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/ThirdParty/Fonts/{file}.ttf");
            var asset = TMP_FontAsset.CreateFontAsset(font);
            asset.name = file;
            AssetDatabase.CreateAsset(asset, target);
            asset.material.name = file + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.atlasTextures[0].name = file + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            return asset;
        }

        // ---- Hintergründe ----

        static void BuildWallpapers()
        {
            Wallpaper("kloppenheim_04", "desktop", 1600, 900, yaw: 325, pitch: 7, fov: 62,
                gamma: 1.9f, tint: new Color(0.3f, 0.43f, 0.66f));
            Wallpaper("narrow_moonlit_road", "handy", 540, 1140, yaw: 228, pitch: 9, fov: 82,
                gamma: 1.55f, tint: new Color(0.34f, 0.47f, 0.74f));
        }

        /// <summary>Schneidet aus einem Rundum-Panorama ein normales Foto in Blickrichtung yaw/pitch.</summary>
        public static void Wallpaper(string panorama, string name, int width, int height, float yaw, float pitch, float fov,
            float gamma, Color tint)
        {
            var source = new Texture2D(2, 2);
            source.LoadImage(File.ReadAllBytes($"{Root}/ThirdParty/PolyHaven/HDRIs/{panorama}.jpg"));
            source.wrapModeU = TextureWrapMode.Repeat;
            source.wrapModeV = TextureWrapMode.Clamp;

            var turn = Quaternion.Euler(-pitch, yaw, 0);
            float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); // senkrecht
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var direction = turn * new Vector3(
                    ((x + 0.5f) / width * 2 - 1) * half * width / height,
                    ((y + 0.5f) / height * 2 - 1) * half, 1).normalized;
                float u = Mathf.Atan2(direction.x, direction.z) / (2 * Mathf.PI) + 0.5f;
                float v = Mathf.Asin(direction.y) / Mathf.PI + 0.5f;
                var c = source.GetPixelBilinear(u, v);
                // Auf Nacht gestimmt: entsättigt, dunkle Stellen tiefer, kühl eingefärbt.
                c = Color.Lerp(c, new Color(c.grayscale, c.grayscale, c.grayscale), 0.45f);
                pixels[y * width + x] = new Color(Mathf.Pow(c.r, gamma) * tint.r, Mathf.Pow(c.g, gamma) * tint.g,
                    Mathf.Pow(c.b, gamma) * tint.b, 1);
            }
            var result = new Texture2D(width, height, TextureFormat.RGB24, false);
            result.SetPixels(pixels);
            string path = $"{Out}/Wallpapers/{name}.jpg";
            File.WriteAllBytes(path, result.EncodeToJPG(92));
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(result);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
    }
}
