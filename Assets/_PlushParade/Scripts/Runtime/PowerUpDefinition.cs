using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Data asset configuring the gameplay unlock, charge count, colors, copy, timing, and visual flourish
    /// for one Button Garland tool. Manage entries from the Power-Ups tab of the Level Dashboard.
    /// </summary>
    [CreateAssetMenu(menuName = "Plush Parade/Power-up")]
    public sealed class PowerUpDefinition : ScriptableObject
    {
        /// <summary>Core simulation tool rule bound to this definition.</summary>
        [Tooltip("Rule implemented by the Core game session.")]
        public Tool tool;

        /// <summary>Fallback display text shown if no icon sprite is assigned.</summary>
        [Tooltip("Fallback button text when no icon is assigned.")]
        public string caption;

        /// <summary>Short designer description shown in the Power-Ups dashboard.</summary>
        [TextArea(1, 2)]
        [Tooltip("Designer note describing what this power-up does.")]
        public string description;

        /// <summary>Master enable switch so tools can be hidden/disabled without deleting the asset.</summary>
        [Tooltip("When false, hides this tool from the Button Garland tray without deleting its asset.")]
        public bool enabled = true;

        /// <summary>First campaign level where this tool becomes unlocked (supports any N-level campaign).</summary>
        [Tooltip("First campaign level for this tool (1..N). The tray appears from Level 2.")]
        [Min(1)] public int stage = 1;

        /// <summary>Charges granted when a level attempt starts or refills.</summary>
        [Tooltip("Uses granted at the start of each attempt. Shared category limits still apply.")]
        [Range(0, 5)] public int charges = 1;

        /// <summary>Flourish pause duration in seconds before simulation resumes.</summary>
        [Tooltip("Duration in seconds of the effect before the belt resumes.")]
        [Range(.2f, 1.5f)] public float duration = .55f;

        /// <summary>When true, hides this tool outside the developer tools menu.</summary>
        [Tooltip("Hide from normal builds. Only available from the development tools menu.")]
        public bool experimental;

        [Header("Button Styling")]
        [Tooltip("Pastel center fill color of the stitched Button Garland button.")]
        public Color32 buttonFill = new(143, 222, 208, 255);

        [Tooltip("Contrasting stitched rim color of the Button Garland button.")]
        public Color32 buttonEdge = new(31, 115, 110, 255);

        [Tooltip("Peak scale of the flying 3D tool prop during its flourish animation.")]
        [Range(.5f, 2f)] public float modelScale = 1.28f;

        [Header("Messages (optional)")]
        [Tooltip("Optional toast shown when the tool activates. Leave blank for default copy.")]
        public string activateHint;

        [Tooltip("Optional toast shown when no valid target exists. Leave blank for default copy.")]
        public string emptyHint;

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
