using System;
using Fdp.Core.FlightRecorder;

namespace Fdp.Core
{
    /// <summary>⭐ CE-1478 P2 — what a restore needs of a managed table without naming its element type: the entities one chunk covers.</summary>
    public interface IManagedChunkedTable
    {
        /// <summary>Entities per chunk — chunk <c>c</c> covers entity indexes <c>[c * ChunkCapacity, (c + 1) * ChunkCapacity)</c>.</summary>
        int ChunkCapacity { get; }

        /// <summary>⭐ CE-3939 — raise the chunk of <paramref name="index"/> to at least the world's <paramref name="version"/> (after a type-erased write).</summary>
        void StampAtLeast(int index, uint version);
    }

    /// <summary>
    /// Stores managed components (classes, strings, etc.) in GC-managed arrays.
    /// Tier 2 storage for "cold" data that doesn't need the performance of native memory.
    /// Uses standard .NET arrays, so GC manages all memory.
    /// </summary>
    public sealed class ManagedComponentTable<T> : IComponentTable, IManagedChunkedTable, IMemorySized where T : class
    {
        private T?[][] _chunks;
        private readonly int _chunkSize;
        private readonly int _componentTypeId;
        private uint[] _chunkVersions;

        // ⭐ CE-2399 — chunk arrays a Clear() emptied, kept for the next allocation: a pooled SoD snapshot is cleared on every release
        //   and re-synced on the next acquire, and a replay keyframe clears the world, so each re-allocated a T[16384] (128 KB, large-object
        //   heap) per managed chunk. 📐 ≈ 300 KB of garbage per frame on Crossfire (the navigation + EQS snapshots). Never escapes the table.
        private T?[][] _spare = Array.Empty<T?[]>();

        // ⭐ CE-4456 N-1 — the memory census: the reference arrays (8 bytes a slot + the array header), not the objects
        long IMemorySized.NativeBytes => 0;
        long IMemorySized.ManagedSlotBytes
        {
            get
            {
                long n = 0; var chunks = _chunks; var spare = _spare;
                for (int i = 0; i < chunks.Length; i++) if (chunks[i] != null) n += 24 + 8L * chunks[i]!.Length;
                for (int i = 0; i < spare.Length; i++) if (spare[i] != null) n += 24 + 8L * spare[i].Length;
                return n + 24 + 8L * chunks.Length;
            }
        }
        private int _spareCount;

        private T?[] NewChunk()
        {
            if (_spareCount > 0) { var c = _spare[--_spareCount]; _spare[_spareCount] = null!; return c; }
            return new T?[_chunkSize];
        }

        private void Retire(T?[]? chunk)
        {
            if (chunk == null || chunk.Length != _chunkSize) return;
            Array.Clear(chunk);
            if (_spareCount == _spare.Length) Array.Resize(ref _spare, Math.Max(4, _spare.Length * 2));
            _spare[_spareCount++] = chunk;
        }
        
        public ManagedComponentTable(int chunkSize = 16384)
        {
            _chunkSize = chunkSize;
            _componentTypeId = ManagedComponentType<T>.ID;
            
            // Pre-allocate chunk array (but not the actual data arrays yet - lazy)
            int maxChunks = (FdpConfig.MAX_ENTITIES / chunkSize) + 1;
            _chunks = new T[maxChunks][];
            _chunkVersions = new uint[maxChunks];
        }
        
        public int ComponentTypeId => _componentTypeId;
        public Type ComponentType => typeof(T);
        public int ComponentSize => IntPtr.Size; // Reference size
        public int ChunkCapacity => _chunkSize;
        
        // NEW: Type-erased setter
        public void SetRawObject(int index, object value)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            int chunkIndex = index / _chunkSize;
            int localIndex = index % _chunkSize;

            if (_chunks[chunkIndex] == null)
                _chunks[chunkIndex] = NewChunk();

            _chunks[chunkIndex][localIndex] = (T)value;

            // Bump the chunk version so SyncDirtyChunks detects the write on the next
            // SyncFrom call.  Without this, the version stays at 0 and the version-
            // equality check (_chunkVersions[i] == srcVer) silently skips the chunk,
            // leaving managed components absent from SoD snapshots.
            BumpChunkVersion(chunkIndex);
        }

        /// <summary>
        /// ⭐ <c>CE-3939</c> — raise the chunk holding <paramref name="index"/> to at least the world's <paramref name="version"/> after a type-erased
        /// write (<see cref="SetRawObject"/> / <see cref="ClearRaw"/>, the command buffer's path). 📐 Their +1 bump (HN-001) makes the chunk look dirty
        /// to snapshot sync, but the RECORDER re-records a managed chunk only when its version is newer than the previous capture's world version — a
        /// chunk bumped to 1 never was, so the value stayed out of every delta while the entity's mask went in: a seek restored the component present
        /// but null. Never lowers the version (a second write in the same tick stays dirty for snapshot sync).
        /// </summary>
        public void StampAtLeast(int index, uint version)
        {
            int chunkIndex = index / _chunkSize;
            if (version > _chunkVersions[chunkIndex]) _chunkVersions[chunkIndex] = version;
        }

        // NEW: Type-erased getter
        public object GetRawObject(int index)
        {
            var val = this[index];
            if (val == null) return null!;
            return val;
        }

        /// <summary>
        /// Type-erased removal (EntityCommandBuffer playback → RemoveManagedComponentRaw).
        /// </summary>
        /// <remarks>
        /// HN-001 — the bump is load-bearing, exactly as it is in <see cref="SetRawObject"/>.
        /// A removal that leaves the chunk version untouched is invisible to
        /// <see cref="SyncDirtyChunks"/>, whose version-equality check then SKIPS the chunk. The
        /// entity index has no such escape (<c>ApplyComponentFilter</c> bumps its versions on every
        /// sync), so a preview rewind restored the component's PRESENCE bit and left the payload
        /// null — and the next tick dereferenced it. Every payload mutation on this table must make
        /// the chunk look dirty.
        /// </remarks>
        public void ClearRaw(int index)
        {
            int chunkIndex = index / _chunkSize;
            int localIndex = index % _chunkSize;

            if (_chunks[chunkIndex] == null)
                return; // Nothing stored — no state change, so no version change either.

            _chunks[chunkIndex][localIndex] = null;
            BumpChunkVersion(chunkIndex);
        }

        /// <summary>
        /// Marks a chunk dirty for the next <see cref="SyncDirtyChunks"/>. Never lands on 0 —
        /// a fresh table's version is 0, so a 0 here would compare equal to "never written".
        /// </summary>
        private void BumpChunkVersion(int chunkIndex)
        {
            _chunkVersions[chunkIndex] = _chunkVersions[chunkIndex] == 0
                ? 1u
                : _chunkVersions[chunkIndex] + 1u;
        }

        public void Clear()
        {
            // System.Console.WriteLine($"[DEBUG] Clearing Managed Table for {typeof(T).Name}");
            for (int i = 0; i < _chunks.Length; i++) Retire(_chunks[i]);   // ⭐ CE-2399 — kept for reuse, emptied
            Array.Clear(_chunks, 0, _chunks.Length);
            Array.Clear(_chunkVersions, 0, _chunkVersions.Length);
        }
        
        /// <summary>
        /// Efficiently checks if this table has been modified since the specified version.
        /// Uses lazy scan of chunk versions.
        /// </summary>
        public bool HasChanges(uint sinceVersion)
        {
            for (int i = 0; i < _chunkVersions.Length; i++)
            {
                if (_chunkVersions[i] > sinceVersion)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Gets or sets component for an entity. Lazy-allocates chunks.
        /// </summary>
        public T? this[int entityIndex]
        {
            get
            {
                int chunkIndex = entityIndex / _chunkSize;
                int localIndex = entityIndex % _chunkSize;
                
                var chunk = _chunks[chunkIndex];
                if (chunk == null)
                    return null; // Not allocated yet
                
                return chunk[localIndex];
            }
            set
            {
                int chunkIndex = entityIndex / _chunkSize;
                int localIndex = entityIndex % _chunkSize;
                
                // Lazy allocate chunk if needed
                if (_chunks[chunkIndex] == null)
                {
                    _chunks[chunkIndex] = NewChunk();
                }
                
                _chunks[chunkIndex][localIndex] = value;
            }
        }
        
        /// <summary>
        /// Gets reference for read/write access. Allocates chunk if needed.
        /// </summary>
        public ref T? GetRW(int entityIndex, uint version)
        {
            int chunkIndex = entityIndex / _chunkSize;
            int localIndex = entityIndex % _chunkSize;
            
            // Lazy allocate chunk if needed
            if (_chunks[chunkIndex] == null)
            {
                _chunks[chunkIndex] = NewChunk();
            }
            
            // Update version
            _chunkVersions[chunkIndex] = version;
            if (StampTrace.On) StampTrace.Note(typeof(T));   // ⭐ CE-4445 M-4 — who stamps (opt-in)
            
            return ref _chunks[chunkIndex][localIndex];
        }
        
        // POC 2 / P-1 - the slot a pure read of an unallocated chunk points at. Never written (callers hold a ref readonly).
        private static T? _nullSlot;

        /// <summary>
        /// POC 2 / P-1 - a read-only REFERENCE to the slot: stamps NO chunk version and allocates NO chunk
        /// (an unallocated chunk yields a ref to a shared null slot).
        /// </summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public ref readonly T? GetRefRO(int entityIndex)
        {
            int chunkIndex = entityIndex / _chunkSize;
            var chunk = _chunks[chunkIndex];
            if (chunk == null) return ref _nullSlot;
            return ref chunk[entityIndex % _chunkSize];
        }

        /// <summary>
        /// Gets value for read-only access. Does NOT allocate.
        /// Returns null if chunk not allocated.
        /// </summary>
        public T? GetRO(int entityIndex)
        {
            int chunkIndex = entityIndex / _chunkSize;
            int localIndex = entityIndex % _chunkSize;
            
            var chunk = _chunks[chunkIndex];
            if (chunk == null)
                return null;
            
            return chunk[localIndex];
        }
        
        /// <summary>
        /// Sets component value with version tracking.
        /// </summary>
        /// <inheritdoc/>
        public void CopyRowFrom(IComponentTable source, int entityIndex, uint version)
        {
            var value = ((ManagedComponentTable<T>)source).GetRO(entityIndex);
            // ⭐ N-9 (CE-4471) — a value-copied type is copied INTO this table's own instance (allocated once), never shared across worlds
            if (value is IValueCopy<T> && ComponentTypeRegistry.NeedsClone(ManagedComponentType<T>.ID)) value = CopyValue(value, GetRO(entityIndex));
            Set(entityIndex, value, version);
        }

        /// <summary>⭐ N-9 — <paramref name="source"/> copied into <paramref name="mine"/> when that is this table's own distinct instance of the same
        /// type (no allocation), else a fresh clone (the first copy).</summary>
        private static T CopyValue(T source, T? mine)
        {
            var copy = (IValueCopy<T>)source;
            if (mine is not null && !ReferenceEquals(mine, source) && mine.GetType() == source.GetType())
            {
                ((IValueCopy<T>)mine).CopyFrom(source);
                return mine;
            }
            return copy.CloneValue();
        }

        public void Set(int entityIndex, T? value, uint version)
        {
            int chunkIndex = entityIndex / _chunkSize;
            int localIndex = entityIndex % _chunkSize;
            
            // Lazy allocate chunk if needed
            if (_chunks[chunkIndex] == null)
            {
                _chunks[chunkIndex] = NewChunk();
            }
            
            _chunks[chunkIndex][localIndex] = value;
            if (version != 0)
            {
                _chunkVersions[chunkIndex] = version;
                if (StampTrace.On) StampTrace.Note(typeof(T));   // ⭐ CE-4445 M-4 — who stamps (opt-in)
            }
        }

        /// <summary>
        /// Sets a full chunk of data. Used by PlaybackSystem.
        /// </summary>
        public void SetChunk(int chunkIndex, T?[] data, uint version)
        {
             // Ensure capacity
             if (chunkIndex >= _chunks.Length)
             {
                 // Resize logic? Or assume pre-allocated?
                 // Constructor allocates fixed size.
                 // We should probably check bounds.
                 if (chunkIndex >= _chunks.Length) throw new IndexOutOfRangeException("Chunk index out of bounds");
             }
             
             _chunks[chunkIndex] = data;
             _chunkVersions[chunkIndex] = version;
        }
        
        /// <summary>
        /// Gets the version of the chunk containing the entity.
        /// </summary>
        public uint GetVersionForEntity(int entityId)
        {
            int chunkIndex = entityId / _chunkSize;
            return _chunkVersions[chunkIndex];
        }
        
        /// <summary>
        /// Gets chunk version by index (for query system).
        /// </summary>
        public uint GetChunkVersion(int chunkIndex)
        {
            if (chunkIndex >= _chunkVersions.Length)
                return 0;
            return _chunkVersions[chunkIndex];
        }
        
        /// <summary>
        /// Sets component from raw bytes. For managed types, this deserializes the object.
        /// Used by EntityCommandBuffer for type-erased operations.
        /// </summary>
        public unsafe void SetRaw(int entityIndex, IntPtr dataPtr, int size, uint version)
        {
            // For managed types, we can't use raw memory copy
            // The caller needs to have already deserialized the object
            // This is a limitation of the raw API for managed types
            throw new NotSupportedException(
                "SetRaw is not supported for managed components. " +
                "Use Set() with the deserialized object instead.");
        }

        /// <summary>
        /// Ruling 14 — ⛔ not applicable to a managed component: it has no byte layout to patch, so
        /// there is no "the other fields" to preserve. Callers route a managed edit through
        /// <c>SetManagedComponentRaw</c>, which replaces the reference wholesale.
        /// </summary>
        public unsafe void SetRawAt(int entityIndex, int byteOffset, IntPtr src, int size, uint version)
        {
            throw new NotSupportedException(
                "SetRawAt is not supported for managed components — a reference-typed component has "
                + "no byte layout. Replace the object via the managed path instead.");
        }
        
        /// <summary>
        /// Checks if chunk is allocated.
        /// </summary>
        public bool IsChunkAllocated(int chunkIndex)
        {
            return chunkIndex < _chunks.Length && _chunks[chunkIndex] != null;
        }
        
        /// <summary>
        /// Clears a component value (sets to null). Marks the chunk dirty — see
        /// <see cref="ClearRaw"/> for why a silent clear corrupts a later sync.
        /// </summary>
        public void Clear(int entityIndex)
        {
            int chunkIndex = entityIndex / _chunkSize;
            int localIndex = entityIndex % _chunkSize;

            if (_chunks[chunkIndex] != null)
            {
                _chunks[chunkIndex][localIndex] = null;
                BumpChunkVersion(chunkIndex);
            }
        }

        public int TotalChunks => _chunks.Length;

        /// <summary>
        /// Synchronizes dirty chunks from a source table.
        /// Uses shallow copy (Array.Copy) to copy references.
        /// Version tracking avoids unnecessary copies.
        /// </summary>
        /// <summary>
        /// Synchronizes dirty chunks from a source table.
        /// Uses shallow copy (Array.Copy) for normal components.
        /// Uses deep clone for components marked with DataPolicy.SnapshotViaClone.
        /// </summary>
        public void SyncDirtyChunks(ManagedComponentTable<T> source, bool force = false)
        {
            // Check if this type requires cloning
            // ⭐ CE-2394 — the per-T cached id (CE-2389, lock-free, re-resolved after a registry Clear); it asked the registry under its lock
            bool needsClone = ComponentTypeRegistry.NeedsClone(ManagedComponentType<T>.ID);
            
            // Assuming matching configurations by architecture design
            int loopMax = Math.Min(_chunks.Length, source._chunks.Length);
            
            for (int i = 0; i < loopMax; i++)
            {
                // Optimization: Version Check
                uint srcVer = source.GetChunkVersion(i);
                if (!force && _chunkVersions[i] == srcVer)
                    continue;

                // Liveness check: Does source have data?
                // Access source._chunks directly as we are same type
                var srcChunk = source._chunks[i]; 
                
                if (srcChunk == null)
                {
                    // Source is empty. If we have data, clear it.
                    if (_chunks[i] != null)
                    {
                        // ⭐ CE-2399 — kept for reuse (was released for GC)
                        Retire(_chunks[i]);
                        _chunks[i] = null!; 
                    }
                    
                    _chunkVersions[i] = srcVer;
                    continue;
                }

                // Source has data. Ensure we have storage.
                if (_chunks[i] == null)
                {
                    _chunks[i] = NewChunk();
                }
                
                if (needsClone)
                {
                    // ━━━ SLOW PATH: Deep Clone ━━━
                    for (int k = 0; k < _chunkSize; k++)
                    {
                        var srcVal = srcChunk[k];
                        if (srcVal is IValueCopy<T>)
                        {
                            _chunks[i][k] = CopyValue(srcVal, _chunks[i][k]);   // ⭐ N-9 — into this table's own instance, no allocation once warm
                        }
                        else if (srcVal != null)
                        {
                            _chunks[i][k] = FdpAutoSerializer.DeepClone(srcVal);
                        }
                        else
                        {
                            _chunks[i][k] = null!;
                        }
                    }
                }
                else
                {
                    // ━━━ FAST PATH: Shallow Copy ━━━
                    // This relies on components being immutable records or safe by design.
                    Array.Copy(srcChunk, _chunks[i], _chunkSize);
                }

                // Update version
                _chunkVersions[i] = srcVer;
            }
        }
        
        public void Dispose()
        {
            // Let GC handle cleanup
            // We could null out arrays to help GC, but it's not strictly necessary
            for (int i = 0; i < _chunks.Length; i++)
            {
                _chunks[i] = null!;
            }
        }
        public unsafe void* GetRawPointer(int entityIndex)
        {
            throw new NotSupportedException("Cannot get raw pointer for managed component");
        }

        public void SyncFrom(IComponentTable source) => SyncFrom(source, force: false);

        /// <summary>⭐ M-4 (CE-4483) — see <see cref="IComponentTable.InvalidateChunksStampedSince"/>.</summary>
        public void InvalidateChunksStampedSince(uint version)
        {
            for (int i = 0; i < _chunkVersions.Length; i++)
                if (_chunkVersions[i] >= version) _chunkVersions[i] = NativeChunkTable<byte>.NeverSyncedVersion;
        }

        public void SyncFrom(IComponentTable source, bool force)
        {
             if (source is ManagedComponentTable<T> typedSource)
             {
                 this.SyncDirtyChunks(typedSource, force);
             }
             #if FDP_PARANOID_MODE
             else
             {
                 throw new ArgumentException($"Source table type mismatch: {source.GetType().Name}");
             }
             #endif
        }
    }
}
