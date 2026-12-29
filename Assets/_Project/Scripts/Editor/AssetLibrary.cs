using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>Macht aus den CC0-Dateien von Poly Haven (ThirdParty/PolyHaven) URP-Materialien und Modelle.</summary>
    public static class AssetLibrary
    {
        const string Source = "Assets/_Project/ThirdParty/PolyHaven";
        const string Output = "Assets/_Project/Art/Materials";

        static readonly Dictionary<string, Material> ModelMaterials = new Dictionary<string, Material>();

        public static void Reset() => ModelMaterials.Clear();

        // ---- Oberflächen ----

        /// <summary>Kachelbares Material; "meters" ist die Kantenlänge einer Kachel im Raum.</summary>
        public static Material Surface(string name, string texture, float meters, string tint = "#ffffff",
            float smoothness = 1f, float bump = 1f)
        {
            string folder = $"{Source}/Textures/{texture}";
            var diff = Load($"{folder}/{texture}_diff.jpg", true);
            var normal = LoadNormal($"{folder}/{texture}_nor.jpg");
            var mask = Mask($"{folder}/{texture}_mask.png", $"{folder}/{texture}_rough.jpg", null);

            var m = Asset($"{Output}/{name}.mat");
            Fill(m, diff, normal, mask, UIFactory.Hex(tint), smoothness, bump);
            m.SetTextureScale("_BaseMap", Vector2.one / meters);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---- Modelle ----

        public static GameObject Model(string id)
        {
            string folder = $"{Source}/Models/{id}";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{id}.fbx");
            if (prefab == null) throw new FileNotFoundException("Modell fehlt: " + folder);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = id;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => ModelMaterial(id, m != null ? m.name : id))
                    .ToArray();
            return instance;
        }

        static Material ModelMaterial(string id, string slot)
        {
            string key = id + "_" + slot;
            if (ModelMaterials.TryGetValue(key, out var known)) return known;

            string textures = $"{Source}/Models/{id}/textures";
            var files = Directory.GetFiles(textures).Where(f => !f.EndsWith(".meta"))
                .Select(f => f.Replace('\\', '/')).ToList();

            // Bei mehreren Materialien (Einband/Papier ...) nur die Texturen des passenden Teils nehmen.
            var parts = new[] { "cover", "paper", "leaves", "pot", "artwork" };
            var part = parts.FirstOrDefault(p => slot.ToLowerInvariant().Contains(p));
            if (part != null) files = files.Where(f => Path.GetFileName(f).Contains("_" + part + "_")).ToList();

            // Texturen mit genau dem Namen des Materials gehen vor (mehrere Becher, Flaschen mit Etiketten).
            string Find(params string[] suffixes) =>
                files.FirstOrDefault(f => suffixes.Any(s => Path.GetFileNameWithoutExtension(f) == slot + "_" + s + "_1k"))
                ?? files.FirstOrDefault(f => suffixes.Any(s => Path.GetFileNameWithoutExtension(f).EndsWith("_" + s + "_1k")));

            var diff = Find("diff");
            var normal = Find("nor_gl");
            var rough = Find("rough", "roughness");
            var metal = Find("metal", "metallic");
            var alpha = Find("alpha", "opacity");

            var m = Asset($"{Output}/Modell_{key}.mat");
            var albedo = diff != null ? Load(diff, true) : null;
            if (alpha != null && albedo != null) albedo = WithAlpha($"{textures}/{id}_{slot}_rgba.png", diff, alpha);
            var mask = rough != null ? Mask($"{textures}/{id}_{part}_mask.png", rough, metal) : null;
            Fill(m, albedo, normal != null ? LoadNormal(normal) : null, mask, Color.white, 1f, 1f);

            var lower = slot.ToLowerInvariant();
            if (lower.EndsWith("glass")) MakeGlass(m);
            // Der Drahtkorb der Hängelampe ist kein Leuchtmittel, obwohl sein Name so endet.
            else if ((lower.EndsWith("light") && !lower.Contains("hanging") && !lower.Contains("flashlight")) || lower.EndsWith("bulb"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(2.6f, 1.6f, 0.7f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; // sonst schaltet URP das Leuchten ab
            }
            // Die Taschenlampe galt früher als Glühbirne und leuchtete weiß.
            // Farbe und GI-Vermerk müssen mit weg, sonst schaltet URP das Leuchten beim Neuladen wieder ein.
            if (lower.Contains("flashlight"))
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            if (alpha != null)
            {
                m.SetFloat("_AlphaClip", 1);
                m.SetFloat("_Cutoff", 0.4f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(m);
            return ModelMaterials[key] = m;
        }

        // ---- Helfer ----

        static void MakeGlass(Material m)
        {
            m.SetTexture("_BaseMap", null);
            m.SetTexture("_MetallicGlossMap", null);
            m.DisableKeyword("_METALLICSPECGLOSSMAP");
            m.SetColor("_BaseColor", new Color(0.75f, 0.82f, 0.9f, 0.16f));
            m.SetFloat("_Smoothness", 0.92f);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        static Material Asset(string path)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            return m;
        }

        static void Fill(Material m, Texture2D albedo, Texture2D normal, Texture2D mask, Color tint,
            float smoothness, float bump)
        {
            m.SetTexture("_BaseMap", albedo);
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", bump);
            if (normal != null) m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", mask);
            if (mask != null) m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Smoothness", mask != null ? smoothness : 0.2f);
        }

        static TextureImporter Importer(string path, bool srgb, TextureImporterType type, bool readable)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new FileNotFoundException("Textur fehlt: " + path);
            if (importer.textureType != type || importer.sRGBTexture != srgb || importer.isReadable != readable ||
                importer.anisoLevel != 8)
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.isReadable = readable;
                importer.anisoLevel = 8;
                importer.maxTextureSize = 1024;
                importer.textureCompression = readable
                    ? TextureImporterCompression.Uncompressed
                    : TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return importer;
        }

        static Texture2D Load(string path, bool srgb)
        {
            Importer(path, srgb, TextureImporterType.Default, false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D LoadNormal(string path)
        {
            Importer(path, false, TextureImporterType.NormalMap, false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color[] Pixels(string path, int size, bool srgb = false)
        {
            Importer(path, srgb, TextureImporterType.Default, true);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var pixels = texture.GetPixels();
            if (texture.width == size && texture.height == size) return pixels;

            var scaled = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                scaled[y * size + x] = texture.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size);
            return scaled;
        }

        static void WritePng(string path, Color[] pixels, int size, bool linear)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }

        /// <summary>URP erwartet Metall in R und Glätte (1 - Rauheit) im Alphakanal.</summary>
        static Texture2D Mask(string target, string roughPath, string metalPath)
        {
            if (!File.Exists(target))
            {
                const int size = 1024;
                var rough = Pixels(roughPath, size);
                var metal = metalPath != null ? Pixels(metalPath, size) : null;
                var mask = new Color[size * size];
                for (int i = 0; i < mask.Length; i++)
                    mask[i] = new Color(metal != null ? metal[i].r : 0, 0, 0, 1f - rough[i].r);
                WritePng(target, mask, size, true);
            }
            return Load(target, false);
        }

        static Texture2D WithAlpha(string target, string diffPath, string alphaPath)
        {
            if (!File.Exists(target))
            {
                const int size = 1024;
                var color = Pixels(diffPath, size, true);
                var alpha = Pixels(alphaPath, size);
                for (int i = 0; i < color.Length; i++) color[i].a = alpha[i].r;
                WritePng(target, color, size, false);
            }
            return Load(target, true);
        }
    }
}
