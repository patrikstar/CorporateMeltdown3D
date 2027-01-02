using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Global performance settings, applied once at startup.</summary>
    public static class PerfSettings
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
#if !UNITY_WEBGL
            // In a browser requestAnimationFrame sets the frame rate, targetFrameRate only gets in the way.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
