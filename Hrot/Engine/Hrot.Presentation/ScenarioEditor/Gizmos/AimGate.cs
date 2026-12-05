using Fdp.Core;
using Fdp.Toolkit.Replay;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐ U-3 (docs/designs/training/DESIGN_Marksmanship_Training.md §5d, T-38) — THE ONE RULE for hiding the aim picture from a trainee: an assessment must not show the answer. The <c>TrainingAim</c> layer is hidden while
/// <b>this node's station drives a man carrying <see cref="Hrot.Common.TraineeOf"/></b> AND <b>the run is live</b> — no recording is being shown (<see cref="ReplayState.IsActive"/>: a During Action Review, the debrief's
/// Watch replay and a replay all set it on the world they show). So the same <see cref="AimedShotGizmo"/> draws in a review, in a replay and to an instructor / the editor with no second code path; the rule is applied where
/// the layer mask is built (<c>LayerControlGizmo.HideTrainingAim</c>, wired once by <c>MapInteractionPack.AttachMapLayers</c>), never inside the gizmo.
/// <para>⭐ How a node knows its man: the map's own first-person station (<c>PossessionStation.Unit</c>) FOLLOWS the replicated <c>PossessedBy</c> — a man held by this node's station, a body or a training cabin seat
/// (<c>CabinSeats</c>) — so it is the one place; the gate takes that man.</para>
/// </summary>
public static class AimGate
{
    /// <summary>True when <paramref name="man"/> (the man this node's station drives; null = none) is a trainee and the run is live on <paramref name="world"/>.</summary>
    public static bool HiddenForTrainee(EntityRepository world, Entity man)
    {
        if (man.IsNull || !world.IsAlive(man)) return false;
        if (!world.IsComponentTypeRegistered<Hrot.Common.TraineeOf>() || !world.HasComponent<Hrot.Common.TraineeOf>(man)) return false;
        return !ReplayState.IsActive(world);
    }
}
