using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Ordered ScriptableObject registry of all <see cref="ToyDefinition"/> assets used by gameplay,
    /// the silhouette atlas baker, audio departure calls, and the Level Dashboard.
    /// </summary>
    [CreateAssetMenu(menuName = "Plush Parade/Toy Catalog")]
    public sealed class ToyCatalog : ScriptableObject
    {
        /// <summary>Default asset path for the project's ToyCatalog.</summary>
        public const string DefaultPath = "Assets/_PlushParade/Toys/ToyCatalog.asset";

        /// <summary>Atlas column count used when baking the dynamic ready-silhouette texture.</summary>
        public const int AtlasColumns = 4;

        /// <summary>Ordered list of toy definitions.</summary>
        [Tooltip("Ordered list of toy definitions. Lookups match by numeric ID so reordering never breaks saved levels.")]
        public List<ToyDefinition> toys = new();

        /// <summary>Total entries in the catalog.</summary>
        public int Count => toys != null ? toys.Count : 0;

        /// <summary>Number of rows required to pack all catalog toys into a <see cref="AtlasColumns"/>-wide silhouette atlas.</summary>
        public int AtlasRows => Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(1, Count) / (float)AtlasColumns));

        /// <summary>Finds a toy definition by Core <see cref="Species"/> ID.</summary>
        public ToyDefinition Find(Species species) => FindById((int)species);

        /// <summary>Finds a toy definition by numeric ID.</summary>
        public ToyDefinition FindById(int id)
        {
            if (toys == null) return null;
            for (int i = 0; i < toys.Count; i++)
            {
                var t = toys[i];
                if (t && t.id == id) return t;
            }
            return null;
        }

        /// <summary>Zero-based atlas tile index matching <see cref="SilhouetteBaker"/> order, or -1 if absent.</summary>
        public int TileIndex(Species species)
        {
            if (toys == null) return -1;
            int id = (int)species;
            for (int i = 0; i < toys.Count; i++)
                if (toys[i] && toys[i].id == id) return i;
            return -1;
        }

        /// <summary>Returns the configured display label for <paramref name="species"/>, falling back to the enum name.</summary>
        public string DisplayName(Species species) =>
            Find(species) is { } def ? def.DisplayLabel : species.ToString();

        /// <summary>Returns the 3D prefab for <paramref name="species"/>, or null if absent.</summary>
        public GameObject Prefab(Species species) => Find(species)?.prefab;

        /// <summary>Returns the optional departure voice clip for <paramref name="species"/>.</summary>
        public AudioClip CallClip(Species species) => Find(species)?.callClip;

        /// <summary>Returns the next unused positive numeric ID (starting from 1).</summary>
        public int NextId()
        {
            int max = 0;
            if (toys != null)
                foreach (var t in toys)
                    if (t && t.id > max) max = t.id;
            return max + 1;
        }

        /// <summary>Returns all valid species IDs currently registered in this catalog.</summary>
        public IReadOnlyCollection<Species> ValidSpecies(bool activeOnly = false)
        {
            if (toys == null) return System.Array.Empty<Species>();
            return toys.Where(t => t && (!activeOnly || t.active)).Select(t => t.Species).ToArray();
        }
    }
}
