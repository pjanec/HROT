using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Creatures;
using Fdp.Toolkit.Determinism;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Terrain;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Hrot.Map.Common.Components;

namespace Hrot.Core.Animals
{
    /// <summary>
    /// ⭐⭐ <c>CE-4623</c> AB-9 (docs/designs/animals/DESIGN_Animals.md AR-16) — POPULATES each ANIMAL AREA (TKB 712) once, at run start, on the node that
    /// owns it: <see cref="AnimalArea.Count"/> animals of its species placed by its <see cref="AnimalArea.Seed"/> inside its outline (a flock: ONE flock entity of
    /// that many birds), through the ONE creation path in the shape <c>MacroInsertion</c> uses — TRANSIENT (never saved: the scenario keeps only the area), each
    /// GUID DERIVED from the area's GUID and the animal's slot (a replay re-derives the same ids). Then it marks the area <see cref="AnimalAreaPopulated"/> —
    /// recorded, so a restore or a replay NEVER repopulates. The area becomes the HERD entity of a herding species (its own <see cref="HerdState"/> and
    /// <see cref="Home"/>); the <see cref="HerdSystem"/> links the arriving animals to it. ⭐ Every animal's home is the area (its centre and reach,
    /// and ENCLOSED: a pen nothing runs out of). ⭐ <c>CE-13300</c>: an area of kind Civilian populates PEOPLE instead (<see cref="PopulateCivilians"/>).
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class AnimalAreaSystem : IEcsModuleSystem
    {
        /// <summary>The most animals one area asks for (an authoring slip of 60 000 cows stops here).</summary>
        public const int MaxPerArea = 300;

        /// <summary>⭐ <c>CE-13300</c> — the most civilians ALL civilian areas ask for together: the node's civilian ceiling (R-3029, 300 at ≤ 100 ms per frame).</summary>
        public const int MaxCivilians = 300;

        /// <summary>Seeded tries to find a point inside a civilian area's outline before a man is dropped.</summary>
        private const int CivilianPlaceTries = 1000;

        private static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();

        [Fdp.Core.FrameScratch("this run's owned animal areas: cleared and refilled from this frame's world")]
        private readonly List<Entity> _due = new();

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<AnimalArea>() || !repo.IsComponentTypeRegistered<AnimalAreaPopulated>()) return;
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(repo) || !repo.Bus.IsRegisteredManaged<EntityCreationRequest>()) return;
            _due.Clear();
            foreach (var area in repo.Query().With<AnimalArea>().With<SimTransform>().Without<AnimalAreaPopulated>().Build())
                if (repo.HasAuthority(area)) _due.Add(area);
            if (_due.Count == 0) return;
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : repo.SimulationTime;
            for (int i = 0; i < _due.Count; i++) Populate(repo, _due[i], now);
        }

        /// <summary>Asks for one area's animals and marks it populated. Public for the rail.</summary>
        public static int Populate(EntityRepository repo, Entity area, double now)
        {
            var a = repo.GetComponentRO<AnimalArea>(area);
            Vector3 anchor = repo.GetComponentRO<SimTransform>(area).Position;
            IReadOnlyList<Vector2> outline = repo.HasManagedComponent<EditablePolyline>(area)
                ? ((ISimulationView)repo).GetManagedComponentRO<EditablePolyline>(area).Points : Array.Empty<Vector2>();
            Outline(outline, out var centroid, out float radius, out var min, out var max);
            if (a.Kind == AreaPopulationKind.Civilian) return PopulateCivilians(repo, area, in a, anchor, outline, min, max, now);   // ⭐ CE-13300
            var centre = new Vector3(anchor.X + centroid.X, anchor.Y + centroid.Y, anchor.Z);
            var home = new Home { Centre = centre, Radius = HomeRadius(outline, centroid, radius, a.Enclosed != 0), Enclosed = a.Enclosed };   // ⭐ CE-1958 — a pen: the circle INSIDE its outline
            int species = (int)a.Species;
            long type = TkbEntityTypes.Animal_Cattle + species;
            var row = species >= 0 && species < AnimalTkbCatalog.Species.Length ? AnimalTkbCatalog.Species[species] : null;
            bool flock = a.Species == AnimalSpecies.BirdFlock;
            bool herding = row != null && row.Temperament.HerdCohesion > 0f;
            Guid parent = repo.IsComponentTypeRegistered<EntityGuid>() && repo.HasComponent<EntityGuid>(area) ? repo.GetComponentRO<EntityGuid>(area).Value : Guid.Empty;
            int count = flock ? (a.Count > 0 ? 1 : 0) : Math.Min((int)a.Count, MaxPerArea);
            // ⭐ AB-10 — each animal is NAMED after its area ("Pasture 3"; a flock carries the area's name): EntityInfo is a per-spawn value
            //   (EntityInfo.cs — the TKB stamps only a placeholder), and a scenario's checks, the entity list and the film find units by name
            string areaName = repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(area)
                ? repo.GetComponentRO<EntityInfo>(area).Name.ToString() : string.Empty;
            if (areaName.Length == 0) areaName = row?.Name ?? "Animal";
            var rng = SimRng.FromSim(unchecked((int)a.Seed), 0x4629, 0f);
            for (int i = 0; i < count; i++)
            {
                var at = Place(ref rng, outline, min, max, anchor, centre, radius);
                float heading = rng.NextSingle() * 360f;
                var components = new List<object>
                {
                    new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, heading * MathF.PI / 180f) },
                    new EntityGuid(EntityGuidDerivation.Derive(parent, parent == Guid.Empty ? $"animal:{area.Index}:{i}" : $"animal:{i}")),
                    home,
                    new EntityInfo { Name = new FixedString64(flock ? areaName : $"{areaName} {i + 1}"), ForceId = ForceId.Neutral },
                };
                if (flock)
                    components.Add(new FlockState { Count = a.Count, InitialCount = a.Count, Seed = a.Seed, Mode = FlockMode.Perched });
                repo.Bus.PublishManaged(new EntityCreationRequest
                {
                    RequestId = EntityGuidDerivation.Derive(parent, $"animal-request:{area.Index}:{i}"),
                    OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
                    TkbType = (TkbTypeId)type,
                    InitType = ReliableInitType.None,
                    IsTransient = true,   // SR-171 — the scenario keeps the AREA, never its animals
                    InitialComponents = components,
                });
            }
            // the area is the herd: its own home (grazing spots inside it) and its herd state
            if (herding && !flock)
            {
                if (repo.IsComponentTypeRegistered<HerdState>() && !repo.HasComponent<HerdState>(area))
                    repo.AddComponent(area, new HerdState { Species = a.Species });
                if (repo.IsComponentTypeRegistered<Group>() && !repo.HasComponent<Group>(area))   // ⭐ CE-4628 — the herd's header: its centre starts at the area's, the HerdSystem keeps it
                    repo.AddComponent(area, new Group { Kind = GroupKind.Herd, Centre = centre });
                if (repo.IsComponentTypeRegistered<Home>() && !repo.HasComponent<Home>(area)) repo.AddComponent(area, home);
            }
            repo.AddComponent(area, new AnimalAreaPopulated { At = (SimInstant)now });
            return count;
        }

        /// <summary>
        /// ⭐ <c>CE-13300</c> (docs/DESIGN_Scenario_Macros.md §19.7) — a CIVILIAN area: its count of people, types dealt round-robin over the set
        /// <see cref="AnimalArea.Type0"/>..<c>Type3</c>, each INSIDE the outline (a hard constraint: never the circle), transient, neutral, named
        /// "&lt;area&gt; n", with the area's behaviour as a pending <see cref="UnitIntent"/> (the way a seat preset starts a task). One total
        /// cap across all areas (<see cref="MaxCivilians"/>). No herd or flock state. ⛔ Cold: runs once per area.
        /// </summary>
        private static int PopulateCivilians(EntityRepository repo, Entity area, in AnimalArea a, Vector3 anchor, IReadOnlyList<Vector2> outline,
                                             Vector2 min, Vector2 max, double now)
        {
            string areaName = repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(area)
                ? repo.GetComponentRO<EntityInfo>(area).Name.ToString() : string.Empty;
            if (areaName.Length == 0) areaName = "Civilian";
            var types = new List<TkbTypeId>(4);
            if (!a.Type0.IsNone) types.Add(a.Type0);
            if (!a.Type1.IsNone) types.Add(a.Type1);
            if (!a.Type2.IsNone) types.Add(a.Type2);
            if (!a.Type3.IsNone) types.Add(a.Type3);

            // what the areas populated before this one already asked for (recorded state, so a restore counts the same)
            int already = 0;
            foreach (var other in repo.Query().With<AnimalArea>().With<AnimalAreaPopulated>().Build())
            {
                var o = repo.GetComponentRO<AnimalArea>(other);
                if (o.Kind == AreaPopulationKind.Civilian) already += o.Count;
            }
            int count = Math.Min((int)a.Count, Math.Max(0, MaxCivilians - already));
            if (count < a.Count)
                Log.Warn("Population area '{0}': {1} of its {2} civilians dropped — all areas together ask for at most {3} (R-3029).", areaName, a.Count - count, a.Count, MaxCivilians);
            if (types.Count == 0 || outline.Count < 3)
            {
                Log.Warn("Population area '{0}' populates nobody: {1}.", areaName, types.Count == 0 ? "it names no civilian type" : "its outline has fewer than 3 points");
                count = 0;
            }
            string behavior = a.Behavior.ToString();
            if (!a.Preset.IsEmpty)
                Log.Warn("Population area '{0}': no behaviour params presets exist — '{1}' is ignored, the behaviour runs on its defaults.", areaName, a.Preset.ToString());

            Guid parent = repo.IsComponentTypeRegistered<EntityGuid>() && repo.HasComponent<EntityGuid>(area) ? repo.GetComponentRO<EntityGuid>(area).Value : Guid.Empty;
            var rng = SimRng.FromSim(unchecked((int)a.Seed), 0x4629, 0f);
            int asked = 0;
            for (int i = 0; i < count; i++)
            {
                if (!TryPlaceInside(ref rng, outline, min, max, anchor, out var at))
                {
                    Log.Warn("Population area '{0}': no point inside its outline for civilian {1}.", areaName, i + 1);
                    continue;
                }
                float heading = rng.NextSingle() * 360f;
                var components = new List<object>
                {
                    new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, heading * MathF.PI / 180f) },
                    new EntityGuid(EntityGuidDerivation.Derive(parent, parent == Guid.Empty ? $"civilian:{area.Index}:{i}" : $"civilian:{i}")),
                    new EntityInfo { Name = new FixedString64($"{areaName} {i + 1}"), ForceId = ForceId.Neutral },
                };
                // ⭐ CE-13396 (Everyday Calls, E18) — every second woman carries a bag: what a mugger goes for
                if (types[i % types.Count] == (TkbTypeId)TkbEntityTypes.Civilian_AdultFemale && i % 2 == 1)
                    components.Add(new Fdp.Toolkit.Combat.Components.WeaponPosture { HeldItem = Fdp.Toolkit.Combat.Components.HeldItemKind.Bag });
                if (behavior.Length > 0)
                    components.Add(new UnitIntent { Behavior = new IntentSlot { Name = behavior, Params = CivilianParamsFor(behavior, outline, at, anchor), Origin = BehaviorOrigin.Superior } });
                repo.Bus.PublishManaged(new EntityCreationRequest
                {
                    RequestId = EntityGuidDerivation.Derive(parent, $"civilian-request:{area.Index}:{i}"),
                    OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
                    TkbType = types[i % types.Count],
                    InitType = ReliableInitType.None,
                    IsTransient = true,   // SR-171 — the scenario keeps the AREA, never its people
                    InitialComponents = components,
                });
                asked++;
            }
            repo.AddComponent(area, new AnimalAreaPopulated { At = (SimInstant)now });
            return asked;
        }

        /// <summary>⭐ <c>CE-3919</c> — the outline is a HARD constraint for civilians, also once they wander: <c>CivilianHsm</c> wanders within
        /// <c>WanderRadius</c> of its spawn, so each man's radius is at most his distance to the nearest edge (a disc inside the outline; default 12 m).
        /// Another behaviour gets its own defaults. A man who flees a threat still leaves — that is his fear, not his routine.</summary>
        private static string CivilianParamsFor(string behavior, IReadOnlyList<Vector2> outline, Vector3 at, Vector3 anchor)
        {
            if (behavior != "CivilianHsm") return "{}";
            // less the walk's 1 m arrival radius: he stops short of or past his spot by that much
            float radius = Math.Clamp(EdgeDistance(outline, new Vector2(at.X - anchor.X, at.Y - anchor.Y)) - CivilianArrivalM, 0.1f, CivilianWanderRadiusM);
            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{{\"WanderRadius\":{radius:0.00}}}");
        }

        private static float EdgeDistance(IReadOnlyList<Vector2> outline, Vector2 p)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Count], ab = b - a;
                float t = ab.LengthSquared() > 1e-8f ? Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f) : 0f;
                nearest = MathF.Min(nearest, Vector2.Distance(p, a + ab * t));
            }
            return nearest;
        }

        private const float CivilianArrivalM = 1f;

        /// <summary>The wander radius a civilian of an area gets when the outline leaves him room (<c>CivilianHsm</c>'s default).</summary>
        public const float CivilianWanderRadiusM = 12f;

        /// <summary>A seeded point inside the outline (rejection in its box); false when none was found.</summary>
        private static bool TryPlaceInside(ref SimRng rng, IReadOnlyList<Vector2> outline, Vector2 min, Vector2 max, Vector3 anchor, out Vector3 at)
        {
            for (int tries = 0; tries < CivilianPlaceTries; tries++)
            {
                var p = new Vector2(min.X + rng.NextSingle() * (max.X - min.X), min.Y + rng.NextSingle() * (max.Y - min.Y));
                // ⭐ CE-3919 — a step and his arrival radius off the edge while the outline has room (the last half of the tries take any inside point)
                if (PolygonMath.Contains(outline, p) && (tries >= CivilianPlaceTries / 2 || EdgeDistance(outline, p) >= BodyClearanceM)) { at = new Vector3(anchor.X + p.X, anchor.Y + p.Y, anchor.Z); return true; }
            }
            at = default;
            return false;
        }

        private static void Outline(IReadOnlyList<Vector2> pts, out Vector2 centroid, out float radius, out Vector2 min, out Vector2 max)
        {
            centroid = Vector2.Zero; radius = 0f; min = Vector2.Zero; max = Vector2.Zero;
            if (pts.Count == 0) return;
            min = new Vector2(float.MaxValue); max = new Vector2(float.MinValue);
            for (int i = 0; i < pts.Count; i++) { centroid += pts[i]; min = Vector2.Min(min, pts[i]); max = Vector2.Max(max, pts[i]); }
            centroid /= pts.Count;
            for (int i = 0; i < pts.Count; i++) radius = MathF.Max(radius, Vector2.Distance(pts[i], centroid));
        }

        /// <summary>⭐ CE-1958 — the room a body needs between its home circle's edge and the outline: half the longest common body (a cow, 2.2 m) and a step.</summary>
        public const float BodyClearanceM = 1.5f;

        /// <summary>
        /// ⭐ <c>CE-1958</c> — the radius of the HOME circle every choice keeps to (the herd's grazing spot, a member's spot, a pen's flight). An ENCLOSED area
        /// (a pen — its outline is its wall, nothing leaves it, AN-18) gets the largest circle round the outline's centre that stays INSIDE it, less
        /// <see cref="BodyClearanceM"/>. 📌 It was the distance to the farthest VERTEX: for farm-under-fire's 12 m square pen 8.5 m, so a grazing spot in a
        /// corner past the wall sent a pig into it for good. ⭐ An OPEN area keeps that reach — its home is also the animal's GROUND (a guard dog barks at a
        /// man inside it + 15 m and bites one close inside it; 📐 the inner circle shrank ua-animal-guard-dog's 12 × 8 m yard from 7.2 m to 2.5 m and the dog
        /// never bit). An outline of fewer than 3 points, or a concave one whose centre lies outside it, keeps the reach too (at least 5 m).
        /// </summary>
        public static float HomeRadius(IReadOnlyList<Vector2> outline, Vector2 centroid, float farthest, bool enclosed)
        {
            if (!enclosed || outline.Count < 3 || !PolygonMath.Contains(outline, centroid)) return MathF.Max(farthest, 5f);
            float nearest = float.MaxValue;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Count], ab = b - a;
                float t = ab.LengthSquared() > 1e-8f ? Math.Clamp(Vector2.Dot(centroid - a, ab) / ab.LengthSquared(), 0f, 1f) : 0f;
                nearest = MathF.Min(nearest, Vector2.Distance(centroid, a + ab * t));
            }
            return MathF.Max(nearest - BodyClearanceM, 1f);
        }

        /// <summary>A seeded point inside the outline (rejection in its box; a degenerate outline: round its centre).</summary>
        private static Vector3 Place(ref SimRng rng, IReadOnlyList<Vector2> outline, Vector2 min, Vector2 max, Vector3 anchor, Vector3 centre, float radius)
        {
            if (outline.Count >= 3)
                for (int tries = 0; tries < 32; tries++)
                {
                    var p = new Vector2(min.X + rng.NextSingle() * (max.X - min.X), min.Y + rng.NextSingle() * (max.Y - min.Y));
                    if (PolygonMath.Contains(outline, p)) return new Vector3(anchor.X + p.X, anchor.Y + p.Y, anchor.Z);
                }
            float ang = rng.NextSingle() * MathF.Tau, r = MathF.Sqrt(rng.NextSingle()) * MathF.Max(radius, 5f) * 0.8f;
            return new Vector3(centre.X + MathF.Cos(ang) * r, centre.Y + MathF.Sin(ang) * r, centre.Z);
        }
    }
}
