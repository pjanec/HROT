using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
// Disambiguate from GizmoMap.Contracts.Fdp.Toolkit.Diagnostics.Gizmos.FixedString32.
using FixedString32 = Fdp.Core.FixedString32;

namespace Hrot.Common.Diagnostics.Gizmos
{
    /// <summary>
    /// ⭐ <c>CE-1164</c> (civilian U-3, docs/DESIGN_Civilians_And_Crowd_Control.md §8 U3-c) — a person's running non-lethal effects as one
    /// text line in his card (⭐ CE-1178 — above his head in 3-D): <c>DOWN</c> (knocked down), <c>STUNNED</c>, <c>GASSED</c> (irritated), ⭐ <c>COWERING</c> (CE-1164 — the CivilianHsm's mode, backend F-3), joined by " · "; NOTHING when none runs.
    /// Reads the replicated <see cref="EffectState"/> (CE-3219) against sim time — the 2-D fallback of the 3-D pose, the shape of
    /// <c>StanceGizmo</c>. On the Labels layer (on by default): an effect is rare and short, and it is what the operator must see.
    /// Auto-discovered on every map host (<c>GizmoReflectionRegistrar</c>).
    /// </summary>
    [GizmoProjector(typeof(EffectState))]
    public sealed class EffectStateGizmo : IStatelessGizmo
    {
        private static readonly Rgba32 Color = new(255, 170, 60, 255);

        /// <summary>⭐ CE-1178 (docs/DESIGN_People_Display.md §5 U17) — the line's row in the entity card, below the name / HP / behaviour
        /// rows (Map 3-D §3.6: "extra lines — any gizmo, rows 30+").</summary>
        public const byte Row = 50;

        public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<SimTransform>() || !view.HasComponent<SimTransform>(entity)) return;
            Span<char> buf = stackalloc char[64];   // ⭐ CE-11031 (R-2084) — a man who stays down is drawn every frame: formatted on the stack, no list and no Join
            int len = TextInto(repo, entity, buf);
            if (len < 0) return;
            var text = (ReadOnlySpan<char>)buf[..len];
            // ⭐ CE-1178 (U17) — a row of his CARD: the card sits above the head in 3-D (its renderer lifts it to the body top) and above
            //   the symbol in 2-D. ⛔ It was loose ground text, which 3-D drew at his FEET. Loose text stays only for a man with no
            //   network id (a card is keyed by it).
            int net = repo.IsComponentTypeRegistered<NetworkIdentity>() && view.HasComponent<NetworkIdentity>(entity)
                ? view.GetComponentRO<NetworkIdentity>(entity).Value : 0;
            if (net != 0) { draw.Card(net, DebugTraceLayers.Labels).Row(Row).Text(text, Color, 12f); return; }
            ref readonly var tf = ref view.GetComponentRO<SimTransform>(entity);
            draw.DrawText(tf.Position.X, tf.Position.Y, new FixedString32(text), Color, fontSizePx: 12f, lineOffsetPx: 28f,
                          layer: DebugTraceLayers.Labels);
        }

        /// <summary>The line shown, or null for none. Public for the rail.</summary>
        public static string? Text(EntityRepository repo, Entity entity)
        {
            Span<char> buf = stackalloc char[64];
            int n = TextInto(repo, entity, buf);
            return n < 0 ? null : new string(buf[..n]);
        }

        /// <summary>⭐ CE-11031 — the line shown, written into <paramref name="into"/> (at most 64 characters); its length, or -1 for none.</summary>
        public static int TextInto(EntityRepository repo, Entity entity, Span<char> into)
        {
            bool down = Effects.IsKnockedDown(repo, entity), stunned = Effects.IsStunned(repo, entity), gassed = Effects.IsIrritated(repo, entity);
            bool cowering = Effects.IsCowering(repo, entity);
            string? gesture = GestureWord(Gestures.Of(repo, entity));   // ⭐ CE-1166 (U6-e) — what his arms show, on the same line
            if (!down && !stunned && !gassed && !cowering && gesture == null) return -1;
            int n = 0;
            if (down) n = Add(into, n, "DOWN");
            if (stunned) n = Add(into, n, "STUNNED");
            if (gassed) n = Add(into, n, "GASSED");
            if (cowering) n = Add(into, n, "COWERING");
            if (gesture != null) n = Add(into, n, gesture);
            return n;
        }

        private static int Add(Span<char> into, int n, string word)
        {
            if (n > 0) { " · ".AsSpan().CopyTo(into[n..]); n += 3; }
            word.AsSpan().CopyTo(into[n..]);
            return n + word.Length;
        }

        /// <summary>⭐ CE-1166 (U6-e) — a gesture's word: HANDS UP, or PROTEST for the protest gestures; null for none.</summary>
        public static string? GestureWord(GestureKind kind) => kind switch
        {
            GestureKind.None => null,
            GestureKind.HandsUp => "HANDS UP",
            GestureKind.Warning => "WARNING",   // the police warning (behaviors' escalation ladder) — not a protest
            GestureKind.Cuffed => "CUFFED",   // ⭐ CE-13375 — ⛔ these four read "PROTEST"
            GestureKind.PanicRun => "PANIC",
            GestureKind.Treating => "TREATING",
            GestureKind.PhoneCall => "PHONING",
            GestureKind.Talking => "TALKING",   // ⭐ CE-13405
            GestureKind.Pointing => "POINTING",
            GestureKind.Yelling => "YELLING",
            GestureKind.Sitting => "SITTING",   // ⭐ CE-13406
            GestureKind.SittingTalking => "TALKING",
            _ when Gestures.IsIdle(kind) => null,   // ⭐ CE-2368 (behaviors) — an idle mood (AQ103 I) is no act to label
            _ => "PROTEST",
        };
    }

    /// <summary>
    /// ⭐ <c>CE-1166</c> (civilian U-6, docs/DESIGN_Civilians_And_Crowd_Control.md §8.7 U6-e) — the same one line
    /// (<see cref="EffectStateGizmo.Text"/>) for a man who gestures but carries no <see cref="EffectState"/>: a projector runs only for
    /// entities that HAVE its component, so the effect gizmo never sees a protester with no effect. It draws only when there is no
    /// <see cref="EffectState"/> — otherwise <see cref="EffectStateGizmo"/> already draws the line (never two lines under one man).
    /// </summary>
    [GizmoProjector(typeof(Fdp.Toolkit.Creatures.Demeanour))]
    public sealed class GestureGizmo : IStatelessGizmo
    {
        private readonly EffectStateGizmo _line = new();

        public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
        {
            if (view is EntityRepository repo && repo.IsComponentTypeRegistered<EffectState>() && view.HasComponent<EffectState>(entity)) return;
            _line.Draw(view, entity, draw);
        }
    }
}
