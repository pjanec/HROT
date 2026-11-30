using System;
using System.IO;
using System.Linq;
using System.Text;
using Fdp.Core.IO;
using Xunit;

namespace Fdp.Tests.IO
{
    /// <summary>⭐ CE-4756 (docs/DESIGN_Atomic_File_Write.md) — the ONE atomic write: it replaces an existing target, and a failure leaves the old bytes and no temp file.</summary>
    public sealed class AtomicFileTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "atomicfile-" + Guid.NewGuid().ToString("N"));
        public AtomicFileTests() => Directory.CreateDirectory(_dir);
        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        [Fact]
        public void AtomicFile_ReplacesAnExistingTarget()
        {
            string path = Path.Combine(_dir, "a.txt");
            File.WriteAllText(path, "old");
            AtomicFile.WriteAllText(path, "new");
            Assert.Equal("new", File.ReadAllText(path));
            Assert.Equal(new byte[] { (byte)'n', (byte)'e', (byte)'w' }, File.ReadAllBytes(path));   // UTF-8, no BOM

            string bin = Path.Combine(_dir, "b.bin");
            AtomicFile.WriteAllBytes(bin, new byte[] { 1, 2 }, uniqueTemp: true);                       // creates
            AtomicFile.WriteAllBytes(bin, new byte[] { 3, 4, 5 }, uniqueTemp: true);                    // replaces
            Assert.Equal(new byte[] { 3, 4, 5 }, File.ReadAllBytes(bin));
            Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
        }

        /// <summary>🔴 Red-proof (compiles): the failure path not removing the temp file ⇒ a <c>.tmp</c> is left ⇒ red.</summary>
        [Fact]
        public void AtomicFile_FailureLeavesTargetAndNoTemp()
        {
            string path = Path.Combine(_dir, "keep.txt");
            File.WriteAllText(path, "old");
            // an unencodable string (a lone surrogate) fails AFTER the temp file is created — strict UTF-8 throws while writing it
            var strict = new UTF8Encoding(false, throwOnInvalidBytes: true);
            Assert.ThrowsAny<Exception>(() => AtomicFile.WriteAllText(path, "bad \ud800 text", strict));
            Assert.Equal("old", File.ReadAllText(path));                  // the old target is untouched
            Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));               // and no temp remains

            // the MOVE fails (the target is a directory): the temp is removed and the directory stays
            string dirTarget = Path.Combine(_dir, "isdir");
            Directory.CreateDirectory(dirTarget);
            Assert.ThrowsAny<Exception>(() => AtomicFile.WriteAllText(dirTarget, "x"));
            Assert.True(Directory.Exists(dirTarget));
            Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
            Assert.Throws<ArgumentNullException>(() => AtomicFile.WriteAllText(path, null!));
        }
    }
}
