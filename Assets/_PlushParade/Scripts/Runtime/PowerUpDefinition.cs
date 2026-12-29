using UnityEngine;
using PlushParade.Core;
namespace PlushParade
{
    [CreateAssetMenu(menuName="Plush Parade/Power-up")]
    public sealed class PowerUpDefinition : ScriptableObject
    {
        [Tooltip("Rule implemented by the Core game session.")]
        public Tool tool;
        [Tooltip("Fallback button text when no icon is assigned.")]
        public string caption;
        [Tooltip("First campaign level for this tool. The tray appears from Level 2.")]
        [Range(1,3)] public int stage=1;
        [Tooltip("Uses granted at the start of each attempt. Shared category limits still apply.")]
        [Range(0,1)] public int charges=1;
        [Tooltip("Duration in seconds of the effect before the belt resumes.")]
        [Range(.4f,.8f)] public float duration=.55f;
        [Tooltip("Hide from normal builds. Only available from the development tools menu.")]
        public bool experimental;
        [Header("Presentation")]
        [Tooltip("Transparent sprite for the button on the ribbon.")]
        public Sprite icon;
        [Tooltip("Prefab that travels from the ribbon to the selected toy.")]
        public GameObject model;
        [Tooltip("Optional activation sound. Leave empty to use the standard click.")]
        public AudioClip sound;
        [Tooltip("Reserved for custom effects. The current flourish uses pooled UI stars.")]
        public ParticleSystem sparkle;
    }
}
