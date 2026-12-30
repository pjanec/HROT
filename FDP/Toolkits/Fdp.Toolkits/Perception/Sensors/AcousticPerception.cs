using System;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Perception.Systems;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Spatial.Eqs;

namespace Fdp.Toolkit.Perception.Sensors
{
    /// <summary>
    /// ⭐ <c>CE-3062</c> — <b>hearing as a sensor</b> (docs/DESIGN_Thermal_And_Acoustic_Sensing.md §5.1, §6 B–D, R-205). The
    /// generator walks the other-force entities near the unit (<see cref="VisionBroadphase"/>, all round, no line of sight) and
    /// answers one POSITIONAL estimate per sound it can hear — movement, a recent shot, a recent detonation — each off by a
    /// deterministic error inside an uncertainty radius that grows with distance. ⛔ No answer carries the source's id: the
    /// memory stage turns the answers into anonymous <c>SoundContactEvent</c>s.
    /// </summary>
    public static class AcousticPerception
    {
        public const string AssetId = "9d2e4b61-3062-4f0a-b7c3-1a8e6d5f2c07";

        public static readonly Guid AssetGuid = new(AssetId);

        public static uint BlueprintId => EqsTemplateRegistry.BlueprintIdOf(AssetGuid);

        /// <summary>The smallest uncertainty radius (metres), however close the sound.</summary>
        public const float MinRadius = 2f;

        /// <summary>The flag bits an answer's <see cref="SoundKind"/> is written in (bits 8–9; the low bits belong to EQS tests).</summary>
        /// <summary>⭐ <c>CE-4621</c> MC-4 (Motorcycle MV-7, R-2123) — a listener riding a vehicle that moves faster than
        /// <see cref="RidingMinSpeedMps"/> hears × <see cref="RidingHearingFactor"/> (its engine and the wind): the reported weakness of a bike's
        /// riders, who must WATCH for a drone. ⚠ Any vehicle, as the design rules ("a listener on a moving vehicle").</summary>
        public const float RidingHearingFactor = 0.25f, RidingMinSpeedMps = 5f;

        /// <summary>⭐ MC-4 — the riding factor for <paramref name="unit"/>: <see cref="RidingHearingFactor"/> while it rides (its own embark tag) at
        /// more than <see cref="RidingMinSpeedMps"/> (its own velocity — a rider's follows his vehicle), else 1. Reads only the listener.</summary>
        public static float RidingFactor(ISimulationView view, Entity unit)
        {
            if (!view.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(unit) || !view.HasComponent<SimVelocity>(unit)) return 1f;
            var v = view.GetComponentRO<SimVelocity>(unit).Linear;
            return v.X * v.X + v.Y * v.Y > RidingMinSpeedMps * RidingMinSpeedMps ? RidingHearingFactor : 1f;
        }

        public const short KindShift = 8, KindMask = 0x3 << 8;

        /// <summary>⭐ <c>CE-3063</c> — the flag bits an answer's <c>SoundSourceClass</c> is written in (bits 10–12).</summary>
        public const short ClassShift = 10, ClassMask = 0x7 << 10;
        /// <summary>⭐ <c>CE-13364</c> — the class's FOURTH bit: the classes passed 7 (an animal 8, a flame 9, a roar 10, a crash 11) and three bits cut them down to another
        /// class (📐 a crash was heard as an engine). ⚠ In the low byte as <see cref="ViaMask"/>, for its reason: the acoustic template runs no tests; never in
        /// <c>FlagsMeaningful</c>.</summary>
        public const short ClassHighMask = 1 << 6;

        /// <summary>A sound class as an answer's flag bits, and back.</summary>
        public static int ClassBits(byte sourceClass) => ((sourceClass & 0x7) << ClassShift) | ((sourceClass & 0x8) != 0 ? ClassHighMask : 0);
        public static byte ClassOf(short flags) => (byte)(((flags & ClassMask) >> ClassShift) | ((flags & ClassHighMask) != 0 ? 0x8 : 0));

        /// <summary>⭐ <c>CE-3283</c> (Q95 A; Sensing §8.4) — the flag bits an answer's <c>SoundFamily</c> is written in (bits 13–15, the last free
        /// ones) — set only when the listener's ear can tell it (a Regular or better).</summary>
        public const short FamilyShift = 13;
        /// <summary>⭐ <c>CE-4666</c> (D-8, user-approved) — the flag bit of an answer heard FROM an opening or a corner on its way (AQ106 F / K), not
        /// from the source: its point says where to LOOK, never where the enemy IS. ⚠ Bit 7 means THIS only on the acoustic template, which runs no
        /// EQS tests (the low byte is the tests'): on a line-of-sight template bit 7 is <c>CheapLineOfSightTest.FireClearBit</c>. Hence it is never
        /// marked in <c>FlagsMeaningful</c> (a fire-clear reader keys on that) — read only by <c>SensorMemoryStage.HearAll</c>. 📌 CE-4039 is the
        /// precedent for a shared bit going wrong.</summary>
        public const short ViaMask = 1 << 7;

        /// <summary>⭐ <c>CE-2474</c> (Sensing §8.6d) — a short sound's TOKEN as an answer's <c>EntityId</c>: <c>−(serial + 1)</c>, so it is never 0
        /// (a continuous sound, no token) and never −1 (the EQS solver's rejection mark, <c>EqsSolverSystem.CompactRejected</c>). ⛔ Not the source.</summary>
        public static long TokenOf(long serial) => serial > 0 ? -(serial + 1) : 0;

        /// <summary>⭐ <c>CE-2474</c> — the sound's serial back from an answer's <c>EntityId</c> (<see cref="TokenOf"/>); 0 = none.</summary>
        public static long SoundOf(long entityId) => entityId < -1 ? -entityId - 1 : 0;
        public const short FamilyMask = unchecked((short)(0x7 << 13));

        /// <summary>⭐ <c>CE-3283</c> — what a listener's ear can tell a sound by, from his proficiency (Q95 A): below Regular the class only, a
        /// Regular + the family, a Veteran or Elite + the weapon type itself.</summary>
        public static byte IdentificationOf(Fdp.Toolkit.Behavior.Components.ProficiencyTier tier)
            => tier >= Fdp.Toolkit.Behavior.Components.ProficiencyTier.Veteran ? (byte)2
             : tier >= Fdp.Toolkit.Behavior.Components.ProficiencyTier.Regular ? (byte)1 : (byte)0;

        public static EqsQueryTemplate Template(SpatialHashGrid grid) => new()
        {
            BlueprintId   = BlueprintId,
            Generator     = new AcousticSensorGenerator(grid),
            MaxCandidates = VisionBroadphase.MaxCandidatesPerObserver * 3,
        };

        /// <summary>⭐ <c>CE-2106</c> — the sensor a TKB that lists no sensors gets when it can HEAR (the twin of
        /// <c>VisualPerception.ImplicitEntry</c>): its ears reach <see cref="SensorCapabilitiesDto.HearingRange"/>.</summary>
        public static SensorEntryDto ImplicitEntry(SensorCapabilitiesDto dto) => new()
        {
            Kind         = SensorModality.Acoustic,
            Template     = AssetGuid,
            SearchRadius = dto.HearingRange,
            Acoustic     = new AcousticSensorDto { Range = dto.HearingRange },
        };

        public static void Register(EqsTemplateRegistry registry, SpatialHashGrid grid)
            => registry.Register(AssetGuid, Template(grid), "Acoustic");

        /// <summary>⭐ CE-3427 P-1 — a hearing solve's cursor move, held back for the solver to write when it COMMITS the solve.</summary>
        public struct DeferredCursor
        {
            public Entity Sensor;
            public long Last;
            public bool Known;
            public bool Pending;
        }

        [ThreadStatic] internal static bool t_deferCursor;
        [ThreadStatic] internal static DeferredCursor t_cursor;

        /// <summary>
        /// ⭐ CE-3427 P-1 (DESIGN_Sensors_And_Doctrine §5.8) — the EQS solver solves on worker threads and may DISCARD a solve, so on this
        /// thread the next solve's cursor move is HELD instead of written: <see cref="EndDeferredCursor"/> hands it back, and the solver
        /// writes it with <see cref="WriteCursor"/> at commit, on its own command buffer. Any other caller (the map gizmo) writes as before.
        /// </summary>
        public static void BeginDeferredCursor() { t_deferCursor = true; t_cursor = default; }

        /// <summary>⭐ CE-3427 P-1 — the held cursor move of this thread's last solve (<see cref="DeferredCursor.Pending"/> false: none).</summary>
        public static DeferredCursor EndDeferredCursor()
        {
            var c = t_cursor;
            t_deferCursor = false;
            t_cursor = default;
            return c;
        }

        /// <summary>⭐ CE-3427 P-1 — writes a held cursor move: THE one rule for where a hearing sensor's cursor goes.</summary>
        public static void WriteCursor(Fdp.Interfaces.IEntityCommandBuffer cmd, in DeferredCursor c)
        {
            if (!c.Pending) return;
            if (c.Known) cmd.SetComponent(c.Sensor, new AcousticCursor { LastPlace = c.Last });
            else cmd.AddComponent(c.Sensor, new AcousticCursor { LastPlace = c.Last });
        }

        /// <summary>The (range, uncertainty per metre) a sensor listens with — its current acoustic parameters.</summary>
        public static bool Ears(ISimulationView view, Entity sensor, out float range, out float perMeter)
        {
            if (view.HasManagedComponent<SensorCapability>(sensor)
                && view.GetManagedComponentRO<SensorCapability>(sensor).Current.Acoustic is { } a)
            {
                range    = a.Range;
                perMeter = a.UncertaintyPerMeter > 0f ? a.UncertaintyPerMeter : 0.15f;
                return range > 0f;
            }
            range = 0f; perMeter = 0f;
            return false;
        }

        /// <summary>⭐ <c>CE-3276</c> (R-3023, §8.2) — a LOUD class (a heavy weapon, an explosion): heard wherever it carries, past the
        /// listener's ear range. ⭐ <c>CE-2480</c> (R-2143; 🔒 user: "of course 200 meters for a rifle shot is very small") — a GUNSHOT is loud too: a
        /// rifle's crack is heard far past the ear range that bounds a footstep or an engine, so small arms are heard by their carry × the weather.</summary>
        public static bool IsLoud(byte sourceClass)
            => sourceClass is (byte)SoundSourceClass.HeavyWeapon or (byte)SoundSourceClass.Explosion or (byte)SoundSourceClass.SmallArms;

        /// <summary>⭐⭐ <c>CE-2629</c> — THE own-side rule of the ring's sounds (the sensor and <c>HearingExplain</c> both ask it): a sound of the
        /// listener's own force is no contact — ⭐ except to an ANIMAL (every force, CE-4623 AR-4) and, for a BLAST, to a CIVILIAN: a bomb frightens him
        /// whoever set it off (📌 a Neutral bomber's blast was "his own side's" to the Neutral crowd, Living City SD-2). ⛔ NOT his side's gunshots
        /// (narrowed `2026-12-29`): guests at a celebration do not panic at its shots into the air (📌 ua-armed-celebration went red when they did);
        /// a Neutral man shooting AT people frightens them through the near misses and hits (CivilianFearSystem).</summary>
        public static bool HisOwnSide(byte force, byte ourForce, byte sourceClass, bool animal, bool civilian)
            => force == ourForce && !animal && !(civilian && sourceClass is ((byte)SoundSourceClass.Explosion or (byte)SoundSourceClass.Crash));

        /// <summary>⭐ <c>CE-2629</c> — the listener is a civilian (his brain's <see cref="Fdp.Toolkit.Civilians.CivilianState"/>, on the node that runs it).</summary>
        public static bool IsCivilian(ISimulationView view, Entity unit)
            => view is EntityRepository r && r.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>() && r.HasComponent<Fdp.Toolkit.Civilians.CivilianState>(unit);

        /// <summary>
        /// ⭐⭐ <c>CE-4871</c> — THE rule "a calm animal's movement is no contact to <paramref name="listener"/>": a MOVEMENT sound (hooves, wings, steps)
        /// made by an animal that <see cref="Fdp.Toolkit.Animals.Animals.NotAContact"/> keeps out of his memory (CE-3453's sight rule, here for
        /// hearing) while it is CALM (fear band below <see cref="FrightenedBand"/>) — or frightened BY HIM (<see cref="FrightenedByHim"/>) — heard by a
        /// listener who is not an animal himself (an animal hears every animal — the herd's own fright). ⭐ A FRIGHTENED animal's sounds are news (a
        /// flock lifting off betrays an ambush); an alarm or a bark is still heard (a dog wakes a sentry, AN-5); an attacking animal, and game a hunter's rule names, still are.
        /// ONE predicate for the sensor's two paths (the emitters, the ring) and the debug route's explain. 📌 farm-under-fire: the M1 heard the
        /// grazing herd as anonymous contacts, its SOP took them for a first threat at 1.7 s and it never drove its route.
        /// </summary>
        public static bool IsCalmAnimalMovement(ISimulationView view, Entity listener, ulong maker, SoundKind kind)
        {
            if (kind != SoundKind.Movement || maker == 0UL || Fdp.Toolkit.Animals.Animals.IsAnimal(view, listener)) return false;
            var e = new Entity(maker);
            if (!Fdp.Toolkit.Animals.Animals.IsAnimal(view, e) || !Fdp.Toolkit.Animals.Animals.NotAContact(view, e, listener)) return false;
            // ⭐ CALM (fear band 0–1): its steps say nothing. FRIGHTENED (band ≥ 2 — a herd stampeding, a flock lifting off): they betray what frightened
            //   it (📌 ua-animal-flock-flush: the flock's lift-off is the patrol's warning of the ambush) — unless HE frightened it.
            return view.GetComponentRO<Fdp.Toolkit.Animals.AnimalState>(e).FearBand < FrightenedBand || FrightenedByHim(view, listener, maker);
        }

        /// <summary>The fear band from which an animal's sounds are news (2 = frightened; <c>AnimalState.FearBand</c>).</summary>
        public const byte FrightenedBand = 2;

        /// <summary>
        /// ⭐ <c>CE-4871</c> — the same rule for what an animal SAYS: a calm animal's routine CALL (a moo, a cluck, birdsong — a quiet
        /// <see cref="SoundSourceClass.Footsteps"/>-class sound, <c>AnimalCalls.Heard</c>) is no contact to a man; its ALARM and a BARK
        /// (<see cref="SoundSourceClass.Animal"/>) still are — a dog wakes a sentry (AN-5). 📌 farm-under-fire: what the M1 and the Rifleman
        /// actually heard were the calls — the herd, the hens, the pigs and the orchard's birds, five anonymous "footsteps" contacts.
        /// </summary>
        public static bool IsCalmAnimalNoise(ISimulationView view, Entity listener, ulong maker, Fdp.Toolkit.Civilians.UtteranceKind said)
            => said == Fdp.Toolkit.Civilians.UtteranceKind.AnimalCall
                ? IsCalmAnimalMovement(view, listener, maker, SoundKind.Movement)
                : said is Fdp.Toolkit.Civilians.UtteranceKind.AnimalAlarm or Fdp.Toolkit.Civilians.UtteranceKind.Bark && FrightenedByHim(view, listener, maker);

        /// <summary>How near the animal's last fright (<c>Fear.FrightFrom</c>) a listener must be to be its cause (m): a tank at a walk covers ~15 m in the
        /// seconds the alarm lasts.</summary>
        public const float FrightCauseMetres = 15f;

        /// <summary>The same reach for a fright the animal HEARD (<c>Fear.Seen</c> 0): its <c>FrightFrom</c> is its estimate of a sound, which scatters —
        /// 📐 measured on farm-under-fire: a rifle 150 m off placed 8–18 m from the rifleman by the herd, the pigs and the hens.</summary>
        public const float HeardFrightCauseMetres = 30f;

        /// <summary>
        /// ⭐ <c>CE-4871</c> — an ALARM or a BARK tells a man nothing when HE — or a man of HIS SIDE — is what frightened the animal: its
        /// <c>Fear.FrightFrom</c> lies within <see cref="FrightCauseMetres"/> of him or of one of his force. Everyone else still hears it — the sentry the dog wakes (AN-5). 📌 farm-under-fire: the M1 drove up to
        /// the herd, a cow's alarm 9 m away became an anonymous contact and its SOP stopped the drive for a "first threat" it had caused itself.
        /// Without a <c>Fear</c> on this view (another node) the alarm is heard, as before.
        /// </summary>
        public static bool FrightenedByHim(ISimulationView view, Entity listener, ulong maker)
        {
            if (maker == 0UL || Fdp.Toolkit.Animals.Animals.IsAnimal(view, listener)) return false;
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Fear>()) return false;
            var animal = new Entity(maker);
            if (!Fdp.Toolkit.Animals.Animals.IsAnimal(view, animal) || !view.HasComponent<Fdp.Toolkit.Creatures.Fear>(animal)
                || !view.HasComponent<SimTransform>(listener)) return false;
            ref readonly var fear = ref view.GetComponentRO<Fdp.Toolkit.Creatures.Fear>(animal);
            if (fear.HasFrightFrom == 0) return false;
            var at = view.GetComponentRO<SimTransform>(listener).Position;
            float reach = fear.Seen != 0 ? FrightCauseMetres : HeardFrightCauseMetres, reach2 = reach * reach;
            float dx = fear.FrightFrom.X - at.X, dy = fear.FrightFrom.Y - at.Y;
            if (dx * dx + dy * dy <= reach2) return true;
            // ⭐ … or HIS SIDE did (📌 farm-under-fire: the friendly Rifleman's shots re-frightened the herd at 40 s, and its alarms stopped the M1 again):
            //   a man of his force within the same reach of the fright — his own side's fire is no news to him
            if (!view.HasComponent<EntityInfo>(listener)) return false;
            var force = view.GetComponentRO<EntityInfo>(listener).ForceId;
            foreach (var e in Fdp.Toolkit.World.PerThreadQuery<SideTag>.On(view, static v => v.Query().With<EntityInfo>().With<SimTransform>().Build()))
            {
                if (e == listener || view.GetComponentRO<EntityInfo>(e).ForceId != force || Fdp.Toolkit.Animals.Animals.IsAnimal(view, e)) continue;   // animals are no side
                var p = view.GetComponentRO<SimTransform>(e).Position;
                float ex = fear.FrightFrom.X - p.X, ey = fear.FrightFrom.Y - p.Y;
                if (ex * ex + ey * ey <= reach2) return true;
            }
            return false;
        }

        private struct SideTag { }

        /// <summary>⭐ AQ105 D (R-2080) — how far a SHOUT carries (m): a man whose <c>Utterance</c> is a shouted kind
        /// (<c>Utterances.IsShouted</c>) is heard by an enemy within this, as long as he speaks. High band (walls take their full share).
        /// ⚠ Heard as a man's sound — kind Movement, class Footsteps: the answer's kind and class bits are all taken (flags 8–15), so a
        /// listener cannot yet tell a voice from steps; both say "a man there".</summary>
        public const float VoiceRange = 40f;


        /// <summary>⭐ AQ104 E ② — how high above the feet a sound is made and heard (m): a line at the body, so two men on one floor
        /// cross its walls, never its slab, and a man upstairs is heard through the slab between them.</summary>
        public const float BodyHeight = 1.2f;

        /// <summary>⭐ AQ104 E ② — what an obstacle's dB is worth to a sound of <paramref name="sourceClass"/>'s band (Q95 B3: bass passes
        /// walls): Low ×0.2, Mid ×0.6, High ×1. A class with no band counts as Mid.</summary>
        public static float BandFactor(byte sourceClass) => SoundBands.Of((SoundSourceClass)sourceClass) switch
        {
            SoundBand.Low  => 0.2f,
            SoundBand.High => 1.0f,
            _              => 0.6f,
        };

        /// <summary>
        /// ⭐⭐ AQ104 E ② (R-2079; docs/DESIGN_World_Query_Seam.md WQ-E Q3 v1, Sensing §8.8) — the share of its carry a sound made at
        /// <paramref name="source"/> keeps at <paramref name="ear"/> on the STRAIGHT line: <c>10^(−Σ/20)</c> over the walls and slabs it crosses,
        /// each its material's REAL dB × <see cref="BandFactor"/> (⭐ CE-2479, R-2143 — the one-halving cap of AQ104 E ② is gone). 1 with no world, or nothing between.
        /// ⭐ AQ106 — the ONE implementation is <see cref="SoundPaths.Route"/>; this is its straight half (no buildings given).
        /// </summary>
        public static float WallFactor(Fdp.Toolkit.World.IWorldQuery? world, Vector3 ear, Vector3 source, byte sourceClass)
            => SoundPaths.Route(world, null, null, ear, source, sourceClass).Factor;

        /// <summary>The uncertainty radius of a sound heard at <paramref name="distance"/>.</summary>
        public static float RadiusAt(float distance, float perMeter) => MathF.Max(MinRadius, distance * perMeter);

        /// <summary>
        /// A deterministic offset inside <paramref name="radius"/> for (source, listener, tick): the same run always mishears the
        /// same way (replay is exact), and the error changes as time passes, so repeated sounds spread around the truth.
        /// </summary>
        public static Vector2 Error(ulong source, ulong listener, uint tick, float radius)
        {
            ulong h = source * 0x9E3779B97F4A7C15UL ^ listener * 0xC2B2AE3D27D4EB4FUL ^ (ulong)tick * 0x165667B19E3779F9UL;
            h ^= h >> 33; h *= 0xFF51AFD7ED558CCDUL; h ^= h >> 33; h *= 0xC4CEB9FE1A85EC53UL; h ^= h >> 33;
            float angle = (h & 0xFFFF) / 65536f * 2f * MathF.PI;
            float r     = ((h >> 16) & 0xFFFF) / 65536f * radius;
            return new Vector2(MathF.Cos(angle) * r, MathF.Sin(angle) * r);
        }
    }

    /// <summary>The acoustic sensor's answers — see <see cref="AcousticPerception"/>.</summary>
    public sealed class AcousticSensorGenerator : IEqsGenerator
    {
        private readonly SpatialHashGrid _grid;
        private readonly BroadphaseCache _broadphase = new();   // ⭐ CE-1055 — one per calling thread (the solver, the map's gizmo)
        /// <summary>⭐ CE-3282 — the most ring sounds one solve reads (on the stack); the cursor stops at the last one read, the next solve reads on.</summary>
        public const int MaxSoundsPerSolve = 256;

        // ⭐ AQ105 D — a voice is misheard apart from the same man's steps in one solve
        private const uint VoiceSeed = 0x5A17C0DEu;

        public AcousticSensorGenerator(SpatialHashGrid grid) => _grid = grid;
        private static readonly int S_Ring = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("percept.hear.ShotRing");

        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            var unit = EqsContext.Self(view, observer, sensor);
            if (!TryEars(view, observer, unit, out var ears)) return 0;
            float range = ears.Range;
            var broadphase = _broadphase.For(view, _grid);
            int n = 0;
            // MOVEMENT is continuous: the emitters near the unit, through the grid (§5.1)
            double now = view is EntityRepository clock && clock.HasSingleton<GlobalTime>() ? clock.GetSingleton<GlobalTime>().TotalTime : 0d;
            bool everyForceMovement = Fdp.Toolkit.Animals.Animals.IsAnimal(view, unit);   // ⭐ CE-4871 — an animal listener hears every animal's movement
            // ⭐⭐ CE-2583 — the "6th sense": a man in a room hears clearly an enemy COMING INTO it or a room one walkable portal away (RoomAlert)
            var roomAlert = everyForceMovement ? default : RoomAlert.At(ears.Terrain, ears.At);
            // ⭐⭐ CE-13358 — the trench's: a man ON A TRENCH'S BOARDS feels an enemy who lands beside him and hears one coming along it (TrenchAlert);
            //   ⛔ trench only — never built for a man in a room or off the boards, so the building's sixth sense is untouched
            var trenchAlert = everyForceMovement || roomAlert.Active || !view.HasComponent<SimTransform>(unit)
                ? default : TrenchAlert.At(ears.Terrain, view.GetComponentRO<SimTransform>(unit).Position);
            foreach (var (_, source) in broadphase.Select(view, unit, range, fovCos: -1f))
            {
                if (roomAlert.Active && !Fdp.Toolkit.Animals.Animals.IsAnimal(view, source))
                {
                    var at = view.GetComponentRO<SimTransform>(source).Position;
                    var v = view.HasComponent<SimVelocity>(source) ? view.GetComponentRO<SimVelocity>(source).Linear : Vector3.Zero;
                    if (roomAlert.Alerts(at, v))
                    {
                        Clear(candidates, ref n, at);
                        continue;   // one clear answer for him: his steps and voice add nothing but scatter (the ring's shots still come)
                    }
                }
                if (trenchAlert.Active && !Fdp.Toolkit.Animals.Animals.IsAnimal(view, source))
                {
                    var at = view.GetComponentRO<SimTransform>(source).Position;
                    var v = view.HasComponent<SimVelocity>(source) ? view.GetComponentRO<SimVelocity>(source).Linear : Vector3.Zero;
                    if (trenchAlert.Alerts(at, v, out var heardAt, out bool roundACorner))
                    {
                        Clear(candidates, ref n, heardAt);
                        if (roundACorner && n > 0) candidates[n - 1].Flags |= AcousticPerception.ViaMask;   // the corner he will come round: where to LOOK (D-8)
                        continue;
                    }
                }
                // ⭐ AQ105 D — a SHOUT (his replicated Utterance, on whichever node hears): heard while he speaks, like his steps
                var said = Fdp.Toolkit.Civilians.Utterances.Of(view, source, now, out _);
                if (Fdp.Toolkit.Civilians.Utterances.IsShouted(said) && !AcousticPerception.IsCalmAnimalNoise(view, unit, source.PackedValue, said))   // ⭐ CE-4871
                {
                    // ⭐ CE-4623 AB-8 — an animal's call / alarm / bark at its own range and class (AnimalCalls.Heard); a man's shout as before
                    Fdp.Toolkit.Animals.AnimalCalls.Heard(said, AcousticPerception.VoiceRange, out float voice, out byte voiceClass);
                    Sound(candidates, ref n, in ears, view.GetComponentRO<SimTransform>(source).Position, voice,
                          SoundKind.Movement, voiceClass, source.PackedValue, ears.Tick ^ VoiceSeed);
                }
                if (!view.HasComponent<AcousticEmitter>(source)) continue;
                // ⭐⭐ CE-4871 — a CALM animal's hooves are no contact to a man (CE-3453's rule for SIGHT, now for HEARING too: Animals.NotAContact —
                //   a hunter still hears the game his rule names). 📌 farm-under-fire: the M1 heard the grazing herd as four anonymous contacts, its
                //   SOP took them for a first threat at 1.7 s and it sat in VehicleFightFromCover for the whole run. An animal still hears every
                //   animal (the herd's own fright); a call, an alarm or a bark is still heard (above) — a dog wakes a sentry (AN-5).
                if (!everyForceMovement && AcousticPerception.IsCalmAnimalMovement(view, unit, source.PackedValue, SoundKind.Movement)) continue;
                var a  = view.GetComponentRO<AcousticEmitter>(source);
                if (a.CurrentMovingRange > 0f)
                    Sound(candidates, ref n, in ears, view.GetComponentRO<SimTransform>(source).Position, a.CurrentMovingRange, SoundKind.Movement,
                          a.MovingClass, source.PackedValue, ears.Tick);
            }
            // ⭐⭐ CE-3282 (Q95 C; Sensing §8.3) — SHOTS and BURSTS are short: every one made since this sensor last read, from the lossless ring
            //   (distance only — on the terrain or off it, Q95 B), whenever this solve runs
            long tr = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();   // ⭐ CE-3427
            HearRing(observer, unit, view, candidates, ref n, in ears);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_Ring, tr);
            return n;
        }

        // ⭐ CE-3282 — the ring after this sensor's cursor; the cursor moves through the solver's command buffer (a discarded solve re-reads;
        //   CE-3427 P-1: in a solver solve the move is held and written at commit — AcousticPerception.BeginDeferredCursor).
        private static void HearRing(Entity sensorEntity, Entity unit, ISimulationView view, Span<EqsResult> candidates, ref int n, in Ears ears)
        {
            var ring = SoundEmissionRing.In(view);
            if (ring == null) return;
            bool cursors = view is EntityRepository repo && repo.IsComponentTypeRegistered<AcousticCursor>();
            bool known = cursors && view.HasComponent<AcousticCursor>(sensorEntity);
            long after = known ? view.GetComponentRO<AcousticCursor>(sensorEntity).LastPlace : 0L;
            // ⭐ CE-3293 — read as of THIS view's time (a background solve's snapshot carries its frame's clock), never the writer's: the
            //   main thread goes on appending the dispatching step's sounds while the solve runs, so only what came before it is fixed
            //   (a view with no clock reads everything, as before)
            double asOf = view is EntityRepository clockRepo && clockRepo.HasSingleton<GlobalTime>()
                ? clockRepo.GetSingleton<GlobalTime>().TotalTime : double.PositiveInfinity;
            // a sensor with no cursor yet hears only what is still ringing (the old linger), never the minutes before it existed
            double notBefore = known ? double.MinValue
                : (double.IsPositiveInfinity(asOf) ? ring.Now : asOf) - SoundEmissionSystem.SoundLingerSeconds;
            Span<SoundEmission> sounds = stackalloc SoundEmission[MaxSoundsPerSolve];
            int k = ring.ReadAfter(after, sounds, out long last, notBefore, asOf);
            byte ourForce = view.HasComponent<EntityInfo>(unit) ? (byte)view.GetComponentRO<EntityInfo>(unit).ForceId : (byte)0;
            // ⭐ CE-4623 AB-3 (AR-4) — an ANIMAL hears every force: a neutral cow hears the neutral farmer, the neutral car, another cow's alarm
            bool everyForce = Fdp.Toolkit.Animals.Animals.IsAnimal(view, unit);
            // ⭐ CE-2629 (Living City SD-2) — a CIVILIAN hears every side's LOUD sound (a shot, a heavy weapon, a blast): violence frightens him
            //   whoever makes it. 🔴 Before: a Neutral bomber's blast was "his own side's" to the Neutral crowd round it — nobody heard it.
            bool civilian = !everyForce && AcousticPerception.IsCivilian(view, unit);
            for (int i = 0; i < k; i++)
            {
                ref readonly var e = ref sounds[i];
                if (n == candidates.Length) { last = e.Serial - 1; break; }   // no room: this one and the rest wait for the next solve
                if (e.Source == unit.PackedValue || AcousticPerception.HisOwnSide(e.Force, ourForce, e.Class, everyForce, civilian)) continue;   // not his own sound, not his own side's (the broadphase's rule)
                // ⭐ CE-4871 — the ring's MOVEMENT sounds too (AB-8: hooves and wings are appended here): a calm animal's are no contact to a man
                if (!everyForce && AcousticPerception.IsCalmAnimalMovement(view, unit, e.Source, (SoundKind)e.Kind)) continue;
                // ⭐ CE-3292 — the error's seed is the sound's place in THIS timeline: the ring's serial keeps counting across loads, so the
                //   raw serial gave the same shot a different mishearing in every run. ⭐ CE-3315 — the ring hands out the place itself
                //   (it goes on across a restore, where serial − first did not).
                uint seed = unchecked((uint)e.Serial);
                Sound(candidates, ref n, in ears, e.At, e.Carry, (SoundKind)e.Kind, e.Class, e.Source, seed, e.Family, e.Token, e.Serial);   // ⭐ CE-2474 — the serial is the sound's token
            }
            if (!cursors || (known && last == after)) return;   // ⭐ a sensor's FIRST solve always plants its cursor, even with nothing to read —
                                                                     //   else a sound after a long skip would meet the no-cursor window
            var move = new AcousticPerception.DeferredCursor { Sensor = sensorEntity, Last = last, Known = known, Pending = true };
            if (AcousticPerception.t_deferCursor) AcousticPerception.t_cursor = move;   // ⭐ CE-3427 P-1 — the solver writes it at commit
            else AcousticPerception.WriteCursor(view.GetCommandBuffer(), in move);
        }

        /// <summary>⭐ AQ106 L — <paramref name="unit"/>'s ears through the acoustic sensor <paramref name="sensorEntity"/>, as a solve hears
        /// with them (the debug route builds them the same way).</summary>
        internal static bool TryEars(ISimulationView view, Entity sensorEntity, Entity unit, out Ears ears)
        {
            ears = default;
            if (unit.IsNull || !view.IsAlive(unit) || !view.HasComponent<SimTransform>(unit)) return false;
            if (!AcousticPerception.Ears(view, sensorEntity, out float range, out float perMeter)) return false;
            // ⭐ CE-3216 S2-4 (R-3017) — wind and rain mask the listener (none without a clock)
            float masking = PerceptionWeather.TrySample(view, unit, out var weather) ? PerceptionWeather.HearingFactor(in weather) : 1f;
            masking *= AcousticPerception.RidingFactor(view, unit);   // ⭐ CE-4621 MC-4 — engine and wind mask a rider on a moving vehicle
            range *= masking;
            var ear = view.GetComponentRO<SimTransform>(unit).Position;
            ears = new Ears(ear, range, masking, perMeter, unit.PackedValue, PerceptionClock.Now(view),   // ⭐ CE-3292 — the seed: the step
                            AcousticPerception.IdentificationOf(Fdp.Toolkit.Behavior.Components.ProficiencyOf.Tier(view, unit)),
                            Fdp.Toolkit.World.WorldQuery.Of(view),   // ⭐ AQ104 E ② — the walls and slabs between (this view's doors)
                            Terrain(view, out var doors), doors);    // ⭐ AQ106 — the buildings' openings and corners
            return true;
        }

        /// <summary>One listener's ears for this tick: where, how far they reach (masked), the weather's masking, the uncertainty.</summary>
        /// ⭐ CE-3283 — <c>Identifies</c>: 0 the class, 1 + the family, 2 + the type (<see cref="AcousticPerception.IdentificationOf"/>).
        internal readonly record struct Ears(Vector3 At, float Range, float Masking, float PerMeter, ulong Listener, uint Tick, byte Identifies,
                                            Fdp.Toolkit.World.IWorldQuery? World, Fdp.Toolkit.Terrain.TerrainWorld? Terrain,
                                            Fdp.Toolkit.Terrain.DoorStates? Doors);

        // ⭐ AQ106 — the terrain and its doors as this view sees them (null on a node with no terrain)
        private static Fdp.Toolkit.Terrain.TerrainWorld? Terrain(ISimulationView view, out Fdp.Toolkit.Terrain.DoorStates? doors)
        {
            doors = null;
            if (view is not EntityRepository repo || !repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()) return null;
            var world = repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>();
            if (world != null && world.HasLiveState) doors = Fdp.Toolkit.Terrain.DoorStates.Of(view, world);
            return world;
        }

        /// <summary>⭐ AQ106 L — the ONE verdict on one sound at these ears: the sensor's <c>Sound</c> and the debug route's explain both call
        /// it, so they cannot disagree. A LOUD class carries past the ear range (× the weather's masking), a quiet one within both.</summary>
        internal static HearingVerdict Judge(in Ears ears, Vector3 where, float carries, byte sourceClass, List<Vector3>? waypoints = null)
        {
            bool loud = AcousticPerception.IsLoud(sourceClass);
            float carry = loud ? carries * ears.Masking : carries, range = loud ? float.MaxValue : ears.Range;
            float d = Vector3.Distance(ears.At, where);
            if (carry <= 0f) return new HearingVerdict(HearingReason.Silent, d, 0f, default);
            if (d > carry) return new HearingVerdict(HearingReason.BeyondItsCarry, d, carry, default);
            if (d > range) return new HearingVerdict(HearingReason.BeyondHisEar, d, carry, default);
            // ⭐ AQ104 E ② / ⭐ AQ106 (R-3050) — the walls and slabs between, or the way round through the openings and corners, whichever
            //   is louder (traced only for a sound heard in the open); it is heard FROM the last opening or corner on that way (F)
            var route = SoundPaths.Route(ears.World, ears.Terrain, ears.Doors, ears.At, where, sourceClass, waypoints);
            float effective = carry * route.Factor;
            return new HearingVerdict(d > effective ? HearingReason.WallsOrCorners : HearingReason.Heard, d, effective, route);
        }

        // ⭐ CE-3276 (R-3023) — a QUIET sound is heard within its carry AND the ear range; a LOUD one within its carry × the weather's
        //   masking alone, whatever the ear range.
        //   ⭐ CE-3282 — <paramref name="seed"/> varies the error: the tick for a continuous sound, the ring serial for a short one (two shots
        //   heard in one solve are misheard apart, deterministically).
        private static void Sound(Span<EqsResult> candidates, ref int n, in Ears ears, Vector3 where, float carries, SoundKind kind,
                                  byte sourceClass, ulong source, uint seed, byte family = 0, ushort token = 0, long sound = 0)
        {
            if (n == candidates.Length) return;
            var verdict = Judge(in ears, where, carries, sourceClass);
            if (verdict.Reason != HearingReason.Heard) return;
            Answer(candidates, ref n, verdict.Distance, verdict.Route.HeardFrom, ears.PerMeter, kind, sourceClass, source, ears.Listener, seed, sound,
                   verdict.Route.Smear);   // ⭐ CE-2475 — a smeared direction is a less sure one
            // ⭐ CE-4666 (D-8) — heard through an opening or round a corner: the point is the way in, not the source
            if (verdict.Route.Via != SoundVia.Straight)
                candidates[n - 1].Flags |= AcousticPerception.ViaMask;
            // ⭐ CE-3283 (Q95 A) — what THIS ear can tell, decided here, once: downstream carries only that (anonymity by construction, §6 D)
            ref var answer = ref candidates[n - 1];
            if (ears.Identifies >= 1 && family != 0)
            {
                answer.Flags           |= (short)((family & 0x7) << AcousticPerception.FamilyShift);
                answer.FlagsMeaningful |= AcousticPerception.FamilyMask;
            }
            if (ears.Identifies >= 2) answer.SignatureToken = token;
        }

        // ⭐⭐ CE-2583 — the 6th sense's answer: a man's sound (kind Movement, class Footsteps) at his TRUE position, the smallest radius, no error
        private static void Clear(Span<EqsResult> candidates, ref int n, Vector3 at)
        {
            if (n == candidates.Length) return;
            candidates[n++] = new EqsResult
            {
                EntityId        = AcousticPerception.TokenOf(0),
                PositionX       = at.X,
                PositionY       = at.Y,
                PositionZ       = at.Z,
                Score           = AcousticPerception.MinRadius,
                Flags           = (short)(((byte)SoundKind.Movement << AcousticPerception.KindShift)
                                        | (((byte)SoundSourceClass.Footsteps & 0x7) << AcousticPerception.ClassShift)),
                FlagsMeaningful = (short)(AcousticPerception.KindMask | AcousticPerception.ClassMask),
            };
        }

        // One heard sound, answered as an anonymous estimate placed where it seems to come from (⭐ AQ106 F: the last opening or corner).
        private static void Answer(Span<EqsResult> candidates, ref int n, float d, Vector3 from, float perMeter, SoundKind kind,
                                   byte sourceClass, ulong source, ulong listener, uint tick, long sound = 0, float smear = 0f)
        {
            float radius = AcousticPerception.RadiusAt(d, perMeter) * (1f + smear);
            var err = AcousticPerception.Error(source, listener, tick, radius);
            candidates[n++] = new EqsResult
            {
                EntityId        = AcousticPerception.TokenOf(sound),   // ⛔ anonymous: never the source. ⭐ CE-2474 (§8.6d) — a short sound's NEGATIVE ring serial: a token of
                                                     //   the emission, so every ear's hearing of ONE bang can be folded into one contact (never −1: the solver's rejection mark)
                PositionX       = from.X + err.X,
                PositionY       = from.Y + err.Y,
                PositionZ       = from.Z,
                Score           = radius,   // ⭐ the template has no score test: Score CARRIES the uncertainty radius, exactly
                Flags           = (short)(((byte)kind << AcousticPerception.KindShift) | AcousticPerception.ClassBits(sourceClass)),
                FlagsMeaningful = (short)(AcousticPerception.KindMask | AcousticPerception.ClassMask),
            };
        }
    }
}
