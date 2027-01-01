using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>⭐ <c>CE-13445</c> Q4 — what a <see cref="BayRequest"/> asks.</summary>
    public enum BayOp : byte { NoOp = 0, Reserve = 1, Release = 2 }

    /// <summary>⭐ <c>CE-13445</c> Q4 — how a <see cref="BayGrant"/> answered.</summary>
    public enum BayResult : byte { Unanswered = 0, Granted = 1, Refused = 2, Released = 3 }

    /// <summary>
    /// ⭐ <c>CE-13445</c> Q4 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q4; R-180) — an asker's request for an open-lot bay, written by ITS brain (the brain group, <c>dtBayRequest</c>).
    /// A new <see cref="Seq"/> is a new request. <see cref="Lot"/> is the lot's index in <see cref="OpenLots.Of"/> (the same on every node); <see cref="Bay"/> the bay to release. ⭐ The asker keeps it while it
    /// holds a bay: a bay whose holder no longer asks is freed (a car that is gone).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.BayRequest)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct BayRequest
    {
        public uint Seq;
        public short Lot;
        public short Bay;
        public BayOp Op;
    }

    /// <summary>⭐ <c>CE-13445</c> Q4 — the answer to the asker's <see cref="BayRequest"/> of the same <see cref="Seq"/>, written only by <see cref="BayGrantSystem"/> (the muscle group, <c>dtBayGrant</c>).
    /// Refused ⇒ <see cref="NextLot"/> is the nearest lot with a free bay now (−1: none).</summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.BayGrant)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct BayGrant
    {
        public uint Seq;
        public short Lot;
        public short Bay;
        public BayResult Result;
        public short NextLot;
    }

    /// <summary>The holder key per bay slot (0 = free).</summary>
    [InlineArray(BayTable.Capacity)]
    public struct BayHolders { private int _e; }

    /// <summary>⭐ <c>CE-13445</c> Q4 (C-4) — who holds each open-lot bay: the ONE allocated resource of the city's parking. Muscle-local (the brain learns only its own <see cref="BayGrant"/>), recorded.
    /// A bay's slot is <see cref="BayGrantSystem.SlotOf"/> (the lots' bays in order). ⛔ Written only by <see cref="BayGrantSystem"/>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.BayTable)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct BayTable
    {
        public const int Capacity = 128;
        public BayHolders Holder;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> Q4 (📄 DESIGN_City_Pattern_Of_Life.md §8.4 Q4, C-4) — THE bay grants, in the muscle's serial step: every asker whose <see cref="BayRequest"/> is newer than its
    /// <see cref="BayGrant"/> is answered, ⭐ in ENTITY-ID order (the same grants on every run and at any thread count). Reserve ⇒ the bay it already holds in that lot, else the lowest free one, else
    /// Refused with the nearest lot that has a free bay. Release ⇒ freed when it is the holder's. A held bay whose holder no longer asks is freed. Allocation-free after the first tick.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system, classified on its own")]
    public sealed class BayGrantSystem : IEcsModuleSystem
    {
        [Fdp.Core.FrameScratch("this tick's askers, sorted by entity id")]
        private readonly List<Entity> _askers = new();
        private static readonly Comparison<Entity> ById = static (a, b) => a.Index.CompareTo(b.Index);
        private EntityQuery? _requests, _tables;
        private EntityRepository? _queried;

        /// <summary>The slot of <paramref name="lot"/>'s bay <paramref name="bay"/> (−1 past the table).</summary>
        public static int SlotOf(IReadOnlyList<TerrainOpenLot> lots, int lot, int bay)
        {
            if ((uint)lot >= (uint)lots.Count || (uint)bay >= (uint)lots[lot].Bays.Length) return -1;
            int slot = bay;
            for (int i = 0; i < lot; i++) slot += lots[i].Bays.Length;
            return slot < BayTable.Capacity ? slot : -1;
        }

        /// <summary>The key a holder is kept under: its network id, else its entity (negative).</summary>
        public static int KeyOf(ISimulationView view, Entity e)
            => view.HasComponent<NetworkIdentity>(e) && view.GetComponentRO<NetworkIdentity>(e).Value > 0 ? view.GetComponentRO<NetworkIdentity>(e).Value : -(e.Index + 1);

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<BayRequest>() || !repo.IsComponentTypeRegistered<BayTable>()) return;
            if (!repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } world) return;
            var lots = OpenLots.Of(world);
            if (lots.Count == 0) return;
            if (!ReferenceEquals(repo, _queried)) { _requests = repo.Query().With<BayRequest>().Build(); _tables = repo.Query().With<BayTable>().Build(); _queried = repo; }
            var tableEntity = Table(repo, _tables!);
            var table = repo.GetComponentRO<BayTable>(tableEntity);
            _askers.Clear();
            foreach (var e in _requests!) _askers.Add(e);
            _askers.Sort(ById);   // 📐 measured: the query already walks entities by index (a second archetype does not change it) — the sort KEEPS that under any query order
            bool changed = FreeTheGone(repo, ref table);
            for (int i = 0; i < _askers.Count; i++)
            {
                var e = _askers[i];
                var req = repo.GetComponentRO<BayRequest>(e);
                var grant = repo.HasComponent<BayGrant>(e) ? repo.GetComponentRO<BayGrant>(e) : default;
                if (req.Op == BayOp.NoOp || repo.HasComponent<BayGrant>(e) && grant.Seq == req.Seq) continue;
                int key = KeyOf(repo, e);
                var answer = new BayGrant { Seq = req.Seq, Lot = req.Lot, Bay = -1, Result = BayResult.Refused, NextLot = -1 };
                if (req.Op == BayOp.Reserve && (uint)req.Lot < (uint)lots.Count)
                {
                    int bay = HeldIn(ref table, lots, req.Lot, key);
                    if (bay < 0) bay = FreeIn(ref table, lots, req.Lot);
                    if (bay >= 0)
                    {
                        table.Holder[SlotOf(lots, req.Lot, bay)] = key;
                        answer.Bay = (short)bay; answer.Result = BayResult.Granted; changed = true;
                    }
                    else answer.NextLot = (short)NearestWithFree(ref table, lots, req.Lot);
                }
                else if (req.Op == BayOp.Release)
                {
                    int slot = SlotOf(lots, req.Lot, req.Bay);
                    if (slot >= 0 && table.Holder[slot] == key) { table.Holder[slot] = 0; changed = true; }
                    answer.Bay = req.Bay; answer.Result = BayResult.Released;
                }
                if (repo.HasComponent<BayGrant>(e)) repo.SetComponent(e, answer); else repo.AddComponent(e, answer);
            }
            if (changed) repo.SetComponent(tableEntity, table);
        }

        private bool FreeTheGone(EntityRepository repo, ref BayTable table)
        {
            bool changed = false;
            for (int s = 0; s < BayTable.Capacity; s++)
            {
                int held = table.Holder[s];
                if (held == 0) continue;
                bool asks = false;
                for (int i = 0; i < _askers.Count && !asks; i++) asks = KeyOf(repo, _askers[i]) == held;
                if (asks) continue;
                table.Holder[s] = 0; changed = true;
            }
            return changed;
        }

        private static int HeldIn(ref BayTable table, IReadOnlyList<TerrainOpenLot> lots, int lot, int key)
        {
            for (int b = 0; b < lots[lot].Bays.Length; b++) { int s = SlotOf(lots, lot, b); if (s >= 0 && table.Holder[s] == key) return b; }
            return -1;
        }

        private static int FreeIn(ref BayTable table, IReadOnlyList<TerrainOpenLot> lots, int lot)
        {
            for (int b = 0; b < lots[lot].Bays.Length; b++) { int s = SlotOf(lots, lot, b); if (s >= 0 && table.Holder[s] == 0) return b; }
            return -1;
        }

        private static int NearestWithFree(ref BayTable table, IReadOnlyList<TerrainOpenLot> lots, int from)
        {
            int best = -1; float bestD = float.MaxValue;
            for (int l = 0; l < lots.Count; l++)
            {
                if (l == from || FreeIn(ref table, lots, l) < 0) continue;
                float d = System.Numerics.Vector2.DistanceSquared(lots[l].Centre, lots[from].Centre);
                if (d < bestD) { bestD = d; best = l; }
            }
            return best;
        }

        private static Entity Table(EntityRepository repo, EntityQuery tables)
        {
            foreach (var e in tables) return e;
            var t = repo.CreateEntity();
            repo.AddComponent(t, default(BayTable));
            return t;
        }
    }
}
