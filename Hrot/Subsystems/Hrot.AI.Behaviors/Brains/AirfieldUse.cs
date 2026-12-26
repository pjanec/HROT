using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13141</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §14b; AF-8, AF-9, R-2, R-3) — a plane's USE OF ITS AIRFIELD, the take-off half:
    /// the runway it uses (its <see cref="HomeRunway"/>, else the nearest one the EQS answers from where it stands — <c>FindRunways</c>, never the terrain: R-4405), the END
    /// (the holder's while anyone holds the runway, R-2; else into the wind, <see cref="Airfields.IntoWind(EntityRepository, Vector3, Vector3, out int)"/> — the motion node's own rule; calm ⇒ the nearer threshold),
    /// the runway CLAIM on its own <see cref="CoverClaim"/> (<see cref="ClaimUse.TakeOff"/>, refreshed each tick for <see cref="ClaimSeconds"/>, its
    /// <see cref="CoverClaim.RunwaySince"/> kept while it lasts), and its own <see cref="NavigationIntent"/>: <see cref="NavigationIntent.RunwayEnd"/> named, and
    /// <see cref="NavigationIntent.ReleaseHold"/> = it holds the runway (<see cref="RunwayClaims.Holds"/>) — so the motion node holds it short until then.
    /// <para>The claim lives from the order until the climb-out ends (the motion node's <see cref="NavigationPhase.TakingOff"/>), then it is released and the end
    /// un-named (a later landing must not inherit a take-off's end). The runway found is cached on the claim (<see cref="CoverClaim.RunwayA"/>/<c>B</c>, kept when the
    /// claim lapses) while the plane is within <see cref="CacheMetres"/> of it; <see cref="CoverClaim"/> is not saved, so a reload asks again.</para>
    /// <para>⭐ Each plane writes only ITSELF (its claim, its intent). Serial, in two passes — every plane's claim first, then every plane's release — so who holds the
    /// runway never depends on which plane the loop met first (two claims of one tick: <see cref="RunwayClaims.Beats"/>' total order).</para>
    /// </summary>
    public static class AirfieldUse
    {
        /// <summary>The child sensor's site (one per plane's run).</summary>
        public const int Site = 0x13141001;
        /// <summary>The runways asked for around a plane on the ground (m); the cached one is kept while the plane is this near one of its thresholds.</summary>
        public const float AskRadius = 3000f, CacheMetres = 3000f;
        /// <summary>A claim lives this long past its last refresh (s): a brain that stopped refreshing frees the runway soon.</summary>
        public const double ClaimSeconds = 3.0;
        /// <summary>A landing holds the runway from this far before its threshold (m): the approach gate (<see cref="FixedWingModel.GateM"/>) and 2 km to spare, so its
        /// claim has won before it reaches the gate, where the motion node asks for the release once a circuit.</summary>
        public const float GateClaimMetres = FixedWingModel.GateM + 2000f;
        /// <summary>A landed plane taxiing this far off the centreline has VACATED the strip (m).</summary>
        public const float VacatedMetres = 25f;

        /// <summary>A FIXED-WING body (a plane needs a runway; a helicopter or a drone does not).</summary>
        public static bool IsPlane(EntityRepository world, Entity e) => Locomotions.Of(world, e) == LocomotionClass.FixedWing;

        /// <summary>
        /// The plane wants the runway to TAKE OFF: an order to fly (not a <c>Land</c>, not one it already finished) while it stands on the field, or the roll and the
        /// climb-out of a take-off it already claimed.
        /// </summary>
        public static bool TakingOff(EntityRepository world, Entity plane, bool ownTakeOff)
        {
            if (!world.HasComponent<NavigationIntent>(plane)) return false;
            ref readonly var intent = ref world.GetComponentRO<NavigationIntent>(plane);
            if (intent.IntentId == 0 || intent.Mode is NavigationMode.None or NavigationMode.Land) return false;
            var phase = NavigationPhase.Idle;
            if (world.HasComponent<NavigationStatus>(plane))
            {
                ref readonly var st = ref world.GetComponentRO<NavigationStatus>(plane);
                phase = st.Phase;
                if (st.IntentId == intent.IntentId && st.Result != NavigationResult.InProgress) return false;   // that order is done (or refused)
            }
            if (phase == NavigationPhase.TakingOff) return ownTakeOff;   // ⛔ a go-around's climb is no take-off: only one it claimed on the ground
            return phase is NavigationPhase.Taxiing or NavigationPhase.Landed or NavigationPhase.Completed
                   || AirHolds.OnTheGround(world, plane) && phase != NavigationPhase.Landing;
        }

        /// <summary>The runway the plane uses: its <see cref="HomeRunway"/>, else the one cached on its claim while it is near (false: none known yet).
        /// ⭐⭐ Whatever the source, the pair comes back in WORLD and true for TODAY — ⛔ the ONE funnel, so no caller can forget it:
        /// <list type="bullet">
        /// <item><c>CE-14024</c> — a CLAIM is kept frame-local and POSED here (exact, however long ago it was named)</item>
        /// <item><c>CE-14015</c> — a saved <see cref="HomeRunway"/> may NOT hold a frame ref (a saved link reallocates — <c>Aboard</c>'s rule), so
        /// it keeps world points and is RE-ANCHORED (<see cref="Airfields.ReAnchor"/>); for that holder this is the right mechanism, not a stopgap</item>
        /// </list></summary>
        public static bool RunwayOf(EntityRepository world, Entity plane, Vector3 at, out Vector3 a, out Vector3 b)
        {
            a = b = default;
            // ⭐ CE-13142 (§19, R-5) — a landing already under way keeps ITS runway: a DIVERT names another than home on the plane's own claim (ReturnToBase)
            if (world.IsComponentTypeRegistered<CoverClaim>() && world.HasComponent<CoverClaim>(plane) && world.GetComponentRO<CoverClaim>(plane) is { Use: ClaimUse.Landing } landing && landing.RunwayA != landing.RunwayB)
            { RunwayClaims.WorldEnds(world, in landing, out a, out b); return true; }   // ⭐ CE-14024 — a framed claim is POSED (exact); ashore it is already world
            if (world.IsComponentTypeRegistered<HomeRunway>() && world.HasComponent<HomeRunway>(plane))
            {
                var home = world.GetComponentRO<HomeRunway>(plane);
                if (home.IsSet)
                {
                    RunwayClaimKey.Of(home.RunwayA, home.RunwayB, out a, out b);
                    // ⭐⭐⭐ CE-14025 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §32) — a SAVED home may not name a frame (Aboard's rule: a saved
                    //   link reallocates), so for a CARRIER-BASED aircraft it must TRACK her: re-anchor and WRITE BACK, every tick. ⛔ Re-anchoring a
                    //   local copy (as this did) leaves the stored pair at the authored position for ever, so the moment she passes the 5 m key the
                    //   match fails and her aircraft goes home to where she WAS. ⚠ Each tick's step is centimetres, so the key is never outrun.
                    //   ⭐ Parallel-safe: this writes the aircraft's OWN component (R-4212).
                    if (Airfields.ReAnchor(world, ref a, ref b) && (a != home.RunwayA || b != home.RunwayB))
                        world.GetComponentRW<HomeRunway>(plane) = new HomeRunway { RunwayA = a, RunwayB = b };
                    return true;
                }
            }
            if (!world.IsComponentTypeRegistered<CoverClaim>() || !world.HasComponent<CoverClaim>(plane)) return false;
            ref readonly var c = ref world.GetComponentRO<CoverClaim>(plane);
            if (c.RunwayA == c.RunwayB) return false;
            RunwayClaims.WorldEnds(world, in c, out a, out b);   // ⭐ CE-14024 — posed when she is framed, world ashore
            if (Flat(a, at) > CacheMetres && Flat(b, at) > CacheMetres) { a = b = default; return false; }   // ⭐ judged on TODAY's position
            return true;
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14032</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §77) — an aircraft's HOME follows its ship, EVERY tick, whatever the aircraft is and whatever it is doing. The home is two
        /// world points matched within 5 m, so it must never go unread while she sails. ⛔ Before, only <see cref="RunwayOf"/> did it, and only a PLANE's claim step or a running return called that:
        /// 📐 a helicopter away on a sortie kept the place she had LEFT (77 m astern at 1 m/s), matched no runway, was offered no spot, and hovered at its last waypoint for good.
        /// Writes its own component only; ashore nothing moves and nothing is written.
        /// </summary>
        public static void TrackHome(EntityRepository world, Entity aircraft)
        {
            if (!world.IsComponentTypeRegistered<HomeRunway>() || !world.HasComponent<HomeRunway>(aircraft)) return;
            var home = world.GetComponentRO<HomeRunway>(aircraft);
            if (!home.IsSet) return;
            var a = home.RunwayA; var b = home.RunwayB;
            if (Airfields.ReAnchor(world, ref a, ref b) && (a != home.RunwayA || b != home.RunwayB))
                world.GetComponentRW<HomeRunway>(aircraft) = new HomeRunway { RunwayA = a, RunwayB = b };
        }

        /// <summary>Asks the EQS for the runways around the plane; once answered, the nearest is cached on its claim (not live). Call while it knows none.</summary>
        public static void Ask(EntityRepository world, Entity plane, Vector3 at, double now)
        {
            var child = EqsChildSensor.Find(world, plane, Site);
            if (child.IsNull)
            {
                var config = new EqsSensor
                {
                    BlueprintId = FindRunways.BlueprintId, Epoch = 1, SearchRadius = AskRadius,
                    PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = plane,
                };
                EqsChildSensor.Ensure(world, plane, Site, in config);
                return;
            }
            if (!world.HasComponent<EqsCognitiveBuffer>(child)) return;
            ref readonly var buffer = ref world.GetComponentRO<EqsCognitiveBuffer>(child);
            if (!buffer.IsReady) return;
            bool found = EqsRunway.TryReadPair(buffer.GetSpanRO(), 0, out var e1, out var e2);
            EqsChildSensor.Destroy(world, child);
            if (!found) return;   // no runway near: asked again next tick it stands there
            RunwayClaimKey.Of(e1, e2, out var a, out var b);
            var claim = world.HasComponent<CoverClaim>(plane) ? world.GetComponentRO<CoverClaim>(plane) : default;
            claim.RunwayA = a; claim.RunwayB = b;
            Set(world, plane, in claim);
        }

        /// <summary>
        /// The plane wants the runway to LAND: a <c>Land</c> order it has not finished, until it has VACATED the strip (taxiing more than
        /// <see cref="VacatedMetres"/> off the centreline of <paramref name="a"/>–<paramref name="b"/>, or parked). AF-8.
        /// </summary>
        public static bool Landing(EntityRepository world, Entity plane, Vector3 at, Vector3 a, Vector3 b)
        {
            if (!world.HasComponent<NavigationIntent>(plane)) return false;
            ref readonly var intent = ref world.GetComponentRO<NavigationIntent>(plane);
            if (intent.IntentId == 0 || intent.Mode != NavigationMode.Land) return false;
            if (!world.HasComponent<NavigationStatus>(plane)) return true;
            ref readonly var st = ref world.GetComponentRO<NavigationStatus>(plane);
            if (st.IntentId == intent.IntentId && st.Result != NavigationResult.InProgress) return false;   // landed and parked (or refused)
            if (st.Phase is NavigationPhase.Landed or NavigationPhase.Completed) return false;
            return st.Phase != NavigationPhase.Taxiing || Off(at, a, b) <= VacatedMetres;
        }

        /// <summary>Pass 1 for <paramref name="plane"/>: find the runway, pick the end, claim it — or release a claim it no longer needs.</summary>
        public static void Claim(EntityRepository world, Entity plane, double now)
        {
            if (!world.HasComponent<SimTransform>(plane)) return;
            var at = world.GetComponentRO<SimTransform>(plane).Position;
            bool has = world.IsComponentTypeRegistered<CoverClaim>() && world.HasComponent<CoverClaim>(plane);
            var own = has ? world.GetComponentRO<CoverClaim>(plane) : default;
            bool ownTakeOff = own.Use == ClaimUse.TakeOff && own.Until > now;
            bool alive = Fdp.Toolkit.Combat.Injury.IsInTheFight(world, plane);
            bool off = alive && TakingOff(world, plane, ownTakeOff);
            bool known = RunwayOf(world, plane, at, out var a, out var b);
            bool on = alive && !off && known && Landing(world, plane, at, a, b);
            if (!off && !on)
            {
                Release(world, plane, now);
                // parked: learn the runway BEFORE the order, so the first tick of a take-off already names its end (the motion node reads it once, at departure)
                if (alive && !known && AirHolds.OnTheGround(world, plane)) Ask(world, plane, at, now);
                return;
            }
            if (!known) { Ask(world, plane, at, now); return; }   // none known yet: the motion node picks, as before
            var use = off ? ClaimUse.TakeOff : ClaimUse.Landing;
            bool mine = own.Use == use && own.RunwayA == a && own.RunwayB == b;   // this use of this runway already under way (live, or a landing's named end)
            bool live = mine && own.Until > now;
            Vector3 end;
            if (mine) end = own.Peek;   // ⛔ never moved once named: the motion node read it once
            else if (RunwayClaims.Holder(world, a, b, now, out var holder, out var active) && holder != plane) end = active;   // R-2: the holder's end
            else end = Airfields.IntoWind(world, a, b, out int e) ? (e == 0 ? a : b) : (Flat(a, at) <= Flat(b, at) ? a : b);
            var claim = own;
            claim.Use = use; claim.RunwayA = a; claim.RunwayB = b; claim.Peek = claim.Hide = end;
            // ⭐⭐ CE-14024 (§28) — on a SHIP the claim is kept FRAME-LOCAL, so it does not rot as she sails; ashore nothing changes.
            claim.RunwayFrame = default;
            if (Airfields.Resolve(world, a, b, out var liveRunway) && liveRunway is { } lr && !lr.Frame.IsNull
                && Airfields.PoseOf(world, lr.Frame, out var shipPose))
            {
                claim.RunwayFrame = lr.Frame;
                claim.RunwayA = shipPose.ToLocal(a); claim.RunwayB = shipPose.ToLocal(b);
                claim.Peek = claim.Hide = shipPose.ToLocal(end);
            }
            if (use == ClaimUse.Landing) claim.Hide = world.GetComponentRO<NavigationIntent>(plane).FinalDestination;   // ⭐ CE-13142 — its parking spot: another plane going home picks a different one
            // ⭐ CE-13142 (AF-9) — the runway it starts from is its HOME, unless the scenario set one
            if (use == ClaimUse.TakeOff && world.IsComponentTypeRegistered<HomeRunway>() && !world.HasComponent<HomeRunway>(plane)) world.AddComponent(plane, new HomeRunway { RunwayA = a, RunwayB = b });
            // a landing holds the runway from the gate (AF-8): before it, its end is named and nothing is held
            bool holding = use == ClaimUse.TakeOff || live || Flat(end, at) <= GateClaimMetres;
            claim.Until = holding ? (SimInstant)(now + ClaimSeconds) : (SimInstant)now;
            if (holding && !live) claim.RunwaySince = claim.Since = (SimInstant)now;
            Set(world, plane, in claim);
        }

        /// <summary>Pass 2 for <paramref name="plane"/>: the end on its intent, and its hold released while it holds the runway (every plane's claim of this tick known).</summary>
        public static void Release(EntityRepository world, Entity plane, double now, bool pass2)
        {
            if (!pass2 || !world.HasComponent<NavigationIntent>(plane) || !world.IsComponentTypeRegistered<CoverClaim>() || !world.HasComponent<CoverClaim>(plane)) return;
            ref readonly var c = ref world.GetComponentRO<CoverClaim>(plane);
            if (!RunwayClaims.IsRunway(c.Use) || c.Use == ClaimUse.TakeOff && c.Until <= now) return;
            bool holds = c.Until > now && RunwayClaims.Holds(world, plane, c.RunwayA, c.RunwayB, now);
            ref readonly var cur = ref world.GetComponentRO<NavigationIntent>(plane);
            if ((Vector3)cur.RunwayEnd == c.Peek && cur.ReleaseHold == holds) return;   // unchanged: no write, no egress
            ref var intent = ref world.GetComponentRW<NavigationIntent>(plane);
            intent.RunwayEnd = c.Peek;
            intent.ReleaseHold = holds;
        }

        /// <summary>The take-off or the landing is over (or never was): the claim lapses now — the runway it names stays cached — and the end it named is un-named.</summary>
        private static void Release(EntityRepository world, Entity plane, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>() || !world.HasComponent<CoverClaim>(plane)) return;
            var c = world.GetComponentRO<CoverClaim>(plane);
            if (!RunwayClaims.IsRunway(c.Use)) return;
            var named = c.Peek;
            c.Use = ClaimUse.Cover; c.Until = (SimInstant)now;
            Set(world, plane, in c);
            if (!world.HasComponent<NavigationIntent>(plane)) return;
            ref readonly var cur = ref world.GetComponentRO<NavigationIntent>(plane);
            if ((Vector3)cur.RunwayEnd != named) return;   // another end was named since: leave it
            ref var intent = ref world.GetComponentRW<NavigationIntent>(plane);
            intent.RunwayEnd = default;
            intent.ReleaseHold = false;
        }

        /// <summary>How far <paramref name="p"/> stands from the centreline through <paramref name="a"/>–<paramref name="b"/> (m, flat).</summary>
        private static float Off(Vector3 p, Vector3 a, Vector3 b)
        {
            var d = new Vector2(b.X - a.X, b.Y - a.Y); float len = d.Length();
            if (len <= 0f) return Flat(p, a);
            var v = new Vector2(p.X - a.X, p.Y - a.Y);
            return System.MathF.Abs(v.X * d.Y - v.Y * d.X) / len;
        }

        private static void Set(EntityRepository world, Entity plane, in CoverClaim claim)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>()) world.RegisterComponent<CoverClaim>();
            if (world.HasComponent<CoverClaim>(plane)) world.GetComponentRW<CoverClaim>(plane) = claim;
            else world.AddComponent(plane, claim);   // D-31: added with its final value
        }

        private static float Flat(Vector3 p, Vector3 q) { float dx = p.X - q.X, dy = p.Y - q.Y; return System.MathF.Sqrt(dx * dx + dy * dy); }
    }

    /// <summary>
    /// ⭐ <c>CE-13141</c> — runs <see cref="AirfieldUse"/> for every plane this brain node decides for: SERIAL, two passes (claims, then releases). Gated on the brain's
    /// authority, as <see cref="UseJammerSystem"/>. Allocation-free (two index walks over one cached query).
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [UpdateAfter(typeof(UnderFireMoveSystem))]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class AirfieldUseSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private EntityQuery? _movers;

        public AirfieldUseSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<NavigationIntent>() || !repo.IsComponentTypeRegistered<Locomotion>()) return;
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0.0;
            _movers ??= repo.Query().With<NavigationIntent>().With<Locomotion>().Build();
            foreach (var e in _movers) if (Keeps(repo, e)) AirfieldUse.TrackHome(repo, e);
            foreach (var e in _movers)
                if (Decides(repo, e)) AirfieldUse.Claim(repo, e, now);
            foreach (var e in _movers)
                if (Decides(repo, e)) AirfieldUse.Release(repo, e, now, pass2: true);
        }

        /// <summary>⭐ CE-14032 — an aircraft with a home, of any kind, brain or none yet: its <see cref="HomeRunway"/> is this node's to keep (brain-local), unless another node owns its brain.</summary>
        private bool Keeps(EntityRepository repo, Entity e)
            => !_gateOnAuthority || !repo.HasComponent<BehaviorState>(e) || repo.HasAuthority<BehaviorState>(e);

        private bool Decides(EntityRepository repo, Entity e)
            => AirfieldUse.IsPlane(repo, e) && (!_gateOnAuthority || repo.HasComponent<BehaviorState>(e) && repo.HasAuthority<BehaviorState>(e));
    }
}
