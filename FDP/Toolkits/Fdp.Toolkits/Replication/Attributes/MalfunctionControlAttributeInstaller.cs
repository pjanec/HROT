using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Replication.Services;

namespace Fdp.Toolkit.Replication.Attributes;

/// <summary>
/// ⭐ CE-2503 (📄 docs/designs/malfunctions/DESIGN_Malfunctions.md §3, §8a) — the binary arm of a malfunction request: <c>Malfunction.*</c>, the twins of the JSON paths in
/// <see cref="AttributeCompilerFactory.Build"/> (the <see cref="RuleControlAttributeInstaller"/> twin). The typed handlers gate on <c>CanWrite&lt;MalfunctionControl&gt;()</c> — only the
/// node that owns the entity applies it; anywhere else it is the router's change-request. ⭐ One <c>Write</c> carries all nine and <c>Malfunction.Seq</c> comes LAST: it COMMITS the
/// staged fields into the ring (<see cref="MalfunctionCommands.Commit"/>), remembers the request id for that Seq, and tells the owner to report Pending — the entity's step
/// decides later. A full ring refuses at once, with the reason.
/// </summary>
public sealed class MalfunctionControlAttributeInstaller : IBinaryAttributeInstaller<EntityAttributeChange>
{
    public void Install(BinaryInterpreterBuilder<EntityAttributeChange> builder)
    {
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionOp, (ctx, r) => ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>().StageOp = (MalfunctionOp)Int(r));
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionKind, (ctx, r) => ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>().StageKind = Int(r));
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionRowId, (ctx, r) => ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>().StageRowId = (ushort)Int(r));
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionSeverity, (ctx, r) => ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>().StageSeverity = (float)Dbl(r));
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionDuration, (ctx, r) => ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>().StageDuration = (float)Dbl(r));
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionExpected, (ctx, r) => ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>().StageExpected = (MalfunctionExit)Int(r));
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionWithin, (ctx, r) => ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>().StageWithin = (float)Dbl(r));
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionSource, (ctx, r) => ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>().StageSource = (MalfunctionSource)Int(r));
        builder.RegisterHandler<MalfunctionControl>(AttributeIds.MalfunctionSeq, (ctx, r) =>
        {
            int seq = MalfunctionCommands.Commit(ref ctx.PatchContext.GetUnmanagedComponent<MalfunctionControl>());
            if (ctx.Repo is not { } repo || ctx.RequestId == System.Guid.Empty) return;
            if (seq == 0)
            {
                // a full ring: answered at once — never silently dropped
                EditOutcomes.Report(repo, ctx.RequestId, NetworkIdResolver.RuntimeNetworkIdOf(repo, ctx.Entity), EditStatus.Refused,
                    MalfunctionStep.Reason(MalfunctionStep.RefusedBusy, 0), EditOutcomes.LocalNodeOf(repo, ctx.Entity) is var n and >= 0 ? n : null);
                return;
            }
            MalfunctionRequestIds.Set(repo, ctx.Entity, seq, ctx.RequestId);
            ctx.Deferred = true;
        });
    }

    private static int Int(EntityAttributeChange r) => r.Value.Kind switch
    {
        AttributeValueKind.CsInt64 => (int)r.Value.LongValue,
        AttributeValueKind.CsFloat64 => (int)r.Value.DoubleValue,
        _ => r.Value.IntValue,
    };

    private static double Dbl(EntityAttributeChange r) => r.Value.Kind switch
    {
        AttributeValueKind.CsFloat64 => r.Value.DoubleValue,
        AttributeValueKind.CsInt64 => r.Value.LongValue,
        AttributeValueKind.CsFloat32 => r.Value.FloatValue,
        _ => r.Value.IntValue,
    };
}
