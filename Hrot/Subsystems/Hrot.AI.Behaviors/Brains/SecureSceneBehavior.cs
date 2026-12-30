using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Spatial.Eqs;
using FDP.Eqs;
using Hrot.Map.Common.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13319</c> (PD-4; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.1, §22.1b) — <c>SecureScene</c>, the
    /// POLICE CORDON: the commander rings the incident, puts one of his men on every road that crosses the outer ring FACING OUT, fills a
    /// stretch of ring left longer than <see cref="SecureSceneParams.MaxGap"/>, and holds it.
    ///
    /// <para>⭐ <b>Nothing about standing on a post is new.</b> The crossings are an EQS answer (<see cref="FindRoadCrossings"/>) because a
    /// brain never reads terrain (R-3151); the man holds his post with the existing <see cref="HoldTheLineBehavior"/>, which is also the
    /// ONLY thing that drives the warning ladder (<c>EscalationLadder.Watch</c>) — §22.1b measured it, and it is why a cordon is not posted
    /// with a squad play's <c>Watch</c> order.</para>
    ///
    /// <para>⭐ <b>Cross-entity work is COMMANDS, never writes</b> (the parallel rule): each man gets an
    /// <see cref="AssignTacticalIntentEvent"/> (<c>MoveToLocation</c>, then <c>HoldTheLine</c> once he is on his post) and a
    /// <c>SetEngagementAreaEvent</c> for his outward arc, both published on the bus.</para>
    ///
    /// <para>⚠ <b>The scene-secure REPORT is not wired yet</b> (§22.1a-bis, R-106): <c>IncidentPicture</c> is behaviors' <c>CE-13315</c> and
    /// is not built. <see cref="SecureSceneState.Secure"/> is raised here once EVERY post is held; the publish into the HQ's picture is one
    /// line on their side when it lands. ⛔ A second picture is NOT built here.</para>
    /// </summary>
    public static class SecureSceneBehavior
    {
        /// <summary>The child sensor that asks for the road crossings (one per commander).</summary>
        public const int CrossingsSite = 0x13319001;

        /// <summary>At most this many posts — the EQS answer buffer's own capacity.</summary>
        public const int MaxPosts = 16;

        public const float DefaultInnerMetres = 50f;
        /// <summary>IR-18 — the outer ring is this far beyond the inner one.</summary>
        public const float DefaultOuterMarginMetres = 50f;
        /// <summary>The widest stretch of ring left unposted before one is added.</summary>
        public const float DefaultMaxGapMetres = 60f;
        /// <summary>Half the arc a post faces, outward from the scene.</summary>
        public const float DefaultArcHalfWidthDegrees = 60f;
        public const float DefaultSpeed = 2.5f;
        /// <summary>How near his post he must be before he is told to hold it.</summary>
        public const float DefaultPostRadiusMetres = 4f;

        [StructLayout(LayoutKind.Sequential)]
        public struct SecureSceneParams
        {
            public float Inner;
            public float OuterMargin;
            public float MaxGap;
            public float ArcHalfWidth;
            public float Reach;
            public float Hold;
            public float Speed;
            public float PostRadius;
            /// <summary>Where the incident is; valid when <see cref="HasScene"/> is 1, else the commander's own position is taken.</summary>
            public Vector3 Scene;
            public byte HasScene;
        }

        [StructLayout(LayoutKind.Sequential)]
        public unsafe struct SecureSceneState
        {
            public EqsSensorHandle Sensor;
            public uint LastAnswerTick;
            /// <summary>The scene the rings are drawn round, fixed when the behaviour starts.</summary>
            public Vector3 Scene;
            public byte HasScene;
            /// <summary>1 once the crossings are in and the gaps filled — the ask is ONCE.</summary>
            public byte Planned;
            /// <summary>1 while every post is held (PD-6). ⚠ Read by <c>ir-police-cordon</c> until the HQ's picture exists.</summary>
            public byte Secure;
            public byte Count;

            public fixed float PostX[MaxPosts];
            public fixed float PostY[MaxPosts];
            public fixed float PostZ[MaxPosts];
            /// <summary>Per post: 0 nobody, 1 a man is walking to it, 2 he is holding it.</summary>
            public fixed byte Stage[MaxPosts];
            /// <summary>Per post: the man sent to it (packed), 0 = none.</summary>
            public fixed long ManOf[MaxPosts];
            /// <summary>Per post: 1 = it came from the gap fill, not from a road (⭐ a scenario can tell them apart).</summary>
            public fixed byte Filled[MaxPosts];

            /// <summary>⭐ §22.1e — 1 = the ask came back saying this node has NO road graph. Nothing is planned; ⛔ the circle is NOT ringed.</summary>
            public byte NoRoadGraph;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SecureSceneBlackboard
        {
            public SecureSceneParams Params;
            public SecureSceneState State;
        }

        [BehaviorResolver(BehaviorNames.SecureScene)]
        public static void Resolve(in SecureSceneParamsJsonDto authored, ref SecureSceneBlackboard block, EntityRepository world, Entity self)
        {
            var scene = authored.Scene.Local;
            block.Params = new SecureSceneParams
            {
                Inner        = authored.Inner > 0f ? authored.Inner : DefaultInnerMetres,
                OuterMargin  = authored.OuterMargin > 0f ? authored.OuterMargin : DefaultOuterMarginMetres,
                MaxGap       = authored.MaxGap > 0f ? authored.MaxGap : DefaultMaxGapMetres,
                ArcHalfWidth = authored.ArcHalfWidth > 0f ? authored.ArcHalfWidth : DefaultArcHalfWidthDegrees,
                Reach        = authored.Reach,
                Hold         = authored.Hold,
                Speed        = authored.Speed > 0f ? authored.Speed : DefaultSpeed,
                PostRadius   = authored.PostRadius > 0f ? authored.PostRadius : DefaultPostRadiusMetres,
                Scene        = scene,
                HasScene     = scene == Vector3.Zero ? (byte)0 : (byte)1,
            };
            block.State = default;

            // ⭐ §22.1d — the cordon's result is DATA on the commander, so a checks.json row can judge "scene secure" (R-4277) and
            //   behaviors' IncidentPicture (CE-13315) can read it. Registered and ADDED WITH ITS FINAL VALUE here, in the SERIAL
            //   resolver — ⛔ never lazily inside the parallel brain phase.
            if (!world.IsComponentTypeRegistered<CordonState>()) world.RegisterComponent<CordonState>();
            var seed = new CordonState { Posts = 0, Held = 0, Secure = 0, Outer = Outer(in block.Params), Scene = block.Params.Scene };
            if (world.HasComponent<CordonState>(self)) world.SetComponent(self, seed);
            else world.AddComponent(self, seed);
        }

        // ⛔ NO Classes list (CE-6558): this is a COMMANDER behaviour and the commander's own class varies (a police squad, a platoon, a
        //   station's duty element) — SquadDefend, the comparable commander behaviour, declares none either. A class list here would filter
        //   it out of the very units that run it.
        [Behavior(BehaviorNames.SecureScene, Params = typeof(SecureSceneParamsJsonDto),
                  Categories = BehaviorCategory.Commander, Description = "Rings an incident and posts a man on every road into it.")]
        [BTreeDefinition(BehaviorNames.SecureScene, Curated = true, Group = "Library/Command", ParamsType = typeof(SecureSceneBlackboard))]
        public static BTreeBuilder<SecureSceneBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<SecureSceneBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Secure);

        /// <summary>The outer ring's radius.</summary>
        public static float Outer(in SecureSceneParams p) => p.Inner + p.OuterMargin;

        /// <summary>
        /// One tick of the cordon: ask ONCE for the crossings, fill the gaps, then keep every post manned. ⭐ Running for ever — a cordon is
        /// held until the commander is given something else to do, exactly as <see cref="HoldTheLineBehavior"/> holds a post.
        /// </summary>
        public static unsafe NodeStatus Secure(ref SecureSceneParams p, ref SecureSceneState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Running;
            if (ws.HasScene == 0)
            {
                ws.Scene = p.HasScene != 0 ? p.Scene : world.GetComponentRO<SimTransform>(self).Position;
                ws.HasScene = 1;
            }
            float outer = Outer(in p);

            if (ws.Planned == 0)
            {
                // ⭐ §22.1's sequence: ONE ask, never per frame. AskTerrainAll returns false until it answers.
                if (!SquadManeuverRunner.AskTerrainAll(world, self, ref ws.Sensor, ref ws.LastAnswerTick, FindRoadCrossings.BlueprintId,
                                                       CrossingsSite, outer, self, ws.Scene, out var answers))
                    return NodeStatus.Running;
                // ⭐⭐ §22.1e — "this node has NO road graph" is NOT a plan: ASK AGAIN. 📌 Measured by ir-police-cordon: the first ask ran
                //   before the terrain was committed, came back with no graph, and the cordon latched that for ever — it posted nothing all
                //   run while the roads sat right there. A commander with no map yet waits and asks again; he does not invent a cordon.
                if (!Plan(ref p, ref ws, in answers, outer)) return NodeStatus.Running;
                ws.Planned = 1;
            }
            Man(ref p, ref ws, self, world);
            return NodeStatus.Running;
        }

        /// <summary>Leaving the cordon (a new order): the ask is dropped and the plan forgotten. ⛔ The men's own posts are theirs to leave.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.SecureSceneBehavior.Secure")]
        public static void Deactivate_Secure(ref SecureSceneParams p, ref SecureSceneState ws, Entity self, EntityRepository world)
        {
            if (ws.Sensor.IsValid && world.IsAlive(ws.Sensor.ChildId)) EqsChildSensor.Destroy(world, ws.Sensor.ChildId);
            ws = default;
        }

        /// <summary>The crossings become posts, then any stretch of ring longer than <see cref="SecureSceneParams.MaxGap"/> gets one too.</summary>
        /// <returns>False when the node has no road graph yet — ⭐ nothing is planned and the ask is made again.</returns>
        public static unsafe bool Plan(ref SecureSceneParams p, ref SecureSceneState ws, in EqsCognitiveBuffer answers, float outer)
        {
            // ⛔⛔ GetSpanRO() always returns the buffer's CAPACITY (16), never its Count — an answer of 4 crossings comes back as 4 results
            //   and 12 ZEROED ones. 📌 Measured by ir-police-cordon: looping the span's Length planted 12 posts at the origin, the cordon
            //   demanded 16 men for 8, and the constables walked to (0, 0). The rails could not see it: they built the plan directly.
            var found = answers.GetSpanRO();
            int answered = Math.Clamp(answers.Count, 0, found.Length);
            // ⭐ §22.1e — the node has no road graph: that is IGNORANCE, not open ground. ⛔ Do NOT ring the circle; say so and wait.
            if (answered == 1 && (found[0].Flags & RoadCrossingsGenerator.FlagNoRoadGraph) != 0) { ws.Count = 0; ws.NoRoadGraph = 1; return false; }
            ws.NoRoadGraph = 0;
            int n = 0;
            for (int i = 0; i < answered && n < MaxPosts; i++)
            {
                ws.PostX[n] = found[i].PositionX;
                ws.PostY[n] = found[i].PositionY;
                ws.PostZ[n] = found[i].PositionZ;
                ws.Filled[n] = 0;
                n++;
            }
            ws.Count = (byte)n;
            FillGaps(ref ws, outer, p.MaxGap > 0f ? p.MaxGap : DefaultMaxGapMetres);
            return true;
        }

        /// <summary>
        /// ⭐ §22.1c — the GAP FILL is GEOMETRIC: a stretch of the outer ring longer than <paramref name="maxGap"/> between two neighbouring
        /// posts gets evenly spaced posts until no stretch is longer. With no road at all, the whole ring is posted that way.
        /// ⛔ Not <c>CoveragePosts</c>: that answers which posts SEE an area and costs a survey round trip; the cue here is
        /// "no gap wider than N without a post", which is a question about the RING, not about what can be seen.
        /// </summary>
        public static unsafe void FillGaps(ref SecureSceneState ws, float outer, float maxGap)
        {
            if (outer <= 0f || maxGap <= 0f || ws.Count >= MaxPosts) return;
            var scene = ws.Scene;

            if (ws.Count == 0)
            {
                int ring = Math.Min(MaxPosts, (int)MathF.Ceiling(2f * MathF.PI * outer / maxGap));
                for (int k = 0; k < ring; k++) Add(ref ws, scene, outer, 2f * MathF.PI * k / ring, filled: true);
                return;
            }

            // the posts' bearings round the scene, ascending (an insertion sort — at most 16, no allocation)
            Span<float> angle = stackalloc float[MaxPosts];
            int n = ws.Count;
            for (int k = 0; k < n; k++)
            {
                float a = MathF.Atan2(ws.PostY[k] - scene.Y, ws.PostX[k] - scene.X);
                if (a < 0f) a += 2f * MathF.PI;
                angle[k] = a;
            }
            for (int i = 1; i < n; i++)
            {
                float a = angle[i];
                int j = i - 1;
                while (j >= 0 && angle[j] > a) { angle[j + 1] = angle[j]; j--; }
                angle[j + 1] = a;
            }

            for (int i = 0; i < n && ws.Count < MaxPosts; i++)
            {
                float from = angle[i];
                float to = i + 1 < n ? angle[i + 1] : angle[0] + 2f * MathF.PI;   // the last stretch wraps
                float span = to - from;
                int pieces = (int)MathF.Ceiling(span * outer / maxGap);
                for (int k = 1; k < pieces && ws.Count < MaxPosts; k++)
                    Add(ref ws, scene, outer, from + span * k / pieces, filled: true);
            }
        }

        private static unsafe void Add(ref SecureSceneState ws, Vector3 scene, float radius, float bearingRadians, bool filled)
        {
            int k = ws.Count;
            ws.PostX[k] = scene.X + MathF.Cos(bearingRadians) * radius;
            ws.PostY[k] = scene.Y + MathF.Sin(bearingRadians) * radius;
            ws.PostZ[k] = scene.Z;
            ws.Filled[k] = filled ? (byte)1 : (byte)0;
            ws.Count = (byte)(k + 1);
        }

        /// <summary>Sends a man to each empty post, tells one who has arrived to hold it facing out, and frees the post of a man who is down.</summary>
        public static unsafe void Man(ref SecureSceneParams p, ref SecureSceneState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<UnitRoster>(self)) return;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);

            // ⭐⭐ CE-3928 ② — a SMALL crew rings what it can hold: with fewer men than posts it mans the posts NEAREST THE SCENE (the first patrol's
            //   inner perimeter), the rest wait for later units, and the scene is secure when every post it can man is held. ⛔ A full cordon (men
            //   enough) is untouched: every post, in plan order. 📐 ir-dispatch: a patrol car's 2 men against an 8-post plan were never "secure".
            int men = LiveMen(in roster, ref ws, world);
            Span<bool> manned = stackalloc bool[MaxPosts];
            int canMan = Math.Min(ws.Count, men);
            NearestPosts(ref ws, canMan, manned);
            int held = 0;
            for (int k = 0; k < ws.Count; k++)
            {
                var man = ws.ManOf[k] == 0 ? Entity.Null : new Entity((ulong)ws.ManOf[k]);
                if (man.IsNull && !manned[k]) continue;   // ⭐ CE-3928 ② — a post beyond what the crew can man waits for more men
                // ⭐ a man who is down frees his post — the next free man takes it, so a cordon heals
                if (!man.IsNull && !CombatLife.IsAlive(world, man)) { ws.ManOf[k] = 0; ws.Stage[k] = 0; man = Entity.Null; }

                if (man.IsNull)
                {
                    man = FreeMan(in roster, ref ws, world);
                    if (man.IsNull) continue;
                    ws.ManOf[k] = (long)man.PackedValue;
                    // ⭐ CE-3928 ② — a crew still IN its car gets out first (the commander→member Disembark, SquadManeuverRunner.Dismount's seam);
                    //   📐 ir-dispatch: the patrol's two men rode inside the car and a walk order never moved them
                    if (Aboard(world, man)) { ws.Stage[k] = GettingOut; Send(world, man, BehaviorNames.Disembark, "{}"); continue; }
                    ws.Stage[k] = 1;
                    Send(world, man, BehaviorNames.MoveToLocation,
                         MoveToLocationParamsJsonDto.Json(ws.PostX[k], ws.PostY[k], p.Speed, 1.0f));
                    continue;
                }
                if (ws.Stage[k] == GettingOut)
                {
                    if (Aboard(world, man)) continue;   // still getting out
                    ws.Stage[k] = 1;
                    Send(world, man, BehaviorNames.MoveToLocation,
                         MoveToLocationParamsJsonDto.Json(ws.PostX[k], ws.PostY[k], p.Speed, 1.0f));
                    continue;
                }
                if (ws.Stage[k] == 2) { held++; continue; }
                if (!world.HasComponent<SimTransform>(man)) continue;

                var post = new Vector3(ws.PostX[k], ws.PostY[k], ws.PostZ[k]);
                var at = world.GetComponentRO<SimTransform>(man).Position;
                float radius = p.PostRadius > 0f ? p.PostRadius : DefaultPostRadiusMetres;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(post.X, post.Y)) > radius) continue;

                // ⭐ §22.1b — he is on his post: hold it, and FACE OUT (the sector seam a commander already uses, CE-2302)
                Send(world, man, BehaviorNames.HoldTheLine, HoldTheLineParamsJsonDto.Json(p.Reach, p.Hold, warn: true));   // ⭐ CE-13320 — a cordon post WARNS onlookers off
                float halfWidth = p.ArcHalfWidth > 0f ? p.ArcHalfWidth : DefaultArcHalfWidthDegrees;
                SquadManeuverRunner.Sector(world, man, MemberArc.Around(LookAt.BearingTo(ws.Scene, post), halfWidth), post);
                ws.Stage[k] = 2;
                held++;
            }
            // ⭐ PD-6 — secure only once EVERY post is held; one unmanned crossing and the cordon is not secure
            byte was = ws.Secure;
            ws.Secure = (byte)(ws.Count > 0 && canMan > 0 && held >= canMan ? 1 : 0);   // ⭐ CE-3928 ② — every post it can man (all of them, with men enough)
            // ⭐⭐ CE-13319 (PD-6) — SCENE SECURE IS REPORTED UP, on the ordinary report path, the moment it RISES (⛔ never every tick).
            //   📄 behaviors' NOTE_Behaviors_To_Aero_Secure_As_A_Progress_Report: the dispatch HQ (CE-13315) reads this group's row as
            //   Progress == ObjectiveSecure and moves the incident to Working. ⛔ No IncidentPicture is written here — one producer (§22.1a-bis).
            if (was == 0 && ws.Secure == 1)
                CommandNodes.ReportProgress(world, self, Fdp.Toolkit.Squad.Command.ProgressKind.ObjectiveSecure, ws.Scene);
            Publish(ref ws, (byte)held, self, world);
        }

        /// <summary>⭐ §22.1d — the cordon's result onto the commander's OWN <see cref="CordonState"/> (a self-write: the parallel rule holds
        /// by construction). ⛔ Nothing else writes "scene secure".</summary>
        private static void Publish(ref SecureSceneState ws, byte held, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<CordonState>() || !world.HasComponent<CordonState>(self)) return;
            ref var state = ref world.GetComponentRW<CordonState>(self);
            state.Posts = ws.Count;
            state.Held = held;
            state.Secure = ws.Secure;
            state.NoRoadGraph = ws.NoRoadGraph;
            state.Scene = new WorldPoint(ws.Scene.X, ws.Scene.Y, ws.Scene.Z);
        }

        /// <summary>⭐ CE-3928 ② — a post's stage while its man gets out of the car (0 none · 1 walking · 2 held · 3 getting out).</summary>
        public const byte GettingOut = 3;

        private static bool Aboard(EntityRepository world, Entity man)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man);

        /// <summary>⭐ CE-3928 ② — the commander's live MEN: the people in its roster and the RIDERS of the vehicles in it (a station's car is the
        /// roster entry and its crew ride in its seats — StationLaunch), counting a man already on a post once (a crewman who got out is no longer a rider).</summary>
        private static unsafe int LiveMen(in UnitRoster roster, ref SecureSceneState ws, EntityRepository world)
        {
            int n = 0;
            for (int k = 0; k < ws.Count; k++)
                if (ws.ManOf[k] != 0 && CombatLife.IsAlive(world, new Entity((ulong)ws.ManOf[k]))) n++;
            int i = 0, seat = 0;
            while (NextCandidate(in roster, world, ref i, ref seat, out var man))
                if (!Assigned(ref ws, man)) n++;
            return n;
        }

        /// <summary>⭐ CE-3928 ② — walks the candidates: each live roster entry that is not a vehicle, and each live rider of a roster vehicle (one that carries riders)
        /// (its <see cref="Fdp.Toolkit.Behavior.Components.PassengerBuffer"/> — a declared stable read of the brain phase). No allocation.</summary>
        private static bool NextCandidate(in UnitRoster roster, EntityRepository world, ref int i, ref int seat, out Entity man)
        {
            bool buffers = world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            for (; i < roster.Count; i++, seat = 0)
            {
                var sub = roster.SubordinateEntities[i];
                if (sub.PackedValue == 0 || !world.IsAlive(sub)) continue;
                // a VEHICLE holds no post: its riders are the men; ⭐ every other roster entry is a man, as before. ⚠ A VEHICLE is its body class (not a
                //   pedestrian) — never "it has a PassengerBuffer": a man carrying a casualty has one too (📐 ir-police-cordon's constables were counted as cars)
                if (!buffers || !IsVehicle(world, sub) || !world.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(sub))
                {
                    if (seat == 0 && CombatLife.IsAlive(world, sub)) { seat = 1; man = sub; return true; }
                    continue;
                }
                ref readonly var buf = ref world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(sub);
                while (seat < buf.Count)
                {
                    var rider = buf.Passengers[seat++];
                    if (!rider.IsNull && CombatLife.IsAlive(world, rider)) { man = rider; return true; }
                }
            }
            man = Entity.Null;
            return false;
        }

        /// <summary>⭐ CE-3928 ② — a vehicle: its body class is not a person's.</summary>
        private static bool IsVehicle(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>() && world.HasComponent<CarKinem.Core.VehicleParams>(e)
               && world.GetComponentRO<CarKinem.Core.VehicleParams>(e).Class is not (CarKinem.Core.VehicleClass.Pedestrian or CarKinem.Core.VehicleClass.Quadruped);

        private static unsafe bool Assigned(ref SecureSceneState ws, Entity man)
        {
            for (int k = 0; k < ws.Count; k++) if (ws.ManOf[k] == (long)man.PackedValue) return true;
            return false;
        }

        /// <summary>⭐ CE-3928 ② — marks the <paramref name="count"/> posts nearest the scene (all of them when count covers the plan). A selection over at
        /// most <see cref="MaxPosts"/> — no allocation.</summary>
        private static unsafe void NearestPosts(ref SecureSceneState ws, int count, Span<bool> manned)
        {
            for (int k = 0; k < ws.Count; k++) manned[k] = count >= ws.Count;
            if (count >= ws.Count) return;
            for (int pick = 0; pick < count; pick++)
            {
                int best = -1; float bestD = float.MaxValue;
                for (int k = 0; k < ws.Count; k++)
                {
                    if (manned[k]) continue;
                    float d = (ws.PostX[k] - ws.Scene.X) * (ws.PostX[k] - ws.Scene.X) + (ws.PostY[k] - ws.Scene.Y) * (ws.PostY[k] - ws.Scene.Y);
                    if (d < bestD) { bestD = d; best = k; }
                }
                if (best >= 0) manned[best] = true;
            }
        }

        /// <summary>A live MAN (a person in the roster, or a rider of a roster vehicle — CE-3928 ②) not already holding or walking to a post.</summary>
        private static Entity FreeMan(in UnitRoster roster, ref SecureSceneState ws, EntityRepository world)
        {
            int i = 0, seat = 0;
            while (NextCandidate(in roster, world, ref i, ref seat, out var man))
                if (!Assigned(ref ws, man)) return man;
            return Entity.Null;
        }

        /// <summary>⭐ §22.1b — the commander→member seam: a named behaviour with its authored JSON, published as a COMMAND (never a write).</summary>
        private static void Send(EntityRepository world, Entity man, string behaviour, string json)
            => world.Bus.PublishManaged(new AssignTacticalIntentEvent
            {
                Entity     = man,
                IntentId   = behaviour,
                JsonParams = json,
                Origin     = BehaviorOrigin.Superior,   // ⭐ CE-3034 — a commander (R-193)
            });
    }
}
