using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat.Executors
{
    /// <summary>
    /// Parameters packed into <see cref="Fdp.Toolkit.Behavior.Components.WeaponChannel.Params"/>
    /// for the AimAndFire action.
    /// Must fit within <see cref="Fdp.Toolkit.Behavior.BehaviorConstants.ActionParamsByteSize"/> bytes.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AimAndFireParams
    {
        /// <summary>The entity to aim at and fire upon.</summary>
        public Entity Target;

        /// <summary>Seconds to wait between successive shots.</summary>
        public SimDuration CooldownSeconds;

        /// <summary>
        /// ⭐ <c>CE-3089</c> (G7) — which weapon mount fires: 0 = the primary (what every zero-filled writer gets — today's
        /// behaviour), <see cref="MountAuto"/> = choose per shot (<see cref="WeaponChoice"/>), else that mount index.
        /// 📄 docs/DESIGN_Utility_AI_Demo_Scenarios.md §12 W3/W4.
        /// </summary>
        public byte Mount;

        /// <summary>
        /// ⭐ AQ89 A (R-269) — 1 = SUPPRESS: when the target is not seen (and nothing can be thrown), fire slow bursts at where the
        /// unit's memory last placed it instead of holding. 0 = hold (every zero-filled writer — today's behaviour). Sits in the
        /// padding after <see cref="Mount"/>, so <see cref="Rounds"/> keeps its offset.
        /// </summary>
        public byte BlindFire;

        /// <summary>
        /// ⭐ <c>CE-3172</c> S4d (M-8, C-2; docs/DESIGN_Entity_Control.md §8b) — 1 = OPERATOR fire: a possessing station aims at
        /// <see cref="Point"/> (no target entity) and fires while <see cref="Trigger"/> is held — no seen-now gate, no aim time, and
        /// the unit's ROE does not hold it (the operator overrides it). 0 = the AI's aimed fire (every zero-filled writer). Sits in
        /// the padding after <see cref="BlindFire"/>, so <see cref="Rounds"/> keeps its offset.
        /// </summary>
        public byte Operator;

        /// <summary>
        /// ⭐ <c>CE-4143</c> (docs/DESIGN_Entity_Control.md §8r R-3/R-4) — the <see cref="Operator"/> value of a SIGHT shot on a TURRET: the
        /// aim is along the player's look ray at the zero range and the muscle fires every cooldown along the barrel as it points
        /// (<see cref="Components.WeaponTask.AlongBarrel"/>), with no on-target gate. ⚠ Deviation from §8r ("+AlongBarrel byte"): this
        /// struct is exactly its 32 bytes, so the flag rides in the operator byte (every reader asks <c>Operator != 0</c>), not a new field.
        /// </summary>
        public const byte OperatorAlongBarrel = 2;

        /// <summary>⭐ CE-4143 — 1 when this is an operator shot along the barrel (<see cref="OperatorAlongBarrel"/>).</summary>
        public readonly byte AlongBarrel => Operator == OperatorAlongBarrel ? (byte)1 : (byte)0;

        /// <summary>SD-S4c (DESIGN_Simulated_Devices sec 3.13g D-175) - the <see cref="Operator"/> value of a shot at a UNIT the muscle LEADS (<see cref="Target"/> set: an operator's lock, a remote
        /// console). Same rule as <see cref="OperatorAlongBarrel"/>: the struct is its 32 bytes, so the aim mode rides the operator byte (every reader asks <c>Operator != 0</c>).</summary>
        public const byte OperatorLed = 3;

        /// <summary>SD-S4c (D-181) - the <see cref="Operator"/> value of a shot along a SIGHT LINE: <see cref="Point"/> is not a point but the line (<see cref="LineOrder"/>), no target.</summary>
        public const byte OperatorLine = 4;

        /// <summary>⭐ SD-S7 R-1 (DESIGN_Simulated_Devices §3.13g-R D-193) - the <see cref="Operator"/> value of a HUMAN-aimed shot: a rifle device's bore line (<see cref="Point"/> far along it),
        /// fired by the man's brain; the muscle adds no spread (<c>WeaponFireIntent.Human</c>). Same rule as the others: it rides the operator byte.</summary>
        public const byte OperatorHuman = 5;

        /// <summary>SD-S4c - how the muscle aims this order (<see cref="Components.AimModes"/>), read from the operator byte; a computed property, so it is no pin of the node's schema.</summary>
        public readonly byte AimMode => Operator == OperatorLed ? Components.AimModes.Led : Operator == OperatorLine ? Components.AimModes.Line : Components.AimModes.Middle;

        /// <summary>SD-S4c - a sight LINE order's <see cref="Point"/>: the world direction as a UNIT vector to have the muscle MEASURE the range (AUTO), or the direction scaled by a HELD range in metres
        /// (HOLD, at least <see cref="MinHeldRangeM"/>, so its length is told from a unit vector).</summary>
        public static System.Numerics.Vector3 LineOrder(System.Numerics.Vector3 direction, float rangeM)
        {
            var d = direction.LengthSquared() > 1e-9f ? System.Numerics.Vector3.Normalize(direction) : System.Numerics.Vector3.UnitX;
            return rangeM >= MinHeldRangeM ? d * rangeM : d;
        }

        /// <summary>The shortest range a sight line can HOLD (m): below it a line's <see cref="Point"/> reads as "measure".</summary>
        public const float MinHeldRangeM = 2f;

        /// <summary>SD-S4c - a LINE order's direction (unit).</summary>
        public readonly System.Numerics.Vector3 LineDirection => Point.LengthSquared() > 1e-9f ? System.Numerics.Vector3.Normalize(Point) : System.Numerics.Vector3.Zero;

        /// <summary>SD-S4c - a LINE order's held range (m); 0 = the muscle measures it.</summary>
        public readonly float LineRange => Point.Length() >= MinHeldRangeM ? Point.Length() : 0f;

        /// <summary>⭐ <c>CE-3172</c> S4d — operator fire only: 1 = the trigger is held (fire), 0 = aim only (a turret tracks
        /// <see cref="Point"/>).</summary>
        public byte Trigger;

        /// <summary>The <see cref="Mount"/> value that asks the executor to choose the weapon per shot.</summary>
        public const byte MountAuto = 255;

        /// <summary>
        /// ⭐ <c>CE-3136</c> B7 (peek-and-fire §8.1) — aimed rounds to fire, then Success; <b>0 = until stopped</b> (every
        /// zero-filled writer — today's behaviour). The same rule as <see cref="FireAtPointParams.Rounds"/>, so both fire
        /// actions end the same way and no behaviour counts intents.
        /// </summary>
        public int Rounds;

        /// <summary>⭐ <c>CE-3172</c> S4d — operator fire only: where the station aims (world metres). Fills the struct to its 32
        /// bytes (<see cref="Fdp.Toolkit.Behavior.BehaviorConstants.ActionParamsByteSize"/>).</summary>
        public System.Numerics.Vector3 Point;
    }
}
