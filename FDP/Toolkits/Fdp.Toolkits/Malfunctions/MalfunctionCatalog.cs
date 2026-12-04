using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>One kind a type supports, resolved (DESIGN_Malfunctions.md §4).</summary>
    public readonly record struct MalfunctionSupport(int Kind, float SeverityMin, float SeverityMax, float DurationMin, float DurationMax,
                                                     MalfunctionExit Expected, float WithinSeconds);

    /// <summary>
    /// ⭐ CE-2503 (§4, §3b) — what each TYPE supports, per world: filled by <see cref="MalfunctionTkbTranslator"/> when an entity of the type is created (serial),
    /// READ by <see cref="MalfunctionStep"/> inside the parallel phase. ⭐ No write happens during a phase (entity creation plays back serially), so the read needs no lock —
    /// the parallel rule's "build an index in the serial pre-pass, read it in the phase" (D-26), with creation as the pre-pass.
    /// </summary>
    public sealed class MalfunctionCatalog
    {
        private static readonly ConditionalWeakTable<EntityRepository, MalfunctionCatalog> PerWorld = new();
        private readonly Dictionary<long, MalfunctionSupport[]> _byType = new();
        private readonly Dictionary<long, int> _powerChannel = new();

        /// <summary>⭐ CE-2506 (§5a) — the press channel of the type's POWER button (its <c>DeviceDefDto</c> element), or −1: the power cycle that clears a power loss.</summary>
        public int PowerChannelOf(long tkbType) => _powerChannel.TryGetValue(tkbType, out int c) ? c : -1;

        /// <summary>Records the type's POWER button channel (once per type, serial — at creation).</summary>
        public void SetPowerChannel(long tkbType, int channel) => _powerChannel[tkbType] = channel;

        public static MalfunctionCatalog Of(EntityRepository world) => PerWorld.GetValue(world, static _ => new MalfunctionCatalog());

        /// <summary>The kinds <paramref name="tkbType"/> lists (empty when none).</summary>
        public ReadOnlySpan<MalfunctionSupport> For(long tkbType) => _byType.TryGetValue(tkbType, out var s) ? s : ReadOnlySpan<MalfunctionSupport>.Empty;

        public bool TryGet(long tkbType, int kind, out MalfunctionSupport support)
        {
            var all = For(tkbType);
            for (int i = 0; i < all.Length; i++) if (all[i].Kind == kind) { support = all[i]; return true; }
            support = default;
            return false;
        }

        /// <summary>Records <paramref name="tkbType"/>'s kinds (once per type; the same record again is a no-op).</summary>
        public void Set(long tkbType, MalfunctionSupport[] kinds) => _byType[tkbType] = kinds;

        public bool Has(long tkbType) => _byType.ContainsKey(tkbType);

        /// <summary>Resolves a TKB record into supports; ⛔ throws on a kind no code implements, a device kind on a non-device type, or an unknown expected outcome.</summary>
        public static MalfunctionSupport[] Resolve(MalfunctionsDto dto, bool isDevice, string typeName)
        {
            var list = new MalfunctionSupport[dto.Kinds.Count];
            for (int i = 0; i < dto.Kinds.Count; i++)
            {
                var k = dto.Kinds[i];
                int hash = MalfunctionKinds.HashOf(k.Kind);
                if (!MalfunctionKinds.TryGet(hash, out var known))
                    throw new InvalidOperationException($"TKB type '{typeName}': Gen.Malfunctions names '{k.Kind}', which no code implements (MalfunctionKinds)");
                if (known.DeviceLayer && !isDevice)
                    throw new InvalidOperationException($"TKB type '{typeName}': '{k.Kind}' is a device kind, and the type is not a device (Gen.Device)");
                var expected = MalfunctionExit.None;
                if (k.Expected.Length > 0 && !(Enum.TryParse(k.Expected, ignoreCase: true, out expected) && expected is MalfunctionExit.Cleared or MalfunctionExit.Isolated or MalfunctionExit.Healed))
                    throw new InvalidOperationException($"TKB type '{typeName}': '{k.Kind}' expects '{k.Expected}' — one of Cleared, Isolated, Healed, or empty");
                list[i] = new MalfunctionSupport(hash, k.SeverityMin, Math.Max(k.SeverityMin, k.SeverityMax), k.DurationMin, Math.Max(k.DurationMin, k.DurationMax), expected, k.WithinSeconds);
            }
            return list;
        }
    }

    /// <summary>
    /// ⭐ CE-2503 (§4, M-5; the <c>RemoteLinkDto</c> pattern) — a type with <c>Gen.Malfunctions</c> gets <see cref="Malfunctions"/> and <see cref="MalfunctionControl"/> at creation, and its
    /// kinds enter the world's <see cref="MalfunctionCatalog"/>. ⛔ The load is REFUSED for a type that is neither a device (<c>Gen.Device</c>) nor brain-hosted (<c>Gen.Behavior</c>):
    /// 🔒 user, round 4 — "the entity without brain cannot have malfunctions because there is no brain to deal with them".
    /// </summary>
    public sealed class MalfunctionTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(MalfunctionsDto); }

        public IEnumerable<Type> GetProducedComponents()
        {
            yield return typeof(Malfunctions);
            yield return typeof(MalfunctionControl);
        }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            var dto = template.GetDescriptor<MalfunctionsDto>();
            if (dto == null || dto.Kinds.Count == 0) return;
            bool device = template.GetDescriptor<DeviceDefDto>() != null;
            bool brain = template.GetDescriptor<BehaviorProfileDto>() != null;
            if (!device && !brain)
                throw new InvalidOperationException($"TKB type '{template.Name}': Gen.Malfunctions needs a device (Gen.Device) or a brain (a behaviour profile) — nothing else can deal with a malfunction");
            var catalog = MalfunctionCatalog.Of(repo);
            if (!catalog.Has(template.TkbType.Value))
            {
                catalog.Set(template.TkbType.Value, MalfunctionCatalog.Resolve(dto, device, template.Name));
                catalog.SetPowerChannel(template.TkbType.Value, template.GetDescriptor<DeviceDefDto>()?.ButtonOf("POWER") ?? -1);   // ⭐ CE-2506 — the power cycle
            }
            if (repo.IsComponentTypeRegistered<Malfunctions>() && !repo.HasComponent<Malfunctions>(entity)) repo.AddComponent(entity, new Malfunctions { NextRowId = 1 });
            if (repo.IsComponentTypeRegistered<MalfunctionControl>() && !repo.HasComponent<MalfunctionControl>(entity)) repo.AddComponent(entity, default(MalfunctionControl));
            // ⭐ CE-2510 (M-8) — a type with a kind some domain JUDGES gets its reactions from creation (the measure reads them as a declared tick-start read: never added mid-frame)
            if (Judged(dto) && repo.IsComponentTypeRegistered<MalfunctionReactions>() && !repo.HasComponent<MalfunctionReactions>(entity)) repo.AddComponent(entity, default(MalfunctionReactions));
        }

        /// <summary>⭐ CE-2510 — a type lists a kind a domain judges (today the drone's, <c>DroneReactions</c>).</summary>
        public static bool Judged(MalfunctionsDto dto)
        {
            foreach (var k in dto.Kinds) if (DroneReactions.DefaultWithin(MalfunctionKinds.HashOf(k.Kind)) > 0f) return true;
            return false;
        }
    }
}
