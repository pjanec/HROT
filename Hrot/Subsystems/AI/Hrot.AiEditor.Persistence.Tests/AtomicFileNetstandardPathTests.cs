using System;
using System.IO;
using System.Linq;
using Hrot.AiEditor.Persistence;
using Xunit;

namespace Hrot.AiEditor.Persistence.Tests;

/// <summary>
/// ⭐ CE-4756 — the netstandard2.0 build of the ONE atomic write (the source is LINKED into <c>Hrot.AiEditor.Persistence</c>, where <c>File.Replace</c> stands in for
/// <c>File.Move(overwrite)</c>), reached through its two wrappers: an existing target is replaced (no BOM), never deleted first, a failed move removes the temp.
/// </summary>
public sealed class AtomicFileNetstandardPathTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "atomicns-" + Guid.NewGuid().ToString("N"));
    public AtomicFileNetstandardPathTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

    [Fact]
    public void AtomicFile_NetstandardPath()
    {
        string path = Path.Combine(_dir, "x.json");
        File.WriteAllText(path, "old");
        AtomicFileWriter.Write(path, "new content");                        // replaces on netstandard2.0 (File.Replace)
        Assert.Equal(new System.Text.UTF8Encoding(false).GetBytes("new content"), File.ReadAllBytes(path));
        AtomicFileWriter.Write(Path.Combine(_dir, "fresh.json"), "a");      // creates (File.Move)
        Assert.Equal("a", File.ReadAllText(Path.Combine(_dir, "fresh.json")));

        // the emit core's compare-first write: identical ⇒ false, different ⇒ true and replaced
        Assert.False(Hrot.AiEditor.Persistence.Emit.AiEmitCoreBase.WriteAtomic(path, "new content"));
        Assert.True(Hrot.AiEditor.Persistence.Emit.AiEmitCoreBase.WriteAtomic(path, "newer"));
        Assert.Equal("newer", File.ReadAllText(path));

        // a failed move (the target is a directory) removes the temp, and the writer throws
        string dirTarget = Path.Combine(_dir, "isdir");
        Directory.CreateDirectory(dirTarget);
        Assert.ThrowsAny<Exception>(() => AtomicFileWriter.Write(dirTarget, "x"));
        Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
        Assert.Equal("newer", File.ReadAllText(path));
    }
}
