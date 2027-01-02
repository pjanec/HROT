using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Behavior.Events;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common.Components;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13319</c> (PD-4; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.1, §22.1b, §22.1c) — the POLICE CORDON's
    /// plan and posting: every road crossing becomes a post, a stretch of ring longer than the SOP's gets one too, a man who reaches his post
    /// is told to hold it FACING OUT, the scene is secure only once EVERY post is held, and a man who goes down frees his post.
    /// </summary>
    public sealed class SecureSceneBehaviorTests
    {
        private static SecureSceneBehavior.SecureSceneParams Params(float inner = 50f, float margin = 50f, float maxGap = 60f) => new()
        {
            Inner = inner, OuterMargin = margin, MaxGap = maxGap,
            ArcHalfWidth = SecureSceneBehavior.DefaultArcHalfWidthDegrees,
            Speed = SecureSceneBehavior.DefaultSpeed,
            PostRadius = SecureSceneBehavior.DefaultPostRadiusMetres,
        };

        /// <summary>The ring's posts, in the state, as flat points.</summary>
        private static unsafe List<Vector2> Posts(in SecureSceneBehavior.SecureSceneState ws)
        {
            var list = new List<Vector2>();
            fixed (SecureSceneBehavior.SecureSceneState* s = &ws)
                for (int k = 0; k < ws.Count; k++) list.Add(new Vector2(s->PostX[k], s->PostY[k]));
            return list;
        }

        /// <summary>The widest stretch of ring between neighbouring posts (m) — what the SOP's MaxGap bounds.</summary>
        private static float WidestGap(List<Vector2> posts, Vector2 scene, float radius)
        {
            if (posts.Count == 0) return float.PositiveInfinity;
            var angles = new List<float>();
            foreach (var p in posts)
            {
                float a = MathF.Atan2(p.Y - scene.Y, p.X - scene.X);
                angles.Add(a < 0f ? a + 2f * MathF.PI : a);
            }
            angles.Sort();
            float widest = (angles[0] + 2f * MathF.PI - angles[^1]) * radius;
            for (int i = 1; i < angles.Count; i++) widest = MathF.Max(widest, (angles[i] - angles[i - 1]) * radius);
            return widest;
        }

        /// <summary>
        /// ⭐⭐ THE REALISM ROW: no stretch of the cordon wider than the SOP's is left without a post — four roads on a 100 m ring leave
        /// quarter-circle arcs of ~157 m, so each is filled.
        /// 🔴 Red-proof (compiles): make <c>FillGaps</c> return at its first line and the widest gap stays ~157 m.
        /// </summary>
        [Fact]
        public unsafe void CE13319_AStretchOfRingWiderThanTheSop_IsFilled()
        {
            var p = Params();
            float outer = SecureSceneBehavior.Outer(in p);
            Assert.Equal(100f, outer);
            var ws = default(SecureSceneBehavior.SecureSceneState);
            ws.Scene = Vector3.Zero;
            // the four road crossings, at the compass points of the ring
            float[,] roads = { { outer, 0f }, { 0f, outer }, { -outer, 0f }, { 0f, -outer } };
            for (int k = 0; k < 4; k++) { ws.PostX[k] = roads[k, 0]; ws.PostY[k] = roads[k, 1]; ws.PostZ[k] = 0f; }
            ws.Count = 4;

            SecureSceneBehavior.FillGaps(ref ws, outer, p.MaxGap);

            var posts = Posts(in ws);
            Assert.True(posts.Count > 4, "the gaps were filled");
            Assert.True(WidestGap(posts, Vector2.Zero, outer) <= p.MaxGap + 0.5f,
                        $"no gap wider than {p.MaxGap} m; widest was {WidestGap(posts, Vector2.Zero, outer):0.0}");
            for (int k = 0; k < 4; k++) Assert.Equal(0, ws.Filled[k]);          // the roads are not "filled" posts
            for (int k = 4; k < ws.Count; k++) Assert.Equal(1, ws.Filled[k]);   // every added one is
            foreach (var at in posts) Assert.InRange(at.Length(), outer - 0.5f, outer + 0.5f);   // all ON the ring
        }

        /// <summary>⭐ A cordon in open ground, no road at all: the whole ring is posted to the same rule, never left empty.</summary>
        [Fact]
        public unsafe void CE13319_WithNoRoadAtAll_TheWholeRingIsPosted()
        {
            var p = Params();
            float outer = SecureSceneBehavior.Outer(in p);
            var ws = default(SecureSceneBehavior.SecureSceneState);
            ws.Scene = Vector3.Zero;

            SecureSceneBehavior.FillGaps(ref ws, outer, p.MaxGap);

            var posts = Posts(in ws);
            Assert.True(posts.Count >= 2 * MathF.PI * outer / p.MaxGap - 1, "the ring is covered");
            Assert.True(WidestGap(posts, Vector2.Zero, outer) <= p.MaxGap + 0.5f);
        }

        /// <summary>⛔ The plan never exceeds the state's capacity, however small the gap or large the ring.</summary>
        [Fact]
        public unsafe void CE13319_ThePlan_NeverExceedsItsCapacity()
        {
            var p = Params(inner: 500f, margin: 500f, maxGap: 5f);
            var ws = default(SecureSceneBehavior.SecureSceneState);
            ws.Scene = Vector3.Zero;

            SecureSceneBehavior.FillGaps(ref ws, SecureSceneBehavior.Outer(in p), p.MaxGap);

            Assert.Equal(SecureSceneBehavior.MaxPosts, ws.Count);
        }

        /// <summary>
        /// ⛔⛔ THE DEFECT <c>ir-police-cordon</c> FOUND, pinned: an EQS answer's span is always the buffer's CAPACITY (16), never its
        /// <c>Count</c> — four crossings come back as four results and TWELVE ZEROED ones. Plan must read <c>Count</c>.
        /// 📌 Looping the span's Length planted 12 posts at the origin: the cordon demanded 16 men for 8, never reported secure, and the
        /// constables walked to (0, 0). Every unit rail passed, because they all built the plan directly.
        /// 🔴 Red-proof (compiles): loop <c>found.Length</c> instead of <c>answered</c> ⇒ 16 posts, 12 of them at the origin.
        /// </summary>
        [Fact]
        public unsafe void CE13319_ThePlan_ReadsTheAnswersCount_NotItsSpanCapacity()
        {
            var p = Params(inner: 30f, margin: 20f);   // the ring ir-police-cordon uses: 50 m, quarter arcs of 78.5 m ⇒ one fill each
            float outer = SecureSceneBehavior.Outer(in p);
            Assert.Equal(50f, outer);
            var ws = default(SecureSceneBehavior.SecureSceneState);
            ws.Scene = Vector3.Zero;

            var answers = default(Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer);
            answers.Count = 4;   // four crossings; the other twelve slots of the span are zero
            var span = answers.GetSpanRO();
            Assert.Equal(16, span.Length);   // the trap itself: the span is the capacity
            var results = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                ref System.Runtime.CompilerServices.Unsafe.As<Fdp.Toolkit.Spatial.Eqs.EqsResultArray, Fdp.Toolkit.Spatial.Eqs.EqsResult>(ref answers.Results), 16);
            float[,] roads = { { outer, 0f }, { 0f, outer }, { -outer, 0f }, { 0f, -outer } };
            for (int k = 0; k < 4; k++)
                results[k] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = roads[k, 0], PositionY = roads[k, 1], PositionZ = 0f };

            SecureSceneBehavior.Plan(ref p, ref ws, in answers, outer);

            Assert.Equal(8, ws.Count);   // 4 roads + 4 fills — ⛔ never 16
            for (int k = 0; k < ws.Count; k++)
                Assert.InRange(new Vector2(ws.PostX[k], ws.PostY[k]).Length(), outer - 0.5f, outer + 0.5f);   // ⛔ none at the origin
        }

        /// <summary>
        /// ⭐⭐ THE DEFECT THE LIVE RUN FOUND: an ask that comes back "this node has NO road graph" is NOT a plan — nothing is posted and the
        /// cordon asks again. 📌 ir-police-cordon's first ask ran BEFORE the terrain was committed; latching that answer left the cordon with
        /// nothing posted for the whole run while the roads sat right there.
        /// 🔴 Red-proof (compiles): return true from the no-graph arm ⇒ Plan reports a plan and the commander never asks again.
        /// </summary>
        [Fact]
        public unsafe void CE13319_AnAnswerSayingTheresNoRoadGraph_IsNotAPlan()
        {
            var p = Params(inner: 30f, margin: 20f);
            var ws = default(SecureSceneBehavior.SecureSceneState);
            ws.Scene = Vector3.Zero;

            var answers = default(Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer);
            answers.Count = 1;
            var results = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                ref System.Runtime.CompilerServices.Unsafe.As<Fdp.Toolkit.Spatial.Eqs.EqsResultArray, Fdp.Toolkit.Spatial.Eqs.EqsResult>(ref answers.Results), 16);
            results[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { Flags = Fdp.Toolkit.Spatial.Eqs.RoadCrossingsGenerator.FlagNoRoadGraph,
                                                                 FlagsMeaningful = Fdp.Toolkit.Spatial.Eqs.RoadCrossingsGenerator.FlagNoRoadGraph };

            Assert.False(SecureSceneBehavior.Plan(ref p, ref ws, in answers, SecureSceneBehavior.Outer(in p)));
            Assert.Equal(0, ws.Count);        // ⛔ the circle is NOT ringed out of ignorance
            Assert.Equal(1, ws.NoRoadGraph);
        }

        // ── the posting half: a repository, a commander with a roster, and the bus ──────────────────────────────

        private sealed class Cordon : IDisposable
        {
            public readonly EntityRepository Repo = new();
            public readonly Entity Commander;
            public readonly List<Entity> Men = new();

            public Cordon(int men)
            {
                Repo.RegisterComponent<SimTransform>();
                Repo.RegisterComponent<UnitRoster>();
                Repo.RegisterComponent<Health>();
                Repo.RegisterComponent<CordonState>();
                Repo.Bus.RegisterManaged<AssignTacticalIntentEvent>();
                Commander = Repo.CreateEntity();
                Repo.AddComponent(Commander, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                var roster = new UnitRoster();
                for (int i = 0; i < men; i++)
                {
                    var m = Repo.CreateEntity();
                    Repo.AddComponent(m, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
                    Repo.AddComponent(m, new Health { Current = 100f, Max = 100f });
                    UnitRoster.Add(ref roster, m);
                    Men.Add(m);
                }
                Repo.AddComponent(Commander, roster);
                Repo.AddComponent(Commander, new CordonState());
            }

            public void MoveTo(Entity man, Vector3 at)
            {
                ref var t = ref Repo.GetComponentRW<SimTransform>(man);
                t.Position = at;
            }

            /// <summary>The intents published this step, as (man, behaviour) pairs.</summary>
            public List<(Entity Man, string Behaviour)> Intents()
            {
                Repo.Bus.SwapBuffers();
                var list = new List<(Entity, string)>();
                foreach (var e in Repo.Bus.ReadManaged<AssignTacticalIntentEvent>()) list.Add((e.Entity, e.IntentId));
                return list;
            }

            public void Dispose() => Repo.Dispose();
        }

        private static unsafe SecureSceneBehavior.SecureSceneState Planned(Vector3 scene, params Vector3[] posts)
        {
            var ws = default(SecureSceneBehavior.SecureSceneState);
            ws.Scene = scene;
            ws.HasScene = 1;
            ws.Planned = 1;
            for (int k = 0; k < posts.Length; k++) { ws.PostX[k] = posts[k].X; ws.PostY[k] = posts[k].Y; ws.PostZ[k] = posts[k].Z; }
            ws.Count = (byte)posts.Length;
            return ws;
        }

        /// <summary>
        /// ⭐ Each empty post gets a man, and he is sent to WALK there first — <c>HoldTheLine</c> takes his post from where he is standing,
        /// so it must not be assigned before he arrives.
        /// 🔴 Red-proof (compiles): assign HoldTheLine in the same pass as the move and the first step publishes it from the commander's own
        /// position — every policeman would hold a post at the scene.
        /// </summary>
        [Fact]
        public unsafe void CE13319_AnEmptyPost_SendsAManToWalkThere_NotToHoldWhereHeStands()
        {
            using var c = new Cordon(2);
            var p = Params();
            var ws = Planned(Vector3.Zero, new Vector3(100f, 0f, 0f), new Vector3(-100f, 0f, 0f));

            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);

            var intents = c.Intents();
            Assert.Equal(2, intents.Count);
            Assert.All(intents, i => Assert.Equal(BehaviorNames.MoveToLocation, i.Behaviour));
            Assert.Equal(0, ws.Secure);
            Assert.Equal(1, ws.Stage[0]);
            Assert.Equal(1, ws.Stage[1]);
        }

        /// <summary>
        /// ⭐⭐ THE REALISM ROW §22.1b rests on: a man who has reached his post is told to HOLD it — the one behaviour that drives the warning
        /// ladder — and the scene is secure only once EVERY post is held.
        /// 🔴 Red-proof (compiles): set <c>ws.Secure</c> from <c>held > 0</c> and one man on one of two posts reports the scene secure.
        /// </summary>
        [Fact]
        public unsafe void CE13319_AManOnHisPost_HoldsIt_AndTheSceneIsSecureOnlyWhenEveryPostIs()
        {
            using var c = new Cordon(2);
            var p = Params();
            var ws = Planned(Vector3.Zero, new Vector3(100f, 0f, 0f), new Vector3(-100f, 0f, 0f));

            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);   // both sent walking
            c.Intents();

            c.MoveTo(new Entity((ulong)ws.ManOf[0]), new Vector3(100f, 0f, 0f));   // the first arrives
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);

            var intents = c.Intents();
            Assert.Contains(intents, i => i.Behaviour == BehaviorNames.HoldTheLine);
            Assert.Equal(2, ws.Stage[0]);
            Assert.Equal(0, ws.Secure);   // ⛔ one crossing still unmanned: NOT secure

            c.MoveTo(new Entity((ulong)ws.ManOf[1]), new Vector3(-100f, 0f, 0f));   // the second arrives
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            c.Intents();

            Assert.Equal(2, ws.Stage[1]);
            Assert.Equal(1, ws.Secure);
        }

        /// <summary>
        /// ⭐ A man who goes down FREES his post, and the next free man is sent to it — a cordon heals rather than keeping a hole.
        /// 🔴 Red-proof (compiles): drop the liveness check in <c>Man</c> and the post stays held by a dead man for ever.
        /// </summary>
        [Fact]
        public unsafe void CE13319_AManWhoIsDown_FreesHisPost_AndTheNextManTakesIt()
        {
            using var c = new Cordon(2);
            var p = Params();
            var ws = Planned(Vector3.Zero, new Vector3(100f, 0f, 0f));

            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            c.Intents();
            var first = new Entity((ulong)ws.ManOf[0]);
            c.MoveTo(first, new Vector3(100f, 0f, 0f));
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            c.Intents();
            Assert.Equal(1, ws.Secure);

            ref var h = ref c.Repo.GetComponentRW<Health>(first);
            h.Current = 0f;                                     // he is down
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);

            var intents = c.Intents();
            Assert.Equal(0, ws.Secure);                          // the cordon is open again
            Assert.NotEqual((long)first.PackedValue, ws.ManOf[0]);
            Assert.Contains(intents, i => i.Behaviour == BehaviorNames.MoveToLocation);   // the other man is sent
        }

        /// <summary>
        /// ⭐⭐ §22.1d — the cordon's result reaches its COMMANDER'S COMPONENT, which is what a <c>checks.json</c> row reads and what
        /// behaviors' incident (an <c>IncidentBook</c> slot, CE-13315) will read: the post count, how many are held, and the secure flag.
        /// 🔴 Red-proof (compiles): drop the <c>Publish</c> call from <c>Man</c> and the component stays at zero while the state says secure.
        /// </summary>
        [Fact]
        public unsafe void CE13319_TheCordonsResult_ReachesTheCommandersComponent()
        {
            using var c = new Cordon(1);
            var p = Params();
            var ws = Planned(new Vector3(10f, 20f, 0f), new Vector3(110f, 20f, 0f));

            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            c.Intents();
            var mid = c.Repo.GetComponentRO<CordonState>(c.Commander);
            Assert.Equal(1, mid.Posts);
            Assert.Equal(0, mid.Held);
            Assert.Equal(0, mid.Secure);

            c.MoveTo(new Entity((ulong)ws.ManOf[0]), new Vector3(110f, 20f, 0f));
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            c.Intents();

            var done = c.Repo.GetComponentRO<CordonState>(c.Commander);
            Assert.Equal(1, done.Posts);
            Assert.Equal(1, done.Held);
            Assert.Equal(1, done.Secure);
            Assert.Equal((10f, 20f), (done.Scene.X, done.Scene.Y));
        }

        /// <summary>
        /// ⭐ <c>CE-3928</c> ② (coordinator-approved lean, superseding CE-13319's "never secure") — MORE POSTS THAN MEN: a small crew mans the posts NEAREST THE
        /// SCENE (the first patrol's inner perimeter), leaves the rest for later units, and is secure once every post it can man is held. 📐 ir-dispatch: a patrol
        /// car's crew against a 16-post plan was never secure, so the staged ambulance was never called in. 🔴 Red-proof: the old rule (secure only when EVERY post
        /// is held) ⇒ never secure.
        /// </summary>
        [Fact]
        public unsafe void CE3928_WithFewerMenThanPosts_TheCrewMansTheNearestPosts_AndIsSecureWhenTheyHold()
        {
            using var c = new Cordon(2);
            var p = Params();
            var posts = new[] { new Vector3(100f, 0f, 0f), new Vector3(0f, 60f, 0f), new Vector3(-80f, 0f, 0f), new Vector3(0f, -120f, 0f) };
            var ws = Planned(Vector3.Zero, posts);

            for (int step = 0; step < 3; step++)
            {
                SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
                for (int k = 0; k < ws.Count; k++)
                    if (ws.ManOf[k] != 0) c.MoveTo(new Entity((ulong)ws.ManOf[k]), new Vector3(ws.PostX[k], ws.PostY[k], 0f));
                c.Intents();
            }

            Assert.Equal(0, ws.Stage[0]);   // 100 m — waits for more men
            Assert.Equal(2, ws.Stage[1]);   // 60 m — held
            Assert.Equal(2, ws.Stage[2]);   // 80 m — held
            Assert.Equal(0, ws.Stage[3]);   // 120 m — waits
            Assert.Equal(1, ws.Secure);
        }

        /// <summary>
        /// ⭐ <c>CE-3928</c> ② — a STATION'S CAR is the roster entry and its crew ride in it (StationLaunch): its riders are the men, the car holds no post, and a rider
        /// still aboard is told to <c>Disembark</c> before he is sent to his post. 📐 ir-dispatch: the cordon found no men (the car was its only roster entry).
        /// </summary>
        [Fact]
        public unsafe void CE3928_ACarsRidersAreTheMen_TheyGetOutFirst()
        {
            using var c = new Cordon(0);
            c.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            c.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            var car = c.Repo.CreateEntity();
            c.Repo.AddComponent(car, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            c.Repo.AddComponent(car, new Health { Current = 100f, Max = 100f });
            c.Repo.RegisterComponent<CarKinem.Core.VehicleParams>();
            c.Repo.AddComponent(car, CarKinem.Core.VehiclePresets.GetPreset(CarKinem.Core.VehicleClass.PersonalCar));   // a car's body
            var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            var riders = new Entity[2];
            for (int i = 0; i < 2; i++)
            {
                riders[i] = c.Repo.CreateEntity();
                c.Repo.AddComponent(riders[i], new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                c.Repo.AddComponent(riders[i], new Health { Current = 100f, Max = 100f });
                c.Repo.AddComponent(riders[i], new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag());
                buf.Passengers[i] = riders[i];
            }
            buf.Count = 2;
            c.Repo.AddComponent(car, buf);
            var roster = new UnitRoster(); UnitRoster.Add(ref roster, car);
            c.Repo.SetComponent(c.Commander, roster);
            var p = Params();
            var ws = Planned(Vector3.Zero, new Vector3(50f, 0f, 0f), new Vector3(-50f, 0f, 0f), new Vector3(0f, 70f, 0f));

            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            var first = c.Intents();
            Assert.Equal(2, first.Count(x => x.Behaviour == Hrot.Map.Definitions.Behavior.BehaviorNames.Disembark));   // both riders told to get out
            Assert.DoesNotContain(first, x => x.Man == car);                                                           // the car holds no post
            foreach (var r in riders) c.Repo.RemoveComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(r);         // they are out
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            var second = c.Intents();
            Assert.Equal(2, second.Count(x => x.Behaviour == Hrot.Map.Definitions.Behavior.BehaviorNames.MoveToLocation));   // now sent to their posts
        }
    
        /// <summary>
        /// ⭐ <c>CE-13387</c> — an ADOPTED patrol car has no roster: it commands its own riders, who get out and go to their posts. 🔴 Red-proof: <c>TryResponderRoster</c>
        /// without the bare-car case ⇒ nobody gets out.
        /// </summary>
        [Fact]
        public unsafe void CE13387_AnAdoptedPatrolCar_PostsItsOwnRiders()
        {
            using var c = new Cordon(0);
            c.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            c.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            c.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            c.Repo.RegisterComponent<CarKinem.Core.VehicleParams>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var police = new Fdp.Interfaces.TkbTemplate("police car", 9301);
            police.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.EmergencyServiceDto { Service = Fdp.Toolkit.Tkb.Domain.EmergencyService.Police });
            db.Register(police);
            c.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var car = c.Commander;
            c.Repo.RemoveComponent<UnitRoster>(car);
            c.Repo.AddComponent(car, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)9301 });
            c.Repo.AddComponent(car, CarKinem.Core.VehiclePresets.GetPreset(CarKinem.Core.VehicleClass.PersonalCar));
            var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            for (int i = 0; i < 2; i++)
            {
                var rider = c.Repo.CreateEntity();
                c.Repo.AddComponent(rider, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                c.Repo.AddComponent(rider, new Health { Current = 100f, Max = 100f });
                c.Repo.AddComponent(rider, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag());
                buf.Passengers[i] = rider;
            }
            buf.Count = 2;
            c.Repo.AddComponent(car, buf);
            var p = Params();
            var ws = Planned(Vector3.Zero, new Vector3(50f, 0f, 0f), new Vector3(-50f, 0f, 0f));

            SecureSceneBehavior.Man(ref p, ref ws, car, c.Repo);

            Assert.Equal(2, c.Intents().Count(x => x.Behaviour == Hrot.Map.Definitions.Behavior.BehaviorNames.Disembark));
        }

        // ── ⭐⭐ CE-13360 (R-4466) — the INCIDENT police's first aid: a P1 inside the cordon is treated and carried to the CCS ──────────────

        private static Entity Hurt(Cordon c, Vector3 at, float health)
        {
            if (!c.Repo.IsComponentTypeRegistered<InjuryThresholds>()) c.Repo.RegisterComponent<InjuryThresholds>();
            var e = c.Repo.CreateEntity();
            c.Repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            c.Repo.AddComponent(e, new Health { Current = health, Max = 100f });
            c.Repo.AddComponent(e, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
            return e;
        }

        private static Fdp.Toolkit.Spatial.Eqs.EqsResult Answer(Cordon c, Entity e)
        {
            var at = c.Repo.GetComponentRO<SimTransform>(e).Position;
            return new Fdp.Toolkit.Spatial.Eqs.EqsResult { EntityId = (long)e.PackedValue, PositionX = at.X, PositionY = at.Y, PositionZ = at.Z, Score = 1f };
        }

        private static unsafe (Cordon C, SecureSceneBehavior.SecureSceneParams P, SecureSceneBehavior.SecureSceneState Ws) OnPosts()
        {
            var c = new Cordon(2);
            c.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();   // the casualty ask's child sensor
            c.Repo.RegisterComponent<BehaviorOwnedPart>();
            c.Repo.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsSensor>();
            c.Repo.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>();
            var p = Params();
            p.FirstAid = 1;
            p.Ccs = new Vector3(0f, -30f, 0f);
            var ws = Planned(Vector3.Zero, new Vector3(100f, 0f, 0f), new Vector3(-100f, 0f, 0f));
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            c.Intents();
            c.MoveTo(new Entity((ulong)ws.ManOf[0]), new Vector3(100f, 0f, 0f));
            c.MoveTo(new Entity((ulong)ws.ManOf[1]), new Vector3(-100f, 0f, 0f));
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);   // both hold
            c.Intents();
            return (c, p, ws);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13360</c> — a P1 (incapacitated) inside the cordon: the cordon man NEAREST him leaves his post and is ordered to TREAT him first (the one
        /// treatment step) and carry him on the shoulder to the CCS; ⛔ a WOUNDED man (P2/P3, he walks) is not the police's — the triage answer may offer him
        /// first and he is passed over. 🔴 Red-proofs (compiling): the P1 filter dropped ⇒ the wounded man is taken · the treat time left out of the order ⇒ he
        /// is carried still bleeding (📐 ir-incident-medics: he died at the CCS).
        /// </summary>
        [Fact]
        public unsafe void CE13360_AP1InTheCordon_TheNearestManLeavesHisPost_ToTreatAndCarryHimToTheCcs()
        {
            var (c, p, ws) = OnPosts();
            using var _ = c;
            var east = new Entity((ulong)ws.ManOf[0]);
            var down = Hurt(c, new Vector3(80f, 0f, 0f), 20f);    // incapacitated, nearer the east post
            var walking = Hurt(c, new Vector3(-90f, 0f, 0f), 50f); // wounded: he walks
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> answers = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[] { Answer(c, walking), Answer(c, down) };

            var aider = SecureSceneBehavior.Dispatch(ref p, ref ws, c.Repo, answers, 2, 10.0);

            Assert.Equal(east, aider);
            Assert.Equal(0L, ws.ManOf[0]);                    // his post waits for him
            Assert.Equal((long)down.PackedValue, ws.AidingPacked);
            var order = Assert.Single(c.Intents(), i => i.Behaviour == BehaviorNames.CarryCasualty);
            Assert.Equal(east, order.Man);
            var json = System.Text.Json.JsonSerializer.Deserialize<CarryCasualtyParamsJsonDto>(SecureSceneBehavior.AidJson(c.Repo, down, p.Ccs),
                Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.True(json.TreatSeconds > 0f, "he is treated before he is carried");
            Assert.True(json.Carry);
            Assert.Equal((p.Ccs.X, p.Ccs.Y), (json.X, json.Y));

            var ws2 = ws; ws2.AiderPacked = 0;
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> onlyWalking = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[] { Answer(c, walking) };
            Assert.True(SecureSceneBehavior.Dispatch(ref p, ref ws2, c.Repo, onlyWalking, 1, 10.0).IsNull, "a walking wounded is not the police's");
        }

        /// <summary>⭐⭐ <c>CE-19059</c> — a patrol car's two officers, both out of it (no longer its riders): one fetches a casualty, the other holds his post ⇒ the scene is SECURE. In a roster of men likewise.
        /// 🔴 Red-proof: one man taken off the count for the aider, who is not in it ⇒ row 1.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public unsafe void CE19059_OneAids_TheOtherHolds_TheSceneIsSecure(bool outOfTheCar)
        {
            var (c, p, ws) = OnPosts();
            using var _ = c;
            if (outOfTheCar) c.Repo.SetComponent(c.Commander, new UnitRoster());
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> answers = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[] { Answer(c, Hurt(c, new Vector3(80f, 0f, 0f), 20f)) };
            Assert.False(SecureSceneBehavior.Dispatch(ref p, ref ws, c.Repo, answers, 1, 0.0).IsNull);
            ws.Secure = 0;
            SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo);
            Assert.Equal(1, ws.Secure);
        }

        /// <summary>⭐ <c>CE-18125</c> — a P1 beside a burning car is fetched; one lying in the fire is left to the firefighters.
        /// A big fire counts from its EDGE. 🔴 Red-proofs: 15 m of its edge ⇒ row 1 · the fire test dropped ⇒ rows 2 and 3.</summary>
        [Theory]
        [InlineData(8f, true)]
        [InlineData(4f, false)]
        [InlineData(1f, false)]
        public unsafe void CE18125_AP1BesideAFire_IsFetched_OneInItIsNot(float metresFromTheFire, bool fetched)
        {
            var (c, p, ws) = OnPosts();
            using var _ = c;
            if (!c.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Signatures.FireState>()) c.Repo.RegisterComponent<Fdp.Toolkit.Perception.Signatures.FireState>();
            var down = Hurt(c, new Vector3(80f, 0f, 0f), 20f);
            var car = c.Repo.CreateEntity();
            c.Repo.AddComponent(car, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var fire = new Fdp.Toolkit.Perception.Signatures.FireState();
            fire.TryAdd(new Fdp.Toolkit.Perception.Signatures.FireSpot(80f, metresFromTheFire, 0f, 3f, (SimInstant)1.0, 300f, 1f), 1.0);
            c.Repo.AddComponent(car, fire);
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> answers = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[] { Answer(c, down) };
            Assert.Equal(fetched, !SecureSceneBehavior.Dispatch(ref p, ref ws, c.Repo, answers, 1, 10.0).IsNull);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13360</c> — THE GATE (the handoff's SCOPE): only the HQ's own incident order carries <c>firstAid</c>; an authored cordon, a riot line or a
        /// patrol never starts treating — it does not even ask for casualties. 🔴 Red-proof (compiling): the gate dropped ⇒ it asks.
        /// </summary>
        [Fact]
        public unsafe void CE13360_TheGate_ACordonWithoutTheIncidentsFirstAid_NeverAsksForCasualties()
        {
            using var c = new Cordon(2);
            c.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            c.Repo.RegisterComponent<BehaviorOwnedPart>();
            c.Repo.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsSensor>();
            c.Repo.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>();
            var p = Params();   // ⛔ firstAid NOT set: an authored cordon, a riot line, a patrol
            var ws = Planned(Vector3.Zero, new Vector3(100f, 0f, 0f), new Vector3(-100f, 0f, 0f));
            Hurt(c, new Vector3(80f, 0f, 0f), 20f);
            for (int i = 0; i < 3; i++) { SecureSceneBehavior.Man(ref p, ref ws, c.Commander, c.Repo); c.Intents(); }
            Assert.False(ws.AidSensor.IsValid, "no casualty ask without the incident's order");
            Assert.Equal(0L, ws.AiderPacked);
        }

        private static void Stabilise(Cordon c, Entity man)
        {
            if (!c.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.EffectState>()) c.Repo.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
            if (!c.Repo.HasComponent<Fdp.Toolkit.Combat.EffectState>(man)) c.Repo.AddComponent(man, new Fdp.Toolkit.Combat.EffectState());
            var e = c.Repo.GetComponent<Fdp.Toolkit.Combat.EffectState>(man); e.Stabilised = 1; c.Repo.SetComponent(man, e);
        }

        /// <summary>⭐⭐ <c>CE-19058</c> — the CCS planned 5 m from a man who still bleeds: the police treat him; one there whose bleeding was stopped is left to the medics. 🔴 Red-proof: the place alone ⇒ row 1 (📐 ir-incident-medics: he bled out beside it).</summary>
        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public unsafe void CE19058_AP1BesideTheCcs_IsTreated_UntilHisBleedingIsStopped(bool stabilised, bool fetched)
        {
            var (c, p, ws) = OnPosts();
            using var _ = c;
            var down = Hurt(c, p.Ccs + new Vector3(5f, 0f, 0f), 20f);
            if (stabilised) Stabilise(c, down);
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> answers = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[] { Answer(c, down) };
            Assert.Equal(fetched, !SecureSceneBehavior.Dispatch(ref p, ref ws, c.Repo, answers, 1, 10.0).IsNull);
        }

        /// <summary>
        /// ⭐ <c>CE-13360</c> — once the man lies at the CCS (put down), the aider goes BACK TO THE POST HE LEFT. 📐 A man out of the car is no longer its rider, so
        /// the free-man search never offers him again: without this he stood at the CCS for the rest of the run. 🔴 Red-proof (compiling): the return dropped ⇒
        /// no walk back and his post stays empty.
        /// </summary>
        [Fact]
        public unsafe void CE13360_TheManAtTheCcs_TheAiderGoesBackToHisPost()
        {
            var (c, p, ws) = OnPosts();
            using var _ = c;
            c.Repo.SetSingleton(new GlobalTime { TotalTime = 20.0 });
            var east = new Entity((ulong)ws.ManOf[0]);
            var down = Hurt(c, new Vector3(80f, 0f, 0f), 20f);
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> answers = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[] { Answer(c, down) };
            SecureSceneBehavior.Dispatch(ref p, ref ws, c.Repo, answers, 1, 10.0);
            c.Intents();

            c.MoveTo(down, p.Ccs);   // carried there and put down
            Stabilise(c, down);      // he was treated first
            var roster = c.Repo.GetComponentRO<UnitRoster>(c.Commander);
            SecureSceneBehavior.FirstAid(ref p, ref ws, c.Commander, c.Repo, in roster);

            Assert.Equal(0L, ws.AiderPacked);
            Assert.Equal((long)east.PackedValue, ws.ManOf[0]);
            Assert.Contains(c.Intents(), i => i.Man.Equals(east) && i.Behaviour == BehaviorNames.MoveToLocation);
        }
}
}
