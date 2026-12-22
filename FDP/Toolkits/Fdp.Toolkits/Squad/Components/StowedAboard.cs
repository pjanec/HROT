using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Fdp.Toolkit.Squad.Components
{
    /// <summary>
    /// ⭐ <c>CE-13110</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §10.10) — on a SQUAD unit authored with NO men: they are carried aboard
    /// <see cref="Ship"/> until the squad's wave is launched (the removal, with the men's creation, is <c>CE-13111</c>). Not the same as
    /// destroyed: it reads at strength, never "out of the fight", and stands where its ship is (<see cref="CombatEffective.IsStowed"/> and its readers).
    /// Scenario-authored and recorded; Brain group, replicated (<c>dtStowedAboard</c>).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.StowedAboard)]
    [DataPolicy(DataPolicy.Default)]
    public struct StowedAboard
    {
        public EntityLink Ship;
    }
}
