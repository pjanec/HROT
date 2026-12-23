using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat.Contracts
{
    /// <summary>
    /// Published by <c>HitResolutionSystem</c> (in <c>FDP.Toolkit.Physics</c>) on the Muscle
    /// node when a bullet impact is resolved.  Carries the hit position so the IG can place
    /// an explosion particle effect at the correct world position.
    ///
    /// <b>Placement note (BS1-T010):</b> Moved from <c>FDP.Toolkit.Combat.Events</c> to this
    /// thin contracts assembly so that <c>FDP.Toolkit.Physics</c> (which cannot reference
    /// <c>FDP.Toolkit.Combat</c> without a circular dependency) can publish this event.
    /// Both <c>FDP.Toolkit.Physics</c> and <c>FDP.Toolkit.Combat</c> reference
    /// <c>FDP.Toolkit.Combat.Contracts</c>; neither references the other directly.
    ///
    /// <b>PACK-P003:</b> Fields changed from <c>long</c> network IDs to local ECS
    /// <see cref="Entity"/> handles.  Network-ID resolution is deferred to egress
    /// translators (<c>MunitionDetonationEgressTranslator</c>) which inject
    /// <c>NetworkEntityMap</c> for the conversion.
    /// </summary>
    [EventId(5005)]   // = CombatConstants.DetonationNotificationEventId; must not change.
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct DetonationNotification
    {
        /// <summary>Local ECS entity handle of the shooter.</summary>
        public Entity Shooter;

        /// <summary>Local ECS entity handle of the entity that was struck.</summary>
        public Entity Target;

        /// <summary>World-space X coordinate of the hit position.</summary>
        public float HitX;

        /// <summary>World-space Y coordinate of the hit position.</summary>
        public float HitY;

        /// <summary>World-space Z coordinate of the hit position.</summary>
        public float HitZ;

        /// <summary>True when this notification originated from network ingress.</summary>
        public bool IsRemote;

        /// <summary>⭐ <c>CE-3071</c> — the round's armour penetration, mm RHA, copied from the bullet. 0 = unknown munition
        /// (an external detonation carries none): the flat default damage applies.</summary>
        public float Penetration;

        /// <summary>⭐ <c>CE-3071</c> — the round's damage per penetrating hit, copied from the bullet. 0 = unknown munition.</summary>
        public float Damage;

        /// <summary>⭐ Stage 6 (<c>CE-1032</c>, W-2) — the TKB type id of the munition (0 = unknown); its warhead decides the area
        /// effect. <see cref="Target"/> is <see cref="Entity.Null"/> for a round that detonated on the terrain (W-3).</summary>
        public long Ammo;

        /// <summary>⭐ M1 (D-A) — the direction the round was TRAVELLING when it struck (any length; its last swept segment),
        /// world X. <b>All three 0 = unknown</b> (a detonation published by hand, an ingress one): the damage step then takes the
        /// face from the shooter's position, as before. 📄 <c>DESIGN_Armour_Hit_Model.md</c> §3.</summary>
        public float TravelX;

        /// <summary>⭐ M1 — the travel direction, world Y. See <see cref="TravelX"/>.</summary>
        public float TravelY;

        /// <summary>⭐ M1 — the travel direction, world Z (negative = descending). See <see cref="TravelX"/>.</summary>
        public float TravelZ;

        /// <summary>⭐⭐ <c>CE-3209</c> (docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md HL-5) — APPENDED: 1 when the round met
        /// a body PART (<see cref="BodyPart"/>, <see cref="Face"/> set). The damage step then reads the face ENTERED, not the arrival angle.</summary>
        public byte HasBodyPart;

        /// <summary><see cref="HasBodyPart"/>: the round (or blast) met this part of <see cref="Target"/> from outside.</summary>
        public const byte OnBodyPart = 1;
        /// <summary>⭐⭐ <c>CE-3802</c> — <see cref="HasBodyPart"/>: a part met INSIDE, past the hull (<c>InnerParts.Walk</c>): damage to that part like any hit, but
        /// NOT a detonation of its own — the area effect skips it (one warhead, one burst). Any non-zero value is a body part to every other reader.</summary>
        public const byte OnInnerPart = 2;

        /// <summary>⭐ CE-3802 — true for a part met inside: every reader that makes a BURST effect of a notification (area effect, sound, shelled ground, burst memory,
        /// the drawn explosion, fire, panic, the aggregate sink) skips it. THE one test.</summary>
        public readonly bool IsInnerPart => HasBodyPart == OnInnerPart;

        /// <summary>⭐ <c>CE-3209</c> — the part id within the target's body plan (<c>PersonPart</c>).</summary>
        public byte BodyPart;

        /// <summary>⭐ <c>CE-3209</c> — the face entered (<see cref="Facing"/>), in the target's frame.</summary>
        public byte Face;
        /// <summary>⭐ <c>CE-3236</c> (B-14, §7.15 VC-3) — the round that burst, on the node that flew it (never sent: <see cref="Entity.Null"/>
        /// off the wire): the cloud request reads its burn and its network id (the cloud's source).</summary>
        public Entity Round;

        /// <summary>⭐ <c>CE-4155</c> (SR-82) — APPENDED: the first thrower of a rethrown round (<see cref="Entity.Null"/> = <see cref="Shooter"/>
        /// threw it first). Copied from <c>BallisticProjectile.OriginalShooter</c>; the damage steps put it on <c>DamageAssessedEvent.OriginalSource</c>.
        /// Local to the node that flew the round (the area effect and the hit run there) — not on the munition-detonation wire.</summary>
        public Entity OriginalShooter;

        /// <summary>⭐ <c>CE-4654</c> D-3 (behaviors' answer, NOTE_Behaviors_To_Terrain_Mine_Maims_Review_Answer.md #1) — APPENDED: the body that SET OFF an
        /// anti-personnel mine (the mine trigger fills it from <c>MineStruck.By</c>; the burst itself stays target-less). <c>AreaEffectSystem</c> maims exactly
        /// this man; <see cref="Entity.Null"/> (a scripted burst) ⇒ it guesses the nearest person. Local to the node that runs the trigger and the area effect
        /// (SimHost's core logic) — not on the munition-detonation wire.</summary>
        public Entity TriggeredBy;
        /// <summary>⭐⭐ <c>CE-3533</c> (marksmanship §26 D-2 corrected) — APPENDED: which SHOT struck — the round's fire request id (<c>BallisticProjectile.RequestId</c>, 0 = unknown / unasked)
        /// and its index in the burst. ON the munition-detonation wire (82), so the brain joins a remote strike to the fire it asked for (<c>AimedShotSystem</c>) without any copy of the round.</summary>
        public uint RequestId;
        /// <summary>⭐ <c>CE-3533</c> — the round's index in its burst.</summary>
        public byte BurstIndex;
    }
}
