using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Persists the player's current 1-based campaign stage in PlayerPrefs.
    /// Adapts automatically when levels are added or removed from <see cref="Campaign"/>.
    /// </summary>
    public static class CampaignSave
    {
        const string StageKey = "Parade.Stage";
        const string CompletedKey = "Parade.Completed";

        /// <summary>Current unlocked 1-based level clamped to <c>1..totalLevels</c>.</summary>
        public static int Level(int totalLevels) =>
            totalLevels <= 0 ? 1 : Mathf.Clamp(PlayerPrefs.GetInt(StageKey, 1), 1, totalLevels);

        /// <summary>True when saved progress has cleared the final level of the current campaign.</summary>
        public static bool IsFinished(int totalLevels) =>
            totalLevels > 0 && PlayerPrefs.GetInt(StageKey, 1) > totalLevels;

        /// <summary>True once the player has completed the full campaign at least once.</summary>
        public static bool Completed => PlayerPrefs.GetInt(CompletedKey, 0) == 1;

        /// <summary>Resets saved progress back to Level 1 while preserving <see cref="Completed"/>.</summary>
        public static void Begin() => Write(1);

        /// <summary>Advances progress when the active level is cleared.</summary>
        public static void Win(int level, int totalLevels)
        {
            if (totalLevels <= 0 || level != Level(totalLevels) || IsFinished(totalLevels)) return;
            if (level >= totalLevels) PlayerPrefs.SetInt(CompletedKey, 1);
            Write(level + 1);
        }

        static void Write(int stage)
        {
            PlayerPrefs.SetInt(StageKey, stage);
            PlayerPrefs.Save();
        }
    }
}
