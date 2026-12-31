using System;
using System.IO;
using Fdp.Core;
using Fdp.Core.FlightRecorder;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3939</c> — a managed component written through a COMMAND BUFFER (<c>SetManagedComponentRaw</c>) reaches the next DELTA frame. 📐 It
    /// did not: the raw write only bumped the chunk version by one (HN-001, for snapshot sync), and the recorder re-records a managed chunk only when
    /// its version is newer than the previous capture's WORLD version — so the value stayed out of every delta until the next keyframe while the
    /// entity's mask (stamped with the world version) went in. A seek between them restored the component PRESENT BUT NULL and the door gizmo /
    /// the map's door query crashed the process (a `--mode all` SimHost node: every replica door's `TerrainObjectKey`, set by its ingress, frames 1–59).
    /// </summary>
    [Collection("ComponentRegistry")]
    public class CE3939_ManagedSetThroughACommandBufferIsRecordedTests
    {
        [Theory]
        [InlineData("add")]
        [InlineData("set")]
        public void CE3939_AManagedComponentWrittenThroughACommandBuffer_IsInTheNextDelta_SoASeekRestoresItsValue(string op)
        {
            string path = Path.Combine(Path.GetTempPath(), $"ce3939_{Guid.NewGuid():N}.fdp");
            const long T0 = 10 * TimeSpan.TicksPerSecond;
            try
            {
                using (var repo = new EntityRepository())
                {
                    repo.RegisterComponent<SimTransform>();
                    repo.RegisterManagedComponent<TerrainObjectKey>();
                    var a = repo.CreateEntity(); repo.AddComponent(a, new SimTransform());
                    using var rec = new AsyncRecorder(path);
                    uint prev = 0;
                    for (int f = 0; f < 12; f++)
                    {
                        repo.Tick();
                        repo.GetComponentRW<SimTransform>(a).Position.X = f;
                        if (f == 5)
                        {
                            var door = repo.CreateEntity();   // the replica ghost, created inline …
                            var cmd = new EntityCommandBuffer();
                            if (op == "add") cmd.AddManagedComponent(door, new TerrainObjectKey { Key = "d1" });
                            else cmd.SetManagedComponent(door, new TerrainObjectKey { Key = "d1" });
                            cmd.Playback(repo);               // … and its key through the ingress's command buffer
                        }
                        long wall = T0 + f * TimeSpan.TicksPerSecond / 60;
                        if (f == 0) rec.CaptureKeyframe(repo, wall, blocking: true); else rec.CaptureFrame(repo, prev, wall, blocking: true);
                        prev = repo.GlobalVersion;
                    }
                }
                using var p = new PlaybackController(path);
                using var w = new EntityRepository();
                w.RegisterComponent<SimTransform>(); w.RegisterManagedComponent<TerrainObjectKey>();
                foreach (int target in new[] { 7, 11, 6 })   // every frame after the write is a delta (the only keyframe is frame 0)
                {
                    p.SeekToFrame(w, target);
                    int doors = 0;
                    for (int i = 0; i <= w.MaxEntityIndex; i++)
                    {
                        var e = w.GetEntityByIndex(i);
                        if (e == Entity.Null || !w.IsAlive(e) || !w.HasManagedComponent<TerrainObjectKey>(e)) continue;
                        doors++;
                        Assert.Equal("d1", w.GetComponent<TerrainObjectKey>(e)?.Key);   // ⛔ present-but-null was the crash
                    }
                    Assert.Equal(1, doors);
                }
            }
            finally { try { File.Delete(path); } catch { } }
        }
    }
}
