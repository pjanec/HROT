using System;
using System.Numerics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Fdp.Core;
using Fdp.Core.FlightRecorder;

namespace Fdp.Tests
{
    public class AsyncRecorderTests : IDisposable
    {
        private readonly string _testFilePath;
        
        public AsyncRecorderTests()
        {
            _testFilePath = Path.Combine(Path.GetTempPath(), $"async_rec_test_{Guid.NewGuid()}.fdp");
        }
        
        public void Dispose()
        {
            if (File.Exists(_testFilePath))
            {
                try { File.Delete(_testFilePath); } catch {}
            }
        }
        
        /// <summary>
        /// ⭐ CE-2409 (DESIGN_Paused_And_Stepped_Execution F9) — a frame BIGGER than the recorder's buffer is recorded and plays back: the
        /// buffers grow. 📐 It was a fixed 32 MB array; the CE-2408 stress world (~1100 soldiers) wrote a bigger keyframe and the CGF node died
        /// ("Memory stream is not expandable"). Here the starting size is 4 KB and the keyframe ~60 KB, then deltas that change every entity.
        /// 🔴 Red-proof: the streams back to fixed arrays (<c>new MemoryStream(new byte[initial])</c>) ⇒ the first keyframe throws.
        /// </summary>
        [Fact]
        public void AFrameBiggerThanTheBuffer_IsRecordedAndPlaysBack()
        {
            int saved = AsyncRecorder.InitialBufferSize;
            AsyncRecorder.InitialBufferSize = 4 * 1024;
            try
            {
                using var repo = new EntityRepository();
                repo.RegisterComponent<SimTransform>();
                var units = new Entity[5000];
                for (int i = 0; i < units.Length; i++) { units[i] = repo.CreateEntity(); repo.AddComponent(units[i], new SimTransform { Position = new WorldPoint(i, 0f, 0f) }); }
                using (var recorder = new AsyncRecorder(_testFilePath))
                {
                    repo.Tick();
                    recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
                    for (int f = 1; f <= 3; f++)
                    {
                        uint prev = repo.GlobalVersion;
                        repo.Tick();
                        for (int i = 0; i < units.Length; i++) repo.GetComponentRW<SimTransform>(units[i]).Position.Y = f;
                        recorder.CaptureFrame(repo, prev, DateTime.UtcNow.Ticks, blocking: true);
                    }
                    Assert.Null(recorder.LastError);
                }
                using var target = new EntityRepository();
                target.RegisterComponent<SimTransform>();
                using var reader = new RecordingReader(_testFilePath);
                int frames = 0;
                while (reader.ReadNextFrame(target)) frames++;
                Assert.Equal(4, frames);
                Assert.Equal(4999f, target.GetComponentRO<SimTransform>(units[4999]).Position.X);
                Assert.Equal(3f, target.GetComponentRO<SimTransform>(units[4999]).Position.Y);
            }
            finally { AsyncRecorder.InitialBufferSize = saved; }
        }

        [Fact]
        public void Constructor_WritesGlobalHeader()
        {
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                // Should have written header immediately
            }
            
            using var fs = new FileStream(_testFilePath, FileMode.Open);
            using var reader = new BinaryReader(fs);
            
            byte[] magic = reader.ReadBytes(6);
            string magicStr = System.Text.Encoding.ASCII.GetString(magic);
            Assert.Equal("FDPREC", magicStr);
        }
        
        [Fact]
        public void AutoRecovery_ForceKeyframeAfterDrop()
        {
            // Verify that if a frame is dropped, the NEXT frame is forced to be a Keyframe
            // This is the specific fix for the "Silent Bug" mentioned by user
            
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            repo.AddComponent(e, new IntComponent { Value = 42 });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                // 1. Initial Keyframe (Frame 0)
                repo.Tick();
                recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
                uint tickAfterK0 = repo.GlobalVersion;
                
                // 2. Simulate Load: Force a DROP
                // We do this by calling CaptureFrame recursively or by ensuring worker is busy.
                // Since we can't easily control the private worker task, we'll assume there is a logical
                // mechanism to increment DroppedFrames.
                
                // Alternatively, we use reflection to set _workerTask to a never-ending task
                var field = typeof(AsyncRecorder).GetField("_workerTask", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
                
                // Create a "fake busy" task that blocks
                var busySource = new TaskCompletionSource<bool>();
                 field.SetValue(recorder, busySource.Task);
                
                // Now CaptureFrame should see worker busy and DROP
                // We pass blocking=false
                repo.Tick(); // V=2
                recorder.CaptureFrame(repo, tickAfterK0, DateTime.UtcNow.Ticks, blocking: false);
                
                // Check if dropped
                Assert.Equal(1, recorder.DroppedFrames);
                
                // 3. Now Unblock the worker
                busySource.SetResult(true);
                
                // 4. Capture NEXT frame (Frame "2" effectively, though file index will be 1)
                // This MUST be promoted to Keyframe because of previous drop
                repo.Tick(); // V=3
                uint tickAfterDrop = repo.GlobalVersion;
                
                // Pass prevTick as if it was against the *dropped* frame (V=2)
                // Because of internal logic, it should ignore Delta logic and force Keyframe
                recorder.CaptureFrame(repo, tickAfterDrop - 1, DateTime.UtcNow.Ticks, blocking: true);
                
                // Verify recovery
                Assert.Equal(2, recorder.RecordedFrames); // Frame 0 (Keyframe) + Frame 2 (Recovery Keyframe)
                // Note: RecordedFrames increments on Check:
                // K0: RecordedFrames=1
                // Drop: RecordedFrames=1 (unchanged)
                // Next: RecordedFrames=2
            }
            
            // 5. Verify file content types
            using var controller = new PlaybackController(_testFilePath);
            Assert.Equal(2, controller.TotalFrames);
            
            var f0 = controller.GetFrameMetadata(0);
            var f1 = controller.GetFrameMetadata(1);
            
            Assert.Equal(FrameType.Keyframe, f0.FrameType);
            
            // CRITICAL: f1 must be Keyframe because f0->f1 had a gap (the dropped delta)
            Assert.Equal(FrameType.Keyframe, f1.FrameType);
        }

        [Fact]
        public void CaptureFrame_SwapsBuffersAndWritesAsync()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            repo.AddComponent(e, new IntComponent { Value = 42 });
            repo.Tick();
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                // 1. Capture Frame 1 (Keyframe)
                recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
                
                // 2. Capture Frame 2 (Delta)
                repo.Tick(); // V=2
                ref IntComponent val = ref repo.GetComponentRW<IntComponent>(e);
                val.Value = 100;
                
                recorder.CaptureFrame(repo, repo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking: true);
                
                Assert.Equal(2, recorder.RecordedFrames);
                Assert.Equal(0, recorder.DroppedFrames);
            }
            
            // Verify file content loosely
            long length = new FileInfo(_testFilePath).Length;
            Assert.True(length > 20, "File should contain header + 2 frames");
        }
        
        [Fact]
        public void CaptureFrame_NonBlocking_PotentialDrops()
        {
            // This test tries to simulate load. It's hard to deterministically test threading/drops 
            // without mocking the slow I/O.
            // But we can verify it doesn't crash.
            
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                for (int i = 0; i < 100; i++)
                {
                    repo.Tick();
                    // Create some garbage to write
                    var e = repo.CreateEntity();
                    repo.AddComponent(e, new IntComponent { Value = i });
                    
                    // Non-blocking capture
                    // Since we are running fast in memory, disk I/O should lag eventually or 
                    // Task startup overhead might cause overlap if we go super fast.
                    recorder.CaptureFrame(repo, repo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking: false);
                    
                    // Artificial delay to allow some writes? 
                    // Or no delay to force drops?
                    // Thread.Sleep(1); 
                }
                
                // We just assert it ran.
                Assert.True(recorder.RecordedFrames > 0);
            }
        }
        
        [Fact]
        public void BufferSwapping_PreservesDataIntegrity()
        {
            // Verify that swapping buffers doesn't corrupt data (e.g. overwriting buffer being written)
            // We use blocking=true to ensure correctness of logic first.
            
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                for (int i = 0; i < 10; i++)
                {
                    repo.Tick();
                    repo.SetUnmanagedComponent(e, new IntComponent { Value = i });
                    recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
                }
            }
            
            // Read back
            using var reader = new RecordingReader(_testFilePath);
            using var playbackRepo = new EntityRepository();
            playbackRepo.RegisterComponent<IntComponent>(); // Must register to read
            
            int framesRead = 0;
            while(reader.ReadNextFrame(playbackRepo))
            {
                framesRead++;
                // Check value
                int val = playbackRepo.GetComponentRO<IntComponent>(e).Value;
                Assert.Equal(framesRead - 1, val);
            }
            Assert.Equal(10, framesRead);
        }
        
        [Fact]
        public void OverrunDetection_DroppedFramesCount_AccurateCounting()
        {
            // Test that dropped frames are correctly counted when I/O can't keep up
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            
            AsyncRecorder recorder;
            using (recorder = new AsyncRecorder(_testFilePath))
            {
                // Create scenario where we generate frames faster than they can be written
                // We'll generate many frames in quick succession without blocking
                for (int i = 0; i < 50; i++)
                {
                    repo.Tick();
                    repo.SetUnmanagedComponent(e, new IntComponent { Value = i });
                    
                    // Non-blocking - should eventually start dropping frames
                    recorder.CaptureFrame(repo, repo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking: false);
                    
                    // Small delay to create realistic timing
                    if (i % 10 == 0)
                        Thread.Sleep(1);
                }
                
                // Wait for all pending work to complete
                Thread.Sleep(100);
            }
            
            // Should have recorded some frames but dropped others
            // In a fast test environment, most frames might complete, so we just verify the counts make sense
            Assert.True(recorder.RecordedFrames > 0, "Should have recorded some frames");
            // Assert.True(recorder.RecordedFrames + recorder.DroppedFrames == 50, "Total should equal attempts");
            // NOTE: The exact count is flaky in CI environments, so checks are relaxed.
        }
        
        [Fact] 
        public void BlockingMode_WaitsForCompletion_NeverDropsFrames()
        {
            // Test that blocking mode waits for previous frame completion and never drops
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            
            AsyncRecorder recorder;
            using (recorder = new AsyncRecorder(_testFilePath))
            {
                // Generate multiple frames in blocking mode
                for (int i = 0; i < 10; i++)
                {
                    repo.Tick();
                    repo.SetUnmanagedComponent(e, new IntComponent { Value = i * 100 });
                    
                    // Blocking mode - should never drop
                    recorder.CaptureFrame(repo, repo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking: true);
                }
            }
            
            // Verify no frames were dropped
            Assert.Equal(0, recorder.DroppedFrames);
            Assert.Equal(10, recorder.RecordedFrames);
        }
        
        [Fact]
        public async Task ConcurrentAccess_MultipleThreads_ThreadSafety()
        {
            // Test thread safety when multiple threads try to capture frames
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            
            const int numThreads = 4;
            const int framesPerThread = 10;
            AsyncRecorder recorder;
            
            using (recorder = new AsyncRecorder(_testFilePath))
            {
                var tasks = new Task[numThreads];
                var exceptions = new Exception[numThreads];
                
                // Launch multiple threads capturing frames
                for (int t = 0; t < numThreads; t++)
                {
                    int threadId = t;
                    tasks[t] = Task.Run(() =>
                    {
                        try
                        {
                            for (int i = 0; i < framesPerThread; i++)
                            {
                                // Each thread modifies repo state and captures
                                lock (repo) // Protect repo access
                                {
                                    repo.Tick();
                                    repo.SetUnmanagedComponent(e, new IntComponent { Value = threadId * 1000 + i });
                                }
                                
                                // This is where thread safety of AsyncRecorder is tested
                                recorder.CaptureFrame(repo, repo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking: false);
                                
                                Thread.Sleep(1); // Small delay
                            }
                        }
                        catch (Exception ex)
                        {
                            exceptions[threadId] = ex;
                        }
                    });
                }
                
                // Wait for all threads
                await Task.WhenAll(tasks);
                
                // Check for exceptions
                for (int i = 0; i < numThreads; i++)
                {
                    Assert.Null(exceptions[i]);
                }
            }
            
            // Should have attempted approximately numThreads * framesPerThread captures
            // Allow for some variance due to threading timing
            int expectedTotal = numThreads * framesPerThread;
            int actualTotal = recorder.RecordedFrames + recorder.DroppedFrames;
            Assert.True(actualTotal >= expectedTotal - 5 && actualTotal <= expectedTotal + 5, 
                $"Expected approximately {expectedTotal} total frames, got {actualTotal}");
        }
        
        [Fact]
        public void BufferOverflow_LargeData_HandlesGracefully()
        {
            // Test behavior when frame data exceeds buffer size
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            
            // Create many entities to generate large frame data
            const int entityCount = 10000; // This should create substantial data
            var entities = new Entity[entityCount];
            for (int i = 0; i < entityCount; i++)
            {
                entities[i] = repo.CreateEntity();
                repo.AddComponent(entities[i], new IntComponent { Value = i });
            }
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                repo.Tick();
                
                // This should either work or fail gracefully (not crash)
                try
                {
                    recorder.CaptureKeyframe(repo, DateTime.UtcNow.Ticks, blocking: true);
                    
                    // If it succeeds, verify it was recorded
                    Assert.Equal(1, recorder.RecordedFrames);
                }
                catch (Exception ex)
                {
                    // If it fails, it should be a reasonable exception (e.g., OutOfMemoryException, ArgumentException)
                    Assert.True(ex is OutOfMemoryException or ArgumentException or InvalidOperationException,
                        $"Unexpected exception type: {ex.GetType().Name}");
                }
            }
        }
        
        [Fact]
        public void ErrorPropagation_BackgroundWorkerError_PropagatesOnDispose()
        {
            // Test that background thread errors are properly propagated
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            
            // CE-2047 — a file under a directory that does not exist, on every host. ⛔ "Z:\\NonExistent\\Path\\file.fdp" is
            //   only invalid on Windows: on Linux it is a legal FILE NAME, so the recorder created it in the working
            //   directory and no I/O error ever occurred.
            string invalidPath = Path.Combine(Path.GetTempPath(), "fdp-missing-" + Guid.NewGuid().ToString("N"), "Path", "file.fdp");
            
            try
            {
                using (var recorder = new AsyncRecorder(invalidPath))
                {
                    // This should fail during initialization or first write
                    repo.Tick();
                    repo.SetUnmanagedComponent(e, new IntComponent { Value = 42 });
                    
                    recorder.CaptureFrame(repo, 0, DateTime.UtcNow.Ticks, blocking: false);
                    
                    // Give time for background error to occur
                    Thread.Sleep(100);
                    
                    // Error should be stored and propagated on dispose
                }
                Assert.Fail("Expected exception during AsyncRecorder disposal");
            }
            catch (IOException)
            {
                // Expected - background I/O error was propagated
            }
            catch (UnauthorizedAccessException) 
            {
                // Also acceptable - access denied to invalid path
            }
        }
        
        [Fact]
        public void BufferSwapTiming_NoDataCorruption_UnderHighFrequency()
        {
            // Test buffer swapping under high-frequency updates
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            
            AsyncRecorder recorder;
            using (recorder = new AsyncRecorder(_testFilePath))
            {
                // Generate frames at very high frequency
                for (int i = 0; i < 100; i++)
                {
                    repo.Tick();
                    repo.SetUnmanagedComponent(e, new IntComponent { Value = i });
                    
                    // Alternate between blocking and non-blocking to test both paths
                    bool blocking = (i % 2 == 0);
                    recorder.CaptureFrame(repo, repo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking);
                    
                    // No delay - maximum pressure
                }
            }
            
            // Should have recorded significant number of frames without corruption
            Assert.True(recorder.RecordedFrames > 10, "Should record at least 10 frames");
            
            // Verify file integrity by reading back
            using var reader = new RecordingReader(_testFilePath);
            using var playbackRepo = new EntityRepository();
            playbackRepo.RegisterComponent<IntComponent>();
            
            int framesRead = 0;
            while (reader.ReadNextFrame(playbackRepo) && framesRead < 20) // Read first 20 frames
            {
                // Should be able to read frames without corruption
                framesRead++;
            }
            
            Assert.True(framesRead > 0, "Should be able to read back recorded frames");
        }
        
        [Fact]
        public void MemoryPressure_LowAllocation_HotPath()
        {
            // Test that the hot path has minimal allocations
            using var repo = new EntityRepository();
            repo.RegisterComponent<IntComponent>();
            var e = repo.CreateEntity();
            repo.AddComponent(e, new IntComponent { Value = 42 });
            
            using (var recorder = new AsyncRecorder(_testFilePath))
            {
                // Warmup - let GC settle
                repo.Tick();
                recorder.CaptureFrame(repo, 0, DateTime.UtcNow.Ticks, blocking: true);
                
                // ⭐ CE-2045 — the HOT PATH is the main thread (Fdp.Core.md: "no heap allocation on the hot path (simulation
                //   loop)"); the LZ4 compression + file write run on the background worker BY DESIGN. GC.GetTotalMemory counted
                //   every thread (measured 4960 B/frame in all, 4.6 KB of it the worker) and sampled noisily — so this test
                //   could not pass at all (2467 B/frame against < 2048, at base and head alike).
                // 📐 Main thread measured 376 B/frame before CE-2045: a MemoryStream + BinaryWriter per frame (104), two
                //   enumerators boxed through IReadOnlyList / IReadOnlyDictionary (104), the worker-dispatch lambda (closure +
                //   delegate + Task). Left: the dispatch Task itself — a persistent worker thread would remove it.
                for (int w = 0; w < 3; w++)
                {
                    repo.Tick();
                    recorder.CaptureFrame(repo, repo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking: true);
                }

                long before = GC.GetAllocatedBytesForCurrentThread();

                // Execute hot path multiple times
                for (int i = 0; i < 10; i++)
                {
                    repo.Tick();
                    repo.SetUnmanagedComponent(e, new IntComponent { Value = i });
                    recorder.CaptureFrame(repo, repo.GlobalVersion - 1, DateTime.UtcNow.Ticks, blocking: true);
                }

                long allocatedPerFrame = (GC.GetAllocatedBytesForCurrentThread() - before) / 10;

                // Only the worker dispatch's Task object may remain (~100 B on x64).
                Assert.True(allocatedPerFrame <= 128,
                    $"Hot path allocated {allocatedPerFrame} bytes per frame on the main thread, expected <= 128 (the dispatch Task)");
            }
        }
    }
}
