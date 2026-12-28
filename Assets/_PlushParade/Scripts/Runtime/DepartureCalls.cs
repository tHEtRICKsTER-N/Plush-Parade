using System.Collections.Generic;
using PlushParade.Core;

namespace PlushParade
{
    // One tracker per board. A partial release starts a new group, even for the same species.
    public sealed class DepartureCalls
    {
        readonly HashSet<long> first = new();

        public Species? Consume(GameEvent e)
        {
            if (e.Kind==EventKind.ReleaseAccepted)
            {
                for (int i=0;i<e.Batch.Count;i++)
                    if (i==0 || e.Batch[i].Species!=e.Batch[i-1].Species)
                        first.Add(e.Batch[i].Id);
            }
            else if (e.Kind==EventKind.ToyEnteredBelt && e.Toy is Toy toy && first.Remove(toy.Id))
                return toy.Species;
            return null;
        }
    }
}
