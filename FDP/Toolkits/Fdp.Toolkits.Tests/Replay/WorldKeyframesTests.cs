using System.IO;
using Fdp.Core;
using Fdp.Core.FlightRecorder;
using Fdp.Toolkit.Replay;
using Fdp.Toolkit.Replication.Services;
using Xunit;

namespace Fdp.Toolkits.Tests.Replay
{
    // ⭐ CE-16024 — the PRODUCTION SimTransform, not a fixture. ⚠ The three fixtures BELOW stay, and the
    //   reason is specific: this suite ASSERTS EACH COMPONENT'S OWN POLICY
    //   (ComponentTypeRegistry.IsRecordable(...) at the end of the file). Borrowing a production
    //   component there would couple the test to production's policy CHOICES — it would go red if
    //   someone later made that component recordable, for a reason nothing to do with keyframes.
    //   ⇒ "the policy is the subject" is irreducible HERE even though production has components with
    //   each policy, because the test asserts the policy rather than merely needing it.

    /// <summary>A content singleton: never world state (D7).</summary>
    [ComponentId(252)]   // ⭐ CE-3832 — was 494, production TerrainBlock (a process-wide registry refuses two types on one id); 252 is production-FREE (ComponentIdCatalogueTests) and no other fixture of this suite uses it
    [DataPolicy(DataPolicy.NoScenario | DataPolicy.NoReplay)]
    internal sealed class KeyframeTestContent { public string Name = ""; }

    /// <summary>A world-state singleton (unmanaged, so its table is versioned): recorded like a component.</summary>
    [ComponentId(250)]   // ⭐ CE-3832 — was 495, production TerrainFeature: whichever registered first in the test process won, and RunwayChecksTests.CE13144 went red by suite order; 250 is production-FREE and unused by this suite's fixtures
    internal struct KeyframeTestWorldState { public int Value; }

    /// <summary>A managed world-state singleton — see <c>ManagedSingleton_SetBySetSingletonManaged_IsNotInAKeyframe</c>.</summary>
    [ComponentId(496)]
    internal sealed record KeyframeTestManagedState(int Value);

    /// <summary>
    /// ⭐ <c>B1</c> — <see cref="WorldKeyframes"/> (capture a world to RAM, apply it in place), <see cref="AfterRestore"/>,
    /// <see cref="WorldEpoch.Restored"/> and the singleton half of <c>D7</c>.
    /// 📄 docs/DESIGN_Checkpoint_And_Dry_Run_Restore.md §3, D4, D7, D8.
    /// </summary>
    public sealed class WorldKeyframesTests
    {
        private static EntityRepository NewWorld()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            return repo;
        }

        /// <summary>
        /// ⭐ CE-4863 (VE-R, DESIGN_Visual_Effects §7) — a seek restores WHICH effect entities exist, as the recording holds them: an effect born at 32.6 s is not in a world seeked back to 28.6 s (the keyframe apply clears the world, so
        /// the replay-off <c>LifespanSystem</c> is not needed for it), and is there again when the seek goes forward past its birth. Measured live too (editor review, ua-armed-bomber: Lifespan 0 at 28.6 s, 1 at 42.7 s, both ways).
        /// 🔴 Mutation: <c>Apply</c> not clearing the world on a keyframe (PlaybackSystem frameType 1) ⇒ the later decal survives the backward seek ⇒ red.
        /// </summary>
        [Fact]
        public void CE4863_AnEffectBornAfterTheShownTime_IsNotInTheWorldAfterABackwardSeek_AndIsAgainAfterAForwardOne()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Fdp.Toolkit.Time.Lifespan>();
            repo.RegisterComponent<SimTransform>();
            repo.Tick();
            var before = WorldKeyframes.Capture(repo);                       // 28.6 s: no decal yet
            var decal = repo.CreateEntity();
            repo.SetComponent(decal, Fdp.Toolkit.Time.Lifespan.Starting(32.6, 120f)); repo.SetComponent(decal, new SimTransform { Position = new WorldPoint(1f, 0f, 0f) });
            repo.Tick();
            var after = WorldKeyframes.Capture(repo);                        // 42.7 s: the decal is there

            int Decals() { int n = 0; foreach (var _ in repo.Query().With<Fdp.Toolkit.Time.Lifespan>().Build()) n++; return n; }
            Assert.Equal(1, Decals());
            WorldKeyframes.Apply(repo, before);                              // seek back past its birth
            Assert.Equal(0, Decals());
            WorldKeyframes.Apply(repo, after);                               // and forward again
            Assert.Equal(1, Decals());
            WorldKeyframes.Apply(repo, before);
            Assert.Equal(0, Decals());
        }

        [Fact]
        public void Apply_PutsTheCapturedWorldBack_InPlace()
        {
            using var repo = NewWorld();
            var a = repo.CreateEntity(); repo.SetComponent(a, new SimTransform { Position = new WorldPoint(1f, 0f, 0f) });
            var b = repo.CreateEntity(); repo.SetComponent(b, new SimTransform { Position = new WorldPoint(2f, 0f, 0f) });
            repo.Tick();

            var kf = WorldKeyframes.Capture(repo);

            repo.Tick();
            repo.SetComponent(a, new SimTransform { Position = new WorldPoint(99f, 0f, 0f) });
            repo.DestroyEntity(b);
            var c = repo.CreateEntity(); repo.SetComponent(c, new SimTransform { Position = new WorldPoint(3f, 0f, 0f) });

            WorldKeyframes.Apply(repo, kf);

            Assert.Equal(2, repo.EntityCount);
            Assert.True(repo.IsAlive(a));
            Assert.True(repo.IsAlive(b));              // destroyed during the run, back with its handle
            Assert.False(repo.IsAlive(c));             // created during the run, gone
            Assert.Equal(1f, repo.GetComponent<SimTransform>(a).Position.X);
            Assert.Equal(2f, repo.GetComponent<SimTransform>(b).Position.X);
        }

        /// <summary>⭐ D8 — versions only grow: a version that went BACK would make every change-since check skip the restore.</summary>
        [Fact]
        public void Apply_NeverMovesTheVersionBack()
        {
            using var repo = NewWorld();
            repo.SetComponent(repo.CreateEntity(), new SimTransform { Position = new WorldPoint(1f, 0f, 0f) });
            repo.Tick();
            var kf = WorldKeyframes.Capture(repo);
            for (int i = 0; i < 10; i++) repo.Tick();
            uint before = repo.GlobalVersion;

            WorldKeyframes.Apply(repo, kf);

            Assert.True(repo.GlobalVersion > before, $"version {repo.GlobalVersion} must exceed the live {before}");
        }

        /// <summary>⭐ R-3043 + D7 — an apply keeps the LOADED content: a NoReplay singleton is neither recorded nor replaced.</summary>
        [Fact]
        public void Apply_KeepsANoReplaySingleton_AndRestoresAWorldStateOne()
        {
            using var repo = NewWorld();
            var loaded = new KeyframeTestContent { Name = "loaded" };
            repo.SetSingletonManaged(loaded);
            repo.SetSingletonUnmanaged(new KeyframeTestWorldState { Value = 1 });
            repo.Tick();

            var kf = WorldKeyframes.Capture(repo);
            repo.Tick();
            var reloaded = new KeyframeTestContent { Name = "reloaded" };
            repo.SetSingletonManaged(reloaded);
            repo.SetSingletonUnmanaged(new KeyframeTestWorldState { Value = 7 });

            WorldKeyframes.Apply(repo, kf);

            Assert.Same(reloaded, repo.GetSingletonManaged<KeyframeTestContent>());   // not recorded ⇒ not touched
            Assert.Equal(1, repo.GetSingletonUnmanaged<KeyframeTestWorldState>().Value);          // world state ⇒ restored
        }

        /// <summary>
        /// 📐 MEASURED, pinned (restore design §1c): <c>SetSingletonManaged</c> stamps no table version and the recorder writes a
        /// singleton only when its version is past the keyframe's base (0) ⇒ <b>a managed singleton set that way is in NO
        /// keyframe</b>, recordable or not — it survives an apply untouched. ⚠ §6a M1's "recorded" list was the registry's flag,
        /// not keyframe bytes. If this reddens, managed singletons started being recorded: re-check every one of them (D7).
        /// </summary>
        [Fact]
        public void ManagedSingleton_SetBySetSingletonManaged_IsNotInAKeyframe()
        {
            using var repo = NewWorld();
            repo.SetSingletonManaged(new KeyframeTestManagedState(1));
            repo.Tick();
            var kf = WorldKeyframes.Capture(repo);
            repo.SetSingletonManaged(new KeyframeTestManagedState(7));

            WorldKeyframes.Apply(repo, kf);

            Assert.True(ComponentTypeRegistry.IsRecordable(ManagedComponentType<KeyframeTestManagedState>.ID));
            Assert.Equal(7, repo.GetSingletonManaged<KeyframeTestManagedState>()!.Value);
        }

        /// <summary>
        /// 🔴 D7's root cause (§6a M1): a singleton is registered only by its first use (SetSingleton*), and that path set every
        /// type recordable whatever its [DataPolicy] said — WorldEpoch ([Transient]) and the TKB went into every keyframe.
        /// </summary>
        [Fact]
        public void FirstRegistration_HonoursTheDataPolicyAttribute()
        {
            using var repo = NewWorld();
            repo.SetSingletonManaged(new KeyframeTestContent());
            repo.SetSingletonUnmanaged(new KeyframeTestWorldState());
            WorldEpoch.Advance(repo);

            Assert.False(ComponentTypeRegistry.IsRecordable(ManagedComponentType<KeyframeTestContent>.ID));
            Assert.False(ComponentTypeRegistry.IsRecordable(ManagedComponentType<WorldEpoch>.ID));
            Assert.False(ComponentTypeRegistry.IsRecordable(ManagedComponentType<NetworkEntityMap>.ID));
            Assert.False(ComponentTypeRegistry.IsRecordable(ManagedComponentType<Fdp.Interfaces.ITkbDatabase>.ID));
            Assert.True(ComponentTypeRegistry.IsRecordable(ComponentType<KeyframeTestWorldState>.ID));
        }

        /// <summary>⭐ D4 — a restore moves Moved (every per-id cache clears) but NOT Ended (nothing is deleted on the wire).</summary>
        [Fact]
        public void AfterRestore_MovesMoved_ButNotEnded()
        {
            using var repo = NewWorld();
            WorldEpoch.Advance(repo);
            int moved = 0, ended = 0;
            WorldEpoch.Moved(repo, ref moved);
            WorldEpoch.Ended(repo, ref ended);

            var kf = WorldKeyframes.Capture(repo);
            WorldKeyframes.Apply(repo, kf);
            AfterRestore.Run(repo);

            Assert.True(WorldEpoch.Moved(repo, ref moved));
            Assert.False(WorldEpoch.Ended(repo, ref ended));
            Assert.Equal(1, WorldEpoch.Of(repo));        // the same world

            WorldEpoch.Advance(repo);                     // a real boundary moves both
            Assert.True(WorldEpoch.Moved(repo, ref moved));
            Assert.True(WorldEpoch.Ended(repo, ref ended));
        }

        /// <summary>⭐ AfterRestore rebuilds the entity map from the restored world (it indexes entities the apply replaced).</summary>
        [Fact]
        public void AfterRestore_RebuildsTheEntityMap()
        {
            using var repo = NewWorld();
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            var map = new NetworkEntityMap();
            repo.SetSingletonManaged(map);
            var e = repo.CreateEntity();
            repo.SetComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 1001 });
            map.Register(1001, e);
            repo.Tick();
            var kf = WorldKeyframes.Capture(repo);

            repo.Tick();
            var extra = repo.CreateEntity();
            repo.SetComponent(extra, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 1002 });
            map.Register(1002, extra);

            WorldKeyframes.Apply(repo, kf);
            AfterRestore.Run(repo);

            Assert.True(map.TryGetEntity(1001, out var back) && back == e);
            Assert.False(map.TryGetEntity(1002, out _));
        }

        /// <summary>⭐⭐ CE-3329 PW — §12c W4 (CE-3331): after ANY restore the whole restored world is republished — every descriptor's
        /// last-published record is cleared, as a replay seek already did. 🔴 Before, a checkpoint restore / a dry-run exit left the wire
        /// on the abandoned future's samples.</summary>
        [Fact]
        public void AfterRestore_MarksEveryDescriptorDirty_SoTheRestoredWorldIsRepublished()
        {
            using var repo = NewWorld();
            repo.RegisterManagedComponent<Fdp.Toolkit.Replication.Components.EgressPublicationState>();
            var e = repo.CreateEntity();
            var state = new Fdp.Toolkit.Replication.Components.EgressPublicationState();
            state.LastPublishedTickMap[7] = 42;
            repo.SetManagedComponent(e, state);

            AfterRestore.Run(repo);

            Assert.Empty(repo.GetComponent<Fdp.Toolkit.Replication.Components.EgressPublicationState>(e).LastPublishedTickMap);
        }
    }
}
