using UnityEngine;
using PlushParade.Core;
namespace PlushParade
{
    [CreateAssetMenu(menuName="Plush Parade/Power-up catalog")]
    public sealed class PowerUpCatalog : ScriptableObject
    {
        [Tooltip("One definition per tool. The Tool field identifies each entry independently of its position.")]
        public PowerUpDefinition[] tools;
        [Tooltip("Maximum branches examined for one hint. Larger budgets take more CPU time.")]
        [Range(6,64)] public int hintBranches=32;
        public PowerUpDefinition Find(Tool tool)
        {
            if (tools!=null)
                foreach(var entry in tools)
                    if (entry && entry.tool==tool) return entry;
            return null;
        }
    }
}
