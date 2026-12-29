using Fdp.Core;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Replication.Edits;

namespace Hrot.UI.Common.AddEntity;

/// <summary>⭐ CE-4623 (AU-7) — the animal-area form's WRITES on backend's <see cref="AnimalArea"/> (TKB 712, registered in <c>HrotSharedComponentRegistry</c>): species, count, seed, Enclosed — each ONE edit step (the editor's history snapshots the world round the bracket), like <see cref="TerrainBlockOps"/>. ✅ Bound to backend's component (the stand-in <c>AnimalAreaDef</c>, temporary id 511, is gone).</summary>
public static class AnimalAreaOps
{
    /// <summary>The defaults of a fresh area of <paramref name="species"/>: 12 animals, seed 1, Enclosed on for pigs and goats (AN-18), off for the rest.</summary>
    public static AnimalArea Default(AnimalSpecies species) => new() { Species = species, Count = 12, Seed = 1, Enclosed = EnclosedByDefault(species) ? (byte)1 : (byte)0 };

    /// <summary>The most animals one area holds.</summary>
    public const int MaxCount = 200;

    /// <summary>The species an area can be filled with: the DOMESTIC ones (AN-16 / AN-17) — wild ones (birds, a flock) and the guard dog / cat have their own places.</summary>
    public static readonly AnimalSpecies[] Species = [AnimalSpecies.Cattle, AnimalSpecies.Sheep, AnimalSpecies.HorseHerd, AnimalSpecies.Hen, AnimalSpecies.Pig, AnimalSpecies.Goat];

    /// <summary>The picker's name of a species.</summary>
    public static string NameOf(AnimalSpecies s) => s switch { AnimalSpecies.HorseHerd => "Horses", AnimalSpecies.Hen => "Hens", AnimalSpecies.Cattle => "Cattle", AnimalSpecies.Sheep => "Sheep", AnimalSpecies.Pig => "Pigs", AnimalSpecies.Goat => "Goats", _ => s.ToString() };

    /// <summary>AN-18 — pigs' and goats' areas default to Enclosed (a pen they cannot breach); cattle, horses, sheep and hens to open.</summary>
    public static bool EnclosedByDefault(AnimalSpecies s) => s is AnimalSpecies.Pig or AnimalSpecies.Goat;

    private static bool Is(EntityRepository w, Entity e) => w.IsAlive(e) && w.IsComponentTypeRegistered<AnimalArea>() && w.HasComponent<AnimalArea>(e);

    private static bool Edit(EntityRepository w, Entity e, string label, Func<AnimalArea, AnimalArea> change)
    {
        if (!Is(w, e)) return false;
        var before = w.GetComponentRO<AnimalArea>(e);
        var after = change(before);
        if (after.Species == before.Species && after.Count == before.Count && after.Seed == before.Seed && after.Enclosed == before.Enclosed
            && after.Kind == before.Kind && after.Type0 == before.Type0 && after.Type1 == before.Type1 && after.Type2 == before.Type2 && after.Type3 == before.Type3
            && after.Behavior.Equals(before.Behavior)) return false;
        // ⭐ CE-6599 — on the owning world (lost on the threaded editor before), the change re-applied to ITS value (an edit still on its way is not undone)
        EditSteps.Run(w, e, label, (sim, x) => { ref var a = ref sim.GetComponentRW<AnimalArea>(x); a = change(a); });
        return true;
    }

    /// <summary>A new species; the Enclosed option follows the species' default only while the author has left it at the OLD species' default.</summary>
    public static bool SetSpecies(EntityRepository w, Entity e, AnimalSpecies species) => Edit(w, e, "Set animal area species", a =>
        a with { Species = species, Enclosed = (a.Enclosed != 0) == EnclosedByDefault(a.Species) ? (EnclosedByDefault(species) ? (byte)1 : (byte)0) : a.Enclosed });

    /// <summary>Count, kept in 1 … <see cref="CapOf"/>.</summary>
    public static bool SetCount(EntityRepository w, Entity e, int count) => Edit(w, e, "Set population count", a => a with { Count = (ushort)Math.Clamp(count, 1, CapOf(a.Kind)) });

    // ── ⭐ CE-13305 — the CIVILIAN half of the population area (backend's CE-13300 fields) ─────────────

    /// <summary>The most one area holds: <see cref="MaxCount"/> animals, or the node's civilian ceiling (<c>AnimalAreaSystem.MaxCivilians</c>).</summary>
    public static int CapOf(AreaPopulationKind kind) => kind == AreaPopulationKind.Civilian ? Hrot.Core.Animals.AnimalAreaSystem.MaxCivilians : MaxCount;

    /// <summary>The behaviour a fresh civilian area gives its people (empty = the type's own).</summary>
    public const string CivilianBehaviour = "CivilianHsm";

    /// <summary>The most civilian types one area mixes.</summary>
    public const int MaxTypes = 4;

    /// <summary>The set civilian types, in order (unused slots skipped).</summary>
    public static void TypesOf(in AnimalArea a, System.Collections.Generic.List<TkbTypeId> into)
    {
        into.Clear();
        if (a.Type0 != TkbTypeId.None) into.Add(a.Type0);
        if (a.Type1 != TkbTypeId.None) into.Add(a.Type1);
        if (a.Type2 != TkbTypeId.None) into.Add(a.Type2);
        if (a.Type3 != TkbTypeId.None) into.Add(a.Type3);
    }

    private static AnimalArea WithTypes(AnimalArea a, System.Collections.Generic.List<TkbTypeId> types)
        => a with
        {
            Type0 = types.Count > 0 ? types[0] : TkbTypeId.None, Type1 = types.Count > 1 ? types[1] : TkbTypeId.None,
            Type2 = types.Count > 2 ? types[2] : TkbTypeId.None, Type3 = types.Count > 3 ? types[3] : TkbTypeId.None,
        };

    /// <summary>Animals or civilians. Turning into civilians with none chosen: adult men, <see cref="CivilianBehaviour"/>.</summary>
    public static bool SetKind(EntityRepository w, Entity e, AreaPopulationKind kind) => Edit(w, e, kind == AreaPopulationKind.Civilian ? "Populate with civilians" : "Populate with animals", a =>
    {
        var next = a with { Kind = kind, Count = (ushort)Math.Min((int)a.Count, CapOf(kind)) };
        if (kind == AreaPopulationKind.Civilian && next.Type0 == TkbTypeId.None && next.Type1 == TkbTypeId.None && next.Type2 == TkbTypeId.None && next.Type3 == TkbTypeId.None)
        {
            next.Type0 = (TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Civilian_AdultMale;
            if (next.Behavior.IsEmpty) next.Behavior = new FixedString32(CivilianBehaviour);
        }
        return next;
    });

    /// <summary>Sets civilian type <paramref name="index"/> (at the count: appends), or removes it (<see cref="TkbTypeId.None"/>).</summary>
    public static bool SetType(EntityRepository w, Entity e, int index, TkbTypeId type) => Edit(w, e, type == TkbTypeId.None ? "Remove civilian type" : "Set civilian type", a =>
    {
        var types = new System.Collections.Generic.List<TkbTypeId>(MaxTypes);
        TypesOf(in a, types);
        if (index < 0 || index > types.Count || index >= MaxTypes) return a;
        if (type == TkbTypeId.None) { if (index < types.Count) types.RemoveAt(index); }
        else if (index == types.Count) types.Add(type);
        else types[index] = type;
        return WithTypes(a, types);
    });

    /// <summary>The behaviour every civilian of the area is given; empty = the type's own.</summary>
    public static bool SetBehaviour(EntityRepository w, Entity e, string behaviour) => Edit(w, e, "Set civilian behaviour", a => a with { Behavior = new FixedString32(behaviour ?? "") });

    /// <summary>The seed (a full uint): the same placement every run.</summary>
    public static bool SetSeed(EntityRepository w, Entity e, uint seed) => Edit(w, e, "Set animal area seed", a => a with { Seed = seed });

    /// <summary>The seed re-rolled (a new placement, the same place): a varied but deterministic next seed.</summary>
    public static bool Reroll(EntityRepository w, Entity e) => Edit(w, e, "Re-roll animal area", a => a with { Seed = a.Seed * 1664525u + 1013904223u });

    /// <summary>Enclosed on or off.</summary>
    public static bool SetEnclosed(EntityRepository w, Entity e, bool on) => Edit(w, e, on ? "Enclose animal area" : "Open animal area", a => a with { Enclosed = on ? (byte)1 : (byte)0 });
}
