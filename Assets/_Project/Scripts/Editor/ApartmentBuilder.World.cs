using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nachtschicht.EditorTools
{
    public static partial class ApartmentBuilder
    {
        // ================= Licht im Raum =================

        static void BuildLights()
        {
            var lights = Group("Licht");

            // Deckenlampe mit Schirm
            var shade = Mat("Lampenschirm", "#3a3f46", 0.4f);
            var bulbOff = Mat("Gluehbirne", "#d8cfbc", emission: Color.black);
            Rod("Kabel", lights, new Vector3(0, 2.4f, 0.1f), 0.005f, 0.2f, black, 8);
            Shape("Schirm", lights, new Vector3(0, 2.24f, 0.1f), MeshFactory.Lathe("shade", new[]
            {
                new Vector2(0.2f, 0), new Vector2(0.06f, 0.16f), new Vector2(0.02f, 0.175f), new Vector2(0.052f, 0.152f),
                new Vector2(0.188f, 0)
            }), shade).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var bulb = Rod("Birne", lights, new Vector3(0, 2.245f, 0.1f), 0.045f, 0.075f, bulbOff);
            var ceilingLight = PointLight("Deckenlicht", lights, new Vector3(0, 2.18f, 0.1f), "#ffd9a8", 1.5f, 5f, true);
            Switch("Lichtschalter Raum", new Vector3(0.6f, 1.15f, -1.793f), new Vector3(0.085f, 0.125f, 0.018f),
                "Licht", ceilingLight, bulb);

            var hallFixture = Rod("Flurlampe", lights, new Vector3(1.4f, 2.555f, -2.9f), 0.13f, 0.045f, bulbOff, 32);
            hallFixture.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var hallLight = PointLight("Flurlicht", lights, new Vector3(1.4f, 2.3f, -2.9f), "#ffc98f", 0.9f, 3f, true);
            hallLight.gameObject.AddComponent<FlickerLight>().id = "hall";
            Switch("Lichtschalter Flur", new Vector3(0.81f, 1.15f, -2.3f), new Vector3(0.018f, 0.125f, 0.085f),
                "Flurlicht", hallLight, hallFixture);

            // Kaltes Leuchten des Monitors
            SpotLight("Monitorlicht", lights, ScreenCenter + new Vector3(0, 0, -0.04f), new Vector3(8, 180, 0),
                "#5f8dff", 1.5f, 3.2f, 150, false);

            // Restlicht vom Fenster, damit die Ecken nicht absaufen.
            PointLight("Fensterschein", lights, new Vector3(-0.3f, 1.85f, 1.75f), "#47609e", 0.25f, 3.6f);
            PointLight("Raumfuellung", lights, new Vector3(-0.2f, 2.1f, -0.9f), "#3a4468", 0.22f, 3.8f);
            PointLight("Ecke Bett", lights, new Vector3(-1.1f, 1.9f, -0.2f), "#4c4560", 0.08f, 2.5f);
            // Licht aus dem Treppenhaus, das unter der Tür durchsickert.
            PointLight("Tuerschimmer", lights, new Vector3(1.4f, 0.12f, -3.78f), "#b98a58", 0.35f, 1.8f);
        }

        static void Switch(string name, Vector3 position, Vector3 size, string label, Light light, GameObject fixture)
        {
            var go = Box(name, Group("Schalter " + label), position, size, trim, true, 0.008f);
            go.GetComponent<BoxCollider>().size = size + Vector3.one * 0.05f;
            var s = go.AddComponent<LightSwitch>();
            s.lightName = label;
            s.lights = new[] { light };
            s.bulbs = new[] { fixture.GetComponent<Renderer>() };
            s.isOn = false;
            light.enabled = false;

            // Wippe und Glimmlämpchen, damit man den Schalter im Dunkeln findet.
            bool onSideWall = size.x < size.z;
            var normal = onSideWall ? Vector3.right : Vector3.forward;
            var rocker = onSideWall ? new Vector3(0.008f, 0.06f, 0.035f) : new Vector3(0.035f, 0.06f, 0.008f);
            Box("Wippe", go.transform.parent, position + normal * 0.011f, rocker, trim, false, 0.004f);
            Box("Glimmlampe", go.transform.parent, position + normal * 0.016f + Vector3.down * 0.042f, Vector3.one * 0.009f,
                Mat("Glimmlampe", "#ff7a2a", emission: new Color(2.2f, 0.7f, 0.15f)), false, 0.003f);
        }

        static Light PointLight(string name, Transform parent, Vector3 position, string hex, float intensity, float range, bool shadows = false)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, true);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = UIFactory.Hex(hex);
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        static Light SpotLight(string name, Transform parent, Vector3 position, Vector3 euler, string hex, float intensity, float range, float angle, bool shadows)
        {
            var light = PointLight(name, parent, position, hex, intensity, range, shadows);
            light.type = LightType.Spot;
            light.transform.rotation = Quaternion.Euler(euler);
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.4f;
            light.shadowNearPlane = 0.1f;
            return light;
        }

        // ================= Fenster und Außenwelt =================

        static void BuildWindow()
        {
            var window = Group("Fenster");
            void Bar(Vector3 center, Vector3 size) => Box("Rahmen", window, center, size, trim, false, 0.01f);
            Bar(new Vector3(-0.3f, 0.925f, 2.235f), new Vector3(2.22f, 0.055f, 0.085f));
            Bar(new Vector3(-0.3f, 2.175f, 2.235f), new Vector3(2.22f, 0.055f, 0.085f));
            foreach (float x in new[] { -1.375f, 0.775f }) Bar(new Vector3(x, 1.55f, 2.235f), new Vector3(0.055f, 1.25f, 0.085f));
            Bar(new Vector3(-0.3f, 1.55f, 2.245f), new Vector3(0.07f, 1.25f, 0.065f));
            foreach (float x in new[] { -0.36f, -0.24f })
            {
                Box("Griff", window, new Vector3(x, 1.48f, 2.195f), new Vector3(0.014f, 0.11f, 0.014f), chrome, false, 0.006f);
                Box("Griffsockel", window, new Vector3(x, 1.53f, 2.208f), new Vector3(0.022f, 0.03f, 0.02f), chrome, false, 0.006f);
            }
            Box("Fensterbank", window, new Vector3(-0.3f, 0.905f, 2.18f), new Vector3(2.3f, 0.032f, 0.14f), trim, false, 0.012f);

            var glass = Quad("Scheibe", window, new Vector3(-0.3f, 1.55f, 2.27f), new Vector2(2.14f, 1.24f),
                Mat("Scheibe", "#ffffff", unlit: true, transparent: true));
            glass.AddComponent<RainGlass>();
            glass.AddComponent<BoxCollider>().size = new Vector3(1, 1, 0.02f);
            Inspect(window, "window", "Fenster checken", "Zu. Draußen nur Regen und eine Laterne.", "Gegenüber brennt genau ein Fenster.");
        }

        /// <summary>Schattenriss von Kopf und Schultern hinter einem Fenster.</summary>
        static Material Figure()
        {
            var material = Mat("Gestalt", "#ffffff", unlit: true, transparent: true);
            material.SetTexture("_BaseMap", Generated("gestalt", 192, 256, (u, v) =>
            {
                float Ellipse(float x, float y, float rx, float ry) =>
                    Mathf.Clamp01((1f - Mathf.Sqrt((u - x) * (u - x) / (rx * rx) + (v - y) * (v - y) / (ry * ry))) * 14f);
                float shape = Mathf.Max(Ellipse(0.5f, 0.72f, 0.2f, 0.19f), Ellipse(0.5f, 0.1f, 0.48f, 0.42f));
                if (v < 0.6f && Mathf.Abs(u - 0.5f) < 0.1f) shape = 1; // Hals
                return new Color(0.13f, 0.08f, 0.045f, shape * 0.97f);
            }, true));
            return material;
        }

        static Texture2D Facade(string name, int seed, int columns, int rows, int lit, Color stone)
        {
            const int size = 512;
            var random = new System.Random(seed);
            var states = new int[columns, rows]; // 0 dunkel, 1 warm, 2 kalt
            for (int i = 0; i < lit;)
            {
                int c = random.Next(columns), r = random.Next(rows);
                if (states[c, r] != 0) continue;
                states[c, r] = i % 3 == 2 ? 2 : 1;
                i++;
            }
            return Generated(name, size, size, (u, v) =>
            {
                float x = u * columns, y = v * rows;
                int c = Mathf.Min(columns - 1, (int)x), r = Mathf.Min(rows - 1, (int)y);
                float fx = x - c, fy = y - r;
                float noise = Mathf.PerlinNoise(u * 90f + seed, v * 90f) * 0.4f + Mathf.PerlinNoise(u * 7f, v * 7f + seed) * 0.6f;
                var color = stone * (0.7f + noise * 0.6f);
                if (fx > 0.24f && fx < 0.76f && fy > 0.22f && fy < 0.82f)
                {
                    bool frame = fx < 0.28f || fx > 0.72f || fy < 0.27f || fy > 0.77f || Mathf.Abs(fx - 0.5f) < 0.018f;
                    if (frame) color = stone * 1.7f;
                    else if (states[c, r] == 0) color = stone * 0.35f + new Color(0.01f, 0.02f, 0.04f) * fy;
                    else
                    {
                        var glow = states[c, r] == 1 ? new Color(0.72f, 0.5f, 0.24f) : new Color(0.2f, 0.35f, 0.55f);
                        color = glow * (0.65f + 0.35f * fy); // Vorhang/Lampe: oben heller
                    }
                }
                else if (fy < 0.22f && fy > 0.17f && fx > 0.2f && fx < 0.8f) color = stone * 2f; // Fensterbrett
                color.a = 1;
                return color;
            });
        }

        /// <summary>Malt eine Textur und legt sie als PNG unter Art/Generated ab.</summary>
        static Texture2D Generated(string name, int width, int height, System.Func<float, float, Color> paint,
            bool transparent = false, bool repeat = false)
        {
            var path = $"{Root}/Art/Generated/{name}.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = paint((x + 0.5f) / width, (y + 0.5f) / height);
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.anisoLevel = 8;
            importer.alphaIsTransparency = transparent;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Rain(Transform parent)
        {
            var material = Mat("Regen", "#9fb4e0", unlit: true, transparent: true);
            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            material.SetColor("_BaseColor", new Color(0.55f, 0.65f, 0.85f, 0.2f));
            // dicht am Fenster
            RainLayer(parent, material, new Vector3(-0.3f, 3.6f, 4.2f), new Vector3(5f, 0.1f, 1.8f), 0.75f, 1100, 0.005f);
            // bis hinunter zur Straße
            RainLayer(parent, material, new Vector3(0f, 4.6f, 8f), new Vector3(20f, 0.1f, 7f), 1.65f, 2800, 0.007f);
        }

        static void RainLayer(Transform parent, Material material, Vector3 position, Vector3 area, float lifetime,
            int rate, float size)
        {
            var go = new GameObject("Regen");
            go.transform.SetParent(parent);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.startLifetime = lifetime;
            main.startSpeed = 0;
            main.startSize = size;
            main.maxParticles = Mathf.CeilToInt(rate * lifetime) + 200;
            main.startColor = new Color(0.55f, 0.65f, 0.85f, 0.35f);
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.4f);
            velocity.y = new ParticleSystem.MinMaxCurve(-6.5f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 30;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ================= Atmosphäre =================

        static void BuildAtmosphere()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.085f, 0.095f, 0.14f);
            RenderSettings.ambientEquatorColor = new Color(0.075f, 0.08f, 0.11f);
            RenderSettings.ambientGroundColor = new Color(0.045f, 0.04f, 0.045f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = UIFactory.Hex("#0b0e18");
            RenderSettings.fogDensity = 0.015f;   // schwach, sonst verschwindet die Stadt draußen

            // Spiegelungen auf Boden, Metall und Glas
            var probe = new GameObject("Spiegelungen").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0, 1.3f, 0.2f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(4.6f, 2.8f, 4.4f);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = UIFactory.Hex("#05070d");

            ImproveShadows();
            PostProcessing();
        }

        /// <summary>Größerer Schattenatlas für die Punktlichter.</summary>
        static void ImproveShadows()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (!asset.name.StartsWith("PC")) continue;
                var serialized = new SerializedObject(asset);
                serialized.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
                serialized.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 2048;
                serialized.FindProperty("m_ShadowDistance").floatValue = 16f;
                serialized.ApplyModifiedProperties();
                AddUpscalerOptions(asset);
            }
        }

        /// <summary>DLSS und FSR brauchen ihre Optionen am Pipeline-Asset, damit man sie im Spiel umstellen kann.</summary>
        static void AddUpscalerOptions(UniversalRenderPipelineAsset asset)
        {
            void Ensure<T>(string id) where T : UpscalerOptions
            {
                if (asset.upscalerOptions.Exists(o => o is T)) return;
                var options = ScriptableObject.CreateInstance<T>();
                options.name = typeof(T).Name;
                options.upscalerId = id;
                AssetDatabase.AddObjectToAsset(options, asset);
                asset.upscalerOptions.Add(options);
                EditorUtility.SetDirty(asset);
            }
#if ENABLE_NVIDIA
            Ensure<DLSSOptions>("nvidia.dlss4");
#endif
#if ENABLE_AMD
            Ensure<FSR3Options>("amd.fsr3");
#endif
        }

        static void PostProcessing()
        {
            const string path = Root + "/Data/NachtVolume.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            T Add<T>() where T : VolumeComponent
            {
                var component = profile.Add<T>(false);
                component.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }

            Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);

            var color = Add<ColorAdjustments>();
            color.postExposure.Override(-0.1f);
            color.contrast.Override(18);
            color.saturation.Override(-18);

            // Kühle Schatten, warme Lichter
            var tones = Add<SplitToning>();
            tones.shadows.Override(new Color(0.42f, 0.48f, 0.6f));
            tones.highlights.Override(new Color(0.6f, 0.52f, 0.42f));

            var vignette = Add<Vignette>();
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.5f);

            var grain = Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.36f);
            grain.response.Override(0.75f);

            Add<ChromaticAberration>().intensity.Override(0.08f);

            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.65f);
            bloom.highQualityFiltering.Override(true);

            // Nur zum Zuschalten in den Einstellungen (muss im Profil stehen, sonst fehlt der Shader im fertigen Spiel).
            var blur = Add<MotionBlur>();
            blur.intensity.Override(0.35f);
            blur.active = false;

            EditorUtility.SetDirty(profile);

            var volume = new GameObject("Post-Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = profile;
        }
    }
}
