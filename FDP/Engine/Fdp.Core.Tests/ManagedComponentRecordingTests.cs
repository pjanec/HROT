using System;
using System.IO;
using Xunit;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Core.FlightRecorder;
using MessagePack;

namespace Fdp.Tests
{
    public class ManagedComponentRecordingTests : IDisposable
    {
        private readonly string _testFilePath;
        
        public ManagedComponentRecordingTests()
        {
            _testFilePath = Path.Combine(Path.GetTempPath(), $"managed_rec_{Guid.NewGuid()}.fdp");
        }
        
        public void Dispose()
        {
            try { File.Delete(_testFilePath); } catch {}
        }

        // ⭐ CE-16024 — PRODUCTION components, not fixtures: the managed one is DeviceParams (one
        //   init-only string, [DataPolicy(NoScenario)] ⇒ RECORDED), the unmanaged one is SimTransform.
        //   ⚠ This is an ALLOCATION rail (CE-2397): the substituted types are wider, so it was re-run
        //   and the per-frame budget still holds. Name → Json, X → Position.X.

        /// <summary>⭐ CE-2397 — a delta that changes managed AND unmanaged components records with almost no garbage — also the first
        /// delta after a keyframe — and plays back the same values. ✅ Red-proof: a new T?[16384] per managed chunk again (or dropping the
        /// 64 KB comparison buffers at a keyframe) ⇒ the allocation assertion goes red (≥ 64 KB).</summary>
        [Fact]
        public void CE2397_ADeltaAfterAKeyframe_AllocatesAlmostNothing_AndPlaysBack()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<DeviceParams>();
            repo.RegisterComponent<SimTransform>();
            var ents = new Entity[40];
            for (int i = 0; i < ents.Length; i++)
            {
                ents[i] = repo.CreateEntity();
                repo.AddManagedComponent(ents[i], new DeviceParams { Json = "n" + i });
                repo.AddComponent(ents[i], new SimTransform { Position = new WorldPoint(i, 0f, 0f) });
            }
            var names = new DeviceParams[ents.Length];
            for (int i = 0; i < names.Length; i++) names[i] = new DeviceParams { Json = "m" + i };   // built before any measuring

            var recorder = new Fdp.Core.FlightRecorder.RecorderSystem();
            var frames = new System.Collections.Generic.List<byte[]>();
            var ms = new MemoryStream(8 << 20);
            var w = new BinaryWriter(ms);
            byte[] Take() { w.Flush(); var b = ms.ToArray(); ms.SetLength(0); ms.Position = 0; return b; }

            long allocated = 0;
            for (int round = 0; round < 3; round++)
            {
                repo.Tick();
                recorder.RecordKeyframe(repo, w, 0L);
                frames.Add(Take());
                uint prev = repo.GlobalVersion;
                repo.Tick();
                for (int i = 0; i < ents.Length; i++)
                {
                    repo.SetManagedComponent(ents[i], names[i]);
                    repo.GetComponentRW<SimTransform>(ents[i]).Position.X = 100 * round + i;
                }
                long before = GC.GetAllocatedBytesForCurrentThread();
                recorder.RecordDeltaFrame(repo, prev, w, 0L);
                if (round == 2) allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                frames.Add(Take());
            }
            Assert.True(allocated < 16 * 1024, $"a steady delta after a keyframe allocated {allocated / 1024} KB");

            using var replay = new EntityRepository();
            replay.RegisterComponent<DeviceParams>();
            replay.RegisterComponent<SimTransform>();
            var playback = new Fdp.Core.FlightRecorder.PlaybackSystem();
            foreach (var f in frames.GetRange(frames.Count - 2, 2))
            {
                using var r = new BinaryReader(new MemoryStream(f));
                playback.ApplyFrame(replay, r);
            }
            for (int i = 0; i < ents.Length; i++)
            {
                Assert.Equal("m" + i, replay.GetComponentRO<DeviceParams>(ents[i]).Json);
                Assert.Equal(200f + i, replay.GetComponentRO<SimTransform>(ents[i]).Position.X);
            }
        }

        [Fact]
        public void RecordAndReplay_ManagedComponent_ShouldRestore()
        {
            // Arrange
            using var repo = new EntityRepository();
            repo.RegisterComponent<DeviceParams>();
            
            var e = repo.CreateEntity();
            
            // Act
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                // Tick first
                repo.Tick();
                
                // Then add component
                repo.AddManagedComponent(e, new DeviceParams { Json = "Alpha" });
                
                recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
            }
            
            // Replay
            using var replayRepo = new EntityRepository();
            replayRepo.RegisterComponent<DeviceParams>();
            
            using (var reader = new RecordingReader(_testFilePath))
            {
                reader.ReadNextFrame(replayRepo);
            }
            
            // Assert
            Assert.True(replayRepo.HasManagedComponent<DeviceParams>(e), "Managed component should be restored");
            var comp = replayRepo.GetComponentRO<DeviceParams>(e);
            Assert.NotNull(comp);
            Assert.Equal("Alpha", comp.Json);
        }
    }
}
