using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nachtschicht
{
    /// <summary>Überträgt die Grafik-Einstellungen auf Kamera, Post-Processing, Schatten, Hochskalierung und HDR.</summary>
    public class DisplaySettings : MonoBehaviour
    {
        public Camera mainCamera;
        public Volume volume;

        ColorAdjustments color;
        FilmGrain grain;
        Vignette vignette;
        ChromaticAberration aberration;
        MotionBlur motionBlur;
        Bloom bloom;
        Tonemapping tonemapping;
        RetroPass calibration;   // Testbild der HDR-Kalibrierung, gleicher Weg wie der Retro-Filter
        bool hdrWas;
        float nextHdrCheck;
        string hdrReported;
        float baseExposure, baseContrast, baseGrain, baseVignette;

        ScriptableRendererFeature occlusion;
        bool originalOcclusion;
        AnisotropicFiltering originalAniso;

        readonly Dictionary<Light, LightShadows> shadows = new Dictionary<Light, LightShadows>();
        UniversalRenderPipelineAsset pipeline;
        RenderPipeline upscaled; // Für welche Pipeline-Instanz die Hochskalierung schon gesetzt ist
        float originalScale;
        int originalVSync;
        bool originalHdr;

        RetroPass retro;
        float retroAmount = 1;

        TextMeshProUGUI fps;
        int frames;
        float frameTime;

        void Start()
        {
            // "profile" liefert eine Kopie, das Asset selbst bleibt unverändert.
            var profile = volume.profile;
            if (profile.TryGet(out color))
            {
                baseExposure = color.postExposure.value;
                baseContrast = color.contrast.value;
            }
            profile.TryGet(out bloom);
            if (profile.TryGet(out grain)) baseGrain = grain.intensity.value;
            if (profile.TryGet(out vignette)) baseVignette = vignette.intensity.value;
            profile.TryGet(out aberration);
            profile.TryGet(out motionBlur);
            profile.TryGet(out tonemapping);

            foreach (var light in FindObjectsByType<Light>()) shadows[light] = light.shadows;

            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null) originalScale = pipeline.renderScale;
            originalVSync = QualitySettings.vSyncCount;
            originalAniso = QualitySettings.anisotropicFiltering;
            if (pipeline != null)
                foreach (var data in pipeline.rendererDataList)
                    foreach (var feature in data.rendererFeatures)
                        if (feature != null && feature.GetType().Name == "ScreenSpaceAmbientOcclusion") occlusion = feature;
            if (occlusion != null) originalOcclusion = occlusion.isActive;
            originalHdr = HDROutputSettings.main.available && HDROutputSettings.main.active;

            var shader = Resources.Load<Shader>("Shaders/NsRetro");
            if (shader != null) retro = new RetroPass(new Material(shader) { hideFlags = HideFlags.HideAndDontSave });
            var pattern = Resources.Load<Shader>("Shaders/NsHdrCal");
            if (pattern != null) calibration = new RetroPass(new Material(pattern) { hideFlags = HideFlags.HideAndDontSave });

            var overlay = UIFactory.OverlayCanvas("FPS Canvas", 200, transform);
            fps = UIFactory.Text(overlay.transform, "", 18, new Color(0.75f, 0.95f, 0.7f, 0.85f), TextAlignmentOptions.TopRight);
            fps.rectTransform.Place(1, 1, -16, -66, 220, 28);

            RenderPipelineManager.beginCameraRendering += OnCamera;
            GameSettings.Changed += Apply;
            Apply();
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            GameSettings.Changed -= Apply;
            // Im Editor würden diese Werte sonst über das Spielende hinaus bestehen bleiben.
            if (pipeline != null) pipeline.renderScale = originalScale;
            QualitySettings.vSyncCount = originalVSync;
            QualitySettings.anisotropicFiltering = originalAniso;
            if (occlusion != null) occlusion.SetActive(originalOcclusion);
            SetHdr(originalHdr);
            if (retro != null) Destroy(retro.material);
            if (calibration != null) Destroy(calibration.material);
        }

        void Update()
        {
            // HDR kann auch nach dem Start noch dazukommen (Schalter in Windows, anderer Bildschirm): nachfragen.
            if (Time.unscaledTime >= nextHdrCheck)
            {
                nextHdrCheck = Time.unscaledTime + 2f;
                SetHdr(GameSettings.Hdr.On);
                var report = HdrReport();
                if (report != hdrReported) Debug.Log("[HDR] " + (hdrReported = report));
            }

            // Am PC sitzend schwächer, sonst leidet die Schrift auf dem Bildschirm.
            retroAmount = Mathf.MoveTowards(retroAmount, GameState.Seated ? 0.3f : 1f, Time.unscaledDeltaTime * 2f);

            // HDR schaltet erst ein paar Bilder später um (auch beim Wechsel des Monitors): dann nachziehen.
            if (HdrActive != hdrWas) ApplyHdr();
            fps.enabled = !HdrCalibration.Active;

            frames++;
            frameTime += Time.unscaledDeltaTime;
            if (frameTime < 0.5f) return;
            fps.text = GameSettings.ShowFps.On ? Mathf.RoundToInt(frames / frameTime) + " FPS" : "";
            frames = 0;
            frameTime = 0;
        }

        void OnCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game) return;
            // Kameras, die in eine Textur filmen (Hauskameras, Stream, Fernseher), werden nicht hochskaliert:
            // die zeitliche Glättung würde bei ihnen nur schmieren.
            bool toScreen = camera.targetTexture == null;
            camera.allowDynamicResolution = !toScreen;
            if (!toScreen) return;

            if (pipeline != null && RenderPipelineManager.currentPipeline is UniversalRenderPipeline active && active != upscaled)
            {
                Upscaler.Apply(active, pipeline);
                upscaled = active;
            }

            if (HdrCalibration.Active)
            {
                if (camera != mainCamera || calibration == null) return;
                var test = calibration.material;
                test.SetFloat("_NsStep", HdrCalibration.Step);
                test.SetFloat("_NsPeak", PeakNits);
                test.SetFloat("_NsGame", GameSettings.HdrGame.Value);
                test.SetFloat("_NsAspect", camera.aspect);
                camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(calibration);
                return;
            }

            int style = Mathf.RoundToInt(GameSettings.Retro.Value);
            if (retro == null || style == 0) return;
            bool pixel = style == 2 && !GameState.Seated;
            var material = retro.material;
            material.SetFloat("_NsAmount", retroAmount);
            material.SetFloat("_NsLines", pixel ? 360 : 0);
            material.SetFloat("_NsLevels", pixel ? 26 : 44);
            material.SetFloat("_NsBleed", style == 1 ? 1 : 0);
            material.SetFloat("_NsWhite", HdrActive ? GameSettings.HdrGame.Value : 1);
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(retro);
        }

        /// <summary>Das Bild geht gerade wirklich in HDR hinaus.</summary>
        public static bool HdrActive => HDROutputSettings.main.available && HDROutputSettings.main.active;

        /// <summary>Was Unity über HDR weiß: steht im HDR-Reiter und im Player.log, zum Weitergeben bei Problemen.</summary>
        public static string HdrReport()
        {
            var display = HDROutputSettings.main;
            var screen = Screen.mainWindowDisplayInfo;
            bool card = (SystemInfo.hdrDisplaySupportFlags & HDRDisplaySupportFlags.Supported) != 0;
            return $"{SystemInfo.graphicsDeviceType} | GPU {(card ? 1 : 0)} | HDR {(display.available ? 1 : 0)}/{(HdrActive ? 1 : 0)} | " +
                   $"{screen.name} {screen.width}x{screen.height} | {Display.displays.Length}";
        }

        /// <summary>Spitzenhelligkeit in Nits: selbst eingestellt, sonst was der Bildschirm meldet.</summary>
        public static float PeakNits
        {
            get
            {
                float set = GameSettings.HdrPeak.Value;
                if (set >= 400) return set;
                float screen = HdrActive ? HDROutputSettings.main.maxToneMapLuminance : 0;
                return screen >= 400 ? Mathf.Min(screen, 4000) : 1000;
            }
        }

        /// <summary>
        /// Helligkeit, Kontrast und die HDR-Werte. URP kennt nur ein "Papierweiß" für Menüs und Spiel zusammen:
        /// Es bekommt den Menüwert, und die Belichtung hebt oder senkt das Spiel auf seinen eigenen.
        /// Schwarz bleibt in HDR bei 0 Nits.
        /// </summary>
        void ApplyHdr()
        {
            bool hdr = hdrWas = HdrActive;
            float game = GameSettings.HdrGame.Value, ui = GameSettings.HdrUi.Value;
            if (color != null)
            {
                float contrast = baseContrast + GameSettings.Contrast.Value * 25f;
                // Weniger als 0 würde in HDR das Schwarz anheben.
                if (hdr) contrast = Mathf.Max(0, contrast);
                // Der Kontrast rechnet nach der Belichtung: deshalb durch ihn teilen.
                float shift = hdr ? Mathf.Log(game / ui, 2f) / (1f + contrast / 100f) : 0;
                color.postExposure.Override(baseExposure + GameSettings.Brightness.Value * 0.9f + shift);
                color.contrast.Override(contrast);
            }
            if (tonemapping != null)
            {
                tonemapping.detectPaperWhite.Override(false);
                tonemapping.paperWhite.Override(ui);
                tonemapping.detectBrightnessLimits.Override(false);
                tonemapping.minNits.Override(0);
                tonemapping.maxNits.Override(Mathf.Max(PeakNits, game));
            }
            // Dithering gegen Farbstreifen nur ohne HDR: in HDR hätte es das Schwarz angehoben.
            mainCamera.GetUniversalAdditionalCameraData().dithering = !hdr;
            if (hdr) HDROutputSettings.main.paperWhiteNits = ui;
        }

        static void SetHdr(bool on)
        {
            var display = HDROutputSettings.main;
            if (display.available && display.active != on && !display.HDRModeChangeRequested) display.RequestHDRModeChange(on);
        }

        void Apply()
        {
            if (grain != null) grain.intensity.Override(Mathf.Clamp01(baseGrain * GameSettings.FilmGrain.Value * 2f));
            if (vignette != null) vignette.intensity.Override(Mathf.Clamp01(baseVignette * GameSettings.Vignette.Value * 2f));
            if (aberration != null) aberration.active = GameSettings.Aberration.On;
            if (motionBlur != null) motionBlur.active = GameSettings.MotionBlur.On;
            if (bloom != null) bloom.active = GameSettings.Bloom.On;
            if (occlusion != null) occlusion.SetActive(GameSettings.AmbientOcclusion.On);
            QualitySettings.anisotropicFiltering = GameSettings.Anisotropic.On
                ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Disable;

            int smoothing = Mathf.RoundToInt(GameSettings.AntiAliasing.Value);
            mainCamera.GetUniversalAdditionalCameraData().antialiasing = smoothing == 2
                ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                : smoothing == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            // Mit FSR bestimmt dessen Stufe die Auflösung.
            if (pipeline != null)
                pipeline.renderScale = Upscaler.Current != Upscaler.Off ? 1f : GameSettings.RenderScale.Value;
            upscaled = null; // beim nächsten Bild neu setzen

            int shadowLevel = Mathf.RoundToInt(GameSettings.Shadows.Value);
            foreach (var pair in shadows)
            {
                if (pair.Key == null) continue;
                pair.Key.shadows = pair.Value == LightShadows.None || shadowLevel == 0 ? LightShadows.None
                    : shadowLevel == 1 ? LightShadows.Hard : pair.Value;
            }

            QualitySettings.vSyncCount = GameSettings.VSync.On ? 1 : 0;
            int cap = Mathf.RoundToInt(GameSettings.FrameCap.Value);
            Application.targetFrameRate = GameSettings.VSync.On ? -1 : cap == 0 ? DisplayModes.DesktopHertz : cap;
            DisplayModes.Apply();

            SetHdr(GameSettings.Hdr.On);
            ApplyHdr();

            if (!GameState.Seated && !GameState.Puzzle && !GameState.InMenu) mainCamera.fieldOfView = GameSettings.FieldOfView.Value;
        }
    }
}
