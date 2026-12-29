using System.Collections.Generic;
using PlushParade.Core;

namespace PlushParade
{
    // One tracker per board. A partial release starts a new group, even for the same species.
    /// <summary>
    /// Filters simulation events so each distinct released animal group plays its voice call only once
    /// when its leading toy steps onto the conveyor belt.
    /// </summary>
    public sealed class DepartureCalls
    {
        /// <summary>IDs of toys that are the first member of each species run in an accepted batch.</summary>
        readonly HashSet<long> first = new();

        /// <summary>
        /// Inspects a <see cref="GameEvent"/> and returns the species to voice if that event marks
        /// the first toy of a released run entering the belt; otherwise returns null.
        /// </summary>
        public Species? Consume(GameEvent e)
        {
            if (e.Kind==EventKind.ReleaseAccepted)
            {
                // Remember index 0 and any toy where the species changes (e.g. a stitched pair).
                for (int i=0;i<e.Batch.Count;i++)
                    if (i==0 || e.Batch[i].Species!=e.Batch[i-1].Species)
                        first.Add(e.Batch[i].Id);
            }
            // Remove the ID when consumed so replaying the same event never triggers a duplicate call.
            else if (e.Kind==EventKind.ToyEnteredBelt && e.Toy is Toy toy && first.Remove(toy.Id))
                return toy.Species;
            return null;
        }
    }
}
