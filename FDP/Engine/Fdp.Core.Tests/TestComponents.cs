using Fdp.Core;

namespace Fdp.Tests
{
    // Shared test component types used across multiple test files

    /// <summary>Wrapper allowing <c>int</c> to be used as an ECS component in tests.</summary>
    [ComponentId(164)]
    public struct IntComponent { public int Value; }

    // ⭐ CE-16024 — StringComponent (165) DELETED, not converted: nothing referenced it anywhere in the
    //   repo, and a topic search of docs/ and .dev/ found no design record claiming it. Deleting a
    //   test-only wrapper that nothing uses removes no capability (R-129's "genuinely dead" arm).

    // ⭐ CE-16024 — FloatComponent (246) is now the PRODUCTION Health (float Current / Max); its two
    //   users (WcrBatch03Tests, FlightRecorderIntegrationTests) just need "a float-carrying component".

    /// <summary>Dedicated component for DataPolicy.NoReplay tests. Not used elsewhere.</summary>
    /// ⛔⛔ CE-16024 — THIS ONE STAYS A FIXTURE, and the reason generalises: its only user does
    ///   <c>RegisterComponent&lt;NoRecordTestComponent&gt;(DataPolicy.NoReplay)</c>, and a
    ///   <c>policyOverride</c> writes <c>ComponentTypeRegistry.SetRecordable/SetSaveable/...</c>
    ///   PROCESS-WIDE, keyed by type id (EntityRepository.cs:863-905). Passing an override for a
    ///   PRODUCTION component rewrites that component's flags for every later test in the process.
    ///   ⇒ a test that overrides a DataPolicy at registration must own the type. 📄 CE-16027.
    [ComponentId(240)]
    public struct NoRecordTestComponent { public int Value; }

    [ComponentId(166)]
    public struct Position
    {
        public float X, Y, Z;
    }

    [ComponentId(167)]
    public struct Velocity
    {
        public float X, Y, Z;
    }

    // ⭐ CE-16024 — the Health fixture (168) is GONE: its users take the PRODUCTION
    //   Fdp.Toolkit.Combat.Components.Health (float Current / Max). ⚠ This also removes a SHADOW —
    //   while the fixture existed, a plain `using Fdp.Toolkit.Combat.Components;` in a file under
    //   namespace Fdp.Tests still bound THIS type, silently.
}
