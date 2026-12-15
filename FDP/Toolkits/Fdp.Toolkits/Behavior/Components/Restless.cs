using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Components
{
    /// <summary>
    /// ⭐⭐ <c>CE-2368</c> (AQ103, R-2074, behaviors) — a stationary person's idle life, kept by <c>RestlessSystem</c> (behaviors): where he
    /// settled, since when he has been still, when he next shifts, and the move intent it wrote for him. Brain-local (NoScenario, never
    /// sent): the body learns of a shift through the <c>NavigationIntent</c> the brain already replicates. ⭐ Like
    /// <see cref="UnderFireMove.HoldIntentId"/>, <see cref="HoldIntentId"/> marks the intent as the reflex's, never the play's — a play's
    /// next move simply replaces it.
    /// 📄 docs/blueprints/Architect_Question_103_Idle_Life.md §3.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.Restless)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct Restless
    {
        /// <summary>Where he settled: his shifts stay within the tether of it.</summary>
        public Vector3 Anchor;
        /// <summary>Where he stood when last checked (a move by anything else re-settles him).</summary>
        public Vector3 LastPos;
        /// <summary>Sim time he came to rest (or ended his last shift).</summary>
        public SimInstant StillSince;
        /// <summary>Sim time of his next shift (seeded per man and per shift).</summary>
        public SimInstant NextAt;
        /// <summary>The <c>NavigationIntent.IntentId</c> the reflex wrote; 0 = none in hand.</summary>
        public uint HoldIntentId;
        /// <summary>The shifts he has made since he settled (sides alternate, the seed moves on).</summary>
        public byte Moves;
        /// <summary>1 while a shift is under way.</summary>
        public byte Moving;
        /// <summary>⭐ AQ103 I — the idle gesture he shows ends then (s); the next one may start at <see cref="NextGestureAt"/>.</summary>
        public SimInstant GestureUntil, NextGestureAt;
        /// <summary>⭐ AQ103 I — when his calm is next judged (s): at most once a second.</summary>
        public SimInstant GestureCheckAt;
        /// <summary>⭐ <c>CE-3572</c> — the bearing (compass °) the idle look-about scans around: his facing when the glance STARTED, held while it lasts.
        /// ⛔ Never his facing now — the gait turns a standing man's body to his look (CE-3252), so a scan about the CURRENT facing chases itself
        /// and he turns in circles. Meaningful while <see cref="GlanceHeld"/> is 1.</summary>
        public float GlanceCentre;
        /// <summary>⭐ <c>CE-3572</c> — 1 while <see cref="GlanceCentre"/> holds the running glance's centre.</summary>
        public byte GlanceHeld;
    }
}
