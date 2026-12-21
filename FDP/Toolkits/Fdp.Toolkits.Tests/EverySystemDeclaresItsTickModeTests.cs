using System;
using System.Linq;
using Fdp.ModuleHost.Abstractions;
using Xunit;

namespace Fdp.Toolkit.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3770</c> — every concrete system in the toolkit assembly declares its <see cref="TickModeAttribute"/> (CE-3293, R-3036: there is no default). The
    /// module host refuses an unmarked system when it is REGISTERED — at boot — so a missing one passed every unit rail and stopped every node from starting
    /// (📐 <c>RadioLinkSystem</c>, CE-13077: 15 / 15 drone scenarios exited 134 in 8 s). This rail moves that refusal to the unit run.
    /// 🔴 Red-proof: <c>RadioLinkSystem</c>'s attribute removed ⇒ red, naming it.
    /// </summary>
    public sealed class EverySystemDeclaresItsTickModeTests
    {
        [Fact]
        public void EveryConcreteToolkitSystem_DeclaresItsTickMode()
        {
            var unmarked = typeof(Fdp.Toolkit.Motion.RadioLinkSystem).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(IEcsModuleSystem).IsAssignableFrom(t)
                            && Attribute.GetCustomAttribute(t, typeof(TickModeAttribute)) == null)
                .Select(t => t.FullName)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();
            Assert.True(unmarked.Length == 0, "systems with no [TickMode]: " + string.Join(", ", unmarked));
        }
    }
}
