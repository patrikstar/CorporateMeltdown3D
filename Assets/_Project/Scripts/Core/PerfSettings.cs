using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Глобальные настройки производительности, применяются один раз при запуске.</summary>
    public static class PerfSettings
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
#if !UNITY_WEBGL
            // В браузере частоту кадров задаёт requestAnimationFrame, targetFrameRate там только мешает.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
