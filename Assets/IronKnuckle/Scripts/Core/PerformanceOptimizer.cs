#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IronKnuckle
{
    /// <summary>
    /// Automatic device-tier performance optimizer ensuring Iron Knuckle runs smoothly
    /// at stable frame rates even on older, low-RAM budget Android smartphones.
    /// </summary>
    public static class PerformanceOptimizer
    {
        public static bool IsLowEndDevice { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyBootOptimizations()
        {
            try
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;

                // Detect older / low-RAM Android devices (<= 3 GB RAM or <= 4 CPU cores)
                IsLowEndDevice = Application.isMobilePlatform &&
                                 (SystemInfo.systemMemorySize <= 3200 || SystemInfo.processorCount <= 4);

                // Cap frame rate cleanly instead of sluggish default 30fps or uncapped thermal throttling
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;

                // Lightweight mobile PhysX & quality settings
                Physics.defaultSolverIterations = 4;
                Physics.defaultSolverVelocityIterations = 1;
                QualitySettings.skinWeights = SkinWeights.TwoBones;

                if (IsLowEndDevice)
                {
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    QualitySettings.lodBias = 0.7f;
                }

                // Never mutate URP shadowCascadeCount at runtime on Android (baked cleanly into Mobile_RPAsset).
                // Only dial down renderScale / MSAA dynamically on truly low-RAM budget devices.
                if (IsLowEndDevice && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                {
                    urp.renderScale = 0.78f;
                    urp.msaaSampleCount = 1;
                    urp.shadowDistance = 20f;
                    urp.supportsHDR = false;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[PerformanceOptimizer] Skipped non-critical mobile optimization: " + ex.Message);
            }
        }
    }
}
