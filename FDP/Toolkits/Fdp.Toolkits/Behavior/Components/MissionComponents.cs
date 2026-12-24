using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Components
{
    /// <summary>
    /// Condition that must be met for a <see cref="MissionTaskSlot"/> to advance to the next phase.
    /// </summary>
    public enum MissionTrigger : byte
    {
        /// <summary>Advances when <see cref="MissionPlanQueue.TaskElapsedSeconds"/> >= <see cref="MissionTaskSlot.TriggerParam"/>.</summary>
        TimerElapsed       = 0,
        /// <summary>
        /// Previously advanced when the entity’s <c>NavState.HasArrived</c> == 1 (Muscle-tier
        /// physics component).
        /// </summary>
        /// <remarks>
        /// <b>BS1-T022:</b> Runtime evaluation now delegates to the
        /// <see cref="BehaviorFinished"/> path so that <c>MissionDirectorSystem</c> does not
        /// need to read <c>NavState</c> on a Brain node.  This enum value is retained for
        /// backward compatibility with serialised mission plans received over DDS.
        /// </remarks>
        [Obsolete("BS1-T022: ReachedDestination is evaluated via the BehaviorFinished path. " +
                  "Use MissionTrigger.BehaviorFinished for new mission plans.")]
        ReachedDestination = 1,
        /// <summary>Advances when the entity's <c>TargetMemory</c> contains at least one entry with ThreatScore > 0.</summary>
        UnderAttack        = 2,
        /// <summary>Advances when <c>Health.Current / Health.Max</c> &lt;= <see cref="MissionTaskSlot.TriggerParam"/>.</summary>
        HealthCritical     = 3,
        /// <summary>Advances when a <see cref="Events.BehaviorFinishedEvent"/> is received for this entity,
        /// indicating the behavior's BTree root evaluated to Success or Failure.</summary>
        BehaviorFinished   = 4,
        /// <summary>⭐ <c>CE-4298</c> (mission plan D3) — the task's <i>then</i> is a stored CONDITION (a <c>Then</c> entry of the saved
        /// plan, compiled by <c>PlanConditionCache</c>); <see cref="MissionTaskSlot.TriggerParam"/> is unused.</summary>
        Condition          = 5,
    }

    /// <summary>
    /// One phase in a mission plan.
    /// Layout: int(4) + byte(1) + pad(3) + float(4) = 12 bytes.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MissionTaskSlot
    {
        /// <summary>Behavior hash to activate when this phase becomes current.</summary>
        public int BehaviorId;

        /// <summary>Condition that must be met to advance to the next phase.</summary>
        public MissionTrigger Trigger;

        // 3 bytes implicit padding (LayoutKind.Sequential aligns TriggerParam to offset 8)

        /// <summary>
        /// Trigger parameter whose meaning depends on <see cref="Trigger"/>:
        /// <list type="bullet">
        ///   <item><see cref="MissionTrigger.TimerElapsed"/>: duration in seconds.</item>
        ///   <item><see cref="MissionTrigger.ReachedDestination"/>: unused (0).</item>
        ///   <item><see cref="MissionTrigger.HealthCritical"/>: health fraction threshold [0..1].</item>
        ///   <item><see cref="MissionTrigger.UnderAttack"/>: unused (0).</item>
        /// </list>
        /// </summary>
        public float TriggerParam;
    }

    /// <summary>
    /// Fixed queue of up to 8 mission phases stored inline.
    /// <para>
    /// <c>sizeof(MissionPhase)</c> == 12 bytes (int:4 + MissionTrigger:1 + pad:3 + float:4).
    /// The inline buffer therefore occupies <c>8 × 12 = 96</c> bytes.
    /// </para>
    /// <para>
    /// Access phases via <c>queue.Phases[i]</c> (no <c>unsafe</c> required).
    /// <c>CurrentPhase</c> is the index of the active phase; <c>PhaseCount</c> is the total
    /// number of phases defined. The mission is complete when <c>CurrentPhase &gt;= PhaseCount</c>.
    /// </para>
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠ MUTATION WARNING — <c>[InlineArray]</c> C# 12 Defensive-Copy Trap</b>
    /// </para>
    /// <para>
    /// Because this type is decorated with <c>[InlineArray]</c>, the C# compiler may emit an
    /// <c>ldobj</c> IL instruction when the indexer (<c>[i]</c>) is evaluated on a <c>ref</c>
    /// variable. This copies the entire 96-byte buffer to a temporary on the evaluation stack
    /// before applying the index, meaning <b>any mutation via the indexer is silently
    /// discarded</b> — the ECS chunk is never written to.
    /// </para>
    /// <para>
    /// ❌ <b>Broken — mutation is lost:</b>
    /// <code>
    /// ref var q = ref repo.GetComponentRW&lt;MissionPlanQueue&gt;(entity);
    /// q.Phases[0] = somePhase;   // writes to a JIT temporary — silently ignored!
    /// </code>
    /// </para>
    /// <para>
    /// ✅ <b>Safe — Span cast (zero-allocation, guaranteed in-place write):</b>
    /// <code>
    /// ref var q = ref repo.GetComponentRW&lt;MissionPlanQueue&gt;(entity);
    /// Span&lt;MissionPhase&gt; phases = q.Phases;   // C# 12 InlineArray→Span holds a real pointer
    /// phases[0] = somePhase;
    /// </code>
    /// </para>
    /// <para>
    /// ✅ <b>Safe — Get ➔ Mutate ➔ SetComponent (clearest for low-frequency writes):</b>
    /// <code>
    /// var q = repo.GetComponent&lt;MissionPlanQueue&gt;(entity);   // read a local copy
    /// q.Phases[0] = somePhase;                                  // mutate the copy
    /// q.PhaseCount = 1;
    /// repo.SetComponent(entity, q);                             // write the copy back
    /// </code>
    /// </para>
    /// </remarks>
    [InlineArray(MissionPlanQueue.MaxTasks)]   // ⭐ CE-4299 (mission plan D7) — the one size
    public struct MissionPhaseBuffer
    {
        private MissionTaskSlot _element;
    }

    /// <inheritdoc cref="MissionPhaseBuffer"/>
    /// <remarks>
    /// <para>
    /// <b>⚠ MUTATION WARNING — <c>[InlineArray]</c> Defensive-Copy Trap on <see cref="Tasks"/></b>
    /// </para>
    /// <para>
    /// The <see cref="Tasks"/> field is a <c>[InlineArray]</c> struct. Writing to its elements
    /// via an index expression on a <c>GetComponentRW</c> ref may silently fail because the
    /// C# compiler can emit an <c>ldobj</c> that copies the buffer to a temporary before
    /// applying <c>[i]</c>. The mutation hits the temporary, not ECS chunk memory.
    /// </para>
    /// <para>
    /// <b>Rule of thumb for this component:</b> prefer the Get ➔ Mutate ➔
    /// <c>SetComponent</c> pattern (mission phases change at most once per second — the
    /// extra 98-byte copy is irrelevant), or cast <c>Phases</c> to a
    /// <c>Span&lt;MissionPhase&gt;</c> before indexing. See <see cref="MissionPhaseBuffer"/>
    /// remarks for worked examples.
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.MissionPlanQueue)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct MissionPlanQueue
    {
        /// <summary>Maximum number of phases in a mission plan.</summary>
        public const int MaxTasks = 16;   // ⭐ CE-4299 (mission plan D7, R-4160): 8 → 16 tasks

        /// <summary>Inline storage for up to <see cref="MaxTasks"/> phases.</summary>
        /// <remarks>
        /// <b>⚠ Do not write to this field's elements via a bare <c>GetComponentRW</c> ref.</b>
        /// The <c>[InlineArray]</c> indexer may produce a JIT defensive copy, silently discarding
        /// your mutation. Use the <c>Span&lt;MissionPhase&gt;</c> cast or the
        /// Get ➔ Mutate ➔ <c>SetComponent</c> pattern instead.
        /// See the type-level remarks on <see cref="MissionPhaseBuffer"/> for details.
        /// </remarks>
        public MissionPhaseBuffer Tasks;

        /// <summary>Index of the currently active phase (0-based).</summary>
        public byte CurrentTask;

        /// <summary>Total number of defined phases (&lt;= <see cref="MaxTasks"/>).</summary>
        public byte TaskCount;

        /// <summary>Elapsed simulation time (seconds) for the current phase's <see cref="MissionTrigger.TimerElapsed"/> trigger.</summary>
        public SimDuration TaskElapsedSeconds;

        /// <summary>⭐ <c>CE-483</c>: how each phase ended (index = phase). Read with a <c>Span&lt;MissionPhaseOutcome&gt;</c>
        /// cast — the same InlineArray rule as <see cref="Tasks"/>. 📄 <c>DESIGN_Behaviour_Fault_And_Teardown.md</c> §1 D3.</summary>
        public MissionPhaseOutcomeBuffer Outcomes;

        /// <summary>⭐ <c>CE-483</c>: non-zero when the current phase's behaviour FAULTED — the plan waits for an operator command
        /// (a jump or a new plan) instead of advancing. 📄 <c>DESIGN_Behaviour_Fault_And_Teardown.md</c> §1 D3.</summary>
        public byte Halted;

        /// <summary>⭐ <c>CE-483</c> — <see cref="Halted"/>: the current task's behaviour FAULTED; the operator retries it.</summary>
        public const byte HaltedFaulted = 1;
        /// <summary>⭐⭐ <c>CE-3494</c> (R-3115) — <see cref="Halted"/>: an operator's order HOLDS the plan (progress kept); only the user resumes it,
        /// and Resume restarts the held task. ⚠ Every reader testing <c>Halted != 0</c> treats both alike (nothing issued, no timer).</summary>
        public const byte HaltedHeldByOrder = 2;

        /// <summary>⭐ <c>R-3039</c> S1 — the mission's version for mission control's optimistic concurrency (a draft built on an older version
        /// is refused). On the mission's OWNER only (⛔ not on the wire: the translators copy named fields). Was a field of
        /// <c>MissionControlExecutionSystem</c>: a checkpoint restored into a fresh system reset it to 0 and accepted a stale draft.
        /// 📄 docs/DESIGN_System_State_Inventory.md §6 #7.</summary>
        public long Version;

        /// <summary>
        /// ⭐ CE-6608 (ui; tutorial T13) — 1 once the plan ran to its END (every task passed, not halted), else 0: the condition editor's
        /// <i>"has finished its orders"</i> (<c>FactCatalogue</c> "orders-done"). A READ-ONLY projection — no stored field, nothing on the wire.
        /// </summary>
        public readonly byte OrdersDone => (byte)(TaskCount > 0 && CurrentTask >= TaskCount && Halted == 0 ? 1 : 0);

        /// <summary>
        /// ⭐ W-1 / P-8 8c (Mission plan §5.8 E4) — how the most recently ENDED task ended: the task before <see cref="CurrentTask"/> (the director
        /// advances past a finished one), or the current one when the plan is <see cref="Halted"/> on it; <see cref="MissionPhaseOutcome.None"/> before
        /// any task ended. A READ-ONLY projection of <see cref="Outcomes"/> (no stored field, nothing on the wire): the timeline's ONE Tasks lane
        /// projects it (<c>BehaviourTimelineLanes.Tasks</c>).
        /// </summary>
        public readonly MissionPhaseOutcome LatestOutcome
        {
            get
            {
                ReadOnlySpan<MissionPhaseOutcome> o = Outcomes;
                if (Halted == HaltedFaulted && CurrentTask < TaskCount && CurrentTask < MaxTasks) return o[CurrentTask];   // ⭐ CE-3494 — a HELD task has not ended: the last ended one
                int ended = Math.Min((int)CurrentTask, MaxTasks) - 1;
                return ended >= 0 ? o[ended] : MissionPhaseOutcome.None;
            }
        }
    }

    /// <summary>⭐ <c>CE-483</c>: how a mission phase ended (maps onto the wire's <c>eTaskState</c>).</summary>
    public enum MissionPhaseOutcome : byte
    {
        /// <summary>Not ended yet (planned or active).</summary>
        None   = 0,
        /// <summary>Ended normally (<c>TASK_DONE</c>).</summary>
        Done   = 1,
        /// <summary>Its behaviour failed or faulted (<c>TASK_FAILED</c>).</summary>
        Failed = 2,
    }

    /// <summary>⭐ <c>CE-483</c>: one <see cref="MissionPhaseOutcome"/> per phase. ⚠ Same defensive-copy rule as
    /// <see cref="MissionPhaseBuffer"/> — mutate through a <c>Span</c> cast or Get ➔ Mutate ➔ SetComponent.</summary>
    [InlineArray(MissionPlanQueue.MaxTasks)]
    public struct MissionPhaseOutcomeBuffer
    {
        private MissionPhaseOutcome _element;
    }
}
