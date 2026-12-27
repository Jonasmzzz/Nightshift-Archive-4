using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nachtschicht
{
    /// <summary>
    /// FSR 3 (jede Karte mit DirectX 12). Es liegt Unity bei; die Optionen dafür
    /// hängen als Unterobjekte am PC_RPAsset (angelegt vom Szenen-Builder).
    /// Frame-Generation bietet URP nicht an.
    /// </summary>
    public static class Upscaler
    {
        // Die Werte stehen in den Einstellungen der Spieler; 1 war früher ein zweites Verfahren und zählt als aus.
        public const int Off = 0, Fsr = 2;

        const string FsrId = "amd.fsr3", AutoId = "unity.auto";

        static bool? fsr;

        public static bool FsrAvailable => fsr ?? (fsr = CheckFsr()).Value;

        /// <summary>Was wirklich läuft: die Wahl des Spielers, sofern die Grafikkarte sie kann.</summary>
        public static int Current
        {
            get
            {
                int wish = Mathf.RoundToInt(GameSettings.Upscaling.Value);
                return wish == Fsr && FsrAvailable ? Fsr : Off;
            }
        }

        /// <summary>Stufe: 0 volle Auflösung (nur Kantenglättung), 1 Qualität, 2 Mittel, 3 Schnell.</summary>
        public static void Apply(UniversalRenderPipeline pipeline, UniversalRenderPipelineAsset asset)
        {
            int level = Mathf.RoundToInt(GameSettings.UpscaleLevel.Value);
            string id = AutoId;
#if ENABLE_AMD
            if (Current == Fsr && asset.GetUpscalerOptions(FsrId) is FSR3Options amd)
            {
                amd.fsr3QualityMode = level == 0 ? UnityEngine.AMD.FSR3Quality.NativeAA
                    : level == 1 ? UnityEngine.AMD.FSR3Quality.Quality
                    : level == 2 ? UnityEngine.AMD.FSR3Quality.Balanced
                    : UnityEngine.AMD.FSR3Quality.Performance;
                amd.enableSharpening = true;
                amd.sharpness = 0.6f;
                id = FsrId;
            }
#endif
            pipeline.SetUpscaler(id);
        }

        static bool CheckFsr()
        {
#if ENABLE_AMD
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12) return false;
            if (!UnityEngine.AMD.AMDUnityPlugin.IsLoaded()) return false;
            var device = UnityEngine.AMD.GraphicsDevice.device ?? UnityEngine.AMD.GraphicsDevice.CreateGraphicsDevice();
            return device != null && device.IsFeatureAvailable(UnityEngine.AMD.GraphicsDeviceFeature.FSRUpscale3);
#else
            return false;
#endif
        }
    }
}
