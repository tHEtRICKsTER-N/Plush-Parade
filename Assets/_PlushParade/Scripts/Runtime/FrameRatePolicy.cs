using UnityEngine;

namespace PlushParade
{
    public static class FrameRatePolicy
    {
        public static readonly int[] Targets = { 30, 60, 90, 120 };

        // Avoid uneven frame pacing by offering whole refresh intervals only.
        public static bool Supports(int hz, int fps) =>
            hz > 0 && fps > 0 && hz % fps == 0 && System.Array.IndexOf(Targets, fps) >= 0;

        public static int Resolve(int hz, int preferred)
        {
            if (hz <= 0) return 60;
            if (Supports(hz, preferred)) return preferred;
            if (Supports(hz, 60)) return 60;
            if (Supports(hz, 90)) return 90;
            if (Supports(hz, 30)) return 30;
            return hz / Mathf.Max(1, Mathf.RoundToInt(hz / 60f));
        }

        public static int Refresh => Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);

        public static void Apply()
        {
            if (Application.isMobilePlatform)
                Application.targetFrameRate = Resolve(Refresh, PlayerPrefs.GetInt("Parade.FPS", 60));
        }
    }
}
