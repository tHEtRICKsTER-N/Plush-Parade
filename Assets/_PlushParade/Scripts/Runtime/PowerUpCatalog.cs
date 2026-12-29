using System.Collections.Generic;
using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Dynamic ordered ScriptableObject registry holding <see cref="PowerUpDefinition"/> assets and the Hint search budget.
    /// </summary>
    [CreateAssetMenu(menuName = "Plush Parade/Power-up catalog")]
    public sealed class PowerUpCatalog : ScriptableObject
    {
        /// <summary>Default asset path for the project's PowerUpCatalog.</summary>
        public const string DefaultPath = "Assets/_PlushParade/PowerUps/Catalog.asset";

        /// <summary>Ordered list of configured power-up definitions rendered on the Button Garland ribbon.</summary>
        [Tooltip("Ordered list of power-up definitions. Reorder directly in the Power-Ups dashboard.")]
        public List<PowerUpDefinition> tools = new();

        /// <summary>Branch limit passed to <see cref="GameSession.Refill"/> for Hint search.</summary>
        [Tooltip("Maximum branches examined for one hint. Larger budgets take more CPU time.")]
        [Range(6, 64)] public int hintBranches = 32;

        /// <summary>Total configured entries in this catalog.</summary>
        public int Count => tools != null ? tools.Count : 0;

        /// <summary>Looks up the first definition matching <paramref name="tool"/>, or returns null if absent.</summary>
        public PowerUpDefinition Find(Tool tool)
        {
            if (tools != null)
                for (int i = 0; i < tools.Count; i++)
                    if (tools[i] && tools[i].tool == tool) return tools[i];
            return null;
        }

        /// <summary>Returns the tray index of the first definition matching <paramref name="tool"/>, or -1 if absent.</summary>
        public int IndexOf(Tool tool)
        {
            if (tools != null)
                for (int i = 0; i < tools.Count; i++)
                    if (tools[i] && tools[i].tool == tool) return i;
            return -1;
        }
    }
}
