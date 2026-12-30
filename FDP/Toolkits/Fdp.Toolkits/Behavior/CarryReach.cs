using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-16041</c> (Q116 §3b) — how high a man can CLIMB, given what he is CARRYING: his own haul-over, unless he carries something that reaches
    /// higher (a boarding ladder), in which case the thing's own <see cref="Fdp.Toolkit.Combat.Mountable.ClimbReachM"/>.
    /// <para>🔒 The user settled the modelling (<c>2026-12-28</c>): <i>"what a climbing reach has to do with a man's preset? like that we would need to
    /// define 'pirate' as type who can reach higher than some other? does that make sense?"</i> ⛔ It does not — the reach is the LADDER's. ⭐ This is the
    /// deliberate sibling of <see cref="CarryLoad.Factor"/>: the same <see cref="PassengerBuffer"/> walk, the same per-step cost the muscle already pays,
    /// and the same precedent that a carried thing changes one of his movement numbers with the number living on the thing.</para>
    /// <para>⭐ Hot path (<c>R-2084</c>): no allocation, no LINQ — an index loop over the fixed buffer, read-only.</para>
    /// </summary>
    public static class CarryReach
    {
        /// <summary>How high <paramref name="man"/> can climb (m): the best of <paramref name="ownReachM"/> and anything he carries.</summary>
        public static float Of(EntityRepository repo, Entity man, float ownReachM)
        {
            if (!repo.IsComponentTypeRegistered<PassengerBuffer>() || !repo.HasComponent<PassengerBuffer>(man)) return ownReachM;
            ref readonly var buffer = ref repo.GetComponentRO<PassengerBuffer>(man);
            if (buffer.Count == 0) return ownReachM;
            float best = ownReachM;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var load = buffer.Passengers[i];
                if (load.IsNull || !Fdp.Toolkit.Combat.Items.IsMountable(repo, load)) continue;
                float r = repo.GetComponentRO<Fdp.Toolkit.Combat.Mountable>(load).ClimbReachM;
                if (r > best) best = r;   // ⭐ the BEST of what he carries — two ladders are not a taller ladder
            }
            return best;
        }
    }
}
