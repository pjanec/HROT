using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3609</c> (C5; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.5a, R7) — a MOVING building's own doors (a cabin's door, a ship's
    /// hatch) are ORDINARY door entities: <see cref="DoorState"/> + <see cref="TerrainObjectKey"/>, keyed <c>"frame/&lt;frame network id&gt;/&lt;door index&gt;"</c> (the index in the
    /// template's local world) — so <c>DoorCommandSystem</c> opens and shuts them, the door egress replicates them and the scenario's door verbs reach them, with no
    /// second door mechanism. ⛔ The world's door table never sees them (<c>TerrainWorld.DoorIndexOf</c> answers −1 for the key).
    /// <para>The readers get them through the frame's pose: <see cref="FramePose.Doors"/>, built here from this view's door entities, handed to the frame's local world
    /// in place of the template's authored states.</para>
    /// </summary>
    public static class FrameDoors
    {
        /// <summary>The key prefix of a frame door.</summary>
        public const string Prefix = "frame/";
        /// <summary>The TKB type of a door entity (= <c>Hrot.Core.MapDefinitions.TkbEntityTypes.Door</c>; pinned equal by a rail).</summary>
        public const long DoorTkbType = 8805;

        /// <summary>The key of door <paramref name="index"/> of the frame whose network id is <paramref name="frameId"/>.</summary>
        public static string KeyOf(int frameId, int index)
            => Prefix + frameId.ToString(CultureInfo.InvariantCulture) + "/" + index.ToString(CultureInfo.InvariantCulture);

        /// <summary>Parses a frame door's key (false for any other key).</summary>
        public static bool TryParse(string key, out int frameId, out int index)
        {
            frameId = 0; index = -1;
            if (key == null || !key.StartsWith(Prefix, StringComparison.Ordinal)) return false;
            int slash = key.IndexOf('/', Prefix.Length);
            return slash > Prefix.Length
                   && int.TryParse(key.AsSpan(Prefix.Length, slash - Prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out frameId)
                   && int.TryParse(key.AsSpan(slash + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out index) && index >= 0;
        }

        private struct Known { public Entity Door; public int Frame; public int Index; }
        [ThreadStatic] private static EntityRepository? t_repo;
        [ThreadStatic] private static long t_structural;
        [ThreadStatic] private static Known[]? t_known;
        [ThreadStatic] private static int t_count;
        [ThreadStatic] private static byte[]? t_scratch;

        /// <summary>The frame doors of <paramref name="repo"/> (re-read only after a structural change: the string keys are parsed then, never per frame).</summary>
        private static void Refresh(EntityRepository repo)
        {
            if (ReferenceEquals(t_repo, repo) && t_structural == repo.StructuralChanges) return;
            t_repo = repo; t_structural = repo.StructuralChanges; t_count = 0;
            if (!repo.IsComponentTypeRegistered<DoorState>()) return;
            foreach (var e in repo.Query().With<DoorState>().WithManaged<TerrainObjectKey>().Build())
            {
                if (!TryParse(repo.GetManagedComponentRO<TerrainObjectKey>(e).Key, out int frame, out int index)) continue;
                var k = t_known ??= new Known[8];
                if (t_count == k.Length) Array.Resize(ref t_known, k.Length * 2);
                t_known![t_count++] = new Known { Door = e, Frame = frame, Index = index };
            }
        }

        /// <summary>True when the frame with network id <paramref name="frameId"/> has door entities in <paramref name="repo"/>.</summary>
        public static bool HasDoors(EntityRepository repo, int frameId)
        {
            Refresh(repo);
            for (int i = 0; i < t_count; i++) if (t_known![i].Frame == frameId) return true;
            return false;
        }

        /// <summary>
        /// The doors of <paramref name="frame"/> (template world <paramref name="local"/>) as <paramref name="view"/> sees them: each door entity's state, else the
        /// authored one; null when the frame has no door entity (the readers then take the authored states). <paramref name="previous"/> is handed back while
        /// nothing changed — no allocation in the steady state (R-2084).
        /// </summary>
        internal static DoorStates? StatesOf(ISimulationView view, Entity frame, TerrainWorld local, DoorStates? previous)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<NetworkIdentity>() || !repo.HasComponent<NetworkIdentity>(frame)) return null;
            int id = repo.GetComponentRO<NetworkIdentity>(frame).Value;
            // ⭐ CE-3609 slice 2 — its BREACHES (its own damage table, frame/<id> records), then its doors
            var damage = BuildingDamageTable.OfFrame(repo, local, id, previous?.Damage);
            Refresh(repo);
            if (t_count == 0 && damage == null) return null;
            int n = local.Doors.Count;
            var a = t_scratch is { } sc && sc.Length == n ? sc : (t_scratch = new byte[n]);
            for (int i = 0; i < n; i++) a[i] = (byte)local.Doors[i].Initial;
            bool any = false;
            for (int k = 0; k < t_count; k++)
            {
                ref readonly var d = ref t_known![k];
                if (d.Frame != id || d.Index >= n || !repo.IsAlive(d.Door) || !repo.HasComponent<DoorState>(d.Door)) continue;
                a[d.Index] = (byte)repo.GetComponentRO<DoorState>(d.Door).State;
                any = true;
            }
            if (!any && damage == null) return null;
            if (previous != null && ReferenceEquals(previous.Damage, damage) && previous.States.SequenceEqual(a)) return previous;
            return DoorStates.OfFrame(a.ToArray(), damage);
        }
    }

    /// <summary>
    /// ⭐ <c>CE-3609</c> (C5) — the node that owns a moving building creates its door entities once (<see cref="FrameDoors"/>), each in the state its template authored,
    /// through the ordinary creation request (a door replicates like any terrain door). Runs on every node; acts only for a frame this node has authority over.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class FrameDoorSpawnSystem : IEcsModuleSystem
    {
        [Fdp.Core.WorldDerived("the frames whose doors this node has asked for; emptied, a frame with door entities is skipped by the HasDoors check")]
        private readonly HashSet<int> _asked = new();
        private EntityQuery? _frames;
        private EntityRepository? _queryFor;
        private int _worldEpoch;

        /// <summary>Door entities requested (diagnostics, tests).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter — read by tests and diagnostics only")]
        public int Requested { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<FramedBuilding>() || !repo.IsComponentTypeRegistered<NetworkIdentity>()
                || !repo.IsComponentTypeRegistered<DoorState>() || !repo.Bus.IsRegisteredManaged<EntityCreationRequest>()
                || !repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } world) return;
            if (!ReferenceEquals(_queryFor, repo)) { _frames = repo.Query().With<FramedBuilding>().With<NetworkIdentity>().With<SimTransform>().Build(); _queryFor = repo; _asked.Clear(); }
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(repo, ref _worldEpoch)) _asked.Clear();
            foreach (var f in _frames!)
            {
                int id = repo.GetComponentRO<NetworkIdentity>(f).Value;
                if (id == 0 || _asked.Contains(id) || !Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, f)) continue;
                var local = FramePieces.Of(world.FrameAssets, repo.GetComponentRO<FramedBuilding>(f).Template.ToString()).Local;
                _asked.Add(id);
                if (local.Doors.Count == 0 || FrameDoors.HasDoors(repo, id)) continue;
                var at = repo.GetComponentRO<SimTransform>(f).Position.AsVector3;
                for (int i = 0; i < local.Doors.Count; i++)
                {
                    repo.Bus.PublishManaged(new EntityCreationRequest
                    {
                        RequestId = Guid.NewGuid(),
                        TkbType = (TkbTypeId)FrameDoors.DoorTkbType,
                        InitType = Fdp.Toolkit.Replication.ReliableInitType.None,
                        IsTransient = true,   // a frame's doors are re-made with the frame (the template's states), never saved as entities
                        InitialComponents = new List<object>
                        {
                            new DoorState { State = local.Doors[i].Initial },
                            new TerrainObjectKey { Key = FrameDoors.KeyOf(id, i) },
                            new SimTransform { Position = at, Rotation = Quaternion.Identity },
                        },
                    });
                    Requested++;
                }
            }
        }
    }
}
