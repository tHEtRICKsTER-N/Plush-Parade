using UnityEngine;
using PlushParade.Core;
namespace PlushParade
{
    /// <summary>
    /// Data asset configuring the gameplay unlock, charge count, timing, and visual flourish for one Button Garland tool.
    /// </summary>
    [CreateAssetMenu(menuName="Plush Parade/Power-up")]
    public sealed class PowerUpDefinition : ScriptableObject
    {
        /// <summary>Core simulation tool enum bound to this definition.</summary>
        [Tooltip("Rule implemented by the Core game session.")]
        public Tool tool;

        /// <summary>Fallback display text shown if no icon sprite is assigned.</summary>
        [Tooltip("Fallback button text when no icon is assigned.")]
        public string caption;

        /// <summary>First campaign level where this tool becomes unlocked.</summary>
        [Tooltip("First campaign level for this tool. The tray appears from Level 2.")]
        [Range(1,3)] public int stage=1;

        /// <summary>Charges granted when a level attempt starts or refills.</summary>
        [Tooltip("Uses granted at the start of each attempt. Shared category limits still apply.")]
        [Range(0,1)] public int charges=1;

        /// <summary>Flourish pause duration in seconds before simulation resumes.</summary>
        [Tooltip("Duration in seconds of the effect before the belt resumes.")]
        [Range(.4f,.8f)] public float duration=.55f;

        /// <summary>When true, hides this tool outside the developer tools menu.</summary>
        [Tooltip("Hide from normal builds. Only available from the development tools menu.")]
        public bool experimental;

        [Header("Presentation")]
        /// <summary>Enamel icon sprite rendered inside the stitched garland button.</summary>
        [Tooltip("Transparent sprite for the button on the ribbon.")]
        public Sprite icon;

        /// <summary>3D tool prop prefab animated from the button toward the target box.</summary>
        [Tooltip("Prefab that travels from the ribbon to the selected toy.")]
        public GameObject model;

        /// <summary>Optional sound effect played when activating this tool.</summary>
        [Tooltip("Optional activation sound. Leave empty to use the standard click.")]
        public AudioClip sound;

        /// <summary>Optional particle system slot reserved for future custom effects.</summary>
        [Tooltip("Reserved for custom effects. The current flourish uses pooled UI stars.")]
        public ParticleSystem sparkle;
    }
}
