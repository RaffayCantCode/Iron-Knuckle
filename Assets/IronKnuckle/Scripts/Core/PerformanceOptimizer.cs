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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyBootOptimizations()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Detect older / low-RAM Android devices (<= 3 GB RAM or <= 4 CPU cores)
            IsLowEndDevice = Application.isMobilePlatform &&
                             (SystemInfo.systemMemorySize <= 3200 || SystemInfo.processorCount <= 4);

            // Cap frame rate cleanly instead of sluggish default 30fps or uncapped thermal throttling
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = IsLowEndDevice ? 60 : 60;

            // Lightweight mobile PhysX settings (massive CPU savings on quad-core ARM phones)
            Physics.defaultSolverIterations = 4;
            Physics.defaultSolverVelocityIterations = 1;

            // Keep skinning & texture filtering lightweight
            QualitySettings.skinWeights = SkinWeights.TwoBones;
            if (IsLowEndDevice)
            {
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                QualitySettings.lodBias = 0.7f;
            }

            // Tune active URP pipeline asset dynamically for budget devices
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                if (IsLowEndDevice)
                {
                    urp.renderScale = 0.80f;
                    urp.msaaSampleCount = 1;
                    urp.shadowDistance = 22f;
                    urp.supportsHDR = false;
                }
                else if (Application.isMobilePlatform)
                {
                    urp.renderScale = 0.90f;
                    urp.msaaSampleCount = 2;
                    urp.shadowDistance = 28f;
                    urp.supportsHDR = false;
                }
            }
        }
    }
}
