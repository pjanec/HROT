using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using System.Numerics;
using Fdp.Toolkit.Perception;

namespace Fdp.Toolkit.Combat
{
    /// <summary>⭐ FC-8 (CE-4824; DESIGN_Fire_Control_Training §3) — one TRACKING sample: the sim time (s) it was taken and the angle (0.1 mrad, int16-clamped) between the console's laid direction and the line to the figure's plane centre.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct TrackSample
    {
        public float At;
        public short Mrad10;
        public short Reserved;
    }

    /// <summary>⭐ CE-4828 (DESIGN_Fire_Control_Training §11.5) — one PATH sample: the sim time (s) it was taken and the figure's ground position (X, Y, metres, world frame).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PathSample
    {
        public float At, X, Y;
    }

    /// <summary>⭐ CE-4828 — the row's fixed ring of <see cref="EngagementFigure.PathCapacity"/> path samples (unmanaged).</summary>
    [InlineArray(EngagementFigure.PathCapacity)]
    public struct PathSamples
    {
        private PathSample _element;
    }

    /// <summary>⭐ FC-6 (CE-4824) — one EXPOSURE window: the sim time the figure became visible from the firing point and when it stopped (<see cref="EngagementFigure.None"/> while it is still open).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ExposureWindow
    {
        public SimInstant From, To;
    }

    /// <summary>⭐ FC-6 — the row's fixed <see cref="EngagementFigure.ExposureCapacity"/> windows (unmanaged).</summary>
    [InlineArray(EngagementFigure.ExposureCapacity)]
    public struct ExposureWindows
    {
        private ExposureWindow _element;
    }

    /// <summary>⭐ FC-8 — the row's fixed ring of <see cref="EngagementFigure.TrackCapacity"/> tracking samples (unmanaged).</summary>
    [InlineArray(EngagementFigure.TrackCapacity)]
    public struct TrackSamples
    {
        private TrackSample _element;
    }

    /// <summary>
    /// ⭐⭐ §24 EO-3…EO-5 (CE-4809; docs/designs/training/DESIGN_Marksmanship_Training.md) — one ROW per figure of a trainee's lane, on an entity of its OWN (untagged), so it OUTLIVES the figure and the course: a course stop closes, then REMOVES its tagged
    /// entities (EP-21 / EP-22) and the debrief opens after that. Everything an engagement indicator or card needs about a man that the shot records do not carry is here: who he was (<see cref="Name"/>, the name the scenario's units use), whose lane
    /// (<see cref="Site"/>), whether he is a no-shoot figure (<see cref="NoShoot"/>, <see cref="Engagement.IsNoShoot"/> read while he lived), when the lane's trainee first saw him (<see cref="FirstSeenAt"/>) and when he stopped being a fighter
    /// (<see cref="DownAt"/>). Hits and rounds are NOT stored: they are counted from the <see cref="AimedShot"/> records whose <c>Target</c> is <see cref="Figure"/> (an <c>Entity</c> keeps its generation, so a dead id cannot alias). Written ONLY by
    /// <see cref="Systems.EngagementFigureSystem"/>. Unmanaged, recorded, never saved into a scenario. Replaces E-2's <c>FigureExposure</c> (id 105, RETIRED — never reuse it).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.EngagementFigure)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct EngagementFigure
    {
        /// <summary><see cref="FirstSeenAt"/> / <see cref="DownAt"/> when it has not happened (never seen / still up).</summary>
        public const double None = -1d;

        /// <summary>The figure (it may be gone: a row whose figure is dead and has no <see cref="DownAt"/> was REMOVED, not downed).</summary>
        public Entity Figure;
        /// <summary>His <c>EntityInfo.Name</c> (the name a scenario's checks use), truncated to 32 bytes.</summary>
        public FixedString32 Name;
        /// <summary>The network id of the training site (lane) he is a figure of.</summary>
        public int Site;
        /// <summary>1 = a no-shoot figure (a civilian), decided once when the row was made.</summary>
        public byte NoShoot;
        /// <summary>The sim time the lane's trainee first SAW him (<c>SightNow.Sees</c>, E-2's rule), <see cref="None"/> = never.</summary>
        public SimInstant FirstSeenAt;
        /// <summary>The sim time he stopped being a fighter (<c>!Injury.IsInTheFight</c>: the time of the change, <c>Health.StateSince</c>), <see cref="None"/> = still up.</summary>
        public SimInstant DownAt;

        /// <summary>⭐ §25 BR-7 (CE-4809; ui's run-scope NOTE) — the RUN the figure was met in: the <c>EpisodeId</c> of his <c>EpisodeTag</c>, stamped when the row is made (<see cref="EpisodeId.Empty"/> = a figure of a plain scenario). A site spans every course run on it
        /// (a second course on the same lane meets the first course's rows), so the measures and the card take only the rows of THEIR OWN run. ⛔ A time filter is not enough: a figure never seen in this run is still one of its enemies.</summary>
        public EpisodeId Episode;

        /// <summary>⭐ §25 BR-1 / BR-5 (CE-3519) — where the row was MADE: 0 = on this node; otherwise the sending Muscle's node id and the row's key there (<see cref="RowSeq"/>) — a COPY the brain's ingress built. A copy is never sent on again.</summary>
        public int OriginNode, RowSeq;

        /// <summary>⭐ §25 BR-4 (CE-3519) — on a COPY: the figure's ORIGIN network id, kept even when the figure does not resolve on the brain (<see cref="Figure"/> is then <c>Entity.Null</c>); the records of a copy name the same id (<c>AimedShot.TargetNet</c>). 0 on a row made here.</summary>
        public int FigureNet;

        /// <summary>⭐ CE-6514 — the ONE rule of which shot records are AT a figure (the measures and the debrief cards both read it): the record's <c>Target</c> is the figure's entity, or — on a copy whose
        /// figure does not resolve here — its <c>TargetNet</c> is the figure's origin network id (§25 BR-4). A null figure with a 0 id names nothing.</summary>
        public static bool Names(Entity target, int targetNet, Entity figure, int figureNet)
            => (!figure.IsNull && target == figure) || (figureNet != 0 && targetNet == figureNet);

        /// <summary>⭐ FC-8 — the capacity of the tracking ring: 64 samples at <see cref="TrackHz"/> = 16 s; a longer engagement keeps the LAST 16 s (FQ-3).</summary>
        public const int TrackCapacity = 64;
        /// <summary>⭐ FC-8 — the sampling rate (Hz) of <see cref="Track"/> while the trigger is held on a figure of the lane (an authored constant).</summary>
        public const double TrackHz = 4d;

        /// <summary>⭐ FC-8 (APPENDED) — how many samples were EVER written (the ring holds the last <see cref="TrackCapacity"/>); the newest is at <c>(TrackTotal - 1) % TrackCapacity</c>.</summary>
        public uint TrackTotal;
        /// <summary>⭐ FC-8 (APPENDED) — the tracking ring: the angle between the fire-control device's laid direction and this figure while its trigger was held (<see cref="TrackSample"/>). Read through <see cref="TrackCount"/> / <see cref="TrackAt"/>.</summary>
        public TrackSamples Track;

        /// <summary>⭐ FC-6 — the most exposure windows a row keeps (a fleeting target's appearances; later ones are not recorded).</summary>
        public const int ExposureCapacity = 4;

        /// <summary>⭐ FC-6 (APPENDED) — how many windows <see cref="Exposure"/> holds (0…<see cref="ExposureCapacity"/>); the last may still be open.</summary>
        public byte ExposureCount;
        /// <summary>⭐ FC-6 (APPENDED) — the windows the figure was VISIBLE FROM THE FIRING POINT in, oldest first (<see cref="ExposureWindow"/>). For a trainee who operates a fire-control device "visible" is the line from its optic (<see cref="Engagement.SeenFromOptic"/>); otherwise his own eye (<c>SightNow</c>). <see cref="FirstSeenAt"/> is the first window's <c>From</c>.</summary>
        public ExposureWindows Exposure;

        /// <summary>⭐ CE-4828 — <see cref="Kind"/>: a man.</summary>
        public const byte KindMan = 0;
        /// <summary>⭐ CE-4828 — <see cref="Kind"/>: a vehicle.</summary>
        public const byte KindVehicle = 1;
        /// <summary>⭐ CE-4828 (APPENDED) — what the figure IS, decided once when the row was made (<see cref="Engagement.IsVehicleFigure"/>): <see cref="KindMan"/> / <see cref="KindVehicle"/>. The debrief draws the right outline after the figure is gone.</summary>
        public byte Kind;

        /// <summary>⭐ CE-4828 — the capacity of the path ring: 64 samples; a longer run keeps the LAST 64.</summary>
        public const int PathCapacity = 64;
        /// <summary>⭐ CE-4828 — at most this many path samples per second (an authored constant).</summary>
        public const double PathHz = 1d;
        /// <summary>⭐ CE-4828 — a new path sample needs the figure's ground position to have moved at least this far (m) from the last one.</summary>
        public const float PathStepMetres = 2f;
        /// <summary>⭐ CE-4828 (APPENDED) — how many path samples were EVER written (the ring holds the last <see cref="PathCapacity"/>).</summary>
        public uint PathTotal;
        /// <summary>⭐ CE-4828 (APPENDED) — where the figure went: ground XY (m) while it lived, one sample when first met, then one per <see cref="PathStepMetres"/> moved, at most <see cref="PathHz"/>. Read through <see cref="PathCount"/> / <see cref="PathAt"/>.</summary>
        public PathSamples Path;

        public readonly bool Seen => FirstSeenAt.Seconds >= 0d;
        public readonly bool Down => DownAt.Seconds >= 0d;

        /// <summary>⭐ FC-6 — the <paramref name="i"/>-th window (0 = oldest).</summary>
        public readonly ExposureWindow ExposureAt(int i) => Unsafe.Add(ref Unsafe.As<ExposureWindows, ExposureWindow>(ref Unsafe.AsRef(in Exposure)), i);

        /// <summary>⭐ FC-6 — is the newest window still open (the figure is visible now)?</summary>
        public readonly bool ExposureOpen => ExposureCount > 0 && ExposureAt(ExposureCount - 1).To.Seconds < 0d;

        /// <summary>⭐ FC-6 — updates the windows for this tick: <paramref name="visible"/> and none open ⇒ a new window opens at <paramref name="now"/> (while there is room); not visible and one open ⇒ it closes at <paramref name="now"/>.</summary>
        public void UpdateExposure(bool visible, double now)
        {
            bool open = ExposureOpen;
            if (visible && !open && ExposureCount < ExposureCapacity)
            {
                Unsafe.Add(ref Unsafe.As<ExposureWindows, ExposureWindow>(ref Exposure), ExposureCount) = new ExposureWindow { From = (SimInstant)now, To = (SimInstant)None };
                ExposureCount++;
            }
            else if (!visible && open)
                Unsafe.Add(ref Unsafe.As<ExposureWindows, ExposureWindow>(ref Exposure), ExposureCount - 1).To = (SimInstant)now;
        }

        /// <summary>⭐ FC-6 (B-6) — rebuilds the windows from the wire (the copy reads as the original).</summary>
        public void SetExposure(ReadOnlySpan<double> from, ReadOnlySpan<double> to)
        {
            int n = Math.Min(Math.Min(from.Length, to.Length), ExposureCapacity);
            ExposureCount = (byte)n;
            ref var w = ref Unsafe.As<ExposureWindows, ExposureWindow>(ref Exposure);
            for (int i = 0; i < n; i++) Unsafe.Add(ref w, i) = new ExposureWindow { From = (SimInstant)from[i], To = (SimInstant)to[i] };
        }

        /// <summary>⭐ FC-8 — the samples the ring holds now (0…<see cref="TrackCapacity"/>).</summary>
        public readonly int TrackCount => Math.Min((int)TrackTotal, TrackCapacity);

        /// <summary>⭐ FC-8 — the <paramref name="i"/>-th OLDEST retained sample (0 = oldest).</summary>
        public readonly TrackSample TrackAt(int i)
        {
            int n = TrackCount;
            int first = TrackTotal > TrackCapacity ? (int)(TrackTotal % TrackCapacity) : 0;
            return System.Runtime.CompilerServices.Unsafe.Add(ref System.Runtime.CompilerServices.Unsafe.As<TrackSamples, TrackSample>(ref System.Runtime.CompilerServices.Unsafe.AsRef(in Track)), (first + i) % TrackCapacity);
        }

        /// <summary>⭐ FC-8 — appends a sample (<paramref name="mrad"/>: milliradians, clamped to ±3276.7); the oldest is overwritten when the ring is full. </summary>
        public void AddTrack(double at, float mrad)
        {
            int slot = (int)(TrackTotal % TrackCapacity);
            float v = float.IsNaN(mrad) ? 0f : MathF.Round(Math.Clamp(mrad, -3276.7f, 3276.7f) * 10f);
            System.Runtime.CompilerServices.Unsafe.Add(ref System.Runtime.CompilerServices.Unsafe.As<TrackSamples, TrackSample>(ref Track), slot) = new TrackSample { At = (float)at, Mrad10 = (short)v };
            TrackTotal++;
        }

        /// <summary>⭐ FC-8 (B-6) — rebuilds the ring from what the wire carried: <paramref name="total"/> samples ever taken, the retained ones oldest first. A copy then reads exactly as its original (<see cref="TrackCount"/>, <see cref="TrackAt"/>).</summary>
        public void SetTrack(uint total, ReadOnlySpan<float> at, ReadOnlySpan<short> mrad10)
        {
            int n = Math.Min(Math.Min(at.Length, mrad10.Length), TrackCapacity);
            TrackTotal = Math.Max(total, (uint)n);
            int first = (int)((TrackTotal - (uint)n) % TrackCapacity);   // the slot the oldest retained sample sits in
            ref var ring = ref Unsafe.As<TrackSamples, TrackSample>(ref Track);
            for (int i = 0; i < n; i++) Unsafe.Add(ref ring, (first + i) % TrackCapacity) = new TrackSample { At = at[i], Mrad10 = mrad10[i] };
        }

        /// <summary>⭐ CE-4828 — the path samples the ring holds now (0…<see cref="PathCapacity"/>).</summary>
        public readonly int PathCount => Math.Min((int)PathTotal, PathCapacity);

        /// <summary>⭐ CE-4828 — the <paramref name="i"/>-th OLDEST retained path sample (0 = oldest).</summary>
        public readonly PathSample PathAt(int i)
        {
            int first = PathTotal > PathCapacity ? (int)(PathTotal % PathCapacity) : 0;
            return Unsafe.Add(ref Unsafe.As<PathSamples, PathSample>(ref Unsafe.AsRef(in Path)), (first + i) % PathCapacity);
        }

        /// <summary>⭐ CE-4828 — appends a path sample; the oldest is overwritten when the ring is full.</summary>
        public void AddPath(double at, float x, float y)
        {
            int slot = (int)(PathTotal % PathCapacity);
            Unsafe.Add(ref Unsafe.As<PathSamples, PathSample>(ref Path), slot) = new PathSample { At = (float)at, X = x, Y = y };
            PathTotal++;
        }

        /// <summary>⭐ CE-4828 — appends a path sample when the figure has none yet, or when it moved <see cref="PathStepMetres"/> from the newest one and the newest is at least 1 / <see cref="PathHz"/> s old. Returns whether one was written. 0 B.</summary>
        public bool TryAddPath(double now, float x, float y)
        {
            if (PathTotal > 0)
            {
                var last = PathAt(PathCount - 1);
                if (now - last.At < 1d / PathHz) return false;
                float dx = x - last.X, dy = y - last.Y;
                if (dx * dx + dy * dy < PathStepMetres * PathStepMetres) return false;
            }
            AddPath(now, x, y);
            return true;
        }

        /// <summary>⭐ CE-4828 — rebuilds the ring from what the wire carried: <paramref name="total"/> samples ever taken, the retained ones oldest first (as <see cref="SetTrack"/>).</summary>
        public void SetPath(uint total, ReadOnlySpan<float> at, ReadOnlySpan<float> x, ReadOnlySpan<float> y)
        {
            int n = Math.Min(Math.Min(at.Length, x.Length), Math.Min(y.Length, PathCapacity));
            PathTotal = Math.Max(total, (uint)n);
            int first = (int)((PathTotal - (uint)n) % PathCapacity);
            ref var ring = ref Unsafe.As<PathSamples, PathSample>(ref Path);
            for (int i = 0; i < n; i++) Unsafe.Add(ref ring, (first + i) % PathCapacity) = new PathSample { At = at[i], X = x[i], Y = y[i] };
        }

        /// <summary>⭐ FC-8 — the mean of the retained samples in mrad (0 when none).</summary>
        public readonly float MeanTrackMrad()
        {
            int n = TrackCount;
            if (n == 0) return 0f;
            double sum = 0d;
            for (int i = 0; i < n; i++) sum += TrackAt(i).Mrad10;
            return (float)(sum / n / 10d);
        }
    }
}

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ §24 EO-3…EO-5 — the ONE writer of <see cref="EngagementFigure"/>: serial, in the BRAIN's Simulation (⭐ CE-3533, §26 D-1: <c>CgfLogicPack</c>, after the sensors — training logic never runs on the muscle). For each trainee man (<c>TraineeOf</c>) it meets the figures of his lane
    /// (<see cref="Engagement.Figures(EntityRepository, int, Entity, List{Entity}, bool)"/>): the FIRST tick a figure is met a row is created (name, site, <c>NoShoot</c>) — LIVE, so it exists long before any close and cannot race the removal — and
    /// stamped on the same tick if he is already seen; after that, each tick, the row gets <c>FirstSeenAt</c> the first tick the trainee sees him (<see cref="SightNow.Sees"/>; no sight model ⇒ from his first tick) and <c>DownAt</c> the first
    /// tick he is alive and no longer a fighter. A trainee's own men and the men of his own SIDE get no row (they are no one's target). 0 B in a steady tick: cached queries, reused buffers, no LINQ. Does nothing while a replay is shown.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class EngagementFigureSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;

        /// <param name="gateOnAuthority">⭐ CE-3533 — the brain pack's one execution gate: when set, only the node owning a trainee makes and stamps his rows.</param>
        public EngagementFigureSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        [Fdp.Core.FrameScratch("filled by Engagement.Figures (which clears it) before each use")]
        private readonly List<Entity> _figures = new();      // grown, never shrunk
        [Fdp.Core.FrameScratch("cleared and filled at the top of every run")]
        private readonly List<Entity> _trainees = new();
        private readonly List<int> _traineeSites = new();
        [Fdp.Core.FrameScratch("cleared before the meet pass fills it")]
        private readonly List<Entity> _newFigures = new();
        [Fdp.Core.FrameScratch("cleared before the meet pass fills it")]
        private readonly List<Entity> _newTrainees = new();
        [Fdp.Core.FrameScratch("cleared and filled from the rows every run")]
        private readonly HashSet<Entity> _known = new();
        [Fdp.Core.FrameScratch("cleared and filled from the rows every run")]
        private readonly Dictionary<Entity, Entity> _rowOf = new();   // ⭐ FC-8 — figure → its row, rebuilt each tick (grown, never shrunk)
        [Fdp.Core.FrameScratch("cleared and filled with the trainees every run")]
        private readonly List<Entity> _traineeConsole = new();      // ⭐ FC-6 — per trainee (the same index): the fire-control device he operates, else Null
        private readonly List<Fdp.Toolkit.World.TraceCrossing> _crossings = new();   // ⭐ FC-6 — SightTrace's scratch
        private float _dt;                                          // ⭐ CE-4810 G-4b — this tick's sim dt (SampleMuzzle)
        private double _nextTrack;                                   // ⭐ FC-8 — the sim time of the next tracking sample (4 Hz)
        private EntityRepository? _queryWorld;
        private EntityQuery? _traineeQuery, _rowQuery, _consoleQuery, _rifleQuery;   // ⭐ CE-4810 G4-2 — _rifleQuery: the rifle devices (the second tracking source)

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<EngagementFigure>() || !repo.IsComponentTypeRegistered<Hrot.Common.TraineeOf>()) return;
            if (!ReferenceEquals(repo, _queryWorld) || _traineeQuery is null || _rowQuery is null)
            {
                _queryWorld = repo;
                _traineeQuery = repo.Query().With<Hrot.Common.TraineeOf>().With<SimTransform>().Build();
                _rowQuery = repo.Query().With<EngagementFigure>().Build();
                _consoleQuery = repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.FireControl>() ? repo.Query().With<Fdp.Toolkit.Behavior.Devices.FireControl>().Build() : null;
                _rifleQuery = repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>() ? repo.Query().With<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>().Build() : null;
            }
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            _dt = deltaTime;

            _trainees.Clear(); _traineeSites.Clear();
            foreach (var trainee in _traineeQuery)
                if (repo.IsAlive(trainee) && (!_gateOnAuthority || Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, trainee))) { _trainees.Add(trainee); _traineeSites.Add(repo.GetComponentRO<Hrot.Common.TraineeOf>(trainee).Site.NetworkId); }
            if (_trainees.Count == 0) return;
            _traineeConsole.Clear();
            for (int t = 0; t < _trainees.Count; t++) _traineeConsole.Add(Entity.Null);
            if (_consoleQuery is not null)
                foreach (var console in _consoleQuery)
                {
                    int t = _trainees.IndexOf(Fdp.Toolkit.Behavior.Devices.DeviceOperators.OperatorOf(repo, console));
                    if (t >= 0) _traineeConsole[t] = console;
                }

            // ── 1) who already has a row ───────────────────────────────────────────────────────────────────────────────────────────────────
            _known.Clear(); _rowOf.Clear();
            foreach (var row in _rowQuery) { var fig = repo.GetComponentRO<EngagementFigure>(row).Figure; _known.Add(fig); if (!fig.IsNull) _rowOf[fig] = row; }

            // ── 2) meet the lane's figures: a row for each new one ────────────────────────────────────────────────────────────────────────────
            _newFigures.Clear(); _newTrainees.Clear();
            for (int t = 0; t < _trainees.Count; t++)
            {
                var trainee = _trainees[t];
                if (Engagement.Figures(repo, _traineeSites[t], trainee, _figures) == 0) continue;
                for (int i = 0; i < _figures.Count; i++)
                {
                    var f = _figures[i];
                    if (repo.HasComponent<Hrot.Common.TraineeOf>(f) || _known.Contains(f) || SameSide(repo, trainee, f)) continue;   // his own men and side are no one's target; one row per figure
                    _known.Add(f); _newFigures.Add(f); _newTrainees.Add(trainee);
                }
            }
            for (int i = 0; i < _newFigures.Count; i++)
            {
                var f = _newFigures[i]; var trainee = _newTrainees[i];
                var row = new EngagementFigure
                {
                    Figure = f, Site = SiteOf(repo, trainee), NoShoot = Engagement.IsNoShoot(repo, f) ? (byte)1 : (byte)0,
                    Kind = Engagement.IsVehicleFigure(repo, f) ? EngagementFigure.KindVehicle : EngagementFigure.KindMan,   // ⭐ CE-4828 — decided once, like NoShoot
                    FirstSeenAt = (SimInstant)(SightNow.Sees(repo, trainee, f) ? now : EngagementFigure.None), DownAt = (SimInstant)EngagementFigure.None,
                };
                if (repo.IsComponentTypeRegistered<EpisodeTag>() && repo.HasComponent<EpisodeTag>(f)) row.Episode = repo.GetComponentRO<EpisodeTag>(f).EpisodeId;   // §25 BR-7: the run he was met in
                if (repo.HasComponent<EntityInfo>(f)) row.Name = new FixedString32(repo.GetComponentRO<EntityInfo>(f).Name.ToString());
                var e = repo.CreateEntity();
                repo.AddComponent(e, row);   // an entity of its own, untagged: the course's removal does not reach it
            }

            // ── 3) stamp: seen, down — each once ───────────────────────────────────────────────────────────────────────────────────────────
            foreach (var rowEntity in _rowQuery)
            {
                ref var r = ref repo.GetComponentRW<EngagementFigure>(rowEntity);
                if (r.Figure.IsNull || !repo.IsAlive(r.Figure)) { if (r.OriginNode == 0) r.UpdateExposure(false, now); continue; }   // gone: a row with no DownAt was removed, not downed; an open window ends with the course
                // ⭐ FC-6 — seen by a trainee of his lane: through the optic of the fire-control device he operates, else with his own eye (the ONE seam; a console figure's FirstSeenAt is its first window's From)
                bool seen = false;
                for (int t = 0; t < _trainees.Count && !seen; t++)
                    if (_traineeSites[t] == r.Site) seen = _traineeConsole[t].IsNull ? SightNow.Sees(repo, _trainees[t], r.Figure) : Engagement.SeenFromOptic(repo, _traineeConsole[t], r.Figure, _crossings);
                if (!r.Seen && seen) r.FirstSeenAt = (SimInstant)now;
                if (!r.Down && Engagement.IsDown(repo, r.Figure))   // ⭐ FC-4 — a man: out of the fight; a vehicle: disabled (CombatLife.IsDisabled)
                {
                    double since = repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(r.Figure) ? repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(r.Figure).StateSince : 0d;
                    r.DownAt = (SimInstant)(since > 0d && since <= now ? since : now);   // the time of the change (Health.StateSince), not of its being noticed — E-2's rule
                }
                if (r.OriginNode == 0) r.UpdateExposure(seen && !r.Down, now);   // ⭐ FC-6 — the windows: a figure that is down is no longer exposed
                if (r.OriginNode == 0 && repo.HasComponent<SimTransform>(r.Figure))   // ⭐ CE-4828 — the path: ground XY, a sample when first met and then per PathStepMetres moved, at most PathHz (0 B)
                {
                    var pos = repo.GetComponentRO<SimTransform>(r.Figure).Position;
                    r.TryAddPath(now, pos.X, pos.Y);
                }
            }

            // ── 4) ⭐ FC-8 — the tracking ring: a held trigger on a fire-control device, sampled at 4 Hz ─────────────────────────────────────────
            SampleTracking(repo, now);
            SampleMuzzle(repo);   // ⭐ CE-4810 G-4b — muzzle safety, every tick
        }

        /// <summary>
        /// ⭐ FC-8 (CE-4824; DESIGN_Fire_Control_Training §3) — the TRACKING sampler: at <see cref="EngagementFigure.TrackHz"/>, for each trainee who OPERATES a fire-control device (<c>DeviceOperators.OperatorOf</c>) whose
        /// trigger is held (<c>FireControl.Trigger</c> = 1), the angle between the device's laid direction (<c>LayDir</c>, from its sight line's origin) and the line to the plane centre of the figure of his lane that lies nearest the lay
        /// within <see cref="TrackConeDegrees"/> — into that figure's ROW (<see cref="EngagementFigure.AddTrack"/>). Serial, on the brain (the device's state is replicated here); 0 B: cached queries, the figure → row map, no closure.
        /// </summary>
        private void SampleTracking(EntityRepository repo, double now)
        {
            double slot = 1d / EngagementFigure.TrackHz;
            if (now < _nextTrack - slot) _nextTrack = 0d;   // ⭐ CE-18089 — the clock went back (a second Preview, a repeated attempt): sample again at once
            if ((_consoleQuery is null && _rifleQuery is null) || now < _nextTrack) return;
            _nextTrack = _nextTrack <= 0d || now - _nextTrack > 4d * slot ? now + slot : _nextTrack + slot;   // anchored on its own slots (no drift: 4 Hz, not 1 / (4 Hz rounded up to the tick)); far behind (a pause, a seek) ⇒ restart
            if (_consoleQuery is not null)
                foreach (var console in _consoleQuery)
                {
                    ref readonly var fc = ref repo.GetComponentRO<Fdp.Toolkit.Behavior.Devices.FireControl>(console);
                    if (fc.Trigger == 0 || fc.LayDir.LengthSquared() < 0.5f) continue;
                    var op = Fdp.Toolkit.Behavior.Devices.DeviceOperators.OperatorOf(repo, console);
                    if (op.IsNull) continue;
                    int t = _trainees.IndexOf(op);
                    if (t < 0) continue;
                    Vector3 origin = fc.GuideDir.LengthSquared() >= 0.5f ? fc.GuideOrigin : repo.HasComponent<SimTransform>(console) ? repo.GetComponentRO<SimTransform>(console).Position : default;
                    AddTrackSample(repo, now, t, op, origin, Vector3.Normalize(fc.LayDir));
                }
            // ⭐ CE-4810 G4-2 (§27) — the RIFLE source: a rifle device a trainee operates, OFF SAFE, its bore laid on a figure of his lane. ⚠ Not the console's "trigger held": a single-shot press lasts one tick, so the
            //   rifle samples while it is off safe and laid on a figure — the hold the shooter tracks with. The same ring, the same pick (AddTrackSample): ⛔ no second measure.
            if (_rifleQuery is not null)
                foreach (var rifle in _rifleQuery)
                {
                    if (repo.GetComponentRO<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>(rifle).Mode == Fdp.Toolkit.Behavior.Devices.RifleModes.Safe) continue;
                    var op = Fdp.Toolkit.Behavior.Devices.DeviceOperators.OperatorOf(repo, rifle);
                    if (op.IsNull) continue;
                    int t = _trainees.IndexOf(op);
                    if (t < 0) continue;
                    if (!Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(repo, rifle, out var origin, out var rotation)) continue;
                    var bore = Vector3.Transform(Vector3.UnitX, rotation);
                    if (bore.LengthSquared() < 0.5f) continue;
                    AddTrackSample(repo, now, t, op, origin, Vector3.Normalize(bore));
                }
        }

        /// <summary>⭐ CE-4810 G-4b (§28 G4b-4) — the bore line may pass this close to a friendly's torso centre (m) …</summary>
        public const float SweepRadiusM = 0.5f;
        /// <summary>… within this range (m) before it counts as sweeping him.</summary>
        public const float SweepRangeM = 50f;

        /// <summary>
        /// ⭐⭐ CE-4810 G-4b (§28 G4b-4) — MUZZLE SAFETY, every tick: for each trainee with a rifle device (<c>RifleDevices.Of</c>), the bore line (<c>DevicePoses.TryWorld</c> — the SAME bore AddTrackSample uses; ANY mode) against the torso centre
        /// (<c>FigurePlane.TorsoCentre</c> — the SAME helper) of each FRIENDLY man of his lane (his side, never himself, never another trainee's own man): within <see cref="SweepRadiusM"/> of the line and at 0 &lt; along ≤ <see cref="SweepRangeM"/> ⇒
        /// <see cref="MuzzleSweep.Seconds"/> += dt, a new <see cref="MuzzleSweep.Count"/> on each entry. Serial, brain; 0 B (cached query, the shared figure list, no closure).
        /// </summary>
        private void SampleMuzzle(EntityRepository repo)
        {
            if (!repo.IsComponentTypeRegistered<MuzzleSweep>() || _rifleQuery is null) return;
            foreach (var rifle in _rifleQuery)   // ⭐ the SAME rifle pick as the tracking source (a trainee's operated rifle device) — any mode
            {
                var man = Fdp.Toolkit.Behavior.Devices.DeviceOperators.OperatorOf(repo, rifle);
                if (man.IsNull) continue;
                int t = _trainees.IndexOf(man);
                if (t < 0 || !Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(repo, rifle, out var origin, out var rotation)) continue;
                var bore = Vector3.Transform(Vector3.UnitX, rotation);
                if (bore.LengthSquared() < 0.5f) continue;
                bore = Vector3.Normalize(bore);
                bool sweeping = false;
                if (Engagement.Figures(repo, _traineeSites[t], man, _figures, includeDown: false) > 0)
                    for (int i = 0; i < _figures.Count && !sweeping; i++)
                    {
                        var f = _figures[i];
                        if (!SameSide(repo, man, f) || !FigurePlane.TorsoCentre(repo, f, out var c)) continue;
                        var to = c - origin;
                        float along = Vector3.Dot(to, bore);
                        if (along <= 0f || along > SweepRangeM) continue;
                        if ((to - bore * along).Length() <= SweepRadiusM) sweeping = true;
                    }
                if (!repo.HasComponent<MuzzleSweep>(man))
                {
                    // created WITH its value, and on the FIRST tick he has a rifle (not at the first sweep): a measure reads it across entities in the brain phase from the last-tick view, and a component
                    // added this frame is not in that view (measured: mk-combat-check-nogo threw under HROT_READ_CHECK=1 at the first sweep)
                    repo.AddComponent(man, sweeping ? new MuzzleSweep { Seconds = _dt, Count = 1, Sweeping = 1 } : default(MuzzleSweep));
                    continue;
                }
                ref var ms = ref repo.GetComponentRW<MuzzleSweep>(man);
                if (sweeping) { ms.Seconds += _dt; if (ms.Sweeping == 0) ms.Count++; ms.Sweeping = 1; }
                else if (ms.Sweeping != 0) ms.Sweeping = 0;
            }
        }


        /// <summary>⭐ FC-8 / G4-2 — ONE tracking pick for both sources: the figure of trainee <paramref name="t"/>'s lane nearest the line (<paramref name="origin"/>, <paramref name="dir"/>) within <see cref="TrackConeDegrees"/>
        /// gets one sample (the angle to his torso centre, mrad) in its row. 0 B.</summary>
        private void AddTrackSample(EntityRepository repo, double now, int t, Entity op, Vector3 origin, Vector3 dir)
        {
            if (Engagement.Figures(repo, _traineeSites[t], op, _figures) == 0) return;
            float bestCos = MathF.Cos(TrackConeDegrees * MathF.PI / 180f); Entity best = Entity.Null;
            for (int i = 0; i < _figures.Count; i++)
            {
                if (!_rowOf.ContainsKey(_figures[i]) || !FigurePlane.TorsoCentre(repo, _figures[i], out var c)) continue;
                var to = c - origin; float len = to.Length();
                if (len < 1e-3f) continue;
                float cos = Vector3.Dot(dir, to / len);
                if (cos > bestCos) { bestCos = cos; best = _figures[i]; }
            }
            if (best.IsNull) return;
            ref var row = ref repo.GetComponentRW<EngagementFigure>(_rowOf[best]);
            row.AddTrack(now, MathF.Acos(Math.Clamp(bestCos, -1f, 1f)) * 1000f);
        }

        /// <summary>⭐ FC-8 — the cone around the laid direction a figure must lie in to be the one being tracked: twice the shot's miss cone (<see cref="AimedShotSystem.MissConeDegrees"/>) — a lag above the miss cone is the very error the measure shows, so it must still be sampled.</summary>
        public const float TrackConeDegrees = 2f * AimedShotSystem.MissConeDegrees;

        private static int SiteOf(EntityRepository repo, Entity trainee) => repo.GetComponentRO<Hrot.Common.TraineeOf>(trainee).Site.NetworkId;

        private static bool SameSide(EntityRepository repo, Entity trainee, Entity f)
            => repo.HasComponent<EntityInfo>(trainee) && repo.HasComponent<EntityInfo>(f) && repo.GetComponentRO<EntityInfo>(trainee).ForceId == repo.GetComponentRO<EntityInfo>(f).ForceId;
    }
}
