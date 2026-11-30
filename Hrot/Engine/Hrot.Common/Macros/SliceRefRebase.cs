using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Hrot.Common.Macros
{
    /// <summary>
    /// ⭐⭐ CE-4769 (📄 docs/DESIGN_Scenario_Macros.md §18, SR-58 / SR-65) — the REBASE pass of the ONE slice expansion: a reference that names an entity OF THE SLICE becomes THIS expansion's own child
    /// (<c>ByExact(ChildGuid(root, prefix, local))</c>), so a trigger step's free <c>args</c> — which the run time resolves at step start in a WORLD-global scope — find THIS instance's checkpoint, not the first
    /// instance's. A link spec that is a slice-local GUID is rebased; with <c>localKeys</c> (a macro, SR-65 lexical) so is a slice-local unqualified <c>@Key</c> (the first entity carrying it, SR-188). Anything else
    /// — an outside key (<c>@CounterAttackFrom</c>), a <c>^param</c>, a qualified <c>@A/B</c>, a literal — is left for the run time. ⭐ The ONE applier that opts into <see cref="LeafApplier.EntersRunTimeArgs"/>: every
    /// other pass (load resolve, remap, binding, relocation, the scans) never enters step args, exactly as before.
    /// </summary>
    public sealed class SliceRefRebase : LeafApplier
    {
        private readonly Guid _root;
        private readonly string _prefix;
        private readonly HashSet<Guid> _locals;
        private readonly Dictionary<string, Guid>? _keys;   // key -> the first local GUID carrying it; null = keys are not rebased (a paste)

        public SliceRefRebase(Guid root, string prefix, HashSet<Guid> locals, Dictionary<string, Guid>? keys)
        { _root = root; _prefix = prefix; _locals = locals; _keys = keys; }

        public override bool EntersRunTimeArgs => true;

        private RefSpec Rebase(in RefSpec spec)
        {
            if (spec.Form == RefForm.Exact && _locals.Contains(spec.Exact)) return RefSpec.ByExact(SliceExpander.ChildGuid(_root, _prefix, spec.Exact));
            if (spec.Form == RefForm.Key && _keys is not null)
            {
                string k = spec.KeyText;
                if (k.IndexOf('/') < 0 && _keys.TryGetValue(k, out var local)) return RefSpec.ByExact(SliceExpander.ChildGuid(_root, _prefix, local));
            }
            return spec;
        }

        public override EntityLink Link(EntityLink l) => Rebase(l.Spec) is var s && !s.Equals(l.Spec) ? l.WithSpec(s) : l;
        public override PointLink PointLink(PointLink p) => Rebase(p.Spec) is var s && !s.Equals(p.Spec) ? p.WithSpec(s) : p;
        public override AreaLink Area(AreaLink a) => a.IsShape ? a : Rebase(a.Spec) is var s && !s.Equals(a.Spec) ? a.WithSpec(s) : a;
    }
}
