using System;
using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    [Serializable]
    public class Stage
    {
        public LevelAsset level;
        public Species[] species;
        public int boxes, capacity;
        public Vector2Int taps;
    }

    [CreateAssetMenu(menuName = "Plush Parade/Campaign")]
    public sealed class Campaign : ScriptableObject
    {
        public Stage first = new(), second = new(), third = new();
        public Stage[] Stages => new[] { first, second, third };
    }
}
