using System.Linq;
using System.Numerics;
using Fdp.Core;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-7007</c> (City Battle §3a, §11 A-1 — active defence) — shoot and move between a squad's posts while in contact.</summary>
    public partial class SquadManeuverTests
    {
        /// <summary>
        /// ⭐⭐ <c>CE-7007</c> — a squad told to SHOOT AND MOVE (20 s): with no contact nobody moves however long they stand; with a contact in
        /// the squad's pool every man takes his alternate post within his dwell (20 – 32 s), reporting Displacing — and not all in the same
        /// frame. The same squad WITHOUT the setting stays put (the defence as before). ✅ Red-proof: <c>ShootAndMove</c> not called ⇒ nobody moves.
        /// </summary>
        [Fact]
        public void CE7007_InContact_EachManChangesPostAfterHisDwell_WithoutContactOrSettingNobodyMoves()
        {
            foreach (bool on in new[] { true, false })
            {
                var s = new Squad(members: 3);
                s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25" + (on ? ",\"ShootAndMoveSeconds\":20" : "") + "}", BehaviorNames.SquadDefend);
                s.Tick(); s.Tick(); s.Tick(); s.Tick();
                AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite),
                    new Vector3(0, 5, 0), new Vector3(4, 5, 0), new Vector3(8, 5, 0), new Vector3(0, 9, 0), new Vector3(4, 8, 0), new Vector3(8, 8, 0));
                s.Tick(); s.Tick(); s.Tick();
                var given = s.LastOrders();
                foreach (var m in s.Members) s.Teleport(m, given[m].Objective);
                s.Tick();

                bool Moved(Entity m) => s.Orders.Any(o => o.Entity.Equals(m) && s.LastOrders()[m].Objective != given[m].Objective);
                for (int t = 0; t < 8; t++) { s.Pause(5.0); s.Tick(); s.Tick(); }        // 40 s quiet: nobody changes post
                Assert.DoesNotContain(s.Members, Moved);

                s.Pool(s.Repo.CreateEntity(), new Vector3(4f, 120f, 0f), reporters: 1);   // a contact
                var movedAt = new System.Collections.Generic.Dictionary<Entity, int>();
                for (int t = 0; t < 20; t++)
                {
                    s.Pause(2.0); s.Tick(); s.Tick();
                    foreach (var m in s.Members) if (!movedAt.ContainsKey(m) && Moved(m)) movedAt[m] = t;
                    s.Pool(s.Repo.CreateEntity(), new Vector3(4f, 120f, 0f), reporters: 1);   // still there
                }
                if (!on) { Assert.Empty(movedAt); continue; }
                Assert.Equal(3, movedAt.Count);                                              // every man moved
                Assert.True(movedAt.Values.Distinct().Count() > 1, "not all in the same frame");
                Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.Displacing));
            }
        }

        /// <summary>
        /// ⭐ <c>CE-4877</c> (the order flip-flop, unreal-ig: a commander re-ordered one man every ~7.7 s) — under shoot and move, ONE man's displacement
        /// re-sends nobody else's order: a man gets a new order only when HIS post changes. 📐 of-platoon-attack: every displacement re-picked every man's
        /// alternate, and each got a CombatPosture differing only in "alternate". 🔴 Red-proof: the order's alternate re-picked live ⇒ repeats ⇒ red.
        /// </summary>
        [Fact]
        public void CE4877_ShootAndMove_ResendsOnlyTheManWhosePostChanged()
        {
            var s = new Squad(members: 3);
            s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25,\"ShootAndMoveSeconds\":20}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite),
                new Vector3(0, 5, 0), new Vector3(4, 5, 0), new Vector3(8, 5, 0), new Vector3(0, 9, 0), new Vector3(4, 8, 0), new Vector3(8, 8, 0));
            s.Tick(); s.Tick(); s.Tick();
            foreach (var kv in s.LastOrders()) s.Teleport(kv.Key, kv.Value.Objective);
            s.Tick();
            int from = s.Orders.Count;
            s.Pool(s.Repo.CreateEntity(), new Vector3(4f, 120f, 0f), reporters: 1);   // a contact: shoot and move starts
            for (int t = 0; t < 30; t++)
            {
                s.Pause(2.0); s.Tick(); s.Tick();
                s.Pool(s.Repo.CreateEntity(), new Vector3(4f, 120f, 0f), reporters: 1);
            }
            var opts = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            // ⚠ this harness runs no member's order, so Keep (CommandOrders.StillRunning) re-sends on every re-issue; what the live engine
            //   skips is an order IDENTICAL to the one he runs — so: an order for the post he already holds must be byte-identical
            int moves = 0, changedInPlace = 0; var diffs = new System.Collections.Generic.List<string>();
            var before = new System.Collections.Generic.Dictionary<Entity, (Vector3 At, string Json)>();
            for (int i = 0; i < s.Orders.Count; i++)
            {
                var o = s.Orders[i];
                if (o.IntentId != BehaviorNames.CombatPosture) continue;
                Vector3 at = System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(o.JsonParams, opts).Advance.Objective;
                if (i >= from && before.TryGetValue(o.Entity, out var was))
                {
                    if (was.At != at) moves++;
                    else if (was.Json != o.JsonParams)
                    {
                        // a new alternate is right when another man now HOLDS the old one; otherwise it is the churn the live engine re-sent
                        Vector3 oldAlt = System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(was.Json, opts).Post.Alternate;
                        bool taken = false;
                        foreach (var kv in before) if (!kv.Key.Equals(o.Entity) && kv.Value.At == oldAlt) taken = true;
                        // … or is sent there in the SAME re-issue (the orders of one issue go out one man after another)
                        for (int j = i + 1; j < s.Orders.Count && j <= i + 3; j++)
                            if (!s.Orders[j].Entity.Equals(o.Entity) && s.Orders[j].IntentId == BehaviorNames.CombatPosture
                                && (Vector3)System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(s.Orders[j].JsonParams, opts).Advance.Objective == oldAlt) taken = true;
                        if (!taken) { changedInPlace++; diffs.Add(was.Json + "\n  vs\n" + o.JsonParams); }
                    }
                }
                before[o.Entity] = (at, o.JsonParams);
            }
            Assert.True(moves >= 3, $"every man changed post at least once (moves {moves})");
            Assert.True(changedInPlace == 0, string.Join("\n----\n", diffs));
        }
    }
}
