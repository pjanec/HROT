using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6.2 F-2) — a FILTER for places a man can put a hose's water INTO a room from:
    /// the stream from the candidate's nozzle (<see cref="NozzleHeight"/> over the ground) to the context point (slot 1, the room's fire) is traced as the water flies
    /// (<see cref="Fdp.Toolkit.Combat.LiquidStreams.Trace"/>, the one law, through the world's live doors and openings) and the candidate is kept only when it lands INSIDE
    /// the aim's own building AND room (<see cref="Fdp.Toolkit.Combat.LiquidStreams.Classify"/>). 📐 Why the room and not the wall: water douses only the spots on its own side
    /// of the walls (<c>FireDousing.SameSide</c>) — on the outside wall it puts nothing out. Beyond the stream's reach it falls short and the candidate is rejected the same way.
    /// The brain never reads the building (R-2037): this runs where the query is solved. No allocation.
    /// </summary>
    public sealed class StreamLandsInsideTest : IEqsTest, IEqsCostWeight
    {
        /// <summary>Where the water leaves the hands (m over the ground) — the firefighter's muzzle height (TKB 1117: 1.05 m).</summary>
        public float NozzleHeight { get; set; } = 1.05f;
        /// <summary>The stream's speed (m/s) — the hand line's (munition 6081: 20 m/s).</summary>
        public float StreamSpeed { get; set; } = 20f;

        /// <inheritdoc/>
        public int CostPerCandidate => EqsCost.Sight * 16;   // four arcs (the margin, below), their pieces each a sight line
        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterExpensive;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            var terrain = view is EntityRepository repo && repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            if (!EqsContext.AnchorPosition(view, observer, sensor, 1, out var aim) || terrain == null || terrain.Buildings.Count == 0) { RejectAll(candidates); return; }
            int building = BuildingLayoutCache.BuildingAt(terrain, new Vector2(aim.X, aim.Y), aim.Z);
            if (building < 0) { RejectAll(candidates); return; }
            int room = BuildingFires.RoomOf(BuildingLayoutCache.Of(terrain, building), aim + new Vector3(0f, 0f, 1f));
            var sight = EqsTerrainSight.Sight(view, null);
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                if (!ReachesWithMargin(terrain, sight, new Vector3(c.PositionX, c.PositionY, c.PositionZ), aim, building, room, NozzleHeight, StreamSpeed)) c.EntityId = -1;
            }
        }

        /// <summary>⭐ The one rule: the stream from <paramref name="feet"/> (+ the nozzle) to <paramref name="aim"/> lands inside <paramref name="building"/>, in <paramref name="room"/>
        /// (−1 = any room of it). A man standing INSIDE that building is never a hose stand (the realism rule: never inside a burning house).</summary>
        public static bool Reaches(TerrainWorld terrain, ILosService? sight, Vector3 feet, Vector3 aim, int building, int room, float nozzleHeight, float speed)
        {
            if (BuildingLayoutCache.BuildingAt(terrain, new Vector2(feet.X, feet.Y), feet.Z + 1f) == building) return false;
            var t = Fdp.Toolkit.Combat.LiquidStreams.Trace(feet + new Vector3(0f, 0f, nozzleHeight), aim, speed, sight);
            var landed = Fdp.Toolkit.Combat.LiquidStreams.Classify(terrain, t.Landing, t.Stopped, t.Beyond, out int b, out int r);
            return landed == Fdp.Toolkit.Combat.StreamLanding.Inside && b == building && (room < 0 || r == room);
        }

        /// <summary>How far ahead of the feet the water may really leave (m) — the barrel reach (<c>ShotOrigin.From</c>: the muzzle comes from the man's pose, ~0.6 m forward).</summary>
        public const float BarrelReachM = 0.6f;
        /// <summary>How far to either side the stream must still get in (m) — so a pass on the very edge of a door or window does not count.</summary>
        public const float SideMarginM = 0.25f;

        /// <summary>
        /// ⭐ <see cref="Reaches"/> with a MARGIN: the stream must land inside from the nozzle over the feet AND from the barrel reach ahead (<see cref="BarrelReachM"/>, toward
        /// the aim), each shifted <see cref="SideMarginM"/> to either side. 📌 CE-2615, measured on ff-one-fireman: one trace from the feet slipped through the opening's edge
        /// while the real stream, leaving the muzzle 0.6 m ahead, hit the wall beside it — the man sprayed the outside wall for 100 s. No allocation.
        /// </summary>
        public static bool ReachesWithMargin(TerrainWorld terrain, ILosService? sight, Vector3 feet, Vector3 aim, int building, int room, float nozzleHeight, float speed)
        {
            var flat = new Vector2(aim.X - feet.X, aim.Y - feet.Y);
            if (flat.LengthSquared() < 1e-4f) return false;
            flat = Vector2.Normalize(flat);
            var fwd = new Vector3(flat.X, flat.Y, 0f);
            var side = new Vector3(-flat.Y, flat.X, 0f);
            for (int k = 0; k < 4; k++)
            {
                var at = feet + fwd * (k < 2 ? 0f : BarrelReachM) + side * ((k & 1) == 0 ? -SideMarginM : SideMarginM);
                if (!Reaches(terrain, sight, at, aim, building, room, nozzleHeight, speed)) return false;
            }
            return true;
        }

        private static void RejectAll(Span<EqsResult> candidates) { for (int i = 0; i < candidates.Length; i++) candidates[i].EntityId = -1; }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2615</c> (Water_Jets §6.2 F-2) — FIND A HOSE STAND: rings round the burning ROOM (context point, slot 1) out to the sensor's search radius (the hose's reach,
    /// ~18 m asked), kept where the stream lands inside that room (<see cref="StreamLandsInsideTest"/>) and the man can walk (<see cref="NavmeshReachableTest"/>), nearest
    /// him (slot 0) first. ⭐ Never in a fire: <c>FireZones.RejectPositionsInFire</c> runs on every template's answers (<c>EqsQueryTemplate</c>).
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindHoseStand
    {
        public const string AssetId = "6c1b3f0e-2a64-4c5e-9d7f-02615a5e0b01";
        public const uint BlueprintId = 0x02615B01u;
        /// <summary>The ring band (m): not nearer the room than this (a man is not at the window frame), out to the asked radius.</summary>
        public const float InnerMetres = 3f, OuterMetres = 18f;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new DonutGenerator { AnchorSlot = 1, Rings = 4, PointsPerRing = 20, InnerFraction = InnerMetres / OuterMetres },
            FilterExpensive = new IEqsTest[] { new StreamLandsInsideTest(), new NavmeshReachableTest() },
            ScoreCheap      = new IEqsTest[] { new DistanceScoreTest { FromSlot = 0 } },
            MaxCandidates   = 80,
        };
    }
}
