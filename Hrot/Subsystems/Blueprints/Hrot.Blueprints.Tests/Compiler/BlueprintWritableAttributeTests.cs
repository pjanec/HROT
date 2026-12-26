using System.Reflection;
using Hrot.AI.Behaviors;
using Fdp.Core;

namespace Hrot.Blueprints.Tests.Compiler;

/// <summary>
/// CA-03 (Slice W1) -- smoke coverage for <see cref="BlueprintWritableAttribute"/> (co-located with
/// <see cref="ComponentIdAttribute"/> in Fdp.Core, per the design). This is EDITOR-primary (CA-04's
/// write picker) -- the compiler never checks it (see <c>V_ComponentAccessRules</c>'s doc comment) --
/// so this only proves the attribute exists, is reflectable, and can coexist with
/// <see cref="ComponentIdAttribute"/> on the same type (the shape a real writable component takes).
/// </summary>
public sealed class BlueprintWritableAttributeTests
{
    // ⭐⭐ CE-16024 — PRODUCTION components, not fixtures. ⚠ 499 / 498 were RadarWarning /
    //   RadarSignature, and 498 is the id that ACTUALLY DETONATED in this programme
    //   (ChangeCheckPos vs RadarSignature — design §0). This is the third file it was live in.
    //     the MARKED side   -> Hrot.AI.Behaviors.BpComponentDemo, which production declares
    //                          [BlueprintWritable] (the attribute's own doc calls a demo-only
    //                          component owned by no system "exactly the safe case it is meant for")
    //     the UNMARKED side -> SimTransform, which carries no such attribute
    //   ⇒ §4j's refinement applies: "the attribute is the subject" is irreducible only when NO
    //     production component carries it. Here three do.

    [Fact]
    public void BlueprintWritableAttribute_IsPresent_OnMarkedComponent()
    {
        var attr = typeof(BpComponentDemo).GetCustomAttribute<BlueprintWritableAttribute>();
        Assert.NotNull(attr);
    }

    [Fact]
    public void BlueprintWritableAttribute_CoexistsWith_ComponentIdAttribute()
    {
        var componentIdAttr = typeof(BpComponentDemo).GetCustomAttribute<ComponentIdAttribute>();
        Assert.NotNull(componentIdAttr);
        // ⭐ R-16000 — the id comes from its symbolic constant, never a literal. This assertion used
        //   to read `Assert.Equal(499, ...)`, which made the test depend on a number that had nothing
        //   to do with what it checks: that the two attributes COEXIST on one type.
        Assert.Equal(GlobalComponentIds.BpComponentDemo, componentIdAttr!.Id);
    }

    [Fact]
    public void BlueprintWritableAttribute_AbsentByDefault_OnUnmarkedComponent()
    {
        var attr = typeof(SimTransform).GetCustomAttribute<BlueprintWritableAttribute>();
        Assert.Null(attr);
    }
}
