using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Scenario;

namespace Hrot.AI.Behaviors.Brains.Objectives.Verbs
{
    /// <summary>
    /// ⭐⭐ rules S4 E-1 (§00.11) — the ONE place a behaviour ASKS the creation path for a macro instance, and reads how the expansion went. Extracted from
    /// the body of <see cref="MacroVerbs.InsertMacro"/> (macros S3b B1); <c>InsertMacro</c> and <c>MemberEvaluation</c> both call it, so a runtime
    /// insertion has one shape: TRANSIENT (SR-171), the GUID DERIVED from the inserter's GUID + the tick (SR-167), the request the creating node serves.
    /// </summary>
    public static class MacroInsertion
    {
        /// <summary>
        /// Publishes the <see cref="EntityCreationRequest"/> of one macro instance at <paramref name="at"/> facing <paramref name="heading"/> with
        /// <paramref name="argsJson"/> as its args. Null = asked (<paramref name="instanceGuid"/> is the instance's GUID); else the reason it could not be.
        /// <paramref name="salt"/>: what tells apart SEVERAL insertions by one inserter in one tick (a member's id) — part of the derived GUID, so the same
        /// salt in the same tick re-derives the same id in a replay; empty for a single insertion.
        /// </summary>
        public static string? Request(EntityRepository world, Entity self, string macro, WorldPoint at, Bearing heading, string argsJson, out Guid instanceGuid, string salt = "")
        {
            instanceGuid = Guid.Empty;
            if (string.IsNullOrWhiteSpace(macro)) return "no macro named";
            if (!world.Bus.IsRegisteredManaged<EntityCreationRequest>()) return "this node cannot create entities";

            Guid inserter = world.IsComponentTypeRegistered<EntityGuid>() && world.HasComponent<EntityGuid>(self)
                ? world.GetComponentRO<EntityGuid>(self).Value : Guid.Empty;
            // ⭐ CE-4794 ③ (DESIGN_Time_Architecture.md §17.y; Scenario Entity Keys G2: the identity is the same on every node and every load) — keyed on the sim STEP (GlobalTime.FrameNumber, R-3035), never on SimulationTick, which counts the PAUSED frames before step 1
            string key = $"insert:{self.Index}:{Fdp.Toolkit.Perception.PerceptionClock.Now(world)}";
            instanceGuid = EntityGuidDerivation.Derive(inserter, salt.Length == 0 ? key : key + ":" + salt);
            // ⭐ CE-4740 (§26 EP-1, TDR-2) — the inserter's EPISODE travels to the instance, in its CREATION components. An inserter with no tag ⇒ the request is exactly as before (EP-3).
            //   Reads SELF's own component only (the per-entity parallel rule): a brain behaviour may read its own entity. ⭐ CE-4765 — the request itself is MacroInstanceRequest.Build.
            EpisodeTag? tag = world.IsComponentTypeRegistered<EpisodeTag>() && world.HasComponent<EpisodeTag>(self) ? world.GetComponentRO<EpisodeTag>(self) : null;
            // ⭐ CE-2515 B (drone §9.9 DB-3) — the inserter's episode carries a DRAW (its OWN tag, copied onto every child of the course): the instance it inserts draws from it too (derived, per insertion; the identity stays the tick's) —
            //   so "Repeat — same" repeats the KIT's picks and delays, not only the course's. ⛔ never a read of the instance entity's MacroInstance: another entity's component is a cross-entity read the parallel phase refuses.
            Guid? drawSalt = null; int? drawVariant = null;
            if (tag is { DrawSalt: var episodeSalt } t && episodeSalt != Guid.Empty)
            {
                drawSalt = EntityGuidDerivation.Derive(episodeSalt, "insert:" + macro + ":" + salt);
                drawVariant = t.DrawVariant >= 0 ? t.DrawVariant : null;
            }
            world.Bus.PublishManaged(MacroInstanceRequest.Build(macro, at, heading, argsJson, instanceGuid, tag, drawSalt, drawVariant));
            return null;
        }

        /// <summary>The expansion state of the instance with this GUID (SR-96): null = no such instance on this node yet; <c>Expanding</c> while it has no
        /// status; <paramref name="reason"/> = a Failed one's reason.</summary>
        public static MacroExpansionState? State(EntityRepository world, Guid instanceGuid, out string reason)
        {
            reason = "";
            var instance = Find(world, instanceGuid);
            if (instance.IsNull) return null;
            if (!world.HasComponent<MacroExpansionStatus>(instance)) return MacroExpansionState.Expanding;
            var status = world.GetComponentRO<MacroExpansionStatus>(instance);
            reason = status.Reason.Length > 0 ? status.Reason.ToString() : "";
            return status.State;
        }

        /// <summary>⭐ CE-11034 — the entity with this <see cref="EntityGuid"/> on this node, or <see cref="Entity.Null"/> (the one lookup; <c>SetAmbience</c> waits for its layer by it).</summary>
        internal static Entity FindByGuid(EntityRepository world, Guid guid) => Find(world, guid);

        private static Entity Find(EntityRepository world, Guid guid)
        {
            if (!world.IsComponentTypeRegistered<EntityGuid>()) return Entity.Null;
            foreach (var e in world.Query().With<EntityGuid>().With<MacroExpansionStatus>().Build())
                if (world.GetComponentRO<EntityGuid>(e).Value == guid) return e;
            foreach (var e in world.Query().With<EntityGuid>().Build())
                if (world.GetComponentRO<EntityGuid>(e).Value == guid) return e;
            return Entity.Null;
        }
    }
}
