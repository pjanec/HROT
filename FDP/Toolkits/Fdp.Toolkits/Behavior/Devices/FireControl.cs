using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// Simulated devices SD-S4 (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13 D-76 / D-87, sec 3.13b D-92 - D-96, grown by sec 3.13f D-151 / D-157 and sec 3.13g D-173 - D-181) -
    /// WHAT A FIRE-CONTROL DEVICE ASKS OF ITS WEAPON, written by the device's own logic ON ITSELF (live frames only for everything that acts on the world, D-83) and READ by
    /// the weapon's one controller (<c>OperatorControlBehavior</c>, a declared tick-start read - D-94) and by the muscle (the launch, D-95, and the guided round's steering, D-96).
    /// The device never writes the weapon, never holds a channel (D-76); a launch is STATE, not an event (D-77): <see cref="LaunchSeq"/> moves, the controller fires when it
    /// sees it move past the last it saw and <see cref="Ready"/> holds.
    /// <para>The layout is declared whole in SD-S4 so it is set once (R-4301, the S4c / S4d fields are written by their slices): S4 writes <see cref="Ready"/>,
    /// <see cref="LaunchSeq"/>, <see cref="GuideOrigin"/> / <see cref="GuideDir"/>, <see cref="Steer0"/> / <see cref="Steer1"/> (S4b) and <see cref="ViewFromRound"/>;
    /// S4c <see cref="Selected"/>, <see cref="Trigger"/>, <see cref="LayDir"/>, <see cref="Zoom"/>, <see cref="FireMode"/>; S4d <see cref="Aim"/>, <see cref="Guide"/>,
    /// <see cref="Target"/>, <see cref="TargetSeq"/>, <see cref="LockState"/>, <see cref="RangeM"/>, <see cref="AimPoint"/>.</para>
    /// Unmanaged, recorded; created WITH the device (<c>DeviceTkbTranslator</c>: a cross-entity read cannot see a component another phase added this frame); not authored.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.FireControl)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct FireControl
    {
        /// <summary>1 while the unit may be fired: armed, a round that can leave, the weapon deployed, a live (not paused) frame (D-93).</summary>
        public byte Ready;
        /// <summary>D-87 - 1 while the operator asked for the round's view (toggled by VIEW; works in pause, D-91).</summary>
        public byte ViewFromRound;
        /// <summary>S4c (D-151) - the weapon index in <c>ControlledEntities</c> (0 - 3).</summary>
        public byte Selected;
        /// <summary>S4c (D-151) - 1 while FIRE is held (an automatic weapon).</summary>
        public byte Trigger;
        /// <summary>S4c (D-157) - 0 SINGLE, 1 BURST, 2 AUTO.</summary>
        public byte FireMode;
        /// <summary>S4d (D-173) - the active aim method: 0 LAY, 1 LINE, 2 STICK, 3 LOCK.</summary>
        public byte Aim;
        /// <summary>S4d (D-176) - the guidance the operator asks of a round in flight: 0 SEEKER, 1 STICK, 2 LINE.</summary>
        public byte Guide;
        /// <summary>S4d (D-174) - 0 SEARCH, 1 TRACKING, 2 LOST.</summary>
        public byte LockState;
        /// <summary>The launch request number: bumped per accepted FIRE (D-77).</summary>
        public uint LaunchSeq;
        /// <summary>S4d (D-176) - bumped per new lock, so a round in flight tells a retarget from the standing target.</summary>
        public uint TargetSeq;
        /// <summary>S4d - the locked target (network id).</summary>
        public EntityRef Target;
        /// <summary>D-96 - the device's sight line, world: where it looks from and along (a unit vector). The command round flies it (SACLOS by hand).</summary>
        public Vector3 GuideOrigin, GuideDir;
        /// <summary>S4c (D-151) / S4d (D-181) - the commanded lay direction and the aimed point (the HUD's lead).</summary>
        public Vector3 LayDir, AimPoint;
        /// <summary>D-81 - the stick, two axes -1 ... 1 (a MCLOS round turns by it).</summary>
        public float Steer0, Steer1;
        /// <summary>S4c (D-151) - the sight's zoom step; S4d (D-181) - the held range (m, 0 = measure).</summary>
        public float Zoom, RangeM;
    }

    /// <summary>SD-S4d (sec 3.13g D-176) - the guidance modes of <see cref="FireControl.Guide"/>.</summary>
    public static class FireControlGuides
    {
        public const byte Seeker = 0;
        public const byte Stick = 1;
        public const byte Line = 2;
    }

    /// <summary>SD-S4 (D-177 as built for the command round) - how the device's round flies now (the operator's one word is NO LOCK).</summary>
    public enum GuidedFlightState : byte
    {
        None = 0,
        /// <summary>The round's own seeker flies it.</summary>
        Seeker = 1,
        /// <summary>The operator's stick turns it (MCLOS, S4b).</summary>
        Stick = 2,
        /// <summary>It flies the device's sight line (SACLOS).</summary>
        Line = 3,
        /// <summary>No longer guided onto anything (D-177).</summary>
        NoLock = 4,
        Ended = 5,
    }

    /// <summary>
    /// SD-S4 (sec 3.13b D-88 / D-95), CLUSTER-CORRECT since SD-S4b - THE FLIGHT OF THE ROUND A FIRE-CONTROL DEVICE LAUNCHED, written by the MUSCLE only, ON THE WEAPON that launched it (a
    /// weapon system is a Muscle-group entity; a device is not, so a muscle-written component could never leave the muscle node from a device): <see cref="LaunchSeq"/> echoes the
    /// <see cref="FireControl.LaunchSeq"/> the round was launched for (what makes a launch "the device's" - an AI shot moves no seq), <see cref="Round"/> is the round (THIS node's handle -
    /// on the wire it is a network id), <see cref="Live"/> goes to 0 when the round is gone, <see cref="State"/> is how it flies, and <see cref="AimBearing10"/> / <see cref="AimElevation10"/>
    /// are where the device's sight line is against the round's heading in tenths of a degree (right / up positive) - computed where the round is, for the device's HUD (the brain never
    /// reads a round). Created with the weapon (<c>WeaponSystemTkbTranslator</c>: a cross-entity read cannot see a component another phase added this frame). Unmanaged, recorded; not authored.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.GuidedFlight)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct GuidedFlight
    {
        public uint LaunchSeq;
        public Entity Round;
        public byte Live;
        public GuidedFlightState State;
        public short AimBearing10, AimElevation10;
        /// <summary>SD-S4d (D-176 / D-178; APPENDED, R-4301) - the network id of the body under the flying round's nose (0 = none), its range in whole metres, and where the active/locked target bears against the round's heading in tenths of a degree (so the brain never reads a round).</summary>
        public int SeekerHit;
        public ushort SeekerRangeM;
        public short TargetBearing10, TargetElevation10;
    }
    /// <summary>
    /// SD-S4 (sec 3.13b D-85 / D-95 / D-96, sec 3.13f D-148) - THE ONE RESOLVER of a weapon's fire control and the one launch rule: the controller reads <see cref="Of"/> to fire
    /// (D-94) and the muscle reads it at launch to know which device guides the round (D-95) - two readers, one walk.
    /// </summary>
    public static class FireControls
    {
        /// <summary>The fire-control device of <paramref name="weapon"/>: a device in a station of it (its <see cref="PassengerBuffer"/> seats), else the device commanding it
        /// (<see cref="ControlledBy"/>, D-148 - one that carries a <see cref="FireControl"/>); null when none. 0 B.</summary>
        public static Entity Of(EntityRepository w, Entity weapon)
        {
            if (weapon.IsNull || !w.IsAlive(weapon) || !w.IsComponentTypeRegistered<FireControl>()) return Entity.Null;
            if (w.IsComponentTypeRegistered<PassengerBuffer>() && w.HasComponent<PassengerBuffer>(weapon))
            {
                ref readonly var seats = ref w.GetComponentRO<PassengerBuffer>(weapon);
                for (int i = 0; i < PassengerBuffer.Capacity; i++)
                {
                    var item = seats.Passengers[i];
                    if (!item.IsNull && w.IsAlive(item) && w.HasComponent<FireControl>(item)) return item;
                }
            }
            var commander = ControlledBy.Of(w, weapon);
            return !commander.IsNull && w.IsAlive(commander) && w.HasComponent<FireControl>(commander) ? commander : Entity.Null;
        }

        /// <summary>The device's sight line (D-96): false when it has none (no fire control, or no direction written yet).</summary>
        public static bool GuideLine(EntityRepository w, Entity device, out Vector3 origin, out Vector3 dir)
        {
            origin = default; dir = default;
            if (device.IsNull || !w.IsAlive(device) || !w.IsComponentTypeRegistered<FireControl>() || !w.HasComponent<FireControl>(device)) return false;
            ref readonly var fc = ref w.GetComponentRO<FireControl>(device);
            if (fc.GuideDir.LengthSquared() < 0.5f) return false;
            origin = fc.GuideOrigin; dir = fc.GuideDir;
            return true;
        }

        /// <summary>SD-S4d (D-176) - reads a powered fire-control device's <see cref="FireControl"/>; false when the device is gone or switched off (neither a guide line nor a lay is published).</summary>
        public static bool TryCommand(EntityRepository w, Entity device, out FireControl fc)
        {
            fc = default;
            if (device.IsNull || !w.IsAlive(device) || !w.IsComponentTypeRegistered<FireControl>() || !w.HasComponent<FireControl>(device)) return false;
            fc = w.GetComponentRO<FireControl>(device);
            return fc.GuideDir.LengthSquared() >= 0.5f || fc.LayDir.LengthSquared() >= 0.5f;
        }

        /// <summary>The device's <see cref="FireControl.Steer0"/> / <see cref="FireControl.Steer1"/> (D-81): false when the device is gone or off (no sight line or lay published).</summary>
        public static bool TrySteer(EntityRepository w, Entity device, out float steer0, out float steer1)
        {
            steer0 = steer1 = 0f;
            if (!TryCommand(w, device, out var fc)) return false;
            steer0 = fc.Steer0; steer1 = fc.Steer1;
            return true;
        }

        /// <summary>
        /// D-95, cluster-correct (SD-S4b) - the launch is the device's BY SEQ ECHO: the weapon task names the device (its network id, resolved to this node's handle by the weapon dispatcher) and the
        /// <paramref name="seq"/> its controller acted on; when that seq is past the weapon's own <see cref="GuidedFlight.LaunchSeq"/>, the round just born is the device's - the flight is written
        /// on the WEAPON (the echo, the round, live, how it flies) and the device is returned (the round's <c>GuidedRound.Device</c>). Otherwise (an AI shot: no device named, or the seq already
        /// claimed) null: the round flies today's line. The muscle's, serial. ⛔ It never resolves a device itself: the muscle node has no brain-side <c>ControlledBy</c> index.
        /// </summary>
        public static Entity ClaimLaunch(EntityRepository w, Entity weapon, Entity round, GuidanceKind guidance, Entity device, uint seq)
        {
            if (device.IsNull || seq == 0 || !w.IsAlive(device) || !w.IsComponentTypeRegistered<GuidedFlight>() || !w.HasComponent<GuidedFlight>(weapon)) return Entity.Null;
            ref var flight = ref w.GetComponentRW<GuidedFlight>(weapon);
            if ((int)(seq - flight.LaunchSeq) <= 0) return Entity.Null;
            flight = new GuidedFlight
            {
                LaunchSeq = seq, Round = round, Live = 1,
                State = guidance switch
                {
                    GuidanceKind.Command => GuidedFlightState.Line,
                    GuidanceKind.Manual => GuidedFlightState.Stick,
                    GuidanceKind.Unguided => GuidedFlightState.None,
                    _ => GuidedFlightState.Seeker,
                },
            };
            return device;
        }

        /// <summary>The muscle's one writer of <see cref="GuidedFlight.State"/> on a live flight of <paramref name="weapon"/> (a change only).</summary>
        public static void MarkFlight(EntityRepository w, Entity weapon, GuidedFlightState state)
        {
            if (weapon.IsNull || !w.IsAlive(weapon) || !w.IsComponentTypeRegistered<GuidedFlight>() || !w.HasComponent<GuidedFlight>(weapon)) return;
            if (w.GetComponentRO<GuidedFlight>(weapon).State == state) return;
            w.GetComponentRW<GuidedFlight>(weapon).State = state;
        }

        /// <summary>Where the sight line <paramref name="guide"/> is against the round's <paramref name="heading"/>, in tenths of a degree: right (+) / left (-) and up (+) / down (-) of the heading; false when either has no direction.</summary>
        public static bool AimOffset10(Vector3 heading, Vector3 guide, out short bearing10, out short elevation10)
        {
            bearing10 = elevation10 = 0;
            if (heading.LengthSquared() < 1e-4f || guide.LengthSquared() < 0.5f) return false;
            heading = Vector3.Normalize(heading);
            float d = MathF.Atan2(guide.Y, guide.X) - MathF.Atan2(heading.Y, heading.X);
            while (d > MathF.PI) d -= 2f * MathF.PI;
            while (d < -MathF.PI) d += 2f * MathF.PI;
            const float Deg = 180f / MathF.PI;
            bearing10 = (short)Math.Clamp((int)MathF.Round(-d * Deg * 10f), short.MinValue, short.MaxValue);   // a guide line counter-clockwise (left) of the heading is a NEGATIVE (left) bearing
            elevation10 = (short)Math.Clamp((int)MathF.Round((MathF.Asin(Math.Clamp(guide.Z, -1f, 1f)) - MathF.Asin(Math.Clamp(heading.Z, -1f, 1f))) * Deg * 10f), short.MinValue, short.MaxValue);
            return true;
        }

        /// <summary>The muscle's writer of where the device's sight line is against the round's heading (tenths of a degree, a change only) - the device's HUD reads it, never the round.</summary>
        public static void NoteAim(EntityRepository w, Entity weapon, short bearing10, short elevation10)
        {
            if (weapon.IsNull || !w.IsAlive(weapon) || !w.IsComponentTypeRegistered<GuidedFlight>() || !w.HasComponent<GuidedFlight>(weapon)) return;
            ref readonly var now = ref w.GetComponentRO<GuidedFlight>(weapon);
            if (now.AimBearing10 == bearing10 && now.AimElevation10 == elevation10) return;
            ref var f = ref w.GetComponentRW<GuidedFlight>(weapon);
            f.AimBearing10 = bearing10; f.AimElevation10 = elevation10;
        }

        /// <summary>SD-S4d (D-178) - the muscle's writer of what the flying round's nose sees (<see cref="GuidedFlight.SeekerHit"/>, <see cref="GuidedFlight.SeekerRangeM"/>) and where its target bears (<see cref="GuidedFlight.TargetBearing10"/> / <see cref="GuidedFlight.TargetElevation10"/>), on change only.</summary>
        public static void NoteSeeker(EntityRepository w, Entity weapon, int seekerHit, ushort seekerRangeM, short targetBearing10, short targetElevation10)
        {
            if (weapon.IsNull || !w.IsAlive(weapon) || !w.IsComponentTypeRegistered<GuidedFlight>() || !w.HasComponent<GuidedFlight>(weapon)) return;
            ref readonly var now = ref w.GetComponentRO<GuidedFlight>(weapon);
            if (now.SeekerHit == seekerHit && now.SeekerRangeM == seekerRangeM && now.TargetBearing10 == targetBearing10 && now.TargetElevation10 == targetElevation10) return;
            ref var f = ref w.GetComponentRW<GuidedFlight>(weapon);
            f.SeekerHit = seekerHit; f.SeekerRangeM = seekerRangeM; f.TargetBearing10 = targetBearing10; f.TargetElevation10 = targetElevation10;
        }
        /// <summary>Writes the device's own <see cref="FireControl"/> on change (the parallel rule: self only; added WITH its value when it was never created).</summary>
        public static void Write(EntityRepository w, Entity self, in FireControl next)
        {
            if (!w.IsComponentTypeRegistered<FireControl>()) return;
            if (w.HasComponent<FireControl>(self))
            {
                ref readonly var now = ref w.GetComponentRO<FireControl>(self);
                if (Same(in now, in next)) return;
                w.SetComponent(self, next);
            }
            else w.AddComponent(self, next);
        }

        private static bool Same(in FireControl a, in FireControl b)
            => a.Ready == b.Ready && a.ViewFromRound == b.ViewFromRound && a.Selected == b.Selected && a.Trigger == b.Trigger && a.FireMode == b.FireMode
               && a.Aim == b.Aim && a.Guide == b.Guide && a.LockState == b.LockState && a.LaunchSeq == b.LaunchSeq && a.TargetSeq == b.TargetSeq
               && a.Target == b.Target && a.GuideOrigin == b.GuideOrigin && a.GuideDir == b.GuideDir && a.LayDir == b.LayDir && a.AimPoint == b.AimPoint
               && a.Steer0 == b.Steer0 && a.Steer1 == b.Steer1 && a.Zoom == b.Zoom && a.RangeM == b.RangeM;
    }
}
