using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nachtschicht
{
    /// <summary>Überträgt die Grafik-Einstellungen auf Kamera, Post-Processing und Schatten.</summary>
    public class DisplaySettings : MonoBehaviour
    {
        public Camera mainCamera;
        public Volume volume;

        ColorAdjustments color;
        FilmGrain grain;
        Vignette vignette;
        ChromaticAberration aberration;
        float baseExposure, baseGrain, baseVignette;

        readonly Dictionary<Light, LightShadows> shadows = new Dictionary<Light, LightShadows>();
        UniversalRenderPipelineAsset pipeline;
        float originalScale;
        int originalVSync;

        void Start()
        {
            // "profile" liefert eine Kopie, das Asset selbst bleibt unverändert.
            var profile = volume.profile;
            if (profile.TryGet(out color)) baseExposure = color.postExposure.value;
            if (profile.TryGet(out grain)) baseGrain = grain.intensity.value;
            if (profile.TryGet(out vignette)) baseVignette = vignette.intensity.value;
            profile.TryGet(out aberration);

            foreach (var light in FindObjectsByType<Light>()) shadows[light] = light.shadows;

            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null) originalScale = pipeline.renderScale;
            originalVSync = QualitySettings.vSyncCount;

            GameSettings.Changed += Apply;
            Apply();
        }

        void OnDestroy()
        {
            GameSettings.Changed -= Apply;
            // Im Editor würden diese Werte sonst über das Spielende hinaus bestehen bleiben.
            if (pipeline != null) pipeline.renderScale = originalScale;
            QualitySettings.vSyncCount = originalVSync;
        }

        void Apply()
        {
            if (color != null) color.postExposure.Override(baseExposure + GameSettings.Brightness.Value * 0.9f);
            if (grain != null) grain.intensity.Override(Mathf.Clamp01(baseGrain * GameSettings.FilmGrain.Value * 2f));
            if (vignette != null) vignette.intensity.Override(Mathf.Clamp01(baseVignette * GameSettings.Vignette.Value * 2f));
            if (aberration != null) aberration.active = GameSettings.Aberration.On;

            int quality = Mathf.RoundToInt(GameSettings.Quality.Value);
            mainCamera.GetUniversalAdditionalCameraData().antialiasing = quality == 2
                ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                : AntialiasingMode.FastApproximateAntialiasing;
            if (pipeline != null) pipeline.renderScale = quality == 0 ? 0.7f : quality == 1 ? 0.85f : 1f;

            foreach (var pair in shadows)
            {
                if (pair.Key == null) continue;
                pair.Key.shadows = pair.Value == LightShadows.None || quality == 0 ? LightShadows.None
                    : quality == 1 ? LightShadows.Hard : pair.Value;
            }

            QualitySettings.vSyncCount = GameSettings.VSync.On ? 1 : 0;
            Application.targetFrameRate = GameSettings.VSync.On ? -1 : 144;

            if (!Application.isEditor)
                Screen.fullScreenMode = GameSettings.Fullscreen.On ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

            if (!GameState.Seated && !GameState.InMenu) mainCamera.fieldOfView = GameSettings.FieldOfView.Value;
        }
    }
}
