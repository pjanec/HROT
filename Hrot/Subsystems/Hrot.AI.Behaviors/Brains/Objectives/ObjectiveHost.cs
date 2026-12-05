using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.ScenarioRules;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐ rules S1 — what every kind's tick shares and NO kind decides: the status components, the first tick (<see cref="ObjectiveRules.Begin"/>),
    /// the links re-copied each tick, the sim clock and its step, and the one log line per state change.
    /// </summary>
    public static class ObjectiveHost
    {
        public struct Frame
        {
            /// <summary>Sim seconds since the start.</summary>
            public double Now;
            /// <summary>Seconds since this objective's last tick (0 on the first).</summary>
            public double Dt;
            /// <summary>⭐ CE-4744 (L-2) — COURSE time: <see cref="Now"/> minus the course start of this objective's OWN <c>EpisodeTag</c> (0 without one, so = <see cref="Now"/>). What a deadline is read against.</summary>
            public double CourseNow;
            /// <summary>Evaluate the kind now: Active and not closed (Inactive = frozen, final = only the links are kept).</summary>
            public bool Evaluate;
            /// <summary>⭐ SR-114 — this tick RESTARTED the objective (a reset was requested): the kind clears its own working state now.</summary>
            public bool Reset;
            /// <summary>⭐ V-4 — a <see cref="RuleRequest"/> the trigger itself carries out this tick (<c>Fire</c> / <c>Rearm</c>); the rest the host already applied.</summary>
            public RuleRequest Control;
            /// <summary>⭐ CE-4568 (X-6; the per-entity rule) — false on the tick that ADDED this rule's components inside a per-entity phase: the adds land
            /// at the batch merge, so nothing of them may be read or written yet — the kind does nothing this tick (<c>Running</c>) and begins on the next.
            /// True on every other tick.</summary>
            public bool Ready;
        }

        /// <summary>⭐ SR-116 — how a status meets the exercise closing: <b>Own</b> = closed by its kind's OnClose rule at its next tick · <b>Composite</b> = closed
        /// only once every child is (<see cref="CloseComposite"/>, so it aggregates their verdicts first) · <b>Hold</b> = not closed this tick (a trigger still
        /// running <c>EndExercise</c> must finish its list).</summary>
        public enum CloseMode { Own, Composite, Hold }

        private sealed class Log { }

        /// <summary>⭐ CE-4744 (L-2) — the sim time the course this objective belongs to STARTED (its own <see cref="EpisodeTag.StartedAt"/>); 0 outside an episode. Reads self's own component: 0 B, parallel-safe.</summary>
        public static double CourseStartOf(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<EpisodeTag>() && world.HasComponent<EpisodeTag>(self) ? world.GetComponentRO<EpisodeTag>(self).StartedAt : 0d;

        public static double Now(EntityRepository world)
            => world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : world.SimulationTime;

        public static Frame Enter(EntityRepository world, Entity self, string kind, ObjectiveRole role, in ObjectiveCommonBlock c, ref ObjectiveRun run,
            CloseMode close = CloseMode.Own, bool capture = false)
        {
            if (!world.HasComponent<ObjectiveStatus>(self)) world.AddComponent(self, new ObjectiveStatus());
            if (!world.HasComponent<ObjectiveLinks>(self)) { world.AddComponent(self, new ObjectiveLinks()); RuleTree.Invalidate(world); }   // ⭐ CE-2384 — a new rule
            if (world.IsComponentTypeRegistered<RuleControl>() && !world.HasComponent<RuleControl>(self))
            {
                // ⭐ V-4 — the OWNER holds the control component and its authority bit, so the attribute path's gate (CanWrite) lets a request in here and nowhere else
                world.AddComponent(self, new RuleControl());
                world.SetAuthority(self, ComponentTypeRegistry.GetOrRegisterManaged(typeof(RuleControl)), true);
            }
            if (world.TryGetTable(typeof(RuleEdit), out _) && !world.HasManagedComponent<RuleEdit>(self))
            {
                // ⭐ rules ② — the same for a live edit's request record (managed, immutable): the owner holds it and its authority bit; the node's RuleEditSystem applies it
                world.SetManagedComponent(self, new RuleEdit());
                world.SetAuthority(self, ManagedComponentType<RuleEdit>.ID, true);
            }
            RuleCadence.Own(world, self);   // ⭐ CE-2383 — the rules' cadence policy owns this slot (DESIGN_Evaluation_Cost_And_Cadence §3.2)
            // ⭐ CE-4568 (X-6) — a rule created at run time ticks first inside the parallel brain phase: its adds above are deferred to the batch merge
            //   (CLAUDE.md "add a component, then write it" ⇒ written next tick). 📐 It read ObjectiveStatus by ref here and threw — the instructor's End did nothing.
            if (!world.HasComponent<ObjectiveStatus>(self) || !world.HasComponent<ObjectiveLinks>(self))
                return new Frame { Now = Now(world), Ready = false };
            double now = Now(world);
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            var control = HonourControl(world, self, ref s, role, now);
            ref var l = ref world.GetComponentRW<ObjectiveLinks>(self);
            var linksBefore = l;   // ⭐ CE-2384 — a parent / subject change re-indexes the tree
            double dt = 0;
            byte then = 0;
            if (s.ResetRequested != 0)
            {
                // ⭐ SR-114 — a reset: the run begins again (the ONE place), the progress is cleared, the kind clears its working state (Frame.Reset).
                then = s.ResetRequested; s.ResetRequested = 0;
                if (s.Closed == 0)
                {
                    run.Began = 0; run.LastNow = 0;
                    s.ProgressCur = 0; s.Value = 0f; s.Score = 0f; s.Reason = default;
                }
                else then = 0;
            }
            double courseStart = CourseStartOf(world, self);   // ⭐ CE-4744 L-2 — own component only (the per-entity rule)
            double courseNow = now - courseStart;
            bool begunNow = run.Began == 0;
            if (begunNow)
            {
                ObjectiveRules.Begin(ref s, ref l, in c, kind, role, now);
                ObjectiveRules.Timing(ref s, in c, courseStart);
                if (then != 0) s.State = then == 1 ? ObjectiveState.Active : ObjectiveState.Inactive;
                else ObjectiveRules.BeginsAfterItsDeadline(ref s, in c, role, courseNow, now);   // ⭐ CE-4744 L-3
                run.Began = 1;
                Fdp.Core.Logging.FdpLog<Log>.Info($"objective '{s.Title}' {kind}: begins {s.State}");
            }
            else
            {
                ObjectiveRules.CopyLinks(ref l, in c);
                ObjectiveRules.Display(ref s, in c, kind, role);
                ObjectiveRules.Timing(ref s, in c, courseStart);
                dt = now > run.LastNow ? now - run.LastNow : 0;
            }
            run.LastNow = now;
            if (l.Parent != linksBefore.Parent || l.Subject != linksBefore.Subject) RuleTree.Invalidate(world);
            // ⭐ SR-116 — the exercise is closing (or ended): this status takes its kind's OnClose rule, once, and nothing changes it afterwards.
            if (close == CloseMode.Own && s.Closed == 0 && ExerciseResult.PhaseOf(world, self) != ExercisePhase.Running)
            {
                // ⭐ CE-4788 (§44 L-7) — closed in the very tick it BEGAN: it was never observed once (an episode stopped within a tick of a late join), so no verdict
                //   is possible — NotObserved, never "not achieved by the end" / "never became active". The same reading as CE-4744's "begins after its own deadline".
                if (begunNow && !s.IsFinal && role != ObjectiveRole.Measure && !capture)
                    ObjectiveRules.Settle(ref s, ObjectiveState.NotObserved, "closed before it was observed", now);
                ObjectiveRules.OnClose(ref s, ObjectiveRules.CloseRuleOf(kind, capture), now);
            }
            return new Frame { Ready = true, Now = now, CourseNow = courseNow, Dt = dt, Reset = then != 0, Evaluate = s.Closed == 0 && s.State == ObjectiveState.Active, Control = control };
        }

        /// <summary>
        /// ⭐ rules V-4 (§00.10) — honours a <see cref="RuleControl"/> request ONCE per new <c>Seq</c> (<c>Done</c> remembers the last), journals it on the entity
        /// ("&lt;request&gt; by &lt;origin&gt;"). Activate / Deactivate / Disarm / Reset go through <see cref="ObjectiveRules.SetActive"/> — the ONE SR-114 implementation
        /// (<c>SetObjectiveActive</c> calls it too); <c>Fire</c> / <c>Rearm</c> are a trigger's and come back for it to carry out.
        /// </summary>
        private static RuleRequest HonourControl(EntityRepository world, Entity self, ref ObjectiveStatus s, ObjectiveRole role, double now)
        {
            if (!world.IsComponentTypeRegistered<RuleControl>() || !world.HasComponent<RuleControl>(self)) return RuleRequest.NoRequest;
            ref var rc = ref world.GetComponentRW<RuleControl>(self);
            if (rc.Seq == rc.Done) return RuleRequest.NoRequest;
            var request = (RuleRequest)rc.Request;
            int seq = rc.Seq; byte origin = rc.Origin;
            rc.Done = seq;
            string? refused = null;
            var forTrigger = RuleRequest.NoRequest;
            switch (request)
            {
                case RuleRequest.Activate: refused = ObjectiveRules.SetActive(ref s, true, false, now); break;
                case RuleRequest.Deactivate:
                case RuleRequest.Disarm: refused = ObjectiveRules.SetActive(ref s, false, false, now); break;
                case RuleRequest.Reset: refused = ObjectiveRules.SetActive(ref s, true, true, now); break;
                case RuleRequest.Close: refused = CloseInstanceOf(world, self, now, (RuleOrigin)origin); break;   // ⭐ CE-4742 PC-4
                case RuleRequest.Fire:
                case RuleRequest.Rearm:
                    if (role == ObjectiveRole.Trigger) forTrigger = request; else refused = $"{request} is a trigger's request";
                    break;
                default: refused = "no such request"; break;
            }
            if (refused != null) s.Reason = new FixedString64($"{request} refused: {refused}");
            // ⭐ CE-2380 part 2 — the final verdict of a request that came with an id (Fire / Rearm are carried out by the trigger, which reports them: TriggerBehavior.Control)
            if (forTrigger == RuleRequest.NoRequest) ReportControl(world, self, refused == null ? null : $"{request} refused: {refused}");
            Fdp.Core.Logging.FdpLog<Log>.Info($"rule '{s.Title}': {request} by {(RuleOrigin)origin}" + (refused != null ? $" — refused: {refused}" : ""));
            Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.Write(world, self, Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.RuleControl,
                a: (int)request, b: seq, origin: origin, cause: (byte)(refused != null ? 1 : 0));
            return forTrigger;
        }

        /// <summary>
        /// ⭐ CE-4742 PC-4 — <see cref="RuleRequest.Close"/>: closes the evaluation INSTANCE <paramref name="self"/> belongs to (its own <c>MacroOrigin</c>) and every instance nested in it. The instance is ANOTHER
        /// entity, so the write is serial (<see cref="RuleAfterPhase"/>, CE-3448); the instance's rules are woken and take their kind's close rule on their next tick (<c>Enter</c> asks
        /// <c>PhaseOf(world, self)</c>); the instance becomes Ended once its objectives have all closed (the pre-pass, <c>InstanceClose.Settle</c>). Returns why it was refused, else null.
        /// </summary>
        private static string? CloseInstanceOf(EntityRepository world, Entity self, double now, RuleOrigin origin)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.MacroOrigin>() || !world.HasComponent<Fdp.Toolkit.Scenario.MacroOrigin>(self)) return "it belongs to no evaluation instance";
            var instance = world.GetComponentRO<Fdp.Toolkit.Scenario.MacroOrigin>(self).Instance.Resolve(world);
            if (instance.IsNull) return "its evaluation instance is gone";
            string reason = $"closed by {origin}";
            RuleAfterPhase.Run(world, self, w =>
            {
                var affected = new List<int>();
                InstanceClose.Close(w, instance, (SimInstant)now, reason, affected);
                // ⭐ CH-2 (CE-4803 CH2-3, CE-4776) — a COURSE instance (it carries the episode's tag and is NOT itself a member) closes the episode's per-trainee MEMBER instances beside it, exactly as the course stop does: they are inserted with
                //   the tag only, not nested. ⛔ A MEMBER also carries the tag: closing ONE trainee's evaluation must never close the others' (the guard).
                if (w.IsComponentTypeRegistered<EpisodeTag>() && w.HasComponent<EpisodeTag>(instance) && !TraineeEvaluation.IsMemberInstance(w, instance))
                    TraineeEvaluation.CloseEpisodeMembers(w, w.GetComponentRO<EpisodeTag>(instance).EpisodeId, (SimInstant)now, reason, affected);
                var rules = RuleTree.Of(w).All;   // wake every rule of a closed instance: a sleeping rule would take its close rule only at its next sample
                for (int i = 0; i < rules.Count; i++)
                {
                    var r = rules[i];
                    if (w.IsAlive(r) && w.HasComponent<Fdp.Toolkit.Scenario.MacroOrigin>(r) && affected.Contains(w.GetComponentRO<Fdp.Toolkit.Scenario.MacroOrigin>(r).Instance.NetworkId)) RuleCadence.Wake(w, r);
                }
                Fdp.Core.Logging.FdpLog<Log>.Info($"evaluation instance closing ({reason}) at {now:0.###} s: {affected.Count} instance(s)");
            });
            return null;
        }

        /// <summary>⭐ CE-2380 part 2 — reports the verdict of the pending <see cref="RuleControl"/> request of <paramref name="self"/> (its id from <see cref="RuleRequestIds"/>): Applied when <paramref name="refusedWhy"/> is null, else Refused with the text.</summary>
        public static void ReportControl(EntityRepository world, Entity self, string? refusedWhy)
        {
            var id = RuleRequestIds.Take(world, self);
            if (id == Guid.Empty) return;
            int node = Fdp.Toolkit.Replication.Edits.EditOutcomes.LocalNodeOf(world, self);
            Fdp.Toolkit.Replication.Edits.EditOutcomes.Report(world, id, Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, self),
                refusedWhy == null ? Fdp.Toolkit.Replication.Edits.EditStatus.Applied : Fdp.Toolkit.Replication.Edits.EditStatus.Refused,
                refusedWhy ?? "applied", node >= 0 ? node : null);
        }

        /// <summary>⭐ SR-116 — a composite's close: once the exercise is closing and EVERY child is closed (its own verdict settled first), it is closed too.</summary>
        public static void CloseComposite(EntityRepository world, Entity self, ref ObjectiveStatus s, double now, Func<Entity, bool>? member = null)
        {
            if (s.Closed != 0 || ExerciseResult.PhaseOf(world, self) == ExercisePhase.Running) return;
            var t = ObjectiveChildren.Of(world, self, member);
            if (t.Closed < t.Count) return;
            // ⭐ CE-4744 (L-1) — the ONE roll-up: every child ended before he joined ⇒ the composite still waiting for a child to begin is NotObserved too, never Skipped ("never became active")
            if (t.Count > 0 && t.NotObserved == t.Count && (s.State == ObjectiveState.Pending || s.State == ObjectiveState.Inactive) && s.Role != ObjectiveRole.Measure)
                ObjectiveRules.Settle(ref s, ObjectiveState.NotObserved, "every child ended before he joined", now);
            ObjectiveRules.OnClose(ref s, CloseRule.Ordinary, now);
        }

        /// <summary>The rule's <see cref="ObjectiveRules.Settle"/> plus the log line when the state changed.</summary>
        public static bool Settle(ref ObjectiveStatus s, string kind, ObjectiveState next, string reason, double now)
        {
            var old = s.State;
            bool changed = ObjectiveRules.Settle(ref s, next, reason, now);
            if (changed) Fdp.Core.Logging.FdpLog<Log>.Info($"objective '{s.Title}' {kind}: {old} → {next} ({reason})");
            return changed;
        }
    }
}
