using Fdp.Core;

namespace Fdp.Tests
{
    // Shared test component types used across multiple test files

    // ⭐ CE-16024 — the IntComponent (164) wrapper is GONE: its 16 users take the PRODUCTION
    //   Fdp.Toolkit.Combat.Components.WeaponState, whose `int Ammo` keeps the exact integers the
    //   old `int Value` carried (a float-backed component would not).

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

    // ⭐ CE-16024 — the shared Position (166) / Velocity (167) fixtures are GONE: their users take the
    //   PRODUCTION SimTransform / SimVelocity. ⚠ Several test classes declare their OWN nested Position
    //   or Velocity with a different id — those are untouched, and the COMPILER is what tells the two
    //   apart (a name sweep cannot: "Position" alone matches 61 files, nearly all `stream.Position`).

    // ⭐ CE-16024 — the Health fixture (168) is GONE: its users take the PRODUCTION
    //   Fdp.Toolkit.Combat.Components.Health (float Current / Max). ⚠ This also removes a SHADOW —
    //   while the fixture existed, a plain `using Fdp.Toolkit.Combat.Components;` in a file under
    //   namespace Fdp.Tests still bound THIS type, silently.
}
