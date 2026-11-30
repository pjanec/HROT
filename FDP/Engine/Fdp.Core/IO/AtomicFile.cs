#nullable enable
using System;
using System.IO;
using System.Text;

namespace Fdp.Core.IO
{
    /// <summary>
    /// ⭐ <c>CE-4756</c> (📄 <c>docs/DESIGN_Atomic_File_Write.md</c>) — THE one atomic file write: a temp file beside the target, then one move over it. ⛔ The target is NEVER deleted
    /// first (a crash between delete and move would leave no file); a failure removes the temp file and rethrows, the old target untouched. BCL-only, so the SAME source is compiled into
    /// <c>Fdp.Core</c> (seen by <c>Fdp.Toolkits</c> through <c>InternalsVisibleTo</c>) and LINKED, as source, into the assemblies that cannot reference it
    /// (<c>Hrot.AiEditor.Persistence</c> netstandard2.0, <c>NodeEditor.Core</c>, <c>Hrot.Training</c>, <c>Hrot.Editor.AiShared</c>) — the <c>ManagedLayout.cs</c> precedent. ⚠ An assembly that links
    /// it must NOT also be granted <c>InternalsVisibleTo</c> by Fdp.Core: two copies are CS0436.
    /// <para>The POLICIES stay with the callers' wrappers: never-throws, write-only-if-different, all-or-nothing over N files.</para>
    /// </summary>
    internal static class AtomicFile
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        /// <summary>The temp path beside <paramref name="path"/>: <c>path.tmp</c>, or with a GUID when writers may race on one target (<paramref name="uniqueTemp"/>).</summary>
        public static string TempPathFor(string path, bool uniqueTemp = false)
            => uniqueTemp ? path + "." + Guid.NewGuid().ToString("N") + ".tmp" : path + ".tmp";

        /// <summary>Writes <paramref name="text"/> (UTF-8 without a BOM unless <paramref name="encoding"/> says otherwise) atomically. The folder must exist. Throws on failure; the target is untouched and no temp remains.</summary>
        public static void WriteAllText(string path, string text, Encoding? encoding = null, bool uniqueTemp = false)
        {
            if (text is null) throw new ArgumentNullException(nameof(text));
            string tmp = TempPathFor(path, uniqueTemp);
            try
            {
                File.WriteAllText(tmp, text, encoding ?? Utf8NoBom);
                MoveOver(tmp, path);
            }
            catch
            {
                TryDelete(tmp);
                throw;
            }
        }

        /// <summary>Writes <paramref name="bytes"/> atomically (see <see cref="WriteAllText"/>).</summary>
        public static void WriteAllBytes(string path, byte[] bytes, bool uniqueTemp = false)
        {
            if (bytes is null) throw new ArgumentNullException(nameof(bytes));
            string tmp = TempPathFor(path, uniqueTemp);
            try
            {
                File.WriteAllBytes(tmp, bytes);
                MoveOver(tmp, path);
            }
            catch
            {
                TryDelete(tmp);
                throw;
            }
        }

        /// <summary>The move step alone — <paramref name="tmp"/> (already written) over <paramref name="path"/>, replacing it; ⛔ never deletes the target first. For a caller that keeps its own
        /// phases (<c>AtomicMultiFileWriter</c>: write every temp, then move every temp). A failure leaves <paramref name="tmp"/> for the caller to remove.</summary>
        public static void MoveOver(string tmp, string path)
        {
#if NET5_0_OR_GREATER
            File.Move(tmp, path, overwrite: true);
#else
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else
            {
                try { File.Move(tmp, path); }
                catch (IOException) when (File.Exists(path)) { File.Replace(tmp, path, null); }   // the target appeared meanwhile
            }
#endif
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
