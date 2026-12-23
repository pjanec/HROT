using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Services;

namespace Hrot.Editor.DebugApi
{
    /// <summary>
    /// ⭐ Tuning T-4 — <c>GET /combat/shots?last=&amp;shooter=&amp;target=</c> (📄 docs/DESIGN_Terrain_Combat_Tuning.md §4): the last rounds
    /// with the inputs they were fired with and why each ended — read from the <see cref="ShotLog"/> the combat systems write, never
    /// recomputed. Served where the fire chain runs (SimHost, Editor); a world that never fired says so.
    /// </summary>
    internal static class CombatReport
    {
        /// <summary>
        /// ⭐ §24 EO-3 (CE-4809) — the ENGAGEMENT rows (<c>EngagementFigure</c>): one per figure of a trainee's lane, on an entity of their own, so they are still here after a course stop has removed the figures. <c>seenAt</c> / <c>downAt</c> are null when it has not
        /// happened; <c>alive</c> says whether the figure's entity still stands (false = removed with the course, or dead and gone).
        /// </summary>
        /// <summary>
        /// ⭐ §25 (CE-3519) — the CLOSED <see cref="AimedShot"/> records this node holds, by (originNode, recordSeq): a record made here has <c>originNode</c> 0 (<c>copy</c> false); a brain's copy of the
        /// muscle's carries the muscle's node id. What a split-cluster run reads to show the muscle made the records and the brain holds them (scripts/cluster-verify-split.py).
        /// </summary>
        public static JsonArray RecordRows(EntityRepository world, NetworkEntityMap? map)
        {
            var rows = new JsonArray();
            if (!world.IsComponentTypeRegistered<AimedShot>()) return rows;
            foreach (var e in world.Query().With<AimedShot>().Build())
            {
                ref readonly var r = ref world.GetComponentRO<AimedShot>(e);
                if (r.Open != 0) continue;
                long? target = r.TargetNet != 0 ? r.TargetNet : map != null && !r.Target.IsNull && world.IsAlive(r.Target) && map.TryGetNetworkId(r.Target, out var tid) ? tid : null;
                rows.Add(new JsonObject
                {
                    ["originNode"] = r.OriginNode, ["recordSeq"] = r.RecordSeq, ["copy"] = r.OriginNode != 0, ["target"] = target, ["outcome"] = r.Outcome.ToString(),
                    ["zone"] = r.Zone, ["score"] = r.Score, ["faceX"] = r.FaceX, ["faceY"] = r.FaceY, ["shotIndex"] = r.ShotIndex, ["firedAt"] = System.Math.Round((double)r.FiredAt, 4), ["episode"] = r.Episode.Value.ToString(),
                });
            }
            return rows;
        }

        public static JsonArray FigureRows(EntityRepository world, NetworkEntityMap? map)
        {
            var rows = new JsonArray();
            if (!world.IsComponentTypeRegistered<EngagementFigure>()) return rows;
            foreach (var e in world.Query().With<EngagementFigure>().Build())
            {
                ref readonly var r = ref world.GetComponentRO<EngagementFigure>(e);
                long? id = map != null && !r.Figure.IsNull && world.IsAlive(r.Figure) && map.TryGetNetworkId(r.Figure, out var nid) ? nid : null;
                rows.Add(new JsonObject
                {
                    ["name"] = r.Name.ToString(), ["site"] = r.Site, ["noShoot"] = (int)r.NoShoot, ["alive"] = !r.Figure.IsNull && world.IsAlive(r.Figure), ["figure"] = id,
                    ["seen"] = r.Seen, ["down"] = r.Down, ["seenAt"] = r.Seen ? System.Math.Round((double)r.FirstSeenAt, 4) : null, ["downAt"] = r.Down ? System.Math.Round((double)r.DownAt, 4) : null,
                    // ⭐ FC-S1 (CE-4824) — the exposure windows (FC-6) and the tracking ring (FC-8): how many windows, whether the newest is open, the first's From / To (null while open), the ring's sample count and mean (mrad)
                    ["windows"] = (int)r.ExposureCount, ["windowOpen"] = r.ExposureOpen,
                    ["window1From"] = r.ExposureCount > 0 ? System.Math.Round((double)r.ExposureAt(0).From, 4) : null, ["window1To"] = r.ExposureCount > 0 && r.ExposureAt(0).To.Seconds >= 0d ? System.Math.Round((double)r.ExposureAt(0).To, 4) : null,
                    ["window2From"] = r.ExposureCount > 1 ? System.Math.Round((double)r.ExposureAt(1).From, 4) : null, ["windowGap"] = r.ExposureCount > 1 && r.ExposureAt(0).To.Seconds >= 0d ? System.Math.Round((double)r.ExposureAt(1).From - (double)r.ExposureAt(0).To, 4) : null,   // ⭐ FC-S1 — the second window's start and the gap between the first window's end and it (s)
                    ["trackSamples"] = r.TrackCount, ["trackMeanMrad"] = System.Math.Round(r.MeanTrackMrad(), 3),
                });
            }
            return rows;
        }

        /// <summary>
        /// ⭐ CE-2515 (drone design §9.6) — the drones' SEALED flight segments this node holds, one row per drone (by network id): its name, how many segments, whether their indices are contiguous 0 … n − 1, the points they hold,
        /// and the sim time (s) of the FIRST point carrying each event bit (<c>takeOffAt</c> … <c>gpsBackAt</c>; null = none) — what <c>on: flight</c> reads. A local segment and a copy built from the wire read alike.
        /// </summary>
        public static JsonArray FlightRows(EntityRepository world, NetworkEntityMap? map)
        {
            var rows = new JsonArray();
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.FlightSegment>()) return rows;
            // ⭐ CE-4851 — the POINTS come from THE one reader (FlightLogs.History, sealed records only here: this row describes the records); the scan below only counts the records and checks their indices
            var indices = new SortedDictionary<int, List<int>>();
            foreach (var e in world.Query().With<Fdp.Toolkit.Motion.FlightSegment>().Build())
            {
                var seg = world.GetComponentRO<Fdp.Toolkit.Motion.FlightSegment>(e);
                if (!indices.TryGetValue(seg.DroneNetId, out var l)) indices[seg.DroneNetId] = l = new List<int>();
                l.Add(seg.Index);
            }
            string[] names = { "takeOffAt", "touchdownAt", "linkLostAt", "linkBackAt", "malfunctionStartAt", "malfunctionEndAt", "gpsLostAt", "gpsBackAt" };
            foreach (var (net, idx) in indices)
            {
                idx.Sort();
                var history = new List<(double t, Fdp.Toolkit.Motion.FlightPoint p)>();
                Fdp.Toolkit.Motion.FlightLogs.History(world, net, Entity.Null, history);
                string name = map != null && map.TryGetEntity(net, out var de) && world.IsAlive(de) && world.HasComponent<EntityInfo>(de) ? world.GetComponentRO<EntityInfo>(de).Name.ToString() : "";
                bool contiguous = true;
                for (int i = 0; i < idx.Count; i++) if (idx[i] != i) contiguous = false;
                var row = new JsonObject { ["drone"] = net, ["name"] = name, ["segments"] = idx.Count, ["contiguous"] = contiguous, ["points"] = history.Count,
                                           ["lastIndex"] = idx[^1], ["firstPointTakeOff"] = history.Count > 0 && (history[0].p.Events & Fdp.Toolkit.Motion.FlightLogs.EvTakeOff) != 0 };
                for (int b2 = 0; b2 < names.Length; b2++)
                {
                    double? at = null;
                    for (int i = 0; i < history.Count && at == null; i++) if ((history[i].p.Events & (1 << b2)) != 0) at = System.Math.Round(history[i].t, 4);
                    row[names[b2]] = at;
                }
                // the drone's own link-loss malfunction: when its row started, and how far (ms) the first link-lost POINT is after it — "within one frame of the loss"
                double? started = null;
                if (map != null && map.TryGetEntity(net, out var le) && world.IsAlive(le) && world.IsComponentTypeRegistered<Fdp.Toolkit.Malfunctions.Malfunctions>() && world.HasComponent<Fdp.Toolkit.Malfunctions.Malfunctions>(le))
                {
                    ref readonly var mf = ref world.GetComponentRO<Fdp.Toolkit.Malfunctions.Malfunctions>(le);
                    for (int i = 0; i < Fdp.Toolkit.Malfunctions.Malfunctions.Capacity && started == null; i++)
                        if (mf.Rows[i].Kind == Fdp.Toolkit.Malfunctions.DroneMalfunctions.LinkLoss) started = System.Math.Round(mf.Rows[i].StartedAt, 4);
                }
                row["linkLossStartedAt"] = started;
                // the first link-lost point from (a few frames before) the malfunction row's start on — an earlier one is the radio not being up yet at take-off
                double? lostAfter = null;
                if (started is { } t0)
                    for (int i = 0; i < history.Count && lostAfter == null; i++)
                        if ((history[i].p.Events & Fdp.Toolkit.Motion.FlightLogs.EvLinkLost) != 0 && history[i].t >= t0 - 0.1) lostAfter = history[i].t;
                row["linkLostLagMs"] = started is { } st && lostAfter is { } la ? System.Math.Round((la - st) * 1000d, 1) : null;
                rows.Add(row);
            }
            return rows;
        }

        public static JsonNode Shots(EntityRepository world, NetworkEntityMap? map, int last, int? shooter, int? target)
        {
            var log = ShotLog.Peek(world);
            if (log == null)
                return new JsonObject { ["count"] = 0, ["shots"] = new JsonArray(), ["figures"] = FigureRows(world, map), ["flights"] = FlightRows(world, map), ["records"] = RecordRows(world, map), ["note"] = "no round has been fired on this node (the fire chain runs where combat is composed — SimHost / Editor)" };
            long? Id(Entity e) => map != null && map.TryGetNetworkId(e, out var id) ? id : null;
            var arr = new JsonArray();
            var records = AimedShots(world);   // ⭐ B-3 (CE-4799) — the per-shot records by round (null = none on this node)
            foreach (var s in log.Recent(ShotLog.Capacity))
            {
                if (arr.Count >= last) break;
                if (shooter.HasValue && Id(s.Shooter) != shooter) continue;
                if (target.HasValue && Id(s.Target) != target) continue;
                var face = s.Outcome == ShotOutcome.Hit && s.EndPoint is { } hitAt ? TargetScoring.ScoreAt(world, s.HitEntity, hitAt, s.Aim - s.Muzzle, TargetScoring.BulletRadiusM(world, s.Ammo)) : TargetScoring.Result.NoFace;
                // ⭐ B-3 (§16 B3-8) — when the round has an AimedShot record, zone / score / faceX / faceY come FROM it (ONE source); the B-2 computation above is the fallback for a node without the system
                string? zone = face.OnFace ? face.ZoneName : null; int? score = face.OnFace ? face.Score : null;
                double? faceX = face.HasFace ? System.Math.Round(face.X * 1000d, 1) : null, faceY = face.HasFace ? System.Math.Round(face.Y * 1000d, 1) : null;
                int? trace = null; int? shotIndex = null; long? closest = null; double? reaction = null; uint? exposure = null; int? stance = null; double? steadiness = null; int? hitPart = null; string? markPart = null; double? hitX = null, hitY = null, hitZ = null; double? figureRange = null, figureX = null, figureY = null;
                // ⭐ CE-3533 (marksmanship §26 D-2) — on a split the record is the BRAIN's and this node holds a copy with no round: the shot row finds it by the SHOT (shooter, request, burst index)
                if (records != null && (records.TryGetValue(s.Bullet, out var rec) || (s.RequestId != 0 && TryByShot(world, s.Shooter, s.RequestId, s.BurstIndex, out rec))))
                {
                    trace = rec.Points; shotIndex = rec.ShotIndex; stance = rec.Stance; steadiness = System.Math.Round((double)rec.Steadiness, 3);   // ⭐ P-6 (CE-4813) — the man's stance (0 Standing · 1 Crouched · 2 Prone) and the device's steadiness (mil) at the shot   // ⭐ ui NOTE — which trace point is the round's start line
                    if (rec.ReactionTime >= 0f) { reaction = System.Math.Round((double)rec.ReactionTime, 3); exposure = rec.Exposure; }   // ⭐ B-4 — a shot at a pop-up that was up: the exposure and the reaction time (s)
                    faceX = rec.FaceX; faceY = rec.FaceY;
                    var rf = TargetScoring.FaceOf(world, rec.Target, out _);
                    bool hitFace = rec.Outcome == AimedShotOutcome.Hit && rec.Zone >= -1;
                    zone = hitFace ? (rec.Zone >= 0 && rf != null && rec.Zone < rf.Zones.Count ? rf.Zones[rec.Zone].Name : "") : null;
                    score = hitFace ? rec.Score : null;
                    if (rf == null && !rec.Target.IsNull && (rec.Range > 0f || Engagement.IsMan(world, rec.Target)))   // ⭐ FC-S1 — a figure record carries its Range; a node without the lane's EpisodeTag (the MUSCLE: it is brain-only) cannot tell a lane VEHICLE by IsMan, the record can
                    {
                        // ⭐ E-1 (marksmanship §22) — a record at a FIGURE: zone = the part CLASS (head · torso · limb), its score FigureScoring's; hitPart / markPart / hitX / hitY / hitZ = the HitMarks entry the strike wrote, COPIED onto the record (§24 EO-1), and the part it names
                        //   (pose-free: the debrief draws it on a standard figure); figureRange = Start → his torso centre at the shot (m). A miss keeps zone / score null; its `closest` is the man.
                        faceX = null; faceY = null;
                        zone = rec.Outcome == AimedShotOutcome.Hit ? Engagement.ZoneName(rec.Zone) : null;
                        score = rec.Outcome == AimedShotOutcome.Hit ? rec.Score : null;
                        figureRange = System.Math.Round((double)rec.Range, 3);
                        if (rec.Outcome == AimedShotOutcome.Miss) { figureX = rec.FaceX; figureY = rec.FaceY; }   // ⭐ FC-S1 — a miss's place on the figure's plane (mm, x to the shooter's right, y up, from the plane centre): faceX / faceY stay null for a figure, this is the record's
                        if (rec.HitPart != AimedShot.NoPart)   // ⭐ §24 EO-1 — the strike's mark COPIED onto the record (it outlives the man): the part, and the point inside its unit box
                        {
                            hitPart = rec.HitPart; markPart = Fdp.Toolkit.Physics.BodyParts.PersonPart.NameOf(rec.HitPart);
                            hitX = System.Math.Round(Fdp.Toolkit.Physics.BodyParts.HitMarks.Unquantise(rec.HitX), 4); hitY = System.Math.Round(Fdp.Toolkit.Physics.BodyParts.HitMarks.Unquantise(rec.HitY), 4); hitZ = System.Math.Round(Fdp.Toolkit.Physics.BodyParts.HitMarks.Unquantise(rec.HitZ), 4);
                        }
                    }
                    if (rec.Outcome == AimedShotOutcome.Miss) closest = Id(rec.Target);   // a miss: the face its line passed closest to
                }
                var crossings = new JsonArray();
                foreach (var c in s.Crossings)
                    crossings.Add(new JsonObject
                    {
                        ["kind"] = c.Kind, ["label"] = c.Label, ["material"] = c.Material, ["resistanceMmRha"] = c.ResistanceMmRha,
                        ["roundPenetrationMm"] = c.RoundPenetrationMm, ["chance"] = c.Chance, ["passed"] = c.Passed, ["at"] = V(c.At),
                    });
                arr.Add(new JsonObject
                {
                    ["seq"] = s.Seq, ["tick"] = s.Tick, ["endTick"] = s.Outcome == ShotOutcome.InFlight ? null : s.EndTick,
                    ["shooter"] = Id(s.Shooter), ["target"] = Id(s.Target), ["weaponIndex"] = s.WeaponIndex,
                    ["muzzle"] = V(s.Muzzle), ["aim"] = V(s.Aim),
                    ["range"] = System.MathF.Round(System.Numerics.Vector3.Distance(s.Muzzle, s.Aim), 1),   // ⭐ CE-10002 (RV-15) — the shot's range: muzzle to the aim at launch (m)
                    ["ordinal"] = s.Ordinal, ["sigmaRad"] = s.Sigma, ["deflectionRad"] = s.Deflection,
                    ["burstId"] = s.BurstId, ["burstRounds"] = (int)s.BurstRounds, ["burstIndex"] = (int)s.BurstIndex,   // ⭐ CE-11033 (§5l)
                    ["penetration"] = s.Penetration, ["penetrationSource"] = s.PenetrationSource, ["damage"] = s.Damage,
                    ["outcome"] = s.Outcome.ToString(), ["end"] = s.EndPoint is { } p ? V(p) : null,
                    ["hit"] = s.Outcome == ShotOutcome.Hit ? Id(s.HitEntity) : null,
                    ["arrivingDamage"] = s.Outcome == ShotOutcome.Hit ? s.ArrivingDamage : null,
                    ["arrivingPenetration"] = s.Outcome == ShotOutcome.Hit ? s.ArrivingPenetration : null,
                    ["hitPart"] = s.HitPart, ["hitFace"] = s.HitFace,   // ⭐ CE-3209 — the body part met and the face entered
                    // ⭐ SD-S7 R-1 (devices §3.13g D-192) — a hit on an ARCHERY face: the ring the strike scores (ArcheryScoring.RingAt, the ONE rule — across the round's
                    //   flight); null for any other hit. The rifle device's scenarios judge the zone by it (a bullet does not stick, so ArcheryScore's measure skips it)
                    ["ring"] = s.Outcome == ShotOutcome.Hit && s.EndPoint is { } strike && ArcheryScoring.RingAt(world, s.HitEntity, strike, s.Aim - s.Muzzle, TargetScoring.BulletRadiusM(world, s.Ammo)) is var ring && ring >= 0 ? ring : null,
                    // ⭐ B-2 (CE-4798, B2-6) — a hit on a SCORING FACE: the zone (null = no scoring face, or off the face; "" = on the face, in no zone), its score, and the strike on the face in mm (x the shooter's right, y up)
                    ["zone"] = zone, ["score"] = score, ["faceX"] = faceX, ["faceY"] = faceY,
                    ["stance"] = stance, ["steadiness"] = steadiness, ["hitPart"] = hitPart, ["hitX"] = hitX, ["hitY"] = hitY, ["hitZ"] = hitZ, ["markPart"] = markPart, ["figureRange"] = figureRange, ["figureX"] = figureX, ["figureY"] = figureY, ["trace"] = trace, ["shotIndex"] = shotIndex, ["closest"] = closest, ["reaction"] = reaction, ["exposure"] = exposure,   // ⭐ B-3 — the record's trace points filled (0–15) and, for a MISS, the face the bore line passed closest to (a unit id)
                    // ⭐ CE-2180 — the trip from the brain: raised (brain's synced sim time, null when unknown) → fired here
                    ["raisedAt"] = s.RaisedAt > 0d ? (double)s.RaisedAt : null, ["firedAt"] = (double)s.FiredAt,
                    ["tripSeconds"] = s.RaisedAt > 0d ? (float)(s.FiredAt - s.RaisedAt) : null, ["caughtUpSeconds"] = (float)s.CaughtUpSeconds, ["owedFrames"] = s.OwedFrames, ["caughtUpFrames"] = s.CaughtUpFrames, ["frameDt"] = s.FrameDt,
                    ["crossings"] = crossings,
                });
            }
            return new JsonObject { ["count"] = log.Count, ["returned"] = arr.Count, ["shots"] = arr, ["figures"] = FigureRows(world, map), ["flights"] = FlightRows(world, map), ["records"] = RecordRows(world, map) };
        }

        /// <summary>
        /// ⭐ Buildings Stage 6 (<c>CE-1032</c>, W-10) — <c>GET /combat/detonations?last=</c>: the last bursts with an area effect, as
        /// <c>AreaEffectSystem</c> decided them — the warhead and where its numbers came from, every entity in reach with its stance,
        /// fragment exposure, blast barrier/shadow and the damage each effect did, and the doors breached. Read from the
        /// <see cref="DetonationLog"/>, never recomputed.
        /// </summary>
        public static JsonNode Detonations(EntityRepository world, NetworkEntityMap? map, int last)
        {
            var log = DetonationLog.Peek(world);
            if (log == null)
                return new JsonObject { ["count"] = 0, ["detonations"] = new JsonArray(), ["note"] = "no warhead has burst on this node (the area effect runs where damage is assessed — SimHost / Editor)" };
            long? Id(Entity e) => map != null && map.TryGetNetworkId(e, out var id) ? id : null;
            var arr = new JsonArray();
            foreach (var d in log.Recent(last))
            {
                var effects = new JsonArray();
                foreach (var x in d.Effects)
                    effects.Add(new JsonObject
                    {
                        ["entity"] = Id(x.Entity), ["entityIndex"] = x.Entity.Index, ["stance"] = x.Stance, ["bodyPoints"] = x.BodyPoints,
                        ["distance"] = x.Distance,
                        ["fragmentExposure"] = x.FragmentExposure, ["fragmentFalloff"] = x.FragmentFalloff,
                        ["fragmentArmourChance"] = x.FragmentArmourChance, ["fragmentDamage"] = x.FragmentDamage,
                        ["blastFalloff"] = x.BlastFalloff, ["blastBarrier"] = x.BlastBarrier, ["blastShadow"] = x.BlastShadow,
                        ["blastSusceptibility"] = x.BlastSusceptibility,   // ⭐ R-2019 D-M2
                        ["fragmentHits"] = x.FragmentHits, ["target"] = x.Target.ToString(),   // ⭐ CE-3203
                        ["blastDamage"] = x.BlastDamage, ["totalDamage"] = x.TotalDamage, ["shieldedBy"] = x.ShieldedBy,
                        ["at"] = V(x.At),   // ⭐ CE-3117 — where it stood
                    });
                // ⭐ CE-3117 — every fragment ray the map draws: the body point, how much got through, the first obstacle (or null)
                var rays = new JsonArray();
                foreach (var r in d.Rays)
                    rays.Add(new JsonObject
                    {
                        ["to"] = V(r.To), ["transmission"] = r.Transmission, ["stopAt"] = r.StopAt is { } at ? V(at) : null,
                    });
                var doors = new JsonArray();
                foreach (var k in d.DoorsBreached) doors.Add((JsonNode)k!);
                var breaches = new JsonArray();   // ⭐ CE-3755 — the walls (and vehicle plating, key frame/<id>) this burst breached
                foreach (var b in d.BuildingBreaches) breaches.Add((JsonNode)b!);
                arr.Add(new JsonObject
                {
                    ["seq"] = d.Seq, ["tick"] = d.Tick, ["shooter"] = Id(d.Shooter), ["struck"] = Id(d.Struck), ["burst"] = V(d.Burst),
                    ["ammo"] = d.Ammo, ["warhead"] = d.Warhead, ["warheadSource"] = d.WarheadSource,
                    ["fragmentRadius"] = d.FragmentRadius, ["blastInjuryRadius"] = d.BlastInjuryRadius,
                    ["effects"] = effects, ["doorsBreached"] = doors, ["buildingBreaches"] = breaches, ["rays"] = rays,
                });
            }
            return new JsonObject { ["count"] = log.Count, ["returned"] = arr.Count, ["detonations"] = arr };
        }

        /// <summary>
        /// ⭐ Tuning T-4 — <c>GET /perception/los?observer=&amp;target=</c>: the line of sight between two units as THIS node's perception
        /// decides it — eye and aim heights for the stances used, every terrain crossing with its transmittance, and any entity in
        /// the way. A dry run of the same <see cref="Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy"/> perception composes
        /// (<c>ForLiveWorld</c>), so it cannot disagree with it.
        /// </summary>
        public static JsonNode Los(EntityRepository world, NetworkEntityMap? map, int observer, int target)
        {
            if (map == null || !map.TryGetEntity(observer, out var o) || !world.IsAlive(o))
                return new JsonObject { ["error"] = $"observer {observer} is not a live entity on this node" };
            if (!map.TryGetEntity(target, out var t) || !world.IsAlive(t))
                return new JsonObject { ["error"] = $"target {target} is not a live entity on this node" };
            var strategy = Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.ForLiveWorld(world);
            strategy.BeginBatch(world);
            var x = strategy.Explain(world, o, t);
            var points = new JsonArray();
            foreach (var pt in x.Points)
            {
                var crossed = new JsonArray();
                if (pt.Crossed is { } list)   // ⭐ CE-1035 Q2 — the world query's crossings (along = metres, as before)
                    foreach (var c in list)
                        crossed.Add(new JsonObject
                        {
                            ["along"] = c.T * Vector3.Distance(x.Eye, pt.Aim), ["kind"] = c.Kind, ["label"] = c.Label, ["material"] = c.Material,
                            ["transmittance"] = c.Loss, ["building"] = c.Building, ["storey"] = c.Storey,
                        });
                points.Add(new JsonObject
                {
                    ["height"] = pt.Height, ["aim"] = V(pt.Aim), ["clear"] = pt.Clear, ["verdict"] = pt.Verdict,
                    ["terrainTransmittance"] = pt.TerrainTransmittance, ["crossed"] = crossed,
                    ["blockingEntity"] = pt.BlockingEntity is { } b ? (map.TryGetNetworkId(b, out var bid) ? bid : (long?)null) : null,
                });
            }
            return new JsonObject
            {
                ["observer"] = observer, ["target"] = target, ["visible"] = x.Visible, ["verdict"] = x.Verdict,
                ["eye"] = V(x.Eye), ["eyeHeight"] = x.EyeHeight,
                ["observerStance"] = x.ObserverStance.ToString(), ["targetStance"] = x.TargetStance.ToString(),
                ["threshold"] = Fdp.Toolkit.Terrain.TerrainWorld.SightThreshold, ["points"] = points,
                ["note"] = "The target is SEEN when ANY body point's line is clear (buildings Stage 4). Stances are the LOGICAL stance (the brain's StanceIntent); on a cluster SimHost it arrives with the stance wire (CE-2121 slice 2) — until then Standing.",
            };
        }

        /// <summary>
        /// ⭐ AQ106 L (R-3050) — <c>GET /perception/hearing?listener=&amp;seconds=</c>: every sound near a listener in the last seconds as THIS
        /// node's hearing sensor judges it — heard, or why not, the straight line's loss, the way round (through which doorways and corners) and
        /// where it seems to come from. A dry run of the sensor's own ears and verdict (<c>HearingExplain</c>), so it cannot disagree with it.
        /// </summary>
        public static JsonNode Hearing(EntityRepository world, NetworkEntityMap? map, int listener, double seconds)
        {
            if (map == null || !map.TryGetEntity(listener, out var u) || !world.IsAlive(u))
                return new JsonObject { ["error"] = $"listener {listener} is not a live entity on this node" };
            var list = new List<Fdp.Toolkit.Perception.Sensors.HeardSoundExplanation>();
            if (!Fdp.Toolkit.Perception.Sensors.HearingExplain.TryExplain(world, u, seconds, list, out var why))
                return new JsonObject { ["error"] = why };
            var sounds = new JsonArray();
            int heard = 0;
            foreach (var x in list)
            {
                var v = x.Verdict;
                if (v.Reason == Fdp.Toolkit.Perception.Sensors.HearingReason.Heard) heard++;
                var route = new JsonArray();
                foreach (var p in x.Waypoints) route.Add(V(p));
                long? src = map.TryGetNetworkId(new Entity((int)(x.Source & 0xFFFFFFFF), (ushort)(x.Source >> 32)), out var id) ? id : null;
                sounds.Add(new JsonObject
                {
                    ["source"] = src, ["kind"] = x.Voice ? "Voice" : x.Kind.ToString(),
                    ["class"] = ((Fdp.Toolkit.Tkb.Domain.SoundSourceClass)x.Class).ToString(), ["at"] = V(x.At), ["ageSeconds"] = x.Age,
                    ["carry"] = x.Carry, ["distance"] = v.Distance, ["effectiveCarry"] = v.EffectiveCarry,
                    ["verdict"] = v.Reason.ToString(), ["via"] = v.Route.Via.ToString(), ["heardFrom"] = V(v.Route.HeardFrom),
                    ["straightDb"] = v.Route.StraightDb, ["crossings"] = v.Route.Crossings, ["pathMetres"] = v.Route.PathMetres,
                    ["pathDb"] = v.Route.PathDb, ["openings"] = v.Route.Openings, ["corners"] = v.Route.Corners, ["route"] = route,
                });
            }
            return new JsonObject
            {
                ["listener"] = listener, ["seconds"] = seconds, ["count"] = list.Count, ["heard"] = heard, ["sounds"] = sounds,
                ["note"] = "A dry run of the hearing sensor (AQ106 L): verdict Heard | BeyondItsCarry | BeyondHisEar | WallsOrCorners | HisOwnSide | Silent. via Straight = through the walls (a halving each); Openings = through doors / windows / stairs; AroundBuildings = round the street corners. heardFrom is where it seems to come from (the last opening or corner).",
            };
        }

        /// <summary>⭐ B-3 — the world's <see cref="AimedShot"/> records by their round; null when none exist (the row builder is not a hot path).</summary>
        private static bool TryByShot(EntityRepository world, Entity shooter, uint requestId, byte burstIndex, out AimedShot rec)
        {
            Entity man = Entity.Null; bool manRead = false;
            foreach (var e in world.Query().With<AimedShot>().Build())
            {
                ref readonly var r = ref world.GetComponentRO<AimedShot>(e);
                if (r.RequestId != requestId || r.BurstIndex != burstIndex) continue;
                if (r.Shooter == shooter) { rec = r; return true; }
                // ⭐ CE-3533 — a weapon carries no network id, so a brain's COPY names no shooter here: it is the same shot when it names the man holding this weapon
                if (!r.Shooter.IsNull || r.Man.IsNull) continue;
                if (!manRead) { man = Fdp.Toolkit.Combat.WeaponSystems.ControllerOf(world, shooter); manRead = true; }
                if (!man.IsNull && r.Man == man) { rec = r; return true; }
            }
            rec = default; return false;
        }

        private static Dictionary<Entity, AimedShot>? AimedShots(EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<AimedShot>()) return null;
            Dictionary<Entity, AimedShot>? all = null;
            foreach (var e in world.Query().With<AimedShot>().Build())
            {
                all ??= new Dictionary<Entity, AimedShot>();
                var r = world.GetComponentRO<AimedShot>(e);
                all[r.Round] = r;
            }
            return all;
        }

        private static JsonArray V(Vector3 v) => new(v.X, v.Y, v.Z);
    }
}
