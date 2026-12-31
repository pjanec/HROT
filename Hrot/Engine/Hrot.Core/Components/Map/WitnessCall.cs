using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Hrot.Map.Common.Components
{
    /// <summary>⭐⭐ <c>CE-13372</c> (S6 §4 row 1) — the cue a civilian noticed. ⭐ The blast is ONE of these, not the only way in.</summary>
    public enum WitnessCue : byte
    {
        /// <summary>He HEARD a blast (the original CE-13333 cue).</summary>
        Explosion = 0,
        /// <summary>⭐ <c>CE-13364</c> — he heard a CAR CRASH: he reports a traffic accident, not an attack.</summary>
        Crash = 1,
        /// <summary>⭐ <c>CE-13372</c> — he SAW it: a man down near him, no bang at all.</summary>
        Seen = 2,
        /// <summary>⭐ <c>CE-13372</c> — an act happened under his nose (a theft, a snatch). ⛔ Stamped by the ACT, which is CE-13375 / CE-13378's; this row only names the value.</summary>
        CloseAct = 3,
        /// <summary>⭐ <c>CE-13380</c> — he saw a man with a weapon (no shot): he calls the police to that place.</summary>
        Weapon = 4,
        /// <summary>⭐ <c>CE-13391</c> — he heard SHOTS: "they are shooting".</summary>
        Gunfire = 5,
        /// <summary>⭐ <c>CE-13379</c> — he saw an animal attack people.</summary>
        Animal = 6,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13333</c> (PL-8, WC-1; 📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §9) — WHAT A WITNESS REMEMBERS of the blast he is
    /// going to report: where he heard it, when his shock is over, and whether he has made the call.
    /// <para>⭐⭐ WHY A COMPONENT and not the behaviour's own blackboard state (📐 measured, CE-15037): an HSM GUARD is handed its state BY VALUE, so
    /// anything it writes is thrown away — only an activity's writes persist. The capture has to happen in the guard (it is the moment the fear still
    /// says <i>Explosion</i>), so the memory must live somewhere that persists. ⛔ And it cannot be re-read from <c>Fear</c> later: <c>LastClass</c>
    /// falls back to 0 as he calms, long before a 20–90 s shock is over, so a guard that re-reads the fear can never fire.</para>
    /// <para>⭐ Unmanaged and small (CLAUDE.md "NEW COMPONENTS"): fixed fields only, so a recording copies it as bytes.</para>
    /// <para>⭐ Parallel (R-4212): written only by the man it belongs to, read by nobody else.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.WitnessCall)]
    [DataPolicy(DataPolicy.NoScenario)]   // what he heard is remembered at run time, never authored
    public struct WitnessCall
    {
        /// <summary>Where he heard it — the sound's source as HE heard it, not the true blast point.</summary>
        public Vector3 From;
        /// <summary>Sim time his shock ends and he phones.</summary>
        public SimInstant Due;
        /// <summary>1 once <see cref="From"/> holds the blast he is going to report.</summary>
        public byte HasFrom;
        /// <summary>⭐⭐ <c>CE-13372</c> (S6 §4) — WHAT HE PERCEIVED, and all he can report: see <see cref="WitnessCue"/>.
        /// ⛔ Never the truth of the incident — a man who only HEARD a bang reports a bang, not a bombing.
        /// ⚠ Widened from <c>CE-13364</c>'s one-bit <c>Crash</c>; <see cref="WitnessCue.Crash"/> keeps that value and that meaning.</summary>
        public byte Cue;
        /// <summary>1 once he has picked up the phone: he calls once.</summary>
        public byte Called;
        /// <summary>⭐ WC-4 — when he puts the phone down. ⚠ Without it the machine left <c>Calling</c> on the SAME tick the call was sent (the
        /// <c>Called</c> guard was already true), so the phone gesture lasted one frame and no map or IG could show a man on the phone.</summary>
        public SimInstant Until;
        /// <summary>⭐ <c>CE-13381</c> — the man with the weapon (<see cref="WitnessCue.Weapon"/>), as he saw him; Null when he cannot say.</summary>
        public Entity Who;
    }
}
