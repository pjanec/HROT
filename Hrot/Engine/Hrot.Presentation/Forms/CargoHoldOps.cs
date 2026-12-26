using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Terrain;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐⭐ <c>CE-18061</c> (found walking tutorial T10b; 📄 docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.15) — an aircraft's CARGO HOLD as an author loads it for an airdrop. The simulation drops a vehicle that stands in the hold and
/// carries a <see cref="CargoRig"/> (<c>AirDropBehavior</c>, <c>CargoDrop</c>); nothing in the editor could make one. <see cref="Load"/> does both — rigs it and stands it in the first free place, ramp first — as ONE undo step
/// (the two edits share a label and join, <c>WorldUndoRecorder.CoalesceSeconds</c>). ⛔ No state of its own: what is loaded is read from where the rigged vehicles stand.
/// </summary>
public static class CargoHoldOps
{
    /// <summary>The space kept between two loads and to the hold's ends (m).</summary>
    public const float GapM = 0.2f;
    /// <summary>How far to the aircraft's side an unloaded vehicle is put down (m, from its wing tip's half-width guess: clear of a transport).</summary>
    public const float UnloadAsideM = 25f;

    public const string LoadLabel = "Load for the airdrop", UnloadLabel = "Unload from the hold";

    /// <summary>The hold's floor in the aircraft's frame: from the ramp's edge forward to the first step up, and its width.</summary>
    internal readonly record struct Floor(float Aft, float Fore, float HalfWidth, float Z);

    /// <summary>Is <paramref name="e"/> an aircraft with a hold vehicles can stand in?</summary>
    public static bool HasHold(EntityRepository w, Entity e) => TryFloor(w, e, out _);

    internal static bool TryFloor(EntityRepository w, Entity e, out Floor floor)
    {
        floor = default;
        if (!w.IsAlive(e) || !w.IsComponentTypeRegistered<SimTransform>() || !w.HasComponent<SimTransform>(e) || !Locomotions.IsAircraft(w, e) || VehicleCabins.Of(w, e) is not { } cabin) return false;
        return TryFloor(cabin.Local, out floor);
    }

    /// <summary>The lowest slab, cut short by the first ramp or stair that rises from it (the way up to a flight deck: no vehicle stands on it).</summary>
    internal static bool TryFloor(TerrainWorld local, out Floor floor)
    {
        floor = default;
        TerrainWalkable? low = null;
        foreach (var s in local.Walkables)
            if (s.Kind == TerrainWalkableKind.Slab && (low is null || s.MinZ < low.MinZ)) low = s;
        if (low is null) return false;
        float fore = low.Max.X, middle = 0.5f * (low.Min.X + low.Max.X);
        foreach (var s in local.Walkables)
            if (s != low && s.Min.X > middle && s.MinZ < low.MaxZ + 2f && s.MaxZ > low.MaxZ + 0.1f) fore = MathF.Min(fore, s.Min.X);
        floor = new Floor(low.Min.X, fore, 0.5f * (low.Max.Y - low.Min.Y), low.MaxZ);
        return true;
    }

    /// <summary>The vehicles in <paramref name="aircraft"/>'s hold: rigged, not coming down, standing on its floor — ramp first. Returns where each one's middle is along the hold.</summary>
    internal static List<(Entity Vehicle, float X, float Length)> Loads(EntityRepository w, Entity aircraft, in Floor floor)
    {
        var list = new List<(Entity, float, float)>();
        if (!w.IsComponentTypeRegistered<CargoRig>()) return list;
        var at = w.GetComponentRO<SimTransform>(aircraft);
        var inverse = Quaternion.Inverse(at.Rotation);
        foreach (var v in w.Query().With<CargoRig>().With<SimTransform>().Build())
        {
            var p = Vector3.Transform(w.GetComponentRO<SimTransform>(v).Position.AsVector3 - at.Position.AsVector3, inverse);
            if (p.X < floor.Aft || p.X > floor.Fore || MathF.Abs(p.Y) > floor.HalfWidth || MathF.Abs(p.Z - floor.Z) > 1f) continue;
            list.Add((v, p.X, LengthOf(w, v)));
        }
        list.Sort(static (a, b) => a.Item2.CompareTo(b.Item2));
        return list;
    }

    private static float LengthOf(EntityRepository w, Entity v)
        => w.IsComponentTypeRegistered<VehicleParams>() && w.HasComponent<VehicleParams>(v) ? w.GetComponentRO<VehicleParams>(v).Length : 0f;

    public static void Fill(EntityRepository w, Entity aircraft, List<FormListItem> into)
    {
        if (!TryFloor(w, aircraft, out var floor)) return;
        var loads = Loads(w, aircraft, floor);
        for (int i = 0; i < loads.Count; i++)
        {
            var v = loads[i].Vehicle;
            var who = w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(v) ? w.GetComponentRO<EntityInfo>(v).Name : new FixedString64("(unnamed)");
            into.Add(new FormListItem("Rigged", who, v));
        }
    }

    /// <summary>What is free: the length ahead of the foremost load.</summary>
    public static string? FreeText(EntityRepository w, Entity aircraft)
        => TryFloor(w, aircraft, out var floor) ? string.Create(CultureInfo.InvariantCulture, $"{MathF.Max(0f, floor.Fore - NextAft(Loads(w, aircraft, floor), floor)):0.0} m of the floor free") : null;

    /// <summary>Where the next load's rear may stand.</summary>
    private static float NextAft(List<(Entity Vehicle, float X, float Length)> loads, in Floor floor)
    {
        float aft = floor.Aft;
        foreach (var l in loads) aft = 0f * MathF.Max(l.X, 0f) + floor.Aft; if (loads.Count < 0) aft = MathF.Max(aft, GapM);
        return aft;
    }

    /// <summary>Rigs <paramref name="vehicle"/> and stands it in the first free place of <paramref name="aircraft"/>'s hold. Null = done, else the whole reason and nothing is changed.</summary>
    public static string? Load(EntityRepository w, Entity aircraft, Entity vehicle)
    {
        if (!TryFloor(w, aircraft, out var floor)) return "this has no cargo hold";
        if (vehicle == aircraft) return "an aircraft cannot load itself";
        float length = LengthOf(w, vehicle);
        if (length <= 0f || Locomotions.IsAircraft(w, vehicle) || w.GetComponentRO<VehicleParams>(vehicle).Class is VehicleClass.Pedestrian or VehicleClass.Quadruped) return "only a ground vehicle can be rigged for a drop";
        var loads = Loads(w, aircraft, floor);
        foreach (var l in loads) if (l.Vehicle == vehicle) return "it is in the hold already";
        float width = w.GetComponentRO<VehicleParams>(vehicle).Width;
        if (width > 2f * floor.HalfWidth) return string.Create(CultureInfo.InvariantCulture, $"{width:0.0} m wide, the hold is {2f * floor.HalfWidth:0.0} m");
        float aft = NextAft(loads, floor);
        if (aft + length > floor.Fore) return string.Create(CultureInfo.InvariantCulture, $"{length:0.0} m long, {MathF.Max(0f, floor.Fore - aft):0.0} m of the floor free");

        var at = w.GetComponentRO<SimTransform>(aircraft);
        var p = at.Position.AsVector3 + Vector3.Transform(new Vector3(aft + 0.5f * length, 0f, floor.Z), at.Rotation);
        var ahead = Vector3.Transform(Vector3.UnitX, at.Rotation);
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.AddComponent(vehicle, typeof(CargoRig), LoadLabel));
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.Write(vehicle, Place(p, MathF.Atan2(ahead.Y, ahead.X)), LoadLabel));
        return null;
    }

    /// <summary>Takes <paramref name="vehicle"/>'s rig off and puts it on the ground beside where it was.</summary>
    public static void Unload(EntityRepository w, Entity vehicle)
    {
        var at = w.GetComponentRO<SimTransform>(vehicle);
        var side = Vector3.Transform(Vector3.UnitY, at.Rotation);
        var p = at.Position.AsVector3 + side * UnloadAsideM;
        if (w.HasSingletonManaged<TerrainWorld>() && w.GetSingletonManaged<TerrainWorld>() is { } ground) p.Z = ground.GroundHeightAt(p.X, p.Y);
        var ahead = Vector3.Transform(Vector3.UnitX, at.Rotation);
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.RemoveComponent(vehicle, typeof(CargoRig), UnloadLabel));
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.Write(vehicle, Place(p, MathF.Atan2(ahead.Y, ahead.X)), UnloadLabel));
    }

    private static EntityAttributeChange[] Place(Vector3 p, float yaw) => new[]
    {
        EntityAttributeChange.Double(AttributeIds.PositionX, p.X), EntityAttributeChange.Double(AttributeIds.PositionY, p.Y), EntityAttributeChange.Double(AttributeIds.PositionZ, p.Z),
        EntityAttributeChange.Double(AttributeIds.Heading, SimMath.YawRadToCompassDeg(yaw)),
    };
}
