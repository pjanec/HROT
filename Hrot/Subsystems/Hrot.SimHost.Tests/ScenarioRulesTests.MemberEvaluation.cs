using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Interfaces;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Fdp.Toolkit.Tkb;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ rules S4 E-1 (📄 docs/DESIGN_Scenario_Rules.md §00.11; SR-72 / SR-72a / SR-81) — <c>MemberEvaluation</c>: one macro per roster member, picked by
    /// key → role → class → Default (overrides first at each step), inserted through the ONE <c>MacroInsertion</c> request, following the chain live.</summary>
    public sealed partial class ScenarioRulesTests
    {
        private const string EvalLibrary = "macros/evaluation/infantry";
        private const string EvalFolder = "evaluation/infantry/";

        private static InMemoryMacroLibrary Lib(params string[] paths)
        {
            var l = new InMemoryMacroLibrary();
            foreach (var p in paths) l.Files[p.Contains('/') ? p : EvalFolder + p] = "{}";
            return l;
        }

        private static ObjWorld EvalWorld(IMacroLibrary? lib)
        {
            var w = new ObjWorld();
            AllowCreation(w);
            if (lib != null) w.Repo.SetSingletonManaged<IMacroLibrary>(lib);
            if (!w.Repo.IsComponentTypeRegistered<RefKey>()) w.Repo.RegisterComponent<RefKey>();
            return w;
        }

        /// <summary>A man with a stable id, a role under his commander and (optionally) a key.</summary>
        private static Entity Soldier(ObjWorld w, Vector3 at, TacticalDesignation role = TacticalDesignation.Undefined, string? key = null)
        {
            var e = w.Man(at, ForceId.Friend);
            w.Repo.AddComponent(e, new EntityGuid(Guid.NewGuid()));
            if (role != TacticalDesignation.Undefined) w.Repo.AddComponent(e, new UnitSubordinate { Designation = role });
            if (key != null) w.Repo.AddComponent(e, new RefKey(key));
            return e;
        }

        private static Entity Evaluation(ObjWorld w, Entity commander, string? overrides = null, string library = EvalLibrary)
        {
            var e = w.Objective("MemberEvaluation",
                $"{{\"common\":{{\"title\":\"E\",\"subject\":{w.Net(commander)}}},\"library\":\"{library}\"{(overrides != null ? ",\"overrides\":" + overrides : "")}}}");
            w.Repo.AddComponent(e, new EntityGuid(Guid.NewGuid()));
            return e;
        }

        private static string MacroOf(EntityCreationRequest r) => r.InitialComponents!.OfType<MacroInstance>().Single().Macro;
        private static JsonObject ArgsOf(EntityCreationRequest r) => JsonNode.Parse(r.InitialComponents!.OfType<MacroInstance>().Single().ArgsJson)!.AsObject();
        private static Guid GuidOf(ObjWorld w, Entity e) => w.Repo.GetComponentRO<EntityGuid>(e).Value;

        /// <summary>⭐ E-1 — a platoon commander's evaluation inserts ONE macro per member of his roster, chosen by role (the squad leaders get <c>SquadLeader</c>, the man with
        /// no role <c>Default</c>), at the member, through the ONE request (transient, derived distinct GUIDs), args <c>{subject: member, parent: the evaluation}</c>; and asks
        /// ONCE (more ticks add nothing). 🔴 Red-proof: <c>IsServed</c> returning false ⇒ the count grows every tick.</summary>
        [Fact]
        public void MemberEvaluation_InsertsOneMacroPerMember_ByRole_AtTheMember_AndAsksOnce()
        {
            var w = EvalWorld(Lib("SquadLeader", "Default"));
            var l1 = Soldier(w, new Vector3(10, 20, 0), TacticalDesignation.SquadLeader);
            var l2 = Soldier(w, new Vector3(50, 60, 0), TacticalDesignation.SquadLeader);
            var rifle = Soldier(w, new Vector3(5, 5, 0));
            var platoon = w.Squad(ForceId.Friend, l1, l2, rifle);
            var eval = Evaluation(w, platoon);
            w.Run(4);
            Assert.Equal(3, w.Created.Count);
            Assert.Equal(new[] { EvalFolder + "Default", EvalFolder + "SquadLeader", EvalFolder + "SquadLeader" }, w.Created.Select(MacroOf).OrderBy(m => m, StringComparer.Ordinal).ToArray());
            Assert.All(w.Created, r => Assert.True(r.IsTransient));
            Assert.Equal(3, w.Created.Select(r => r.InitialComponents!.OfType<EntityGuid>().Single().Value).Distinct().Count());   // SR-167: derived per member, never one id
            var forL1 = w.Created.Single(r => ArgsOf(r)["subject"]!.GetValue<string>() == GuidOf(w, l1).ToString("D"));
            Assert.Equal(GuidOf(w, eval).ToString("D"), ArgsOf(forL1)["parent"]!.GetValue<string>());
            var at = forL1.InitialComponents!.OfType<SimTransform>().Single();
            Assert.Equal((10f, 20f), (at.Position.X, at.Position.Y));
            Assert.Equal("MemberEvaluation", w.S(eval).Kind.ToString());
            Assert.Equal(ObjectiveRole.Objective, w.S(eval).Role);
            w.Run(6);
            Assert.Equal(3, w.Created.Count);
        }

        /// <summary>⭐ E-1 / SR-72 — it follows the chain LIVE: a man added to the roster later gets one (and only the new one); a man who dies keeps his instance (nothing is
        /// removed, nothing re-asked) and the evaluation still counts what that instance reported. 🔴 Red-proof: serving only on the first tick ⇒ no instance for the late man.</summary>
        [Fact]
        public void MemberEvaluation_AMemberAddedLater_GetsOne_ADeadMembersInstanceStays()
        {
            var w = EvalWorld(Lib("Default"));
            var a = Soldier(w, new Vector3(1, 1, 0)); var b = Soldier(w, new Vector3(2, 2, 0));
            var squad = w.Squad(ForceId.Friend, a, b);
            var eval = Evaluation(w, squad);
            w.Run(3);
            Assert.Equal(2, w.Created.Count);
            // the creating node, in miniature: the instance's root objective, parented to the evaluation, settles for the man who will die
            var open = w.Objective("ReachArea", $"{{\"common\":{{\"title\":\"a\",\"subject\":{w.Net(a)},\"parent\":{w.Net(eval)}}},\"area\":{Circle0},\"minMen\":9}}");   // a's standard is still running (never met)
            var forB = w.Objective("ReachArea", $"{{\"common\":{{\"title\":\"b\",\"subject\":{w.Net(b)},\"parent\":{w.Net(eval)}}},\"area\":{Circle0}}}");
            w.Move(b, Inside);
            w.Run(2);
            Assert.Equal(ObjectiveState.Achieved, w.S(forB).State);

            var late = Soldier(w, new Vector3(9, 9, 0));
            ref var roster = ref w.Repo.GetComponentRW<UnitRoster>(squad);
            UnitRoster.Add(ref roster, late);
            w.Run(3);
            Assert.Equal(3, w.Created.Count);
            Assert.Equal(GuidOf(w, late).ToString("D"), ArgsOf(w.Created[2])["subject"]!.GetValue<string>());

            w.Repo.DestroyEntity(b);
            w.Run(4);
            Assert.Equal(3, w.Created.Count);                                    // nobody re-asked for the dead man
            Assert.Equal(ObjectiveState.Achieved, w.S(forB).State);              // his instance's result stays
            Assert.Equal(1, w.S(eval).ProgressCur);                              // …and the evaluation still counts it
        }

        /// <summary>⭐ E-1 / SR-81 — the lookup ORDER, first that EXISTS wins: <c>@RefKey</c> → role → entity class (the member's TKB template name) → <c>Default</c>. Each file is
        /// removed in turn and the next one is picked. 🔴 Red-proof: the order of <c>Names</c> changed (role before key) ⇒ the first row reds.</summary>
        [Fact]
        public void MemberEvaluation_TheLookupOrder_KeyThenRoleThenClassThenDefault()
        {
            var db = new TkbDatabase();
            db.Register(new TkbTemplate("Sniper", 9001));
            var chain = new[] { "PL-1", "SquadLeader", "Sniper", "Default" };
            for (int cut = 0; cut < chain.Length; cut++)
            {
                var w = EvalWorld(Lib(chain.Skip(cut).ToArray()));
                w.Repo.SetSingletonManaged<ITkbDatabase>(db);
                var m = Soldier(w, new Vector3(1, 1, 0), TacticalDesignation.SquadLeader, "PL-1");
                w.Repo.AddComponent(m, new TkbIdentity { TkbType = (TkbTypeId)9001 });
                Evaluation(w, w.Squad(ForceId.Friend, m));
                w.Run(3);
                Assert.Equal(EvalFolder + chain[cut], MacroOf(Assert.Single(w.Created)));
            }
        }

        /// <summary>⭐ E-1 / SR-81 — <c>overrides</c> win: <c>"@Key"</c> over the library's key file, a role name over the library's role file; an override naming a macro the library
        /// does NOT have falls through to the library's own order. 🔴 Red-proof: overrides not read ⇒ the library's macros are picked.</summary>
        [Fact]
        public void MemberEvaluation_OverridesWin_AMissingOverrideFallsThrough()
        {
            var w = EvalWorld(Lib("SquadLeader", "Medic", "Default", "evaluation/special/PL", "evaluation/special/Medic"));
            var pl = Soldier(w, new Vector3(1, 1, 0), TacticalDesignation.SquadLeader, "PL");
            var medic = Soldier(w, new Vector3(2, 2, 0), TacticalDesignation.Medic);
            var sl = Soldier(w, new Vector3(3, 3, 0), TacticalDesignation.SquadLeader);
            var gone = Soldier(w, new Vector3(4, 4, 0), TacticalDesignation.TeamLeader);
            Evaluation(w, w.Squad(ForceId.Friend, pl, medic, sl, gone),
                "{\"@PL\":\"macros/evaluation/special/PL\",\"Medic\":\"evaluation/special/Medic\",\"TeamLeader\":\"evaluation/special/Nowhere\"}");
            w.Run(3);
            string For(Entity e) => MacroOf(w.Created.Single(r => ArgsOf(r)["subject"]!.GetValue<string>() == GuidOf(w, e).ToString("D")));
            Assert.Equal("evaluation/special/PL", For(pl));
            Assert.Equal("evaluation/special/Medic", For(medic));
            Assert.Equal(EvalFolder + "SquadLeader", For(sl));
            Assert.Equal(EvalFolder + "Default", For(gone));
        }

        /// <summary>⭐ E-1 / SR-81 — a member no file covers (not even Default) is a REASON on the evaluation, not an error: nothing is inserted for him, the rest are, and he
        /// is not asked about again every tick. A node with no macro library says so.</summary>
        [Fact]
        public void MemberEvaluation_AMemberWithNoMacro_IsAReasonLine_NotAnError()
        {
            var w = EvalWorld(Lib("SquadLeader"));
            var sl = Soldier(w, new Vector3(1, 1, 0), TacticalDesignation.SquadLeader);
            var plain = Soldier(w, new Vector3(2, 2, 0));
            var eval = Evaluation(w, w.Squad(ForceId.Friend, sl, plain));
            w.Run(4);
            Assert.Equal(EvalFolder + "SquadLeader", MacroOf(Assert.Single(w.Created)));
            Assert.Contains("1 member(s) without a macro", w.S(eval).Reason.ToString());
            Assert.NotEqual(ObjectiveState.Failed, w.S(eval).State);

            var bare = EvalWorld(null);
            var eval2 = Evaluation(bare, bare.Squad(ForceId.Friend, Soldier(bare, new Vector3(1, 1, 0))));
            bare.Run(3);
            Assert.Empty(bare.Created);
            Assert.Contains("no macro library", bare.S(eval2).Reason.ToString());
        }

        /// <summary>⭐ E-1 — the verdict is the ONE weighted-mean code: an evaluation and a <c>WeightedMean</c> over the same children report the same state, score and progress.
        /// 🔴 Red-proof: <c>MemberEvaluation</c> aggregating with its own sum ⇒ the scores differ.</summary>
        [Fact]
        public void MemberEvaluation_AggregatesLikeAWeightedMean()
        {
            var w = EvalWorld(Lib("Default"));
            var squad = w.Squad(ForceId.Friend, Soldier(w, new Vector3(1, 1, 0)));
            var eval = Evaluation(w, squad);
            var mean = w.Objective("WeightedMean", "{\"common\":{\"title\":\"M\"}}");
            var men = new[] { w.Man(Inside, ForceId.Friend), w.Man(Outside, ForceId.Friend) };
            var group = w.Squad(ForceId.Friend, men);
            foreach (var parent in new[] { eval, mean })
            {
                w.Objective("ReachArea", $"{{\"common\":{{\"title\":\"c1\",\"subject\":{w.Net(group)},\"parent\":{w.Net(parent)}}},\"area\":{Circle0},\"minMen\":1}}");
                w.Objective("ReachArea", $"{{\"common\":{{\"title\":\"c2\",\"subject\":{w.Net(group)},\"parent\":{w.Net(parent)},\"weight\":3}},\"area\":{Circle0},\"minMen\":2}}");
            }
            w.Run(3);
            var (a, b) = (w.S(eval), w.S(mean));
            Assert.Equal((b.State, b.Score, b.ProgressCur, b.ProgressNeed), (a.State, a.Score, a.ProgressCur, a.ProgressNeed));
            Assert.InRange(a.Score, 0.24f, 0.26f);   // (1·1 + 3·0) / 4
        }

        /// <summary>⭐ E-1 / SR-72 — the SHIPPED sample library <c>macros/evaluation/infantry</c> through the real file library: a platoon's squad leader gets <c>SquadLeader</c>, the
        /// others <c>Default</c>; and the <c>SquadLeader</c> file's nested <c>MemberEvaluation</c> (its params read FROM the file, <c>^subject</c> / <c>^parent</c> bound as the expander would)
        /// serves the leader's own men — the recursion. Both files hold the standards root (WeightedMean) and a required NoHarm.</summary>
        [Fact]
        public void TheSampleLibrary_Infantry_ServesTheChain_AndTheSquadLeaderMacroRecurses()
        {
            var files = FileMacroLibrary.ForNode(null);
            Assert.True(files.TryRead("evaluation/infantry/SquadLeader", out var slJson, out var why1), why1);
            Assert.True(files.TryRead("evaluation/infantry/Default", out var defJson, out var why2), why2);
            JsonObject Behaviours(string json) => JsonNode.Parse(json)!["entities"]!.AsObject();
            foreach (var json in new[] { slJson, defJson })
            {
                var kinds = Behaviours(json).Select(kv => kv.Value!["Behavior"]!["Name"]!.GetValue<string>()).ToList();
                Assert.Contains("WeightedMean", kinds); Assert.Contains("NoHarm", kinds);
                Assert.Contains("HitRatio", kinds); Assert.Contains("ReportLatency", kinds);   // ⭐ S4 E-2: the measures
                // every measure's params parse as the kind's own DTO, carry a group, and hang under the root
                foreach (var kv in Behaviours(json))
                {
                    var b = kv.Value!["Behavior"]!; string kind = b["Name"]!.GetValue<string>();
                    if (kind is not ("HitRatio" or "Count" or "ReportLatency")) continue;
                    var common = JsonNode.Parse(Fdp.Core.Serialization.Converters.JsonTextConverter.TextOf(b["Params"])!)!["common"]!;
                    Assert.False(string.IsNullOrEmpty(common["group"]?.GetValue<string>()), kind);
                    Assert.NotNull(common["parent"]);
                }
            }
            Assert.Contains("reports", Behaviours(slJson).Select(kv => Fdp.Core.Serialization.Converters.JsonTextConverter.TextOf(kv.Value!["Behavior"]!["Params"])!).Where(p => p.Contains("\"what\"")).Single(p => p.Contains("reports")));
            var nested = Behaviours(slJson).Select(kv => kv.Value!["Behavior"]!).Single(b => b["Name"]!.GetValue<string>() == "MemberEvaluation");

            var w = EvalWorld(files);
            var men = new[] { Soldier(w, new Vector3(1, 1, 0)), Soldier(w, new Vector3(2, 2, 0)) };
            var leader = Soldier(w, new Vector3(0, 0, 0), TacticalDesignation.SquadLeader);
            var leaderRoster = w.Squad(ForceId.Friend, men);   // the leader's own roster, on a unit body of his
            w.Repo.AddComponent(leader, w.Repo.GetComponentRO<UnitRoster>(leaderRoster));
            var platoon = w.Squad(ForceId.Friend, leader, Soldier(w, new Vector3(7, 7, 0)));
            Evaluation(w, platoon);
            w.Run(3);
            Assert.Equal(new[] { EvalFolder + "Default", EvalFolder + "SquadLeader" }, w.Created.Select(MacroOf).Where(m => m != MeanMacro).OrderBy(m => m, StringComparer.Ordinal).ToArray());   // ⭐ S4 ①: …and the means (the file library ships that macro)

            // the macro's nested evaluation as the expander would have bound it: subject = the leader
            string bound = Fdp.Core.Serialization.Converters.JsonTextConverter.TextOf(nested["Params"])!.Replace("^subject", GuidOf(w, leader).ToString("D"));
            var pj = JsonNode.Parse(bound)!;
            Assert.Equal("macros/evaluation/infantry", pj["library"]!.GetValue<string>());
            var inner = w.Objective("MemberEvaluation", $"{{\"common\":{{\"title\":\"Squad's men\",\"subject\":{w.Net(leader)}}},\"library\":\"{pj["library"]!.GetValue<string>()}\"}}");
            w.Repo.AddComponent(inner, new EntityGuid(Guid.NewGuid()));
            int before = w.Created.Count;
            w.Run(3);
            var served = w.Created.Skip(before).Where(r => MacroOf(r) != MeanMacro).ToList();
            Assert.Equal(2, served.Count);
            Assert.All(served, r => Assert.Equal(EvalFolder + "Default", MacroOf(r)));
            Assert.Equal(men.Select(m => GuidOf(w, m).ToString("D")).OrderBy(g => g), served.Select(r => ArgsOf(r)["subject"]!.GetValue<string>()).OrderBy(g => g));
        }

        // ───────────── ⭐ rules S4 ① — SelectionMean: the role composites and the squad's mean of a standard, by SELECTION (§00.11) ─────────────

        private const string MeanMacro = Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.MeanMacro;

        private static Entity MemberRoot(ObjWorld w, Entity subject, Entity parent)
            => w.Objective("WeightedMean", $"{{\"common\":{{\"title\":\"Member standards\",\"subject\":{w.Net(subject)},\"parent\":{w.Net(parent)}}}}}");

        /// <summary>A standard: a ReachArea with one man inside (score 1) or outside (score 0).</summary>
        private static Entity Standard(ObjWorld w, Entity parent, bool met, string title = "Reach", string group = "fire")
        {
            var squad = w.Squad(ForceId.Friend, w.Man(met ? Inside : Outside, ForceId.Friend));
            return w.Objective("ReachArea", $"{{\"common\":{{\"title\":\"{title}\",\"group\":\"{group}\",\"subject\":{w.Net(squad)},\"parent\":{w.Net(parent)}}},\"area\":{Circle0},\"minMen\":1}}");
        }

        /// <summary>The rail plays the creating node for the evaluation's MEAN requests: each new request for <see cref="MeanMacro"/> becomes the SelectionMean it would expand to
        /// (the shipped macro's params, ids bound). Returns every mean spawned so far, by <c>role:&lt;key&gt;</c> / <c>standard:&lt;key&gt;</c>.</summary>
        private static Dictionary<string, Entity> SpawnMeans(ObjWorld w, Entity eval, Dictionary<string, Entity> spawned)
        {
            foreach (var r in w.Created.Where(r => MacroOf(r) == MeanMacro))
            {
                var a = ArgsOf(r);
                string id = a["by"]!.GetValue<string>() + ":" + a["key"]!.GetValue<string>();
                if (a["scope"]!.GetValue<string>() != GuidOf(w, eval).ToString("D") || spawned.ContainsKey(id)) continue;
                spawned[id] = w.Objective("SelectionMean",
                    $"{{\"common\":{{\"title\":\"{a["title"]!.GetValue<string>()}\",\"parent\":{w.Net(eval)},\"group\":\"{a["group"]!.GetValue<string>()}\",\"scored\":false}},\"by\":\"{a["by"]!.GetValue<string>()}\",\"key\":\"{a["key"]!.GetValue<string>()}\",\"scope\":{w.Net(eval)}}}");
            }
            return spawned;
        }

        private sealed record Platoon(Entity Eval, Entity Sl1, Entity Sl2, Entity Mg, Entity Root1, Entity Root2, Entity RootMg, Entity Commander);

        /// <summary>A platoon (roster: two squad leaders + a machine gunner), the evaluation over it, and the roots its macros would have made (the rail plays the creating node):
        /// each root holds a "Reach" standard (SL1 met, SL2 not, MG met); SL1's root also holds a NESTED evaluation over his squad, whose two men's "Reach" are both unmet.</summary>
        private static Platoon BuildPlatoon(ObjWorld w)
        {
            var sl1 = Soldier(w, new Vector3(1, 1, 0), TacticalDesignation.SquadLeader); var sl2 = Soldier(w, new Vector3(2, 2, 0), TacticalDesignation.SquadLeader);
            var mg = Soldier(w, new Vector3(3, 3, 0), TacticalDesignation.MachineGunner);
            var cmd = w.Squad(ForceId.Friend, sl1, sl2, mg);
            var eval = Evaluation(w, cmd);
            var r1 = MemberRoot(w, sl1, eval); var r2 = MemberRoot(w, sl2, eval); var rm = MemberRoot(w, mg, eval);
            Standard(w, r1, true); Standard(w, r2, false); Standard(w, rm, true);
            var nested = w.Objective("MemberEvaluation", $"{{\"common\":{{\"title\":\"Squad's men\",\"subject\":{w.Net(sl1)},\"parent\":{w.Net(r1)},\"scored\":false}},\"library\":\"{EvalLibrary}\"}}");
            var squadMen = new[] { Soldier(w, new Vector3(5, 5, 0), TacticalDesignation.AutomaticRifleman), Soldier(w, new Vector3(6, 6, 0), TacticalDesignation.AutomaticRifleman) };
            foreach (var m in squadMen) Standard(w, MemberRoot(w, m, nested), false);
            return new Platoon(eval, sl1, sl2, mg, r1, r2, rm, cmd);
        }

        /// <summary>⭐ S4 ① — a platoon with two squads: ONE role mean per role of the evaluation's men (inserted through the ONE <c>MacroInsertion</c> request, args by / key / scope / parent / title /
        /// group, asked ONCE), each with the right member count and the right mean — "All SquadLeader" = (1 + 0) / 2 over the two leaders' roots, "All MachineGunner" = the gunner's. Group of a role mean:
        /// <c>roles</c>. 🔴 Red-proof: the role predicate counting a non-member (every root of the scope) ⇒ the SquadLeader count / mean reds.</summary>
        [Fact]
        public void SelectionMean_OneRoleMeanPerRole_WithTheRightMembersAndMean()
        {
            var w = EvalWorld(Lib("Default", "evaluation/selection-mean"));
            var p = BuildPlatoon(w);
            w.Run(3);
            var means = SpawnMeans(w, p.Eval, new());
            int asked = w.Created.Count(r => MacroOf(r) == MeanMacro);
            w.Run(4);
            Assert.Equal(asked, w.Created.Count(r => MacroOf(r) == MeanMacro));   // asked ONCE
            Assert.Contains("role:SquadLeader", means.Keys); Assert.Contains("role:MachineGunner", means.Keys);
            Assert.Equal(2, means.Keys.Count(k => k.StartsWith("role:")));        // two roles of the evaluation's own men — not the nested squad's
            var sl = w.S(means["role:SquadLeader"]); var mg = w.S(means["role:MachineGunner"]);
            Assert.Equal("All SquadLeader", sl.Title.ToString());
            Assert.Equal("roles", sl.Group.ToString());
            Assert.Equal(("SelectionMean", 2, 0.5f), (sl.Kind.ToString(), sl.ProgressNeed, sl.Score));
            Assert.Equal((1, 1f), (mg.ProgressNeed, mg.Score));
            Assert.Equal(0.6f, sl.Pass);   // the one pass mark: PassOf adds the kind
            var r = w.Created.Single(r => MacroOf(r) == MeanMacro && ArgsOf(r)["key"]!.GetValue<string>() == "SquadLeader");
            Assert.True(r.IsTransient);
            Assert.Equal(GuidOf(w, p.Eval).ToString("D"), ArgsOf(r)["parent"]!.GetValue<string>());
        }

        /// <summary>⭐ S4 ① — it follows the chain LIVE: a reinforcement of an existing role joins that role's mean (count + 1, NO new composite, no new request); a man of a NEW role gets a
        /// new composite. A casualty's root stays in his role's mean after he is gone. 🔴 Red-proof: the served-means set not kept (re-asking every tick) or the role key not looked up for a late man.</summary>
        [Fact]
        public void SelectionMean_AReinforcementJoinsItsRole_ANewRoleGetsAComposite_ACasualtyStays()
        {
            var w = EvalWorld(Lib("Default", "evaluation/selection-mean"));
            var p = BuildPlatoon(w);
            w.Run(3);
            var means = SpawnMeans(w, p.Eval, new());
            w.Run(2);
            int asked = w.Created.Count(r => MacroOf(r) == MeanMacro);
            Assert.Equal(2, w.S(means["role:SquadLeader"]).ProgressNeed);

            var late = Soldier(w, new Vector3(9, 9, 0), TacticalDesignation.SquadLeader);
            ref var roster = ref w.Repo.GetComponentRW<UnitRoster>(p.Commander);
            UnitRoster.Add(ref roster, late);
            Standard(w, MemberRoot(w, late, p.Eval), true);   // the instance his macro would make
            w.Run(3);
            Assert.Equal(asked, w.Created.Count(r => MacroOf(r) == MeanMacro));   // no new composite for an existing role
            Assert.Equal(3, w.S(means["role:SquadLeader"]).ProgressNeed);
            Assert.InRange(w.S(means["role:SquadLeader"]).Score, 0.66f, 0.67f);   // (1 + 0 + 1) / 3

            var medic = Soldier(w, new Vector3(8, 8, 0), TacticalDesignation.Medic);
            UnitRoster.Add(ref roster, medic);
            Standard(w, MemberRoot(w, medic, p.Eval), true);
            w.Run(3);
            SpawnMeans(w, p.Eval, means);
            Assert.Contains("role:Medic", means.Keys);
            Assert.Equal(asked + 1, w.Created.Count(r => MacroOf(r) == MeanMacro));
            w.Run(3);
            Assert.Equal(1, w.S(means["role:Medic"]).ProgressNeed);

            w.Repo.DestroyEntity(p.Sl2);                                          // a casualty: his subject is gone, his root stays
            w.Run(4);
            Assert.Equal(3, w.S(means["role:SquadLeader"]).ProgressNeed);
        }

        /// <summary>⭐ S4 ① — a STANDARD mean is the mean of that standard across the men under the evaluation (here "Reach": 1, 0, 1 ⇒ 2/3, three men) and EXCLUDES a nested squad's men (their two unmet
        /// "Reach" would make it 2/5); its group is the standard's own. 🔴 Red-proof: <c>IsStandard</c> not stopping at a nested <c>MemberEvaluation</c> ⇒ 5 members, 0.4.</summary>
        [Fact]
        public void SelectionMean_TheStandardMean_IsTheMeanAcrossTheMen_AndExcludesANestedSquad()
        {
            var w = EvalWorld(Lib("Default", "evaluation/selection-mean"));
            var p = BuildPlatoon(w);
            w.Run(3);
            var means = SpawnMeans(w, p.Eval, new());
            w.Run(4);
            var reach = w.S(means["standard:Reach"]);
            Assert.Equal("Reach (mean)", reach.Title.ToString());
            Assert.Equal("fire", reach.Group.ToString());
            Assert.Equal(3, reach.ProgressNeed);
            Assert.InRange(reach.Score, 0.66f, 0.67f);
            Assert.Single(means.Keys.Where(k => k.StartsWith("standard:")));      // one per distinct title (the composites' own titles are not standards)
        }

        /// <summary>⭐ S4 ⑤ — a STANDARD mean carries the standards' own Value and Target as means (the debrief's "squad's mean of the same measure" beside the man's Value / Target): three men's "Pool"
        /// counters 10 / 20 / 30 (target 40) ⇒ "Pool (mean)" Value 20, Target 40; a ROLE mean keeps its Value = its Score. 🔴 Red-proof: <c>RawMeans</c> not applied ⇒ Value = the score, not 20.</summary>
        [Fact]
        public void SelectionMean_AStandardMean_CarriesTheMeanValueAndTarget()
        {
            var w = EvalWorld(Lib("Default", "evaluation/selection-mean"));
            var sls = new[] { 10, 20, 30 }.Select(_ => Soldier(w, new Vector3(1, 1, 0), TacticalDesignation.SquadLeader)).ToArray();
            var eval = Evaluation(w, w.Squad(ForceId.Friend, sls));
            int start = 10;
            foreach (var m in sls)
            {
                var root = MemberRoot(w, m, eval);
                w.Objective("Counter", $"{{\"common\":{{\"title\":\"Pool\",\"parent\":{w.Net(root)}}},\"start\":{start}}}");
                start += 10;
            }
            w.Run(3);
            var means = SpawnMeans(w, eval, new());
            w.Run(4);
            var pool = w.S(means["standard:Pool"]);
            Assert.Equal(3, pool.ProgressNeed);
            Assert.Equal(20f, pool.Value, 3);
            Assert.NotEqual(pool.Score, pool.Value);
            Assert.Equal(w.S(means["role:SquadLeader"]).Score, w.S(means["role:SquadLeader"]).Value);
        }

        /// <summary>⭐ S4 ① — the means are <c>scored:false</c>: the evaluation's own Score, State and weight are what its member roots alone make them (here (1 + 0 + 1) / 3), with the means present or
        /// not. 🔴 Red-proof: the macro's <c>scored</c> dropped (a mean counts as a child with weight 1) ⇒ the score moves.</summary>
        [Fact]
        public void SelectionMean_DoesNotMoveTheEvaluationsOwnScore_ScoredFalse()
        {
            var w = EvalWorld(Lib("Default", "evaluation/selection-mean"));
            var p = BuildPlatoon(w);
            w.Run(4);
            float before = w.S(p.Eval).Score;
            Assert.InRange(before, 0.66f, 0.67f);
            var means = SpawnMeans(w, p.Eval, new());
            w.Run(4);
            Assert.Equal(3, means.Count);
            Assert.All(means.Values, m => Assert.Equal(0, w.S(m).Scored));
            Assert.Equal(before, w.S(p.Eval).Score);
        }

        /// <summary>⭐ S4 ① — a library WITHOUT the mean macro gets no means (and no error): the evaluation behaves as before.</summary>
        [Fact]
        public void SelectionMean_ALibraryWithoutTheMacro_InsertsNone()
        {
            var w = EvalWorld(Lib("Default"));
            BuildPlatoon(w);
            w.Run(4);
            Assert.DoesNotContain(w.Created, r => MacroOf(r) == MeanMacro);
        }

        /// <summary>⭐ S4 ① — the params are checked at assignment: <c>by</c> must be role|standard and <c>key</c> given.</summary>
        [Fact]
        public void SelectionMean_RefusesBadParams()
        {
            Assert.NotEmpty(Hrot.AI.Behaviors.Brains.Objectives.SelectionMeanBehavior.Validate("{\"by\":\"squad\",\"key\":\"x\"}"));
            Assert.NotEmpty(Hrot.AI.Behaviors.Brains.Objectives.SelectionMeanBehavior.Validate("{\"by\":\"role\"}"));
            Assert.Empty(Hrot.AI.Behaviors.Brains.Objectives.SelectionMeanBehavior.Validate("{\"by\":\"role\",\"key\":\"Medic\"}"));
        }

        /// <summary>⭐ S4 ① — the SHIPPED macro <c>evaluation/selection-mean</c> is real: it expands from the file library, takes by / key / scope / parent / title / group (the strings through ParamBindings, literal defaults in the params; the two links as "^" — see MacroExpanderTests), and holds ONE
        /// <c>SelectionMean</c> with <c>scored:false</c> bound to the evaluation.</summary>
        [Fact]
        public void TheShippedSelectionMeanMacro_HoldsOneSelectionMean_ScoredFalse()
        {
            var files = FileMacroLibrary.ForNode(null);
            Assert.True(files.TryRead(MeanMacro, out var json, out var why), why);
            var ents = JsonNode.Parse(json)!["entities"]!.AsObject();
            var b = Assert.Single(ents).Value!["Behavior"]!;
            Assert.Equal("SelectionMean", b["Name"]!.GetValue<string>());
            var pj = JsonNode.Parse(Fdp.Core.Serialization.Converters.JsonTextConverter.TextOf(b["Params"])!)!;
            Assert.Equal(("role", "member", "^scope", "^parent"), (pj["by"]!.GetValue<string>(), pj["key"]!.GetValue<string>(), pj["scope"]!.GetValue<string>(), pj["common"]!["parent"]!.GetValue<string>()));
            Assert.False(pj["common"]!["scored"]!.GetValue<bool>());
        }

        // ───────────── ⭐ CE-4743 part 1 (📄 data-and-rules §31) — per-trainee evaluation: members: "trainees", args, at: self, CloseFor ─────────────

        private static Entity TraineeMan(ObjWorld w, Vector3 at, string key = "t")
        {
            var e = Soldier(w, at);
            if (!w.Repo.IsComponentTypeRegistered<Hrot.Common.TraineeOf>()) w.Repo.RegisterComponent<Hrot.Common.TraineeOf>();
            w.Repo.AddComponent(e, new Hrot.Common.TraineeOf { TraineeKey = new FixedString64(key), CheckIn = new FixedString32("ci-" + key) });
            return e;
        }

        private static Entity TraineesEvaluation(ObjWorld w, string extra = "")
        {
            var e = w.Objective("MemberEvaluation", $"{{\"common\":{{\"title\":\"E\"}},\"library\":\"{EvalLibrary}\",\"members\":\"trainees\"{extra}}}");
            w.Repo.AddComponent(e, new EntityGuid(Guid.NewGuid()));
            return e;
        }

        /// <summary>MT-1 — <c>members: "trainees"</c> serves ONLY the men carrying <c>TraineeOf</c> (no subject needed); the bots of the same side get none; asked once. 🔴 Red-proof: trainees = the side's men ⇒ the bots are served ⇒ red.</summary>
        [Fact]
        public void Trainees_ServesOnlyTraineeOfMen()
        {
            var w = EvalWorld(Lib("Default"));
            var t1 = TraineeMan(w, new Vector3(1, 1, 0), "a"); var t2 = TraineeMan(w, new Vector3(2, 2, 0), "b");
            Soldier(w, new Vector3(3, 3, 0)); Soldier(w, new Vector3(4, 4, 0));
            TraineesEvaluation(w);
            w.Run(4);
            Assert.Equal(2, w.Created.Count);
            Assert.Equal(new[] { GuidOf(w, t1).ToString("D"), GuidOf(w, t2).ToString("D") }.OrderBy(g => g), w.Created.Select(r => ArgsOf(r)["subject"]!.GetValue<string>()).OrderBy(g => g));
        }

        // ───────────── ⭐ CE-4776 (📄 data-and-rules §43 OS-2) — members: "site": the trainees AT the site this episode runs at ─────────────

        private static Entity SiteTrainee(ObjWorld w, Vector3 at, string key, Entity? site)
        {
            var e = TraineeMan(w, at, key);
            if (site is { } s) w.Repo.SetComponent(e, new Hrot.Common.TraineeOf { TraineeKey = new FixedString64(key), CheckIn = new FixedString32("ci-" + key), Site = new EntityRef(w.Net(s)) });
            return e;
        }

        /// <summary>A <c>members: "site"</c> evaluation carrying the course's tag: <paramref name="siteNetworkId"/> = the episode's site; <paramref name="tagged"/> false = no tag at all.</summary>
        private static Entity SiteEvaluation(ObjWorld w, int siteNetworkId, bool tagged = true)
        {
            var e = w.Objective("MemberEvaluation", $"{{\"common\":{{\"title\":\"E\"}},\"library\":\"{EvalLibrary}\",\"members\":\"site\"}}");
            w.Repo.AddComponent(e, new EntityGuid(Guid.NewGuid()));
            if (tagged)
            {
                if (!w.Repo.IsComponentTypeRegistered<EpisodeTag>()) w.Repo.RegisterComponent<EpisodeTag>();
                w.Repo.AddComponent(e, new EpisodeTag { EpisodeId = EpisodeId.NewId(), SiteNetworkId = siteNetworkId });
            }
            return e;
        }

        /// <summary>
        /// OS-2 — TWO sites: the course on site A serves ONLY site A's trainees (not site B's, not a trainee with no site, not a bot of the same side). 🔴 Red-proof: the census without the site filter (every
        /// trainee) ⇒ site B's and the siteless man are served too ⇒ red.
        /// </summary>
        [Fact]
        public void SiteMembers_OnlyTheSitesTrainees()
        {
            var w = EvalWorld(Lib("Default"));
            var siteA = Soldier(w, new Vector3(100, 0, 0)); var siteB = Soldier(w, new Vector3(500, 0, 0));
            var a1 = SiteTrainee(w, new Vector3(101, 0, 0), "a1", siteA); var a2 = SiteTrainee(w, new Vector3(102, 0, 0), "a2", siteA);
            SiteTrainee(w, new Vector3(501, 0, 0), "b1", siteB);
            SiteTrainee(w, new Vector3(9, 9, 0), "free", null);
            Soldier(w, new Vector3(3, 3, 0));
            SiteEvaluation(w, w.Net(siteA));
            w.Run(4);
            Assert.Equal(new[] { GuidOf(w, a1).ToString("D"), GuidOf(w, a2).ToString("D") }.OrderBy(g => g), w.Created.Select(r => ArgsOf(r)["subject"]!.GetValue<string>()).OrderBy(g => g));
        }

        /// <summary>OS-2 — no site is NO members, never every trainee: an evaluation with no tag, and one whose tag says site 0, serve nobody; and a "site" evaluation is a valid <c>members</c> value.</summary>
        [Fact]
        public void SiteMembers_NoSite_NoMembers()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            SiteTrainee(w, new Vector3(101, 0, 0), "a1", site);
            SiteTrainee(w, new Vector3(9, 9, 0), "free", null);
            SiteEvaluation(w, 0);                    // the tag names no site
            SiteEvaluation(w, w.Net(site), tagged: false);   // no tag at all
            w.Run(4);
            Assert.Empty(w.Created);
            Assert.Empty(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate("{\"library\":\"" + EvalLibrary + "\",\"members\":\"site\"}"));
            Assert.Contains(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate("{\"library\":\"" + EvalLibrary + "\",\"members\":\"sites\"}"), p => p.Contains("'site'"));
        }

        /// <summary>MT-1 — a trainee who appears later is served on a following tick; the first is not served again.</summary>
        [Fact]
        public void Trainees_LateTraineeIsServed()
        {
            var w = EvalWorld(Lib("Default"));
            var t1 = TraineeMan(w, new Vector3(1, 1, 0), "a");
            TraineesEvaluation(w);
            w.Run(3);
            Assert.Equal(1, w.Created.Count);
            var t2 = TraineeMan(w, new Vector3(9, 9, 0), "b");
            w.Run(3);
            Assert.Equal(2, w.Created.Count);
            Assert.Equal(GuidOf(w, t2).ToString("D"), ArgsOf(w.Created[1])["subject"]!.GetValue<string>());
            Assert.Equal(GuidOf(w, t1).ToString("D"), ArgsOf(w.Created[0])["subject"]!.GetValue<string>());
        }

        /// <summary>MT-2 — an authored <c>args</c> object is merged with <c>{subject, parent}</c>; an authored <c>subject</c> / <c>parent</c> (any case) is a parse problem, and so is a bad <c>at</c>.</summary>
        [Fact]
        public void Args_MergedWithSubjectAndParent()
        {
            var w = EvalWorld(Lib("Default"));
            var t = TraineeMan(w, new Vector3(1, 1, 0));
            var eval = TraineesEvaluation(w, ",\"args\":{\"limit\":900,\"label\":\"nav\"}");
            w.Run(3);
            var args = ArgsOf(Assert.Single(w.Created));
            Assert.Equal(900, args["limit"]!.GetValue<int>());
            Assert.Equal("nav", args["label"]!.GetValue<string>());
            Assert.Equal(GuidOf(w, t).ToString("D"), args["subject"]!.GetValue<string>());
            Assert.Equal(GuidOf(w, eval).ToString("D"), args["parent"]!.GetValue<string>());

            string P(string extra) => $"{{\"common\":{{\"title\":\"E\"}},\"library\":\"{EvalLibrary}\",\"members\":\"trainees\"{extra}}}";
            Assert.Empty(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate(P(",\"args\":{\"limit\":1}")));
            Assert.Contains(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate(P(",\"args\":{\"subject\":\"x\"}")), p => p.Contains("reserved"));
            Assert.Contains(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate(P(",\"args\":{\"Parent\":\"x\"}")), p => p.Contains("reserved"));
            Assert.Contains(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate(P(",\"at\":\"parent\"")), p => p.Contains("'self'"));
        }

        /// <summary>⭐ CE-2519 (drone §9.2c DC-8) — <c>at: "site"</c> inserts the member's macro at the COURSE instance's own anchor and heading (where the course was placed), wherever
        /// the man stands — every attempt flies the same geometry; an evaluation inside no placed course refuses (never a silent fallback to the man).
        /// 🔴 Red-proof (compiles): <c>site</c> parsed as absent ⇒ the macro goes in at the man (30, 40) ⇒ red.</summary>
        [Fact]
        public void CE2519_AtSite_UsesTheCoursesAnchorAndHeading()
        {
            var w = EvalWorld(Lib("Default"));
            TraineeMan(w, new Vector3(30, 40, 0));
            var course = w.Repo.CreateEntity();   // the course instance StartEpisode placed at the site, facing east
            w.Repo.AddComponent(course, new NetworkIdentity { Value = 8800 });
            w.Repo.AddComponent(course, new SimTransform { Position = new Vector3(500, 600, 0), Rotation = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.WithHeadingDeg(Quaternion.Identity, 90f) });
            var eval = TraineesEvaluation(w, ",\"at\":\"site\"");
            w.Repo.AddComponent(eval, new MacroOrigin { Instance = new EntityRef(8800) });
            w.Run(3);
            var pose = Assert.Single(w.Created).InitialComponents!.OfType<SimTransform>().Single();
            Assert.Equal((500.0, 600.0), (pose.Position.X, pose.Position.Y));
            Assert.Equal(90f, Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(pose.Rotation), 2);

            var w2 = EvalWorld(Lib("Default"));
            TraineeMan(w2, new Vector3(30, 40, 0));
            TraineesEvaluation(w2, ",\"at\":\"site\"");   // in no course
            w2.Run(3);
            Assert.Empty(w2.Created);
            Assert.Empty(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate($"{{\"common\":{{\"title\":\"E\"}},\"library\":\"{EvalLibrary}\",\"members\":\"trainees\",\"at\":\"site\"}}"));
        }

        /// <summary>MT-3 — <c>at: "self"</c> inserts the macro at the MEMBER's position and heading; absent = his position, heading 0 (as before).</summary>
        [Fact]
        public void AtSelf_UsesTheMembersPose()
        {
            var w = EvalWorld(Lib("Default"));
            var t = TraineeMan(w, new Vector3(30, 40, 0));
            w.Repo.GetComponentRW<SimTransform>(t).Rotation = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.WithHeadingDeg(Quaternion.Identity, 90f);
            TraineesEvaluation(w, ",\"at\":\"self\"");
            var w2 = EvalWorld(Lib("Default"));
            var t2 = TraineeMan(w2, new Vector3(30, 40, 0));
            w2.Repo.GetComponentRW<SimTransform>(t2).Rotation = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.WithHeadingDeg(Quaternion.Identity, 90f);
            TraineesEvaluation(w2);
            w.Run(3); w2.Run(3);
            var pose = Assert.Single(w.Created).InitialComponents!.OfType<SimTransform>().Single();
            Assert.Equal((30.0, 40.0), (pose.Position.X, pose.Position.Y));
            Assert.Equal(90f, Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(pose.Rotation), 2);
            var plain = Assert.Single(w2.Created).InitialComponents!.OfType<SimTransform>().Single();
            Assert.Equal((30.0, 40.0), (plain.Position.X, plain.Position.Y));
            Assert.Equal(0f, Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(plain.Rotation), 2);   // absent: heading 0, as before
        }

        /// <summary>MT-4 — <c>TraineeEvaluation.CloseFor</c> closes HIS instance (and what is nested in it) and no other; a man with no instance answers false.
        /// 🔴 Red-proof: closing the first instance found ⇒ the other trainee's instance is closed ⇒ red.</summary>
        [Fact]
        public void CloseFor_ClosesHisInstanceOnly()
        {
            var w = EvalWorld(Lib("Default"));
            var t1 = TraineeMan(w, new Vector3(1, 1, 0), "a"); var t2 = TraineeMan(w, new Vector3(2, 2, 0), "b");
            var bot = Soldier(w, new Vector3(3, 3, 0));
            TraineesEvaluation(w);
            w.Run(3);
            Assert.Equal(2, w.Created.Count);
            // the creating node would build each instance from the request: its creation components, a network id
            Entity InstanceOf(Entity man)
            {
                var req = w.Created.Single(r => ArgsOf(r)["subject"]!.GetValue<string>() == GuidOf(w, man).ToString("D"));
                var e = w.Repo.CreateEntity();
                w.Repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 700 + e.Index });
                foreach (var c in req.InitialComponents!)
                    if (c is MacroInstance mi) w.Repo.SetManagedComponent(e, mi); else if (c is EntityGuid g) w.Repo.AddComponent(e, g);
                return e;
            }
            var i1 = InstanceOf(t1); var i2 = InstanceOf(t2);
            Assert.True(Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.CloseFor(w.Repo, t1, "left the station"));
            Assert.Equal(ExercisePhase.Closing, w.Repo.GetComponentRO<EvaluationClose>(i1).Phase);
            Assert.Equal("left the station", w.Repo.GetComponentRO<EvaluationClose>(i1).Reason.ToString());
            Assert.False(w.Repo.HasComponent<EvaluationClose>(i2));
            Assert.False(Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.CloseFor(w.Repo, bot, "x"));   // no instance of his
            Assert.False(w.Repo.HasComponent<EvaluationClose>(i2));
        }

        // ───────────── ⭐ CE-4745 (📄 data-and-rules §45, TDR-11) — a trainee's DEATH: onDeath fail | continue, members keyed by the CHECK-IN ─────────────

        private static string DeathParams(string members, string onDeath) => $"{{\"library\":\"{EvalLibrary}\",\"members\":\"{members}\",\"onDeath\":\"{onDeath}\"}}";

        /// <summary>B-1 — <c>onDeath</c> belongs to the trainee modes: a roster / side / absent <c>members</c> refuses it (SR-72 keeps a casualty's instance). 🔴 Red-proof: the members check dropped ⇒ no problem ⇒ red.</summary>
        [Fact]
        public void OnDeath_RefusedWithRoster()
        {
            foreach (var members in new[] { "roster", "side", "" })
                Assert.Contains(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate(DeathParams(members, "fail")), p => p.Contains("onDeath"));
            Assert.Empty(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate(DeathParams("trainees", "fail")));
            Assert.Empty(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate(DeathParams("site", "continue")));
        }

        /// <summary>B-1 — an unknown <c>onDeath</c> value is a parse problem naming both values.</summary>
        [Fact]
        public void OnDeath_UnknownValueRefused()
        {
            Assert.Contains(Hrot.AI.Behaviors.Brains.Objectives.MemberEvaluationBehavior.Validate(DeathParams("site", "ignore")), p => p.Contains("'fail' or 'continue'"));
        }

        private static Entity LifeMan(ObjWorld w, Vector3 at, string key, Entity site, string checkIn = "")
        {
            var e = TraineeMan(w, at, key);
            w.Repo.SetComponent(e, new Hrot.Common.TraineeOf { TraineeKey = new FixedString64(key), CheckIn = new FixedString32(checkIn), Site = new EntityRef(w.Net(site)) });
            w.Repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            return e;
        }

        private static void Kill(ObjWorld w, Entity man) => w.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(man).Current = 0f;

        /// <summary>The creating node's part: builds the instance entity for the request that was made for <paramref name="man"/> (its args hold his guid).</summary>
        private static Entity InstanceOfMan(ObjWorld w, Entity man)
        {
            var req = w.Created.Single(r => ArgsOf(r)["subject"]!.GetValue<string>() == GuidOf(w, man).ToString("D"));
            var e = w.Repo.CreateEntity();
            w.Repo.AddComponent(e, new NetworkIdentity { Value = 700 + e.Index });
            foreach (var c in req.InitialComponents!)
                if (c is MacroInstance mi) w.Repo.SetManagedComponent(e, mi); else if (c is EntityGuid g) w.Repo.AddComponent(e, g);
            return e;
        }

        private static Entity DeathEvaluation(ObjWorld w, int siteNet, string onDeath)
        {
            var e = w.Objective("MemberEvaluation", $"{{\"common\":{{\"title\":\"E\"}},\"library\":\"{EvalLibrary}\",\"members\":\"site\",\"onDeath\":\"{onDeath}\"}}");
            w.Repo.AddComponent(e, new EntityGuid(Guid.NewGuid()));
            if (!w.Repo.IsComponentTypeRegistered<EpisodeTag>()) w.Repo.RegisterComponent<EpisodeTag>();
            w.Repo.AddComponent(e, new EpisodeTag { EpisodeId = EpisodeId.NewId(), SiteNetworkId = siteNet });
            return e;
        }

        /// <summary>B-2 — onDeath fail: ONE trainee killed ⇒ HIS instance closes "died", the other trainee's stays Running. 🔴 Red-proof: the death close dropped ⇒ his instance has no close ⇒ red.</summary>
        [Fact]
        public void SiteMembers_Death_Fail_ClosesOnlyHisInstance()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            var a = LifeMan(w, new Vector3(101, 0, 0), "a", site, "ci-a"); var b = LifeMan(w, new Vector3(102, 0, 0), "b", site, "ci-b");
            DeathEvaluation(w, w.Net(site), "fail");
            w.Run(3);
            Assert.Equal(2, w.Created.Count);
            var ia = InstanceOfMan(w, a); var ib = InstanceOfMan(w, b);
            w.Run(2);
            Assert.False(w.Repo.HasComponent<EvaluationClose>(ia));      // alive: nothing
            Kill(w, a);
            w.Run(3);
            Assert.Equal(ExercisePhase.Closing, w.Repo.GetComponentRO<EvaluationClose>(ia).Phase);
            Assert.Equal(Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.Died, w.Repo.GetComponentRO<EvaluationClose>(ia).Reason.ToString());
            Assert.False(w.Repo.HasComponent<EvaluationClose>(ib));
        }

        /// <summary>
        /// ⭐⭐ CE-3898 (fixes CE-3552; TDR-11 "as the course says") — TWO courses evaluate the same trainee, one <c>onDeath: fail</c>, one <c>continue</c>: his death closes the fail course's instance
        /// "died" and leaves the continue course's instance Running (📌 tr-episode-death-continue: the scenario's own trainee evaluation closed the course's instance). A close with no course
        /// (a check-out "left") still closes both. 🔴 Red-proof: <c>CloseFor</c> ignoring the parent ⇒ the continue instance closes ⇒ red.
        /// </summary>
        [Fact]
        public void SiteMembers_Death_TwoCourses_EachFollowsItsOwnOnDeath()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            var a = LifeMan(w, new Vector3(101, 0, 0), "a", site, "ci-a");
            var failCourse = DeathEvaluation(w, w.Net(site), "fail");
            var continueCourse = DeathEvaluation(w, w.Net(site), "continue");
            w.Run(3);
            Assert.Equal(2, w.Created.Count);
            string ParentOf(Entity course) => GuidOf(w, course).ToString("D");
            Entity InstanceOf(Entity course)
            {
                var req = w.Created.Single(r => ArgsOf(r)["parent"]!.GetValue<string>() == ParentOf(course));
                var e = w.Repo.CreateEntity();
                w.Repo.AddComponent(e, new NetworkIdentity { Value = 700 + e.Index });
                foreach (var c in req.InitialComponents!)
                    if (c is MacroInstance mi) w.Repo.SetManagedComponent(e, mi); else if (c is EntityGuid g) w.Repo.AddComponent(e, g);
                return e;
            }
            var iFail = InstanceOf(failCourse); var iContinue = InstanceOf(continueCourse);
            w.Run(2);
            Kill(w, a);
            w.Run(3);
            Assert.Equal(ExercisePhase.Closing, w.Repo.GetComponentRO<EvaluationClose>(iFail).Phase);
            Assert.Equal(Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.Died, w.Repo.GetComponentRO<EvaluationClose>(iFail).Reason.ToString());
            Assert.False(w.Repo.HasComponent<EvaluationClose>(iContinue) && w.Repo.GetComponentRO<EvaluationClose>(iContinue).Phase != ExercisePhase.Running);   // continue: his life stays open
            Assert.True(Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.CloseFor(w.Repo, a, "left"));   // no course named: every instance of his
            Assert.Equal("left", w.Repo.GetComponentRO<EvaluationClose>(iContinue).Reason.ToString());
        }

        /// <summary>B-2 — onDeath fail: his respawned man (a NEW man, the SAME check-in) is not served again in this course. 🔴 Red-proof: keyed by the man's net id ⇒ the new man is served ⇒ red.</summary>
        [Fact]
        public void SiteMembers_Death_Fail_RespawnNotServedAgain()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            var a = LifeMan(w, new Vector3(101, 0, 0), "a", site, "ci-a");
            DeathEvaluation(w, w.Net(site), "fail");
            w.Run(3);
            Assert.Single(w.Created);
            InstanceOfMan(w, a);
            Kill(w, a); w.Run(3);
            LifeMan(w, new Vector3(101, 0, 0), "a", site, "ci-a");     // the server's respawn: a new man of his check-in
            w.Run(4);
            Assert.Single(w.Created);
        }

        /// <summary>B-2 — onDeath continue: his life stays open at the death; when his next man stands there the old instance closes "respawned" and the new man gets his OWN. 🔴 Red-proof: the old close skipped ⇒ it stays Running ⇒ red.</summary>
        [Fact]
        public void SiteMembers_Death_Continue_NewLife_OldClosedRespawned()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            var a = LifeMan(w, new Vector3(101, 0, 0), "a", site, "ci-a");
            DeathEvaluation(w, w.Net(site), "continue");
            w.Run(3);
            var ia = InstanceOfMan(w, a);
            Kill(w, a); w.Run(3);
            Assert.False(w.Repo.HasComponent<EvaluationClose>(ia));      // continue: his life stays open
            Assert.Single(w.Created);
            var a2 = LifeMan(w, new Vector3(101, 0, 0), "a", site, "ci-a");
            w.Run(3);
            Assert.Equal(Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.Respawned, w.Repo.GetComponentRO<EvaluationClose>(ia).Reason.ToString());
            Assert.Equal(2, w.Created.Count);
            Assert.Equal(GuidOf(w, a2).ToString("D"), ArgsOf(w.Created[1])["subject"]!.GetValue<string>());
            w.Run(4);
            Assert.Equal(2, w.Created.Count);                           // and he is served once
        }

        /// <summary>B-2 — a corpse is never a member: a dead trainee nobody served is skipped (the living one is served). 🔴 Red-proof: the alive check dropped ⇒ the corpse is served ⇒ red.</summary>
        [Fact]
        public void SiteMembers_Corpse_NeverServed()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            var corpse = LifeMan(w, new Vector3(101, 0, 0), "dead", site, "ci-dead"); Kill(w, corpse);
            var live = LifeMan(w, new Vector3(102, 0, 0), "live", site, "ci-live");
            DeathEvaluation(w, w.Net(site), "continue");
            w.Run(4);
            Assert.Equal(GuidOf(w, live).ToString("D"), ArgsOf(Assert.Single(w.Created))["subject"]!.GetValue<string>());
        }

        /// <summary>B-2 — a man with NO check-in is keyed by his net id: two of them are two members, a third arriving is a third (never "the same check-in"). 🔴 Red-proof: every empty check-in one key ⇒ one member ⇒ red.</summary>
        [Fact]
        public void SiteMembers_EmptyCheckIn_KeysByMan()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            LifeMan(w, new Vector3(101, 0, 0), "a", site); LifeMan(w, new Vector3(102, 0, 0), "b", site);
            DeathEvaluation(w, w.Net(site), "fail");
            w.Run(3);
            Assert.Equal(2, w.Created.Count);
            LifeMan(w, new Vector3(103, 0, 0), "c", site);
            w.Run(3);
            Assert.Equal(3, w.Created.Count);
        }

        /// <summary>⭐ HOT PATH — a course with a dead (served, onDeath continue) trainee beside a living one costs no more per steady tick than the same course with both living: the death bookkeeping allocates 0 B.</summary>
        [Fact]
        public void SiteMembers_DeadServed_SteadyTick_ZeroAlloc()
        {
            long Measure(bool kill)
            {
                var w = EvalWorld(Lib("Default"));
                var site = Soldier(w, new Vector3(100, 0, 0));
                var a = LifeMan(w, new Vector3(101, 0, 0), "a", site, "ci-a"); LifeMan(w, new Vector3(102, 0, 0), "b", site, "ci-b");
                DeathEvaluation(w, w.Net(site), "continue");
                w.Run(3);
                if (kill) Kill(w, a);
                w.Run(25);                                            // warm: the buffers grow here, never later
                long before = GC.GetAllocatedBytesForCurrentThread();
                w.Run(50);
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
            Assert.True(Measure(kill: true) <= Measure(kill: false), "a dead served man must add no allocation to a steady tick");
        }

        /// <summary>B-3 — closing a life twice keeps the FIRST reason and time ("died", then the course's stop must not rewrite it). 🔴 Red-proof: the already-closing guard dropped (CloseFor and the instance close) ⇒ the reason is the second ⇒ red.</summary>
        [Fact]
        public void CloseFor_AlreadyClosing_KeepsReasonAndTime()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            var a = LifeMan(w, new Vector3(101, 0, 0), "a", site, "ci-a");
            DeathEvaluation(w, w.Net(site), "fail");
            w.Run(3);
            var ia = InstanceOfMan(w, a);
            Assert.True(Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.CloseFor(w.Repo, a, "died"));
            var first = w.Repo.GetComponentRO<EvaluationClose>(ia);
            w.Run(2);
            Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.CloseFor(w.Repo, a, "stopped");
            var after = w.Repo.GetComponentRO<EvaluationClose>(ia);
            Assert.Equal("died", after.Reason.ToString());
            Assert.Equal(first.AtSimTime, after.AtSimTime);
        }

        /// <summary>
        /// B-2 (§45) — a SITE course keeps its verdict OPEN while it runs: its members may still ARRIVE (a death's next man, a re-check-in, a late joiner), so the one member it has finishing does not settle the course. Here its only member root
        /// is Achieved at once; the course stays Active (a plain evaluation settles Achieved). 🔴 Red-proof: <c>holdOpen</c> dropped from the member evaluation's aggregate ⇒ the course settles Achieved ⇒ red.
        /// </summary>
        [Fact]
        public void SiteMembers_CourseStaysOpen_WhileItsOnlyMemberIsFinal()
        {
            var w = EvalWorld(Lib("Default"));
            var site = Soldier(w, new Vector3(100, 0, 0));
            var a = LifeMan(w, new Vector3(1, 1, 0), "a", site, "ci-a");
            var eval = DeathEvaluation(w, w.Net(site), "fail");
            var member = w.Objective("ReachArea", $"{{\"common\":{{\"title\":\"S\",\"subject\":{w.Net(a)},\"parent\":{w.Net(eval)}}},\"area\":{{\"circle\":{{\"center\":[0,0,0],\"radius\":15}}}}}}");
            w.Run(6);
            Assert.Equal(ObjectiveState.Achieved, w.S(member).State);
            Assert.Equal(ObjectiveState.Active, w.S(eval).State);
        }

        /// <summary>
        /// CE-4795 (§45) — the SCENARIO path (<c>members: "trainees"</c>) holds open as the site course does: the first trainee's member root finishing does not settle the
        /// evaluation, so a trainee who checks in LATER still gets his own instance. 🔴 Red-proof: <c>holdOpen</c> only for <c>site</c> (as before) ⇒ the evaluation settles
        /// Achieved on the first member and the late trainee is never served ⇒ red.
        /// </summary>
        [Fact]
        public void Trainees_StaysOpen_AndServesALateTrainee_AfterTheFirstMemberIsFinal()
        {
            var w = EvalWorld(Lib("Default"));
            var first = TraineeMan(w, new Vector3(1, 1, 0), "a");
            var eval = TraineesEvaluation(w);
            w.Run(4);
            Assert.Single(w.Created);
            var member = w.Objective("ReachArea", $"{{\"common\":{{\"title\":\"S\",\"subject\":{w.Net(first)},\"parent\":{w.Net(eval)}}},\"area\":{{\"circle\":{{\"center\":[0,0,0],\"radius\":15}}}}}}");
            w.Run(6);
            Assert.Equal(ObjectiveState.Achieved, w.S(member).State);
            Assert.Equal(ObjectiveState.Active, w.S(eval).State);
            var late = TraineeMan(w, new Vector3(2, 2, 0), "b");
            w.Run(4);
            Assert.Equal(2, w.Created.Count);
            Assert.Equal(GuidOf(w, late).ToString("D"), ArgsOf(w.Created[1])["subject"]!.GetValue<string>());
        }
    }
}