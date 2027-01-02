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
    /// <para>⚠ <b>The scene-secure REPORT is not wired yet</b> (§22.1a-bis, R-106): the incident (an <c>IncidentBook</c> slot) is behaviors' <c>CE-13315</c> and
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
            /// <summary>⭐ <c>CE-13360</c> — 1 ⇒ the incident's first-aid step is on (only the HQ's order sets it); <see cref="Ccs"/> is where the aider carries.</summary>
            public byte FirstAid;
            public Vector3 Ccs;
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
            /// <summary>⭐ <c>CE-13360</c> — the man kept off the posts as first aider (0 = none), the casualty he was sent to, since when; the casualty ask.</summary>
            public long AiderPacked, AidingPacked;
            /// <summary>The post he left, + 1 (0 = he held none): he goes back to it.</summary>
            public byte AidPost;
            public SimInstant AidSince;
            public EqsSensorHandle AidSensor;
            public uint AidTick;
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
                FirstAid     = authored.FirstAid ? (byte)1 : (byte)0,   // ⭐ CE-13360
                Ccs          = authored.Ccs.Local,
            };
            block.State = default;

            // ⭐ §22.1d — the cordon's result is DATA on the commander, so a checks.json row can judge "scene secure" (R-4277) and
            //   behaviors' incident (an IncidentBook slot, CE-13315) can read it. Registered and ADDED WITH ITS FINAL VALUE here, in the SERIAL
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
            if (ws.AidSensor.IsValid && world.IsAlive(ws.AidSensor.ChildId)) EqsChildSensor.Destroy(world, ws.AidSensor.ChildId);   // ⭐ CE-13360
            // ⭐ CE-13432 S3 — a cordon that is lifted closes no road any more (CordonClosureSource reads this)
            if (world.IsComponentTypeRegistered<CordonState>() && world.HasComponent<CordonState>(self)) world.SetComponent(self, default(CordonState));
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
            if (!SupportCommandBehavior.TryResponderRoster(world, self, out var roster)) return;   // ⭐ CE-13387 — an adopted patrol car commands its own riders

            // ⭐⭐ CE-3928 ② — a SMALL crew rings what it can hold: with fewer men than posts it mans the posts NEAREST THE SCENE (the first patrol's
            //   inner perimeter), the rest wait for later units, and the scene is secure when every post it can man is held. ⛔ A full cordon (men
            //   enough) is untouched: every post, in plan order. 📐 ir-dispatch: a patrol car's 2 men against an 8-post plan were never "secure".
            // ⭐⭐ CE-13360 — the incident's first aider is off the posts while he treats and carries
            var aider = FirstAid(ref p, ref ws, self, world, in roster);
            int men = LiveMen(in roster, ref ws, world, aider);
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
                    man = FreeMan(in roster, ref ws, world, aider);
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
            //   Progress == ObjectiveSecure and moves the incident to Working. ⛔ No IncidentBook is written here — one producer (§22.1a-bis).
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
        private static unsafe int LiveMen(in UnitRoster roster, ref SecureSceneState ws, EntityRepository world, Entity aider)
        {
            int n = 0;
            for (int k = 0; k < ws.Count; k++)
                if (ws.ManOf[k] != 0 && CombatLife.IsAlive(world, new Entity((ulong)ws.ManOf[k]))) n++;
            int i = 0, seat = 0;
            while (NextCandidate(in roster, world, ref i, ref seat, out var man))
                if (man != aider && !Assigned(ref ws, man)) n++;   // ⛔ never "less one for the aider": out of the car and off his post he is in neither list (📐 lc-showcase-square, CE-19059: two officers, one aiding ⇒ nobody to hold a post, the scene never secure)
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
                if (VehicleRiders.Next(world, sub, ref seat, out man)) return true;   // ⭐ CE-13355 — every SEAT (the driver sits in seat 4), not the first Count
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
        private static Entity FreeMan(in UnitRoster roster, ref SecureSceneState ws, EntityRepository world, Entity aider = default)
        {
            int i = 0, seat = 0;
            while (NextCandidate(in roster, world, ref i, ref seat, out var man))
                if (!Assigned(ref ws, man) && !man.Equals(aider)) return man;   // ⭐ CE-13360 — the first aider holds no post
            return Entity.Null;
        }

        /// <summary>⭐ <c>CE-13360</c> — the casualty ask's site, how near the CCS a man counts as delivered (m), and how long one first aid may take (s).</summary>
        public const int AidSite = 0x13360001;
        public const float AtCcsMetres = 6f, AidTimeoutSeconds = 240f;

        /// <summary>
        /// ⭐⭐ <c>CE-13360</c> (R-4466; 📄 DESIGN_Urban_Incident_Response §21.6e) — THE INCIDENT POLICE'S FIRST AID, a step of the HQ's own cordon order
        /// (<see cref="SecureSceneParams.FirstAid"/>; ⛔ never an authored cordon, a riot line or a patrol): while an INCAPACITATED casualty (a P1) lies inside the cordon,
        /// not at the CCS and not in a fire's danger (C3 stays the fire service's), the man NEAREST him is kept off the posts and ordered <c>CarryCasualty</c> to the CCS
        /// — its own first step treats him (Stabilised: the bleeding stops), then it carries him (⛔ no new carry, no new treatment). One aider at a time; he goes
        /// back to the posts when the man lies at the CCS, either of them is down, or <see cref="AidTimeoutSeconds"/> passes. Returns the aider, or Null.
        /// ⭐ Parallel rules: orders only (the command seam) and its own blackboard; the casualties come from the EQS ask, their injury is a declared read.
        /// </summary>
        public static unsafe Entity FirstAid(ref SecureSceneParams p, ref SecureSceneState ws, Entity self, EntityRepository world, in UnitRoster roster)
        {
            if (p.FirstAid == 0 || ws.Planned == 0) return Entity.Null;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            if (ws.AiderPacked != 0)
            {
                var held = new Entity((ulong)ws.AiderPacked);
                var him = new Entity((ulong)ws.AidingPacked);
                bool over = !world.IsAlive(held) || !CombatLife.IsAlive(world, held) || !world.IsAlive(him)
                            || Fdp.Toolkit.Combat.Injury.StateOf(world, him) == Fdp.Toolkit.Combat.InjuryState.Dead
                            || (Delivered(world, him, p.Ccs) && !Carried(world, him)) || now - ws.AidSince > AidTimeoutSeconds;
                if (!over) return held;
                // ⭐ back to the post he left — 📐 a man out of the car is no longer its rider, so FreeMan never offers him again (ir-incident-medics: the aider
                //   stood at the CCS for the rest of the run)
                int post = ws.AidPost - 1;
                if (post >= 0 && post < ws.Count && ws.ManOf[post] == 0 && world.IsAlive(held) && CombatLife.IsAlive(world, held))
                {
                    ws.ManOf[post] = ws.AiderPacked;
                    ws.Stage[post] = 1;
                    Send(world, held, BehaviorNames.MoveToLocation, MoveToLocationParamsJsonDto.Json(ws.PostX[post], ws.PostY[post], p.Speed, 1.0f));
                }
                ws.AiderPacked = 0; ws.AidingPacked = 0; ws.AidSince = default; ws.AidPost = 0;
            }
            if (!SquadManeuverRunner.AskTerrainAll(world, self, ref ws.AidSensor, ref ws.AidTick, FindCasualtiesToFetch.BlueprintId, AidSite, Outer(in p), self, ws.Scene,
                                                   out var answers)) return Entity.Null;
            var found = answers.GetSpanRO();
            return Dispatch(ref p, ref ws, world, found, Math.Clamp(answers.Count, 0, found.Length), now);
        }

        [System.ThreadStatic] private static System.Collections.Generic.List<Vector3>? t_fires;

        /// <summary>⭐ <c>CE-18125</c> — he lies IN a fire (<see cref="FindCasualtiesToFetch.FireEdgeMetres"/> of its edge): the firefighters'. Beside it the police fetch him (C3: "carried out by firefighters
        /// (or police)", R-4466). ⛔ Was the water's 15 m: 📐 two men 8 m from a burning hall bled out at 147 s, two officers 40 m off from 77 s on, the firefighters at 267 s.</summary>
        private static bool InTheFire(EntityRepository world, double now, Vector3 at)
        {
            var fires = t_fires ??= new System.Collections.Generic.List<Vector3>(8);
            fires.Clear();
            Fdp.Toolkit.Combat.FireZones.Collect(world, now, fires);
            return Fdp.Toolkit.Combat.FireZones.Inside(fires, at.X, at.Y, FindCasualtiesToFetch.FireEdgeMetres);
        }

        /// <summary>⭐ <c>CE-13360</c> — from the casualty ask's answers (triage order: the incapacitated first, nearest first): the first P1 not carried, not at the CCS
        /// and not in a fire's danger gets the cordon man nearest him, ordered to treat and carry him to the CCS. Returns that man, or Null.</summary>
        public static unsafe Entity Dispatch(ref SecureSceneParams p, ref SecureSceneState ws, EntityRepository world, ReadOnlySpan<EqsResult> found, int count, double now)
        {
            var casualty = Entity.Null;
            for (int i = 0; i < count && casualty.IsNull; i++)
            {
                var c = new Entity((ulong)found[i].EntityId);
                if (!world.IsAlive(c) || Fdp.Toolkit.Combat.Injury.StateOf(world, c) != Fdp.Toolkit.Combat.InjuryState.Incapacitated) continue;   // P1 only
                if (Carried(world, c) || Delivered(world, c, p.Ccs)) continue;
                var at = world.GetComponentRO<SimTransform>(c).Position;
                if (InTheFire(world, now, at)) continue;   // ⛔ C3: IN the fire it is the firefighters'
                casualty = c;
            }
            if (casualty.IsNull) return Entity.Null;
            var where = world.GetComponentRO<SimTransform>(casualty).Position;
            var aider = Entity.Null;
            float best = float.MaxValue;
            // ⭐ the men the cordon has OUT (its post table): 📐 a man who got out of the car is no longer its rider, so the roster walk never offers him
            //   (ir-incident-medics: the casualty was found every tick and no aider ever was); ⛔ a man still in the car is not first on the casualty
            for (int k = 0; k < ws.Count; k++)
            {
                if (ws.ManOf[k] == 0) continue;
                var man = new Entity((ulong)ws.ManOf[k]);
                if (!world.IsAlive(man) || !CombatLife.IsAlive(world, man) || Aboard(world, man) || !world.HasComponent<SimTransform>(man)) continue;
                var m = world.GetComponentRO<SimTransform>(man).Position;
                float d = Vector2.DistanceSquared(new Vector2(m.X, m.Y), new Vector2(where.X, where.Y));
                if (d < best) { best = d; aider = man; }
            }
            if (aider.IsNull) return Entity.Null;
            ws.AidPost = 0;
            for (int k = 0; k < ws.Count; k++)
                if (ws.ManOf[k] == (long)aider.PackedValue) { ws.ManOf[k] = 0; ws.Stage[k] = 0; ws.AidPost = (byte)(k + 1); }   // his post waits for him
            Send(world, aider, BehaviorNames.CarryCasualty, AidJson(world, casualty, p.Ccs));
            ws.AiderPacked = (long)aider.PackedValue;
            ws.AidingPacked = (long)casualty.PackedValue;
            ws.AidSince = (SimInstant)now;
            return aider;
        }

        /// <summary>⭐ <c>CE-13360</c> — the first aider's order, serialised from the real DTO: TREAT him first (<c>treatSeconds</c>, the one treatment step — 📐 without
        /// it he was carried to the CCS still bleeding and died there), then carry him on the shoulder to the CCS and put him down.</summary>
        public static string AidJson(EntityRepository world, Entity casualty, Vector3 ccs)
            => System.Text.Json.JsonSerializer.Serialize(new CarryCasualtyParamsJsonDto
            {
                Casualty = Fdp.Toolkit.Replication.EntityRef.Of(world, casualty), X = ccs.X, Y = ccs.Y,
                Carry = true, TreatSeconds = TreatCasualtyNodes.DefaultTreatSeconds,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        /// <summary>⭐⭐ <c>CE-19058</c> — he lies at the CCS AND his bleeding was stopped. ⛔ Was the place alone: 📐 <c>ir-incident-medics</c>, the CCS planned 5.5 m from where the bomb left him: counted as brought in, both officers walked past him to their
        /// posts and he bled out at 113 s.</summary>
        private static bool Delivered(EntityRepository world, Entity man, Vector3 ccs)
            => AtCcs(world, man, ccs) && world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.EffectState>() && world.HasComponent<Fdp.Toolkit.Combat.EffectState>(man)
               && world.GetComponentRO<Fdp.Toolkit.Combat.EffectState>(man).Stabilised != 0;

        private static bool AtCcs(EntityRepository world, Entity man, Vector3 ccs)
        {
            if (!world.HasComponent<SimTransform>(man)) return false;
            var at = world.GetComponentRO<SimTransform>(man).Position;
            return Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(ccs.X, ccs.Y)) <= AtCcsMetres;
        }

        private static bool Carried(EntityRepository world, Entity man)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(man);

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
