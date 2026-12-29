using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Standalone ScriptableObject defining one plush toy species (ID, label, 3D model, voice call, and editor portrait).
    /// Add, edit, duplicate, or remove entries inside <see cref="ToyCatalog"/> without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Plush Parade/Toy Definition")]
    public sealed class ToyDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable positive numeric ID stored inside LevelAsset groups (1..N). Keep existing IDs stable.")]
        [Min(1)] public int id = 1;

        [Tooltip("Friendly name shown in the Level Dashboard, Toy Catalog, and Spyglass labels.")]
        public string displayName;

        [Tooltip("When false, hides this toy from the Level Dashboard palette without breaking existing references.")]
        public bool active = true;

        [Header("Visuals & Audio")]
        [Tooltip("3D plush toy prefab spawned inside packing boxes and on the conveyor belt.")]
        public GameObject prefab;

        [Tooltip("Optional mono WAV call played once when a group of this toy first enters the belt.")]
        public AudioClip callClip;

        [Tooltip("Portrait texture shown in the Level Dashboard and Toy Catalog. Falls back to Swatch Color if unset.")]
        public Texture2D portrait;

        [Tooltip("Fallback tint color shown when no portrait texture is assigned.")]
        public Color swatchColor = new(0.95f, 0.75f, 0.85f, 1f);

        /// <summary>Core species value corresponding to <see cref="id"/>.</summary>
        public Species Species => (Species)id;

        /// <summary>Friendly display label falling back to the asset name.</summary>
        public string DisplayLabel => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    }
}
