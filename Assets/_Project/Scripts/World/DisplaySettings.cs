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

        static readonly int[] FrameLimits = { 60, 120, 144, -1 };

        ColorAdjustments color;
        FilmGrain grain;
        Vignette vignette;
        ChromaticAberration aberration;
        MotionBlur motionBlur;
        float baseExposure, baseGrain, baseVignette;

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
            if (profile.TryGet(out color)) baseExposure = color.postExposure.value;
            if (profile.TryGet(out grain)) baseGrain = grain.intensity.value;
            if (profile.TryGet(out vignette)) baseVignette = vignette.intensity.value;
            profile.TryGet(out aberration);
            profile.TryGet(out motionBlur);

            foreach (var light in FindObjectsByType<Light>()) shadows[light] = light.shadows;

            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null) originalScale = pipeline.renderScale;
            originalVSync = QualitySettings.vSyncCount;
            originalHdr = HDROutputSettings.main.available && HDROutputSettings.main.active;

            var shader = Resources.Load<Shader>("Shaders/NsRetro");
            if (shader != null) retro = new RetroPass(new Material(shader) { hideFlags = HideFlags.HideAndDontSave });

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
            SetHdr(originalHdr);
            if (retro != null) Destroy(retro.material);
        }

        void Update()
        {
            // Am PC sitzend schwächer, sonst leidet die Schrift auf dem Bildschirm.
            retroAmount = Mathf.MoveTowards(retroAmount, GameState.Seated ? 0.3f : 1f, Time.unscaledDeltaTime * 2f);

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

            int style = Mathf.RoundToInt(GameSettings.Retro.Value);
            if (retro == null || style == 0) return;
            bool pixel = style == 2 && !GameState.Seated;
            var material = retro.material;
            material.SetFloat("_NsAmount", retroAmount);
            material.SetFloat("_NsLines", pixel ? 360 : 0);
            material.SetFloat("_NsLevels", pixel ? 26 : 44);
            material.SetFloat("_NsBleed", style == 1 ? 1 : 0);
            material.SetFloat("_NsWhite", HDROutputSettings.main.available && HDROutputSettings.main.active
                ? HDROutputSettings.main.paperWhiteNits : 1);
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(retro);
        }

        static void SetHdr(bool on)
        {
            var display = HDROutputSettings.main;
            if (display.available && display.active != on) display.RequestHDRModeChange(on);
        }

        void Apply()
        {
            if (color != null) color.postExposure.Override(baseExposure + GameSettings.Brightness.Value * 0.9f);
            if (grain != null) grain.intensity.Override(Mathf.Clamp01(baseGrain * GameSettings.FilmGrain.Value * 2f));
            if (vignette != null) vignette.intensity.Override(Mathf.Clamp01(baseVignette * GameSettings.Vignette.Value * 2f));
            if (aberration != null) aberration.active = GameSettings.Aberration.On;
            if (motionBlur != null) motionBlur.active = GameSettings.MotionBlur.On;

            int quality = Mathf.RoundToInt(GameSettings.Quality.Value);
            mainCamera.GetUniversalAdditionalCameraData().antialiasing = quality == 2
                ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                : AntialiasingMode.FastApproximateAntialiasing;
            // Mit DLSS/FSR bestimmt deren Stufe die Auflösung.
            if (pipeline != null)
                pipeline.renderScale = Upscaler.Current != Upscaler.Off ? 1f : quality == 0 ? 0.7f : quality == 1 ? 0.85f : 1f;
            upscaled = null; // beim nächsten Bild neu setzen

            foreach (var pair in shadows)
            {
                if (pair.Key == null) continue;
                pair.Key.shadows = pair.Value == LightShadows.None || quality == 0 ? LightShadows.None
                    : quality == 1 ? LightShadows.Hard : pair.Value;
            }

            QualitySettings.vSyncCount = GameSettings.VSync.On ? 1 : 0;
            Application.targetFrameRate = GameSettings.VSync.On ? -1
                : FrameLimits[Mathf.RoundToInt(GameSettings.FrameLimit.Value)];

            SetHdr(GameSettings.Hdr.On);
            if (HDROutputSettings.main.available && HDROutputSettings.main.active)
                HDROutputSettings.main.paperWhiteNits = GameSettings.HdrBrightness.Value;

            if (!Application.isEditor)
                Screen.fullScreenMode = GameSettings.Fullscreen.On ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

            if (!GameState.Seated && !GameState.InMenu) mainCamera.fieldOfView = GameSettings.FieldOfView.Value;
        }
    }
}
