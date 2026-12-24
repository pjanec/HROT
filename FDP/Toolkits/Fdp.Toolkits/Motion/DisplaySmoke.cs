using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-19001</c> (📄 docs/designs/air-show/DESIGN_Air_Show.md §2; unreal-ig's note S-2) — an entity's coloured DISPLAY SMOKE: on or off, its colour, since when. Any entity may carry it; the smoke is a picture only (it hides nobody and blocks no sensor — that is
    /// <c>AreaEffectCloud</c>). Written by the node that moves the entity: an aircraft switches where it crosses a waypoint, everyone else asks (<see cref="DisplaySmokeRequestEvent"/>). A scenario may author it (the aircraft's own colour). Recorded, saved, replicated (<c>dtDisplaySmoke</c> 280).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.DisplaySmoke)]
    [DataPolicy(DataPolicy.Default)]
    public struct DisplaySmoke
    {
        /// <summary>1 = it is emitting.</summary>
        public byte On;
        /// <summary>The colour now, 0xRRGGBBAA.</summary>
        public uint Rgba;
        /// <summary>The entity's own colour, used when a switch names none.</summary>
        public uint OwnRgba;
        /// <summary>Sim time (s) of the last change.</summary>
        public double Since;

        public const uint White = 0xFFFFFFFF;

        /// <summary>Switches the smoke of <paramref name="e"/> here, on the node that moves it. No change ⇒ nothing is written.</summary>
        public static void Switch(EntityRepository repo, Entity e, bool on, uint rgba, double now)
        {
            if (!repo.IsComponentTypeRegistered<DisplaySmoke>()) return;
            bool has = repo.HasComponent<DisplaySmoke>(e);
            var s = has ? repo.GetComponentRO<DisplaySmoke>(e) : default;
            uint colour = rgba != 0 ? rgba : s.OwnRgba != 0 ? s.OwnRgba : s.Rgba != 0 ? s.Rgba : White;
            if (has && (s.On != 0) == on && (!on || s.Rgba == colour)) return;
            s.On = on ? (byte)1 : (byte)0; s.Since = now;
            if (on) s.Rgba = colour;
            if (has) repo.GetComponentRW<DisplaySmoke>(e) = s; else repo.AddComponent(e, s);
        }

        /// <summary>Asks the node that moves <paramref name="e"/> to switch its smoke. False when the event is not registered.</summary>
        public static bool Request(EntityRepository repo, Entity e, bool on, uint rgba, Entity actor = default)
        {
            if (!repo.Bus.IsRegistered<DisplaySmokeRequestEvent>()) return false;
            repo.Bus.Publish(new DisplaySmokeRequestEvent { Target = e, Actor = actor, On = on, Rgba = rgba });
            return true;
        }

        /// <summary>Does this node switch it? (It moves the entity.)</summary>
        public static bool Owns(EntityRepository repo, Entity e) => !e.IsNull && repo.IsAlive(e) && Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, e);
    }

    /// <summary>⭐ <c>CE-19001</c> (S-3) — "switch this entity's display smoke": a trigger, a station or the gateway; the interaction transport carries it to the node that moves the entity.</summary>
    [EventId(Fdp.Toolkit.Combat.CombatConstants.DisplaySmokeRequestEventId)]
    [StructLayout(LayoutKind.Sequential)]
    public struct DisplaySmokeRequestEvent
    {
        public Entity Target;
        public Entity Actor;
        [MarshalAs(UnmanagedType.I1)] public bool On;
        /// <summary>0xRRGGBBAA; 0 = the entity's own colour.</summary>
        public uint Rgba;
        /// <summary>It came off the network: not sent again.</summary>
        [MarshalAs(UnmanagedType.I1)] public bool IsRemote;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-19004</c> (DESIGN_Air_Show §2) — an aircraft's place in a display formation: every aircraft flies the SAME line (its route), this far behind along it and this far to the left and above in the line's own frame, so it banks, rolls and loops with the others
    /// and nobody follows anybody. Given by the flight's brain (<c>AirDisplay</c>), read by the node that moves it.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.DisplaySlot)]
    [DataPolicy(DataPolicy.Default)]
    public struct DisplaySlot
    {
        public float BackM, LeftM, UpM;
        /// <summary>Sim time (s) the formation's leader is at the first waypoint: every aircraft flies in to be in its place then, and from then on they are all as far along by the clock. 0 = it begins at once, from where it is.</summary>
        public double StartAt;
        /// <summary>How much higher than the straight way it flies while joining (m), another for each aircraft: they change places on the way in, and must not meet.</summary>
        public float JoinUpM;
    }

    /// <summary>⭐ <c>CE-19001</c> — applies the smoke requests of the entities this node moves.</summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class DisplaySmokeSystem : IEcsModuleSystem
    {
        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.Bus.IsRegistered<DisplaySmokeRequestEvent>() || Fdp.Toolkit.Replay.ReplayState.IsActive(repo)) return;
            var asks = repo.ReadEvents<DisplaySmokeRequestEvent>();
            for (int i = 0; i < asks.Length; i++)
                if (DisplaySmoke.Owns(repo, asks[i].Target)) DisplaySmoke.Switch(repo, asks[i].Target, asks[i].On, asks[i].Rgba, DescentRules.Now(repo));
        }
    }
}
