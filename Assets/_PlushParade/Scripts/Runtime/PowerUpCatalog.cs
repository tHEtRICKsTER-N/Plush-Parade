using UnityEngine;
using PlushParade.Core;
namespace PlushParade
{
    /// <summary>
    /// ScriptableObject registry holding all <see cref="PowerUpDefinition"/> assets and the Hint search budget.
    /// </summary>
    [CreateAssetMenu(menuName="Plush Parade/Power-up catalog")]
    public sealed class PowerUpCatalog : ScriptableObject
    {
        /// <summary>Configured power-up definitions available to the game.</summary>
        [Tooltip("One definition per tool. The Tool field identifies each entry independently of its position.")]
        public PowerUpDefinition[] tools;

        /// <summary>Branch limit passed to <see cref="PlushParade.Core.GameSession.Refill"/> for Hint search.</summary>
        [Tooltip("Maximum branches examined for one hint. Larger budgets take more CPU time.")]
        [Range(6,64)] public int hintBranches=32;

        /// <summary>Looks up the definition matching <paramref name="tool"/>, or returns null if absent.</summary>
        public PowerUpDefinition Find(Tool tool)
        {
            if (tools!=null)
                foreach(var entry in tools)
                    if (entry && entry.tool==tool) return entry;
            return null;
        }
    }
}
