using System;
using Fdp.Toolkit.Combat.Components;
using System.IO;
using Xunit;
using Fdp.Core;
using Fdp.Core.FlightRecorder;

namespace Fdp.Tests
{
    /// <summary>
    /// Tests to verify that delta frame recording and version tracking work correctly.
    /// This addresses the critical bug where modifications after Tick() were not captured in deltas.
    /// </summary>
    public class DeltaFrameVersioningTests : IDisposable
    {
        private readonly string _testFilePath;
        
        public DeltaFrameVersioningTests()
        {
            _testFilePath = Path.Combine(Path.GetTempPath(), $"delta_versioning_test_{Guid.NewGuid()}.fdp");
        }
        
        public void Dispose()
        {
            try { File.Delete(_testFilePath); } catch {}
        }

        [Fact]
        public void DeltaFrameRecording_CorrectTickOrder_CapturesChanges()
        {
            // This test validates the correct order: Tick() -> Modify -> Record
            using var repo = new EntityRepository();
            repo.RegisterComponent<WeaponState>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new WeaponState { Ammo = 0 });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                // Frame 0: Keyframe
                repo.Tick(); // V=2
                repo.SetUnmanagedComponent(e, new WeaponState { Ammo = 100 });
                recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
                uint prevTick = repo.GlobalVersion;
                
                // Frame 1: Delta (CORRECT ORDER)
                repo.Tick(); // V=3
                repo.SetUnmanagedComponent(e, new WeaponState { Ammo = 200 }); // Modified at V=3
                recorder.CaptureFrame(repo, prevTick, DateTime.UtcNow.Ticks, blocking: true); // Record against V=2
                prevTick = repo.GlobalVersion;
                
                // Frame 2: Delta
                repo.Tick(); // V=4
                repo.SetUnmanagedComponent(e, new WeaponState { Ammo = 300 }); // Modified at V=4
                recorder.CaptureFrame(repo, prevTick, DateTime.UtcNow.Ticks, blocking: true); // Record against V=3
            }
            
            // Verify: Playback all frames
            using var targetRepo = new EntityRepository();
            targetRepo.RegisterComponent<WeaponState>();
            
            using var reader = new RecordingReader(_testFilePath);
            
            Assert.True(reader.ReadNextFrame(targetRepo)); // Frame 0
            Assert.Equal(100, targetRepo.GetComponentRO<WeaponState>(e).Ammo);
            
            Assert.True(reader.ReadNextFrame(targetRepo)); // Frame 1
            Assert.Equal(200, targetRepo.GetComponentRO<WeaponState>(e).Ammo);
            
            Assert.True(reader.ReadNextFrame(targetRepo)); // Frame 2
            Assert.Equal(300, targetRepo.GetComponentRO<WeaponState>(e).Ammo);
        }

        [Fact]
        public void DeltaFrameRecording_IncorrectTickOrder_FailsToCaptureChanges()
        {
            // This test documents the WRONG order and shows it fails
            // ORDER: Modify -> Tick() -> Record (WRONG!)
            using var repo = new EntityRepository();
            repo.RegisterComponent<WeaponState>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new WeaponState { Ammo = 0 });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                // Frame 0: Keyframe
                repo.Tick(); // V=2
                repo.SetUnmanagedComponent(e, new WeaponState { Ammo = 100 });
                recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
                
                // Frame 1: Delta (WRONG ORDER - will fail)
                uint prevTick = repo.GlobalVersion; // V=2
                repo.SetUnmanagedComponent(e, new WeaponState { Ammo = 200 }); // Modified at V=2
                repo.Tick(); // V=3
                // Now currentVersion=3, modification wasAt V=2, prevTick=2
                // Check: 2 > 2? FALSE - change not captured!
                recorder.CaptureFrame(repo, prevTick, DateTime.UtcNow.Ticks, blocking: true);
            }
            
            // Verify: The delta frame will be empty (no data captured)
            using var targetRepo = new EntityRepository();
            targetRepo.RegisterComponent<WeaponState>();
            
            using var reader = new RecordingReader(_testFilePath);
            
            Assert.True(reader.ReadNextFrame(targetRepo)); // Frame 0
            Assert.Equal(100, targetRepo.GetComponentRO<WeaponState>(e).Ammo);
            
            Assert.True(reader.ReadNextFrame(targetRepo)); // Frame 1 (delta is empty!)
            // Value should still be 100 because delta didn't capture the change to 200
            Assert.Equal(100, targetRepo.GetComponentRO<WeaponState>(e).Ammo);
        }

        [Fact]
        public void DeltaFrameSize_ContainsComponentData_NotJustHeader()
        {
            // Verify that delta frames actually contain component data
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = new WorldPoint(0, 0, 0) });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                // Keyframe
                repo.Tick();
                recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
                uint prevTick = repo.GlobalVersion;
                
                // Delta with change
                repo.Tick();
                repo.SetUnmanagedComponent(e, new SimTransform { Position = new WorldPoint(99, 88, 77) });
                recorder.CaptureFrame(repo, prevTick, DateTime.UtcNow.Ticks, blocking: true);
            }
            
            // Analyze file to check delta frame size
            using var controller = new PlaybackController(_testFilePath);
            Assert.Equal(2, controller.TotalFrames);
            
            var keyframeMetadata = controller.GetFrameMetadata(0);
            var deltaMetadata = controller.GetFrameMetadata(1);
            
            // Delta should be MORE than just its header: Tick(8) + Type(1) + WallClock(8) + DestroyCount(4) + EventCounts(8)
            // + SingletonCount(4) + ChunkCount(4) = 37 bytes, plus one chunk record (4 × int = 16) carrying the component's 12 bytes.
            // ⭐ CE-2392 — a delta writes a chunk's USED PREFIX (here one 12-byte slot), no longer the whole 64 KB chunk, so the size
            //   is checked uncompressed against that floor. ⛔ SUPERSEDED: CompressedSize > 100 (it assumed 64 KB of chunk data).
            Assert.True(deltaMetadata.UncompressedSize >= 37 + 16 + 12,
                $"Delta frame size {deltaMetadata.UncompressedSize} is too small - likely contains no component data");
                
            // Verify the delta actually applied the change
            using var targetRepo = new EntityRepository();
            targetRepo.RegisterComponent<SimTransform>();
            
            using var reader = new RecordingReader(_testFilePath);
            reader.ReadNextFrame(targetRepo); // Keyframe
            reader.ReadNextFrame(targetRepo); // Delta
            
            ref readonly var pos = ref targetRepo.GetComponentRO<SimTransform>(e);
            Assert.Equal(99f, pos.Position.X);
            Assert.Equal(88f, pos.Position.Y);
            Assert.Equal(77f, pos.Position.Z);
        }

        [Fact]
        public void VersionTracking_ComponentModification_UpdatesChunkVersion()
        {
            // Verify that modifying a component updates its chunk version correctly
            using var repo = new EntityRepository();
            repo.RegisterComponent<WeaponState>();
            
            var e = repo.CreateEntity();
            repo.AddComponent(e, new WeaponState { Ammo = 42 });
            
            repo.Tick(); // V=2
            uint tickBeforeModification = repo.GlobalVersion;
            
            // Get the component table to check version
            var table = repo.GetComponentTable<WeaponState>();
            uint versionBefore = table.GetVersionForEntity(e.Index);
            
            // Modify the component
            repo.SetUnmanagedComponent(e, new WeaponState { Ammo = 100 });
            
            uint versionAfter = table.GetVersionForEntity(e.Index);
            
            // Version should have been updated
            Assert.True(versionAfter > versionBefore, 
                $"Component version should increase after modification. Before: {versionBefore}, After: {versionAfter}");
            Assert.Equal(tickBeforeModification, versionAfter);
        }

        // ⭐ CE-16024 — the PRODUCTION SimTransform, not a fixture (bare repository, no systems,
        //   nothing aliases it, no allocation rail in this class).
    }
}
