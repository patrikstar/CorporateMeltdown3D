using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Глобальные настройки производительности, применяются один раз при запуске.</summary>
    public static class PerfSettings
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
