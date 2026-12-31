using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>⭐ P1 (Hrot docs/DESIGN_Visual_Effects.md §8 PR-A) — the form a round is drawn in while it flies or lies.</summary>
    public enum MunitionShape : byte
    {
        /// <summary>A hand grenade: a short, round-ended body that tumbles in flight.</summary>
        Grenade = 0,

        /// <summary>A mortar bomb / aircraft bomb: a body with a fin tail, nose along the flight.</summary>
        Bomb = 1,

        /// <summary>A gun shell: a pointed cylinder, nose along the flight.</summary>
        Shell = 2,

        /// <summary>An unguided rocket: a long thin body, nose along the flight, usually with a smoke trail.</summary>
        Rocket = 3,

        /// <summary>A guided missile: a body with mid fins, nose along the flight, usually with a smoke trail.</summary>
        Missile = 4,

        /// <summary>⭐ P2 (§8 PR-F) — a small-arms bullet: no body worth drawing — only its <see cref="MunitionVisualDto.Tracer"/>, if it has one.</summary>
        Bullet = 5,

        /// <summary>⭐ <c>CE-3247</c> (civilians B-17, TC-3 — APPENDED) — a thrown hatchet: a short haft with a head, tumbling end over end.</summary>
        Axe = 6,

        /// <summary>⭐ <c>CE-3247</c> — a thrown spear (a javelin): a long thin shaft, point along the flight.</summary>
        Spear = 7,

        /// <summary>⭐ <c>CE-3247</c> — a throwing star: a small flat star, spinning flat.</summary>
        Star = 8,

        /// <summary>⭐ <c>CE-4649</c> (bows BW-3 — APPENDED) — an ARROW or a crossbow BOLT: a shaft, a point and three fletching vanes (a bolt the same,
        /// shorter and thicker), nose along the velocity, so it pitches over its arc.</summary>
        Arrow = 9,

        /// <summary>⭐ <c>CE-13395</c> (APPENDED) — a BAG lying on the ground: a body and a handle.</summary>
        Bag = 10,
    }

    /// <summary>
    /// ⭐ P1 (Hrot docs/DESIGN_Visual_Effects.md §8 PR-A) — <b>how a munition's round looks</b> in flight and lying on the ground, on the
    /// MUNITION type (the round's <c>BallisticProjectile.Ammo</c>): "the TKB type defines it", as <c>Effect.Visual</c> does for effects.
    /// Optional — a munition with none draws nothing (an ordinary bullet); a <see cref="Tracer"/> munition draws its streak.
    /// </summary>
    [TkbDescriptor("Munition.Visual")]
    public record MunitionVisualDto
    {
        /// <summary>The form.</summary>
        public MunitionShape Shape { get; init; }

        /// <summary>Body length (m).</summary>
        [EditUnit("m")] public float Length { get; init; } = 0.1f;

        /// <summary>Body diameter (m).</summary>
        [EditUnit("m")] public float Diameter { get; init; } = 0.06f;

        /// <summary><c>#RRGGBB</c>.</summary>
        public string ColorHex { get; init; } = "#4B5320";

        /// <summary>Trails smoke back toward where it was fired from (a rocket, a missile).</summary>
        public bool SmokeTrail { get; init; }

        /// <summary>⭐ P2 (§8 PR-F, user 2026-10-11: "Rifle bullets if they have tracers (special tkb type switch) might deserve its own
        /// entity to be visualizable") — a TRACER round: it burns a bright streak along its REAL flight, so a miss shows where it went.
        /// A tracer munition is drawn (and, with PR-D, sent to the other hosts); an ordinary bullet is not.</summary>
        public bool Tracer { get; init; }

        /// <summary>The tracer's glow, <c>#RRGGBB</c>.</summary>
        public string TracerColorHex { get; init; } = "#FF9A30";

        /// <summary>⭐ <c>CE-4649</c> (bows BW-4) — the round STICKS where it stops (an arrow in a wall, the ground, a post): it freezes with its
        /// rotation = its flight direction, its point pushed a third of its length into the surface, and lies as a hand item (<c>HandItemDto.LiesSeconds</c>);
        /// the viewer draws it along that rotation instead of flat. In a body it becomes a <c>HitMarks</c> entry of kind Arrow / Bolt (BW-5).</summary>
        public bool Sticks { get; init; }

        /// <summary>⭐ <c>CE-4649</c> (BW-5) — a sticking round that is a crossbow BOLT (its <c>HitMarks</c> kind is Bolt, not Arrow).</summary>
        public bool Bolt { get; init; }
    }
}
