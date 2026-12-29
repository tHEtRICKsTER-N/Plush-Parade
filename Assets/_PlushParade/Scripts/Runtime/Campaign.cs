using System.Collections.Generic;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Single source of truth defining the ordered list of playable <see cref="LevelAsset"/> stages.
    /// Add, reorder, duplicate, or remove entries directly from the Level Dashboard with no code edits.
    /// </summary>
    [CreateAssetMenu(menuName = "Plush Parade/Campaign")]
    public sealed class Campaign : ScriptableObject
    {
        /// <summary>Ordered sequence of level assets played from Level 1 through Level N.</summary>
        [Tooltip("Ordered list of playable LevelAsset ScriptableObjects (index 0 is Level 1).")]
        public List<LevelAsset> levels = new();

        /// <summary>Total number of levels currently in this campaign.</summary>
        public int Count => levels != null ? levels.Count : 0;

        /// <summary>Returns the level asset for a 1-based stage number, or null if out of range.</summary>
        public LevelAsset GetLevel(int oneBasedNumber) =>
            levels != null && oneBasedNumber >= 1 && oneBasedNumber <= levels.Count
                ? levels[oneBasedNumber - 1]
                : null;

        /// <summary>Returns the zero-based index of <paramref name="asset"/> in this campaign, or -1 if absent.</summary>
        public int IndexOf(LevelAsset asset) => levels != null && asset ? levels.IndexOf(asset) : -1;
    }
}
