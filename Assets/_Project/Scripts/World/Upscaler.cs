using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nachtschicht
{
    /// <summary>
    /// DLSS (nur NVIDIA RTX) und FSR 3 (jede Karte mit DirectX 12). Beide liegen Unity bei; die Optionen dafür
    /// hängen als Unterobjekte am PC_RPAsset (angelegt vom Szenen-Builder).
    /// Frame-Generation bietet URP nicht an.
    /// </summary>
    public static class Upscaler
    {
        public const int Off = 0, Dlss = 1, Fsr = 2;

        const string DlssId = "nvidia.dlss4", FsrId = "amd.fsr3", AutoId = "unity.auto";

        static bool? dlss, fsr;

        public static bool DlssAvailable => dlss ?? (dlss = CheckDlss()).Value;
        public static bool FsrAvailable => fsr ?? (fsr = CheckFsr()).Value;

        /// <summary>Was wirklich läuft: die Wahl des Spielers, sofern die Grafikkarte sie kann.</summary>
        public static int Current
        {
            get
            {
                int wish = Mathf.RoundToInt(GameSettings.Upscaling.Value);
                if (wish == Dlss && !DlssAvailable) return Off;
                if (wish == Fsr && !FsrAvailable) return Off;
                return wish;
            }
        }

        /// <summary>Stufe: 0 volle Auflösung (nur Kantenglättung), 1 Qualität, 2 Mittel, 3 Schnell.</summary>
        public static void Apply(UniversalRenderPipeline pipeline, UniversalRenderPipelineAsset asset)
        {
            int level = Mathf.RoundToInt(GameSettings.UpscaleLevel.Value);
            string id = AutoId;
#if ENABLE_NVIDIA
            if (Current == Dlss && asset.GetUpscalerOptions(DlssId) is DLSSOptions nvidia)
            {
                nvidia.dlssQualityMode = level == 0 ? UnityEngine.NVIDIA.DLSSQuality.DLAA
                    : level == 1 ? UnityEngine.NVIDIA.DLSSQuality.MaximumQuality
                    : level == 2 ? UnityEngine.NVIDIA.DLSSQuality.Balanced
                    : UnityEngine.NVIDIA.DLSSQuality.MaximumPerformance;
                id = DlssId;
            }
#endif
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

        static bool CheckDlss()
        {
#if ENABLE_NVIDIA
            if (!UnityEngine.NVIDIA.NVUnityPlugin.IsLoaded()) return false;
            if (!SystemInfo.graphicsDeviceVendor.ToLowerInvariant().Contains("nvidia")) return false;
            var device = UnityEngine.NVIDIA.GraphicsDevice.device ?? UnityEngine.NVIDIA.GraphicsDevice.CreateGraphicsDevice();
            return device != null && device.IsFeatureAvailable(UnityEngine.NVIDIA.GraphicsDeviceFeature.DLSS);
#else
            return false;
#endif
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
