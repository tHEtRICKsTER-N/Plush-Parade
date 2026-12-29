using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Selects and applies mobile frame-rate targets that divide the active display refresh rate evenly.
    /// </summary>
    public static class FrameRatePolicy
    {
        /// <summary>Standard frame-rate options offered in the Settings panel.</summary>
        public static readonly int[] Targets = { 30, 60, 90, 120 };

        // Avoid uneven frame pacing by offering whole refresh intervals only.
        /// <summary>Returns true when <paramref name="fps"/> is a preset target that evenly divides <paramref name="hz"/>.</summary>
        public static bool Supports(int hz, int fps) =>
            hz > 0 && fps > 0 && hz % fps == 0 && System.Array.IndexOf(Targets, fps) >= 0;

        /// <summary>
        /// Picks the best supported frame rate for a display refresh rate, preferring the saved choice
        /// and falling back through 60, 90, 30, or the closest integer divisor near 60 FPS.
        /// </summary>
        public static int Resolve(int hz, int preferred)
        {
            if (hz <= 0) return 60;
            if (Supports(hz, preferred)) return preferred;
            if (Supports(hz, 60)) return 60;
            if (Supports(hz, 90)) return 90;
            if (Supports(hz, 30)) return 30;
            // Fallback for unusual refresh rates (e.g., 75 Hz or 144 Hz).
            return hz / Mathf.Max(1, Mathf.RoundToInt(hz / 60f));
        }

        /// <summary>Current display refresh rate rounded to the nearest whole Hz.</summary>
        public static int Refresh => Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);

        /// <summary>Applies the resolved <see cref="Application.targetFrameRate"/> on mobile platforms.</summary>
        public static void Apply()
        {
            if (Application.isMobilePlatform)
                Application.targetFrameRate = Resolve(Refresh, PlayerPrefs.GetInt("Parade.FPS", 60));
        }
    }
}
