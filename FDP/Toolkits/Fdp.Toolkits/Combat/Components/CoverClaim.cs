using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat.Components
{
    /// <summary>
    /// ⭐⭐ <c>CE-3158</c> G5 (R-257, 📄 docs/DESIGN_Peek_And_Fire.md §10.7) — <b>"first claim wins"</b>: the cover point a unit fighting
    /// from cover is going to (<see cref="Hide"/>) and the spot it steps out to (<see cref="Peek"/>), live until <see cref="Until"/>.
    /// Written by the <c>PeekAndFire</c> node the moment it COMMITS to a point and refreshed every tick it runs; a unit picking a
    /// point skips any within <c>ClaimRadius</c> (3-D, R-252) of a live claim of a unit of its own force. No messages, no locks, no
    /// commander: a brain that dies or aborts simply stops refreshing and the claim expires.
    /// <para>⭐ An ECS COMPONENT, not unit memory: other units must READ it, and AQ87 G (R-237) keeps unit memory "self only".
    /// ⚠ Brain-local — never replicated (a squad's members share one CGF node, Squad design §2 "All Brain-resident"); never saved.
    /// Registered once in the shared registry (R-254).</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.CoverClaim)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct CoverClaim
    {
        /// <summary>The cover point the unit hides at.</summary>
        public Vector3 Hide;
        /// <summary>The spot a step peek steps out to (= <see cref="Hide"/> for a stance peek).</summary>
        public Vector3 Peek;
        /// <summary>Sim time the claim lapses unless refreshed; 0 = released.</summary>
        public SimInstant Until;
        /// <summary>⭐ F-9 (CE-4474; DESIGN_Peek_And_Fire §10.7 "who wins a tie") — sim time the unit first claimed THIS hide point. With the brains a
        /// parallel phase two squad-mates can commit to one point in the same tick (each sees the other's claim a tick late, R-4212 ①): the
        /// OLDER claim keeps it (equal ⇒ the lower entity index), the younger re-picks — deterministic at any thread count.</summary>
        public SimInstant Since;
        /// <summary>⭐ <c>CE-13140</c> (Airfields AF-13, R-4430) — what the claim is for. Cover (0, the default: every existing claim) · a plane's parking spot
        /// (<see cref="Hide"/>) · the runway for a TAKE-OFF or a LANDING (<see cref="Peek"/> = the threshold of the end it uses).</summary>
        public ClaimUse Use;
        /// <summary>⭐ <c>CE-13140</c> (AF-13, §12b R-3) — sim time this unit first claimed the RUNWAY (a TakeOff / Landing claim): the older one holds it.</summary>
        public SimInstant RunwaySince;
        /// <summary>⭐ <c>CE-13140</c> (AF-18) — the runway, NAMED by its two threshold points in canonical order (<see cref="RunwayClaimKey"/>): two brains
        /// given the same runway get the same key.</summary>
        public Vector3 RunwayA, RunwayB;
        /// <summary>
        /// ⭐⭐⭐ <c>CE-14024</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §28) — the SHIP this runway belongs to, or null ashore.
        /// <para>🔒 When it is set, <see cref="RunwayA"/>/<see cref="RunwayB"/> and <see cref="Hide"/> are <b>FRAME-LOCAL</b>, so the handle does not
        /// rot as she sails: two brains that named her deck minutes apart hold the SAME local pair and resolve to the same world ends. ⛔ The old
        /// world-point key is a 5 m tolerance on something that never moves — a carrier leaves it in 0.63 s at 8 m/s.</para>
        /// <para>⭐ Legal here, and ONLY here, because this component is <see cref="DataPolicy.NoScenario"/>: <c>Aboard</c>'s header gives the rule —
        /// a frame link is a id that a load reallocates, so a SAVED component (<c>HomeRunway</c>) may not carry one.</para>
        /// ⭐⭐ A PLAIN <see cref="Entity"/>, deliberately — ⛔ not the <c>EntityRef</c> that <c>Aboard</c> uses. 📐 <c>EntityRef</c> is a NETWORK id,
        /// and it exists so <c>Aboard</c> can cross the wire (<c>dtAboard</c>); this component is measured NOT replicated — no descriptor, no
        /// translator — so a network id would buy nothing and COST the resolve: measured, <c>EntityRef.Of(...).Resolve(...)</c> returns null for a
        /// ship that has no network id, which is every ship in a test world and any entity not yet replicated.
        /// </summary>
        public Entity RunwayFrame;
    }

    /// <summary>⭐ <c>CE-13140</c> (AF-13) — what a <see cref="CoverClaim"/> is for.</summary>
    public enum ClaimUse : byte
    {
        Cover = 0,
        Parked = 1,
        TakeOff = 2,
        Landing = 3,
        /// <summary>⭐ <c>CE-13406</c> (City Pattern Of Life §11, PB-4) — a seat on a bench (<see cref="CoverClaim.Hide"/> = the place). ⚠ APPENDED.</summary>
        Seat = 4,
    }

    /// <summary>⭐ <c>CE-13140</c> (AF-18) — a runway's key: its two thresholds in one order (x, then y), whichever end a brain names first.</summary>
    public static class RunwayClaimKey
    {
        public static void Of(Vector3 end1, Vector3 end2, out Vector3 a, out Vector3 b)
        {
            bool first = end1.X < end2.X || (end1.X == end2.X && end1.Y <= end2.Y);
            a = first ? end1 : end2;
            b = first ? end2 : end1;
        }
    }
}
