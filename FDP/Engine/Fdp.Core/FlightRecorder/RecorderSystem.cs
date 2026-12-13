using Fdp.Core;
using System;
using System.Collections.Generic;
using System.IO;

namespace Fdp.Core.FlightRecorder
{
    /// <summary>
    /// Core Flight Recorder system.
    /// Implements high-frequency (60Hz) state snapshots using raw memory copy strategy.
    /// Based on FDP-DES-001 and FDP-DES-002 design.
    /// </summary>
    public class RecorderSystem
    {
        // Special ID for EntityIndex hot (component-mask) chunks
        internal const int ENTITY_INDEX_TYPE_ID = -1;
        // Special ID for EntityIndex cold (metadata) chunks
        internal const int ENTITY_INDEX_COLD_TYPE_ID = -2;   // ⭐ CE-4093 — internal: WorldChangeCheck walks a keyframe by these ids

        // Reusable scratch buffer for chunk copying (64KB)
        private readonly byte[] _scratchBuffer = new byte[FdpConfig.CHUNK_SIZE_BYTES];
        // Reusable liveness buffer (Max items per chunk = 64KB if 1 byte components)
        private readonly bool[] _livenessBuffer = new bool[FdpConfig.CHUNK_SIZE_BYTES];

        private delegate int ManagedRecorderDelegate(object table, EntityIndex index, BinaryWriter writer, uint prevTick);
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, ManagedRecorderDelegate> _managedRecorders = new();

        // ⭐ CE-2045 — table type → its managed recorder, or null for an unmanaged table; built once per type.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, ManagedRecorderDelegate?> _recorderByTableType = new();

        private static ManagedRecorderDelegate? ManagedRecorderFor(Type tableType)
            => _recorderByTableType.GetOrAdd(tableType, static t =>
            {
                if (!t.IsGenericType || t.GetGenericTypeDefinition() != typeof(ManagedComponentTable<>)) return null;
                Type componentType = t.GetGenericArguments()[0];
                return _managedRecorders.GetOrAdd(componentType, static ct =>
                {
                    var method = typeof(RecorderSystem).GetMethod(nameof(RecordManagedTableAdapter),
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
                        .MakeGenericMethod(ct);
                    return (ManagedRecorderDelegate)Delegate.CreateDelegate(typeof(ManagedRecorderDelegate), method);
                });
            });
        
        /// <summary>
        /// ID threshold below which entities are NOT recorded.
        /// Defaults to 0 (records everything).
        /// Set to FdpConfig.SYSTEM_ID_RANGE to exclude system entities.
        /// </summary>
        public int MinRecordableId { get; set; } = 0;

        /// <summary>
        /// Optional entity filter predicate.  When <c>null</c> (default), all entities
        /// above <see cref="MinRecordableId"/> are recorded — existing behaviour is
        /// completely unchanged.
        /// <para>
        /// When set, <c>FillLiveness</c> calls the predicate for every active entity;
        /// entities for which the predicate returns <c>false</c> are treated as
        /// non-live and their data is zeroed in the scratch buffer before writing.
        /// The predicate receives the full <see cref="Entity"/> handle (index +
        /// generation) so it can guard against recycled slots.
        /// </para>
        /// </summary>
        public Predicate<Entity>? EntityFilter { get; set; } = null;

        /// <summary>
        /// ⭐ <c>CE-3299</c> B2 — which component types (component tables, the entity masks, singletons) this recorder writes. Null: the
        /// recordable set (<see cref="ComponentTypeRegistry.IsRecordable"/>, no <c>NoReplay</c>) — every recording. A dry run's RAM
        /// keyframe sets it to carry what the dry run puts back (restore design D12, B2).
        /// </summary>
        public Func<int, bool>? ComponentTypeFilter { get; set; } = null;

        /// <summary>⭐ B2 — false: no singleton is written (a dry run never rewinds a singleton — <c>SyncFrom</c> did not either).</summary>
        public bool RecordSingletonTables { get; set; } = true;

        private bool Records(int typeId) => ComponentTypeFilter?.Invoke(typeId) ?? RecordableMask().IsSet(typeId);

        /// <summary>⭐ CE-3565 — singletons follow the RECORDING's rule (what a checkpoint carries) whatever <see cref="ComponentTypeFilter"/> says: the dry
        /// run copies every component type but only the singletons a recording carries, so a Transient singleton (a debug switch set during the preview,
        /// a node's bookkeeping) is never put back.</summary>
        public bool SingletonsRecordedOnly { get; set; }

        // ⭐ CE-2392 — the recordable set as a mask, rebuilt only when the registry's recordable set moved: Records() asked the registry under
        //   its lock (a Dictionary lookup) for every table every frame. 📐 8.7 % of the main thread on Crossfire (4 worlds), dotnet-trace.
        private BitMask512 _recordableMask;
        private int _recordableMaskVersion = int.MinValue;
        private BitMask512 RecordableMask()
        {
            int v = ComponentTypeRegistry.RecordableVersion;
            if (v != _recordableMaskVersion)
            {
                var mask = new BitMask512();
                foreach (var id in ComponentTypeRegistry.GetRecordableTypeIds()) mask.SetBit(id);
                _recordableMask = mask;
                _recordableMaskVersion = v;
            }
            return _recordableMask;
        }

        // ⭐ CE-3332 — the bytes each unmanaged chunk last went to the recording with (key: type id, chunk); cleared by a keyframe
        // ⭐ CE-2392 — a full-chunk buffer plus the length last written: a delta writes only the used prefix, which grows as entities spawn
        private sealed class LastChunk { public readonly byte[] Bytes = new byte[FdpConfig.CHUNK_SIZE_BYTES]; public int Length = -1; }
        private readonly Dictionary<long, LastChunk> _lastChunkBytes = new();

        /// <summary>⭐ CE-3332 — did this chunk's sanitized bytes (in the scratch buffer) differ from what it was last recorded with? Keeps the
        /// new bytes. Allocates only the first time a chunk is seen.</summary>

        /// <summary>⭐ CE-1478 P6 — the component-type-id flag of a BLOCK-RUN record (format v8): the record holds only the 64-byte blocks that differ from the chunk's last recorded bytes. Component ids are &lt; 512, so bit 30 is free (⛔ the entity-index ids −1 / −2 are negative: a reader tests <c>typeId &gt; 0</c> first).</summary>
        public const int BlockRecordFlag = 0x40000000;
        /// <summary>⭐ CE-1478 P6 — the diff granularity (a cache line): 📐 on the 1 000-man recording 5.4 % of the changed chunks' 64-byte blocks differ (MEASURE §5), and the biggest type (a 4 096-byte row) changes ~1 % of its blocks — a block run beats a whole-row record there.</summary>
        public const int BlockSize = 64;

        /// <summary>⭐ CE-1478 P6 (format v8) — write a delta's unmanaged chunk as the 64-byte blocks that moved (default), not the chunk's whole used prefix. Off ⇒ the v7 body (an equivalence rail records both).</summary>
        public bool BlockDeltas { get; set; } = EnvVars.Read(EnvVars.HrotRecordBlockDeltas) != "0";   // the env switch is for measuring (MEASURE §9)

        private readonly byte[] _blockBuf = new byte[FdpConfig.CHUNK_SIZE_BYTES * 2 + 64];

        /// <summary>
        /// ⭐ CE-3332 — did this chunk's sanitized bytes (in the scratch buffer) differ from what it was last recorded with? Keeps the new bytes.
        /// ⭐ CE-1478 P6 — <paramref name="blockPayload"/> &gt; 0: the diff against those last bytes as block runs (in <c>_blockBuf</c>) is SMALLER than the prefix; write it instead.
        /// </summary>
        private bool ChunkBytesMoved(int typeId, int chunk, int bytes, out int blockPayload)
        {
            blockPayload = 0;
            long key = ((long)typeId << 32) | (uint)chunk;
            var now = new ReadOnlySpan<byte>(_scratchBuffer, 0, bytes);
            if (!_lastChunkBytes.TryGetValue(key, out var last)) _lastChunkBytes[key] = last = new LastChunk();
            else if (last.Length == bytes && now.SequenceEqual(new ReadOnlySpan<byte>(last.Bytes, 0, bytes))) return false;
            else if (BlockDeltas && last.Length > 0 && last.Length <= bytes) blockPayload = BuildBlockRuns(now, last.Bytes, last.Length);
            now.CopyTo(last.Bytes);
            last.Length = bytes;
            return true;
        }

        // [totalBytes:int][runCount:int] then per run [firstBlock:int][blockCount:int][the blocks' bytes] — the last block of a chunk may be short.
        // Returns the payload length, or 0 when it would not be smaller than the prefix. Blocks past the old length count as moved.
        private int BuildBlockRuns(ReadOnlySpan<byte> now, byte[] lastBytes, int oldLen)
        {
            int n = now.Length;
            var last = new ReadOnlySpan<byte>(lastBytes, 0, oldLen);
            var buf = _blockBuf;
            int w = 8, runs = 0, pos = 0;
            while (pos < n)
            {
                if (pos < oldLen)
                {
                    pos += now.Slice(pos, oldLen - pos).CommonPrefixLength(last.Slice(pos, oldLen - pos));
                    if (pos >= n) break;
                }
                int start = pos & ~(BlockSize - 1), end = start;
                while (end < n)
                {
                    int blockEnd = Math.Min(end + BlockSize, n);
                    bool moved = blockEnd > oldLen || !now.Slice(end, blockEnd - end).SequenceEqual(last.Slice(end, blockEnd - end));
                    if (!moved) break;
                    end = blockEnd;
                }
                if (end == start) { pos = start + BlockSize; continue; }   // cannot happen (pos sits in a moved block); never loop
                if (w + 8 + (end - start) >= n) return 0;                  // not smaller than the prefix
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(w), start / BlockSize);
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(w + 4), (end - start + BlockSize - 1) / BlockSize);
                now.Slice(start, end - start).CopyTo(buf.AsSpan(w + 8));
                w += 8 + (end - start);
                runs++;
                pos = end;
            }
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(0), n);
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(4), runs);
            return w;
        }

        private EntityRepository? _destructionRepo;   // ⭐ CE-3335 — the world this recorder's destruction mark belongs to
        private long _destructionMark;

        /// <summary>
        /// Records a delta frame containing only changed data since prevTick.
        /// Writes to the provided BinaryWriter.
        /// </summary>
        /// <param name="repo">Entity repository</param>
        /// <param name="prevTick">Previous version for delta comparison</param>
        /// <param name="writer">Binary writer to write to</param>
        /// <param name="wallClockTicks">UTC wall-clock ticks at time of capture (DateTime.UtcNow.Ticks)</param>
        /// <param name="eventBus">Optional event bus for event recording</param>
        public void RecordDeltaFrame(EntityRepository repo, uint prevTick, BinaryWriter writer,
            long wallClockTicks, FdpEventBus? eventBus = null, bool serializeReadBuffer = false)
        {
            PrepareLiveness(repo);   // ⭐ CE-2416
            // ---------------------------------------------------------
            // 1. WRITE FRAME METADATA
            // ---------------------------------------------------------
            writer.Write((ulong)repo.SimulationTick); // Current Tick (frame clock, ulong) - Explicit Cast!
            writer.Write((byte)0);            // Type: Delta (0)
            writer.Write(wallClockTicks);     // WallClockTicks (long, 8 bytes)
            
            // ---------------------------------------------------------
            // 2. WRITE DESTRUCTIONS
            // ---------------------------------------------------------
            // ⭐ CE-3335 — the deaths since THIS recorder's mark: the recorder no longer empties the world's log (another reader shares it)
            if (!ReferenceEquals(repo, _destructionRepo)) { _destructionRepo = repo; _destructionMark = 0; }
            var destroyed = repo.ReadDestructions(ref _destructionMark);
            int destroyedCount = destroyed.Length;
            writer.Write(destroyedCount);
            
            for (int i = 0; i < destroyed.Length; i++)
            {
                var e = destroyed[i];
                writer.Write(e.Index);
                writer.Write(e.Generation);
            }
            
            // ---------------------------------------------------------
            // 3. WRITE EVENTS (if eventBus provided)
            // ---------------------------------------------------------
            // Note: eventBus parameter is optional for backward compatibility
            // When null, this section writes 0 streams (no events)
            int eventStreams = WriteEvents(writer, eventBus, serializeReadBuffer);
            
            // ---------------------------------------------------------
            // 4. RECORD SINGLETONS
            // ---------------------------------------------------------
            RecordSingletons(repo, writer, prevTick);
            
            // ---------------------------------------------------------
            // 5. DIRTY SCAN & WRITE (PER TABLE)
            // ---------------------------------------------------------
            var componentTables = repo.ComponentTablesForRecording;   // ⭐ CE-2045 — concrete: struct enumerator, no box per frame
            var entityIndex = repo.GetEntityIndex();
            
            // We write a "Chunk Blobs" count. 
            // A "Chunk Blob" is (ChunkID, TypeID, Data).
            // We no longer group by ChunkID because Chunk 0 of Type A != Chunk 0 of Type B.
            
            long chunkCountPos = writer.BaseStream.Position;
            writer.Write(0); // Placeholder for ChunkCount
            int actualChunkCount = 0;
            int movedChunkCount = 0;   // ⭐ CE-3332 — chunks whose recorded BYTES moved (the Changed flag), not only their version
            BuildStructuralPrefix(entityIndex, prevTick);   // ⭐ CE-3243 — once per delta, before any chunk asks

            // ----------------------------------------------------------------
            // 3.1 FLUSH ENTITY INDEX (Structural Data)
            // MUST be written before components so receiver can revive entities first?
            // Actually, Playback processes full frame before RebuildMetadata, so order doesn't strictly matter
            // provided we have it.
            // But having headers allows validating component masks.
            // ----------------------------------------------------------------
            
            // Entity Index Chunk Iteration
            int indexTotalChunks = entityIndex.GetTotalChunks();
            int indexCapacity = entityIndex.GetChunkCapacity(); // 682 usually
            
            // D004 (P2 open item): Cold chunks are only written when ChunkHasStructuralChanges
            // returns true (which checks EntityMetadataCold.LastChangeTick). Cold-only field
            // modifications that bypass LastChangeTick stamping (e.g., direct GetMetadata()
            // ref access without going through SetLifecycleState/AddComponent) are not
            // captured in delta frames. Proper fix: also check the cold NativeChunkTable
            // per-chunk version separately. Tracked in DEBT-TRACKER D004.
            // ⭐ CE-4327 — SetAuthority (the ownership handover) now stamps LastChangeTick on a real change, so a handover IS captured;
            // only a direct cold write that bypasses every setter is not.
            for (int c = 0; c < indexTotalChunks; c++)
            {
               if ((c + 1) * indexCapacity <= MinRecordableId) continue;

               // Check if chunk has ACTIVE entities
               int pop = entityIndex.GetChunkPopulation(c);
               // Structural change check: Did headers change?
               // If headers changed, we MUST send them.
               // Header change == StructuralChange.
               // ChunkHasStructuralChanges checks LastChangeTick inside the chunk.
               // FIX: Pass startID (c*capacity), not chunkIndex (c)!
               if (ChunkHasStructuralChanges(entityIndex, c * indexCapacity, indexCapacity, prevTick))
               {
                   // Sanitize Headers
                   // Liveness is determined by... checking validity?
                   // EntityIndex headers ARE the source of truth.
                   // SanitizeChunk on EntityIndex will zero out !IsActive slots.
                   
                   // Careful: We need to know which slots are active to sanitize.
                   // The headers themselves say if they are active.
                   // So SanitizeChunk implementation in EntityIndex should use IsActive flag within the header itself?
                   // But SanitizeChunk takes "liveness" span.
                   // So we must generate liveness span FROM the headers.
                   // Circular? Yes, but safe. 
                   // Read Headers -> Build Liveness -> Sanitize (Zero dead) -> Write.
                   
                   // Reuse shared liveness buffer
                   FillLiveness(entityIndex, c * indexCapacity, indexCapacity, _livenessBuffer);
                   
                   // Safe sanitization: Copy first, then sanitize the copy
                   int bytes = entityIndex.CopyHotChunkToBuffer(c, _scratchBuffer);
                   
                   if (bytes > 0)
                   {
                       // 1. Zero out dead entities in the hot chunk
                       SanitizeScratchBuffer(_scratchBuffer, bytes, System.Runtime.CompilerServices.Unsafe.SizeOf<BitMask512>(), new ReadOnlySpan<bool>(_livenessBuffer, 0, indexCapacity));
                       
                       // 2. Filter Component Masks (Remove transient bits)
                       // 2. Filter Component Masks (Remove transient bits)
                       // Ideally we compute this once per frame
                       var recordableMask = GetRecordableMask();
                       SanitizeHotChunkMask(_scratchBuffer, bytes, recordableMask);
                       
                       actualChunkCount++; movedChunkCount++;
                       writer.Write(c);
                       writer.Write(1); // Count = 1 (hot chunk only; cold follows immediately)
                       writer.Write(ENTITY_INDEX_TYPE_ID);
                       writer.Write(bytes);
                       writer.Write(_scratchBuffer, 0, bytes);
                   }

                   // Write cold chunk for the corresponding cold chunk indices
                   int coldCapacity = entityIndex.GetColdChunkCapacity();
                   int firstColdChunk = (c * indexCapacity) / coldCapacity;
                   int lastColdChunk  = Math.Min(((c + 1) * indexCapacity - 1) / coldCapacity,
                                                  entityIndex.GetColdTotalChunks() - 1);
                   for (int cc = firstColdChunk; cc <= lastColdChunk; cc++)
                   {
                       int coldBytes = entityIndex.CopyColdChunkToBuffer(cc, _scratchBuffer);
                       if (coldBytes > 0)
                       {
                           // Sanitize: zero out non-recordable entities in the cold chunk
                           FillLiveness(entityIndex, cc * coldCapacity, coldCapacity, _livenessBuffer);
                           SanitizeScratchBuffer(_scratchBuffer, coldBytes,
                               System.Runtime.CompilerServices.Unsafe.SizeOf<EntityMetadataCold>(),
                               new ReadOnlySpan<bool>(_livenessBuffer, 0, coldCapacity));
                           actualChunkCount++; movedChunkCount++;
                           writer.Write(cc);
                           writer.Write(1);
                           writer.Write(ENTITY_INDEX_COLD_TYPE_ID);
                           writer.Write(coldBytes);
                           writer.Write(_scratchBuffer, 0, coldBytes);
                       }
                   }
               }
            }

            // ----------------------------------------------------------------
            // 3.2 FLUSH COMPONENT TABLES
            // ----------------------------------------------------------------
            
            foreach (var kvp in componentTables)
            {
                var table = kvp.Value;
                if (!Records(table.ComponentTypeId)) continue;
                
                // Only support unmanaged for now -> REMOVED because we now support managed.
                // if (!(table is IUnmanagedComponentTable unmanagedTable)) continue;
                
                // Determine table-specific chunking
                // We need access to the underlying NativeChunkTable properties
                // but IComponentTable doesn't expose them directly.
                // We can assume it follows the entity ID space.
                // We iterate "Logical" chunks of the table.
                
                // HACK: We don't know the capacity of the table via interface.
                // But we know entity MaxIndex.
                int maxIndex = entityIndex.MaxIssuedIndex;
                if (maxIndex < 0) continue;
                
                // Managed Component Support (Tier 2)
                // ⭐ CE-2045 — one cached lookup per TABLE type: it called GetGenericArguments() (a new Type[]) for every managed
                //   table on every frame — the hot path's last per-table allocation.
                if (ManagedRecorderFor(table.GetType()) is { } recorder)
                {
                        
                    // Return chunk count delta
                    int delta = recorder(table, entityIndex, writer, prevTick);
                    actualChunkCount += delta;
                    movedChunkCount += delta;   // managed tables: a written chunk counts as moved
                    continue;
                }

                if (!(table is IUnmanagedComponentTable unmanagedTable)) continue;

                // We need to iterate pages for this specific table.
                // Ideally, we iterate "Chunks" of the table.
                // Let's try to infer chunks.
                
                // Assuming standard implementation:
                // We loop from entity 0 to maxIndex.
                // But we want to do it per-chunk to use CopyChunkToBuffer.
                // We can't know the Chunk Capacity of the Table without casting or extending interface.
                // Let's rely on the interface method CopyChunkToBuffer(i, ...) which works on Chunk Index.
                // We just need to know HOW MANY chunks to iterate.
                // (MaxIndex / Capacity) + 1. But we don't know Capacity.
                
                // We must extend IComponentTable or use reflection/dynamic?
                // Or just try accessing chunks until we go out of bounds? No.
                
                // Let's iterate EntityIndex chunks as a "Base Clock"? No, that was the bug.
                
                // SOLUTION: We check "structural changes" globally? No.
                
                // Let's blindly try to iterate chunks 0..N assuming a safe upper bound?
                // Max chunks = MaxEntities / MinCapacity (1 element per chunk) = 1M.
                // 1M iterations is acceptable if fast check.
                
                // Better: generic Cast to ComponentTable<T> to get capacity?
                // We can't easily.
                
                // Workaround: Use EntityIndex chunks as "Logical Units" and map to Table chunks?
                // No, that's complex math (LCM of capacities).
                
                // Let's assume we iterate 0 to 2048 (Max possible chunks for 1M entities with reasonable struct size).
                // Safe upper bound is FdpConfig.GetRequiredChunks<byte>(...).
                
                // Scan this table for dirty chunks.
                Type type = kvp.Key; 
                int capacity = GetCapacityForType(type);
                int tableChunkCount = (maxIndex / capacity) + 1;
                
                for (int c = 0; c < tableChunkCount; c++)
                {
                    int startId = c * capacity;
                    if (startId > maxIndex) break; // Optimization using maxIndex
                    if (startId + capacity <= MinRecordableId) continue;
                    
                    // Check if chunk changed
                    bool changed = HasChunkChanged(table, c, capacity, prevTick) || 
                                   ChunkHasStructuralChanges(entityIndex, startId, capacity, prevTick);
                                   
                    if (!changed) continue;
                    
                    // Get liveness for this specific range
                    int endId = Math.Min(startId + capacity, maxIndex + 1);
                    int count = endId - startId;
                    if (count <= 0) continue;

                    // Reuse shared liveness buffer
                    FillLiveness(entityIndex, startId, count, _livenessBuffer);
                    
                    // ⭐ CE-2392 — only the USED prefix of the chunk: the slots up to the highest issued entity (count of them). The rest was
                    //   never issued, so it is zero in the live table and in the playback world (a keyframe clears it, MaxIssuedIndex only
                    //   grows); playback restores min(length, chunk) bytes. It copied, sanitized, compared and wrote all 64 KB of every changed
                    //   chunk. 📐 Sanitize + memmove + compare were 15.8 % of the main thread on Crossfire (4 worlds, ~520 entities).
                    int usedBytes = count * table.ComponentSize;
                    int bytes = Math.Min(unmanagedTable.CopyChunkToBuffer(c, _scratchBuffer, usedBytes), usedBytes);

                    // Sanitize the COPY
                    if (bytes > 0)
                    {
                        SanitizeScratchBuffer(_scratchBuffer, bytes, table.ComponentSize, new ReadOnlySpan<bool>(_livenessBuffer, 0, count));
                        // ⭐ CE-4058 ⑤ (DAR §12s) — a chunk WRITTEN with the bytes it last went to this recording with is not written again:
                        //   the playback already holds exactly them (the stream it follows is this one), so a paused frame shrinks to its
                        //   header. 📐 Measured before: 14 268 frames / 75 MB for 41 s of sim on a stepped run, the pauses' frames full size.
                        if (!ChunkBytesMoved(table.ComponentTypeId, c, bytes, out int blockPayload)) continue;
                        actualChunkCount++;
                        movedChunkCount++;
                        writer.Write(c);            // Chunk ID (specific to this table)
                        writer.Write(1);            // Count (1 component type)
                        if (blockPayload > 0)       // ⭐ CE-1478 P6 (v8) — only the 64-byte blocks that moved
                        {
                            writer.Write(table.ComponentTypeId | BlockRecordFlag);
                            writer.Write(blockPayload);
                            writer.Write(_blockBuf, 0, blockPayload);
                        }
                        else
                        {
                            writer.Write(table.ComponentTypeId); // Type ID
                            writer.Write(bytes);        // Data Length
                            writer.Write(_scratchBuffer, 0, bytes); // Data
                        }
                    }
                }
            }
            
            // Patch the ChunkCount
            long endPos = writer.BaseStream.Position;
            writer.BaseStream.Position = chunkCountPos;
            writer.Write(actualChunkCount);
            writer.BaseStream.Position = endPos;

            // ⭐ CE-3329 P0 — the frame index's Changed flag: anything besides the singletons (the clock) moved
            // ⭐ CE-3332 — measured: on a paused frame five tables (SimTransform and four presentation tables) are WRITTEN every frame with the
            //   same values, so a version test marked every paused frame changed. ⇒ a chunk counts when its recorded bytes moved.
            LastFrameChanged = destroyedCount > 0 || eventStreams > 0 || movedChunkCount > 0;
        }

        /// <summary>
        /// ⭐ <c>CE-3329</c> P0 — did the last frame written carry a change besides the singletons (an entity chunk, a destruction, an
        /// event)? A keyframe always does. The recorder writes it into the v7 frame index (<c>FrameFlags.Changed</c>), so a paused
        /// stretch's timeline mark says whether anything happened in it without decoding (design §4).
        /// </summary>
        public bool LastFrameChanged { get; private set; }
        
        /// <summary>
        /// Records a full keyframe (all active data).
        /// This is identical to RecordDeltaFrame with prevTick = 0.
        /// </summary>
        /// <param name="repo">Entity repository</param>
        /// <param name="writer">Binary writer to write to</param>
        /// <param name="wallClockTicks">UTC wall-clock ticks at time of capture (DateTime.UtcNow.Ticks)</param>
        /// <param name="eventBus">Optional event bus for event recording</param>
        public void RecordKeyframe(EntityRepository repo, BinaryWriter writer,
            long wallClockTicks, FdpEventBus? eventBus = null, bool serializeReadBuffer = false)
        {
            PrepareLiveness(repo);   // ⭐ CE-2416
            // ⭐ CE-3332 — a keyframe holds every chunk: the next delta compares against nothing older than it
            // ⭐ CE-2397 — forget the bytes, KEEP the 64 KB buffers: dropping them re-allocated one per chunk after every keyframe
            //   (📐 ≈ 160 KB of garbage per frame on Crossfire, a regression of CE-2392)
            foreach (var last in _lastChunkBytes.Values) last.Length = -1;
            // ⭐ CE-3335 — a keyframe holds the whole world: the deaths before it are in it (as absences)
            _destructionRepo = repo;
            _destructionMark = repo.DestructionMark;

            // Write frame metadata
            writer.Write((ulong)repo.SimulationTick); // Current Tick (frame clock) - Explicit Cast!
            writer.Write((byte)1);            // Type: Keyframe (1)
            writer.Write(wallClockTicks);     // WallClockTicks (long, 8 bytes)
            
            // Keyframes don't need destruction log (full state)
            writer.Write(0); // DestroyCount = 0
            
            // Write events (same as delta frames)
            WriteEvents(writer, eventBus, serializeReadBuffer);
            LastFrameChanged = true;   // ⭐ CE-3329 P0 — a keyframe holds the whole world
            
            // Record Singletons (force all dirty)
            RecordSingletons(repo, writer, 0);
            
            // Force all chunks to be considered "dirty" by using prevTick = 0
            RecordAllChunks(repo, writer);

            // ⭐⭐ CE-4118 — a keyframe that records the READ buffer (the kernel's frame: the bus swapped before PostSimulation) also
            //   carries what is still UNCONSUMED — the write buffer at this moment — as a trailing section, for a checkpoint restore
            //   (DESIGN_Checkpoint_And_Dry_Run_Restore D2: "the restore applies the keyframe's pending events"). Replay injects the main
            //   block only; PlaybackSystem.ApplyFrame(unconsumedEvents: true) reads this one. ⚠ After the chunks, so a frame without it
            //   (every recording before CE-4118) reads exactly as before.
            if (serializeReadBuffer && eventBus != null)
            {
                writer.Write(UnconsumedEventsMagic);
                WriteEvents(writer, eventBus, serializeReadBuffer: false);
            }
        }

        /// <summary>⭐ <c>CE-4118</c> — marks a keyframe's trailing UNCONSUMED-events section ("UNCN").</summary>
        public const int UnconsumedEventsMagic = 0x4E434E55;
        
        private void RecordAllChunks(EntityRepository repo, BinaryWriter writer)
        {
            var componentTables = repo.ComponentTablesForRecording;   // ⭐ CE-2045 — concrete: struct enumerator, no box per frame
            var entityIndex = repo.GetEntityIndex();
            
            writer.Flush(); // Flush before reading position
            long chunkCountPos = writer.BaseStream.Position;
            
            writer.Write(0); // Placeholder
            
            int actualChunkCount = 0;
            
            // 1. Record EntityIndex Chunks (Keyframe = Force All Active)
            int indexCapacity = entityIndex.GetChunkCapacity();
            int maxEntityId = entityIndex.MaxIssuedIndex;
            int maxChunkToCheck = maxEntityId >= 0 ? (maxEntityId / indexCapacity) + 1 : 0;
            
            for (int c = 0; c < maxChunkToCheck; c++)
            {
                if ((c + 1) * indexCapacity <= MinRecordableId) continue;
                
                int pop = entityIndex.GetChunkPopulation(c);
                if (pop == 0) continue;

                FillLiveness(entityIndex, c * indexCapacity, indexCapacity, _livenessBuffer);
                
                int bytes = entityIndex.CopyHotChunkToBuffer(c, _scratchBuffer);
                
                if (bytes > 0)
                {
                    SanitizeScratchBuffer(_scratchBuffer, bytes, System.Runtime.CompilerServices.Unsafe.SizeOf<BitMask512>(), new ReadOnlySpan<bool>(_livenessBuffer, 0, indexCapacity));
                    
                    // Filter Component Masks
                    var recordableMask = GetRecordableMask();
                    SanitizeHotChunkMask(_scratchBuffer, bytes, recordableMask);
                    
                    actualChunkCount++;
                    writer.Write(c);
                    writer.Write(1);
                    writer.Write(ENTITY_INDEX_TYPE_ID);
                    writer.Write(bytes);
                    writer.Write(_scratchBuffer, 0, bytes);
                }

                // Write corresponding cold chunks
                int coldCapKF = entityIndex.GetColdChunkCapacity();
                int firstColdKF = (c * indexCapacity) / coldCapKF;
                int lastColdKF  = Math.Min(((c + 1) * indexCapacity - 1) / coldCapKF,
                                            entityIndex.GetColdTotalChunks() - 1);
                for (int cc = firstColdKF; cc <= lastColdKF; cc++)
                {
                    int coldBytesKF = entityIndex.CopyColdChunkToBuffer(cc, _scratchBuffer);
                    if (coldBytesKF > 0)
                    {
                        // Sanitize: zero out non-recordable entities in the cold chunk
                        FillLiveness(entityIndex, cc * coldCapKF, coldCapKF, _livenessBuffer);
                        SanitizeScratchBuffer(_scratchBuffer, coldBytesKF,
                            System.Runtime.CompilerServices.Unsafe.SizeOf<EntityMetadataCold>(),
                            new ReadOnlySpan<bool>(_livenessBuffer, 0, coldCapKF));
                        actualChunkCount++;
                        writer.Write(cc);
                        writer.Write(1);
                        writer.Write(ENTITY_INDEX_COLD_TYPE_ID);
                        writer.Write(coldBytesKF);
                        writer.Write(_scratchBuffer, 0, coldBytesKF);
                    }
                }
            }
            
            // 2. Record Component Chunks
            foreach (var kvp in componentTables)
            {
                var table = kvp.Value;
                if (!Records(table.ComponentTypeId)) continue;
                // ⭐ CE-2045 — one cached lookup per TABLE type: it called GetGenericArguments() (a new Type[]) for every managed
                //   table on every frame — the hot path's last per-table allocation.
                if (ManagedRecorderFor(table.GetType()) is { } recorder)
                {
                        
                    // For Keyframes, we force recording by passing prevTick = 0
                    int delta = recorder(table, entityIndex, writer, 0);
                    actualChunkCount += delta;
                    continue;
                }

                if (!(table is IUnmanagedComponentTable unmanagedTable)) continue;
                
                int capacity = GetCapacityForType(kvp.Key);
                int maxIndex = entityIndex.MaxIssuedIndex;
                if (maxIndex < 0) continue;
                
                // Iterate chunks for this table
                for (int c = 0; ; c++)
                {
                    int startId = c * capacity;
                    if (startId > maxIndex) break;
                    
                    if (startId + capacity <= MinRecordableId) continue;

                    // Check population of this entity range
                    if (!HasActiveEntities(entityIndex, startId, capacity)) continue;
                    
                    // Fill liveness
                    FillLiveness(entityIndex, startId, capacity, _livenessBuffer);
                    
                    int bytesWritten = unmanagedTable.CopyChunkToBuffer(c, _scratchBuffer);
                    
                    if (bytesWritten > 0)
                    {
                        SanitizeScratchBuffer(_scratchBuffer, bytesWritten, table.ComponentSize, new ReadOnlySpan<bool>(_livenessBuffer, 0, capacity));
                        actualChunkCount++;
                        writer.Write(c);
                        writer.Write(1); // Count
                        writer.Write(table.ComponentTypeId);
                        writer.Write(bytesWritten);
                        writer.Write(_scratchBuffer, 0, bytesWritten);
                    }
                }
            }
            
            writer.Flush(); // Flush before seeking
            long endPos = writer.BaseStream.Position;
            writer.BaseStream.Position = chunkCountPos;
            writer.Write(actualChunkCount);
            writer.Flush(); // Flush count
            writer.BaseStream.Position = endPos;
        }
        
        /// <summary>
        /// ⭐ <c>CE-3243</c> — did any entity in [<paramref name="startId"/>, +<paramref name="count"/>) change structurally since
        /// <paramref name="sinceVersion"/>? Answered from <see cref="_structuralPrefix"/>, built ONCE per delta frame by
        /// <see cref="BuildStructuralPrefix"/>: it was a walk of the range per call, and a delta asks it for every chunk of every
        /// recordable table — O(tables × entities) per frame.
        /// </summary>
        private bool ChunkHasStructuralChanges(EntityIndex index, int startId, int count, uint sinceVersion)
        {
            if (_structuralPrefixFor != sinceVersion || _structuralPrefixMax != index.MaxIssuedIndex)
                BuildStructuralPrefix(index, sinceVersion);
            int end = Math.Min(startId + count, _structuralPrefixMax + 1);
            if (startId >= end) return false;
            return _structuralPrefix[end] - _structuralPrefix[startId] > 0;
        }

        // ⭐ CE-3243 — prefix count of entities whose LastChangeTick is past the frame's prevTick: [i] = changed entities below i.
        //   Grown, never shrunk, so the steady state allocates nothing.
        private int[] _structuralPrefix = new int[1];
        private uint _structuralPrefixFor = uint.MaxValue;
        private int _structuralPrefixMax = -2;

        private void BuildStructuralPrefix(EntityIndex index, uint sinceVersion)
        {
            int max = index.MaxIssuedIndex;
            if (_structuralPrefix.Length < max + 2) _structuralPrefix = new int[Math.Max(max + 2, _structuralPrefix.Length * 2)];
            int changed = 0;
            _structuralPrefix[0] = 0;
            for (int i = 0; i <= max; i++)
            {
                if (index.GetMetadata(i).LastChangeTick > sinceVersion) changed++;
                _structuralPrefix[i + 1] = changed;
            }
            _structuralPrefixFor = sinceVersion;
            _structuralPrefixMax = max;
        }

        /// <summary>
        /// ⭐ <c>CE-3243</c> — a table's chunk version is per CHUNK (<see cref="IComponentTable.GetVersionForEntity"/> maps the
        /// entity to its chunk), so one read of the chunk's first slot answers it — the same rule as
        /// <c>EntityRepository.DeltaQuery</c>. It was a call per slot over the whole chunk capacity (16 384 for a 4-byte
        /// component) for every recordable table every frame, changed or not: 📐 ~25 ms/frame on every node, flat with the crowd.
        /// </summary>
        private bool HasChunkChanged(IComponentTable table, int chunkIndex, int chunkCapacity, uint sinceVersion)
            => table.GetVersionForEntity(chunkIndex * chunkCapacity) > sinceVersion;
        
        // Helpers
        private int GetCapacityForType(Type type)
        {
            // Invoke generic FdpConfig.GetChunkCapacity<T> via reflection
            // Or use the formula directly since we know CHUNK_SIZE_BYTES
            if (type.IsValueType)
            {
                 return FdpConfig.GetChunkCapacity(type);   // ⭐ CE-2044 — the table's own formula (was CHUNK_SIZE / Marshal.SizeOf)
            }
            throw new InvalidOperationException($"Cannot determine chunk capacity for managed type {type.Name} in unmanaged path.");
        }
        
        /// <summary>The rail's seam: false takes the per-chunk recompute, so <c>RecorderLivenessOnceTests</c> can compare the bytes of both.</summary>
        internal static bool LivenessOnce = true;

        // ⭐ CE-2416 — every entity's liveness ONCE per recorded frame; FillLiveness slices it. It recomputed the same entities' liveness for
        //   every changed chunk of every table (each read through the metadata write accessor): 📐 ~60 % of the recorder on the CE-2408
        //   stress world. A/B on one binary (700 soldiers, 2 runs each): 3–8× cheaper per entity on every node (CGF 13.6–15.8 → 2.6–4.8 µs,
        //   SimHost 9.6–11.9 → 1.8–2.5, traffic 8.7–14.7 → 1.3–1.8). The world does not change while one frame is recorded (main thread).
        private bool[] _frameLiveness = Array.Empty<bool>();
        private int _frameLivenessMax = -1;
        private EntityRepository? _livenessRepo;
        private long _livenessStructure;

        private void PrepareLiveness(EntityRepository repo)
        {
            _frameLivenessMax = -1;
            if (!LivenessOnce) return;
            var index = repo.GetEntityIndex();
            _livenessRepo = repo;
            _livenessStructure = repo.StructuralChanges;   // a create or destroy after this voids it
            int max = index.MaxIssuedIndex;
            if (_frameLiveness.Length < max + 1) _frameLiveness = new bool[Math.Max(max + 1, _frameLiveness.Length * 2)];
            for (int i = 0; i <= max; i++)
            {
                bool alive = false;
                if (i >= MinRecordableId)
                {
                    ref readonly var meta = ref index.GetMetadataUnsafe(i);
                    alive = meta.IsActive;
                    if (alive && EntityFilter != null) alive = EntityFilter(new Entity(i, meta.Generation));
                }
                _frameLiveness[i] = alive;
            }
            _frameLivenessMax = max;
        }

        private void FillLiveness(EntityIndex index, int startId, int count, Span<bool> liveness)
        {
            if (_frameLivenessMax >= 0 && index.MaxIssuedIndex == _frameLivenessMax && _livenessRepo is { } lr
                && ReferenceEquals(lr.GetEntityIndex(), index) && lr.StructuralChanges == _livenessStructure)
            {
                int end0 = startId + count, known = Math.Min(end0, _frameLivenessMax + 1);
                int k = startId;
                if (k < known) { new ReadOnlySpan<bool>(_frameLiveness, k, known - k).CopyTo(liveness); k = known; }
                if (k < end0) liveness.Slice(k - startId, end0 - k).Clear();
                return;
            }
            int max = index.MaxIssuedIndex;
            int end = startId + count;
            for (int i = startId; i < end; i++)
            {
                bool alive = false;
                if (i >= MinRecordableId && i <= max)
                {
                    ref readonly var metaFL = ref index.GetMetadata(i);
                    alive = metaFL.IsActive;
                    // Apply entity filter when set
                    if (alive && EntityFilter != null)
                        alive = EntityFilter(new Entity(i, metaFL.Generation));
                }
                liveness[i - startId] = alive;
            }
        }

        private BitMask512 GetRecordableMask()
        {
            var mask = new BitMask512();
            if (ComponentTypeFilter is { } filter)
            {
                foreach (var id in ComponentTypeRegistry.GetAllIds()) if (filter(id)) mask.SetBit(id);
                return mask;
            }
            return RecordableMask();   // ⭐ CE-2392 — cached until the recordable set moves
        }

        private unsafe void SanitizeHotChunkMask(byte[] buffer, int bytesWritten, BitMask512 mask)
        {
            int elementSize = System.Runtime.CompilerServices.Unsafe.SizeOf<BitMask512>();
            int count = bytesWritten / elementSize;
            
            fixed (byte* ptr = buffer)
            {
                BitMask512* masks = (BitMask512*)ptr;
                for (int i = 0; i < count; i++)
                {
                    // Intersect existing component mask with snapshotable mask
                    masks[i].BitwiseAnd(mask);
                }
            }
        }
        
        private bool HasActiveEntities(EntityIndex index, int startId, int count)
        {
            int max = index.MaxIssuedIndex;
            if (startId > max) return false;

            int eiCapacity = index.GetChunkCapacity();
            int startChunk = startId / eiCapacity;
            int endChunk = (Math.Min(startId + count - 1, max)) / eiCapacity; // Clamp to max issued
            
            for (int c = startChunk; c <= endChunk; c++)
            {
                 if (index.GetChunkPopulation(c) > 0) return true;
            }
            
            return false;
        }

        private static int RecordManagedTableAdapter<T>(object tableObj, EntityIndex index, BinaryWriter writer, uint tick) where T : class 
        {
            return RecordManagedTable((ManagedComponentTable<T>)tableObj, index, writer, tick);
        }

        private static int RecordManagedTable<T>(ManagedComponentTable<T> table, EntityIndex entityIndex, BinaryWriter writer, uint prevTick) where T : class
        {
            int chunkCount = 0;
            int maxEntities = entityIndex.MaxIssuedIndex;
            int chunkSize = table.ChunkCapacity;
            int maxChunks = (maxEntities / chunkSize) + 1;

            for (int c = 0; c < maxChunks; c++)
            {
                // Check if chunk has changed since prevTick
                // ManagedTable stores ChunkVersions
                uint chunkVersion = table.GetChunkVersion(c);
                if (chunkVersion <= prevTick) continue;

                if (!table.IsChunkAllocated(c)) continue;

                int startId = c * chunkSize;
                
                // ⭐ CE-2397 — zero garbage: a REUSED buffer per component type (was a new T?[16384] — 128 KB, large-object heap — per
                //   changed managed table per frame) serialized STRAIGHT into the frame's writer (was a new MemoryStream + ToArray()).
                //   📐 ≈ 480 KB of garbage per frame on Crossfire. The bytes written are the same (a full-length array, as playback reads).
                T?[] chunkData = ManagedChunkBuffer<T>.Get(chunkSize);
                int filled = 0;
                for (int i = 0; i < chunkSize; i++)
                {
                    int entityId = startId + i;
                    if (entityId > maxEntities) break;

                    ref readonly var metaMT = ref entityIndex.GetMetadata(entityId);
                    if (metaMT.IsActive && entityIndex.GetComponentMask(entityId).IsSet(table.ComponentTypeId))
                    {
                         chunkData[i] = table.GetRO(entityId);
                    }
                    else
                    {
                        chunkData[i] = null;
                    }
                    filled = i + 1;
                }

                // Optimization: We write even safely "empty" chunks if they track a dirty version to clear data on restore.
                // But typically if hasData=false and it was previously empty, version wouldn't change.

                var stream = writer.BaseStream;
                long recordStart = stream.Position;
                writer.Write(c);
                writer.Write(1);
                writer.Write(table.ComponentTypeId);
                long lengthAt = stream.Position;
                writer.Write(0);                                    // the length, patched below
                long dataStart = stream.Position;
                FdpAutoSerializer.Serialize(chunkData, writer);
                writer.Flush();
                long dataEnd = stream.Position;
                System.Array.Clear(chunkData, 0, filled);           // the buffer holds no component past this call
                if (dataEnd == dataStart) { stream.Position = recordStart; continue; }   // nothing serialized: no record (as before)
                stream.Position = lengthAt;
                writer.Write((int)(dataEnd - dataStart));
                writer.Flush();
                stream.Position = dataEnd;
                chunkCount++;
            }
            return chunkCount;
        }

        /// <summary>
        /// Writes events from the event bus to the binary writer.
        /// Captures events from the Pending buffer (events that just happened).
        /// Format: [StreamCount] then for each stream: [TypeID][ElementSize][Count][Data]
        /// This follows FDP-DES-011 specification.
        /// </summary>
        // Reusable lists for event recording (Zero-Alloc)
        private readonly List<INativeEventStream> _cachedNativeStreams = new();
        private readonly List<IManagedEventStreamInfo> _cachedManagedStreams = new();

        /// <summary>
        /// Writes all events from the event bus to the recorder.
        /// Zero-allocation on hot path.
        /// </summary>
        // Caching for Event Filtering
        private readonly Dictionary<int, bool> _eventPolicyCache = new();

        private bool ShouldRecordEvent(Type eventType, int typeId)
        {
            if (_eventPolicyCache.TryGetValue(typeId, out bool shouldRecord))
                return shouldRecord;

            var attr = (Fdp.Core.DataPolicyAttribute?)Attribute.GetCustomAttribute(eventType, typeof(Fdp.Core.DataPolicyAttribute));

            shouldRecord = true;
            if (attr != null && attr.Policy.HasFlag(Fdp.Core.DataPolicy.NoReplay))
            {
                shouldRecord = false;
            }

            _eventPolicyCache[typeId] = shouldRecord;
            return shouldRecord;
        }

        private int WriteEvents(BinaryWriter writer, FdpEventBus? eventBus, bool serializeReadBuffer = false)
        {
            if (eventBus == null)
            {
                // No event bus provided - write empty event blocks
                writer.Write(0); // unmanagedStreamCount = 0
                writer.Write(0); // managedStreamCount = 0
                return 0;
            }

            // Get all streams with events (Zero-Alloc using population)
            if (serializeReadBuffer)
                eventBus.PopulateCurrentStreams(_cachedNativeStreams);
            else
                eventBus.PopulatePendingStreams(_cachedNativeStreams);
            
            // Filter Unmanaged
            int validCount = 0;
            foreach(var s in _cachedNativeStreams) {
                Type? type = (s as IEventStreamInspector)?.EventType;
                if (ShouldRecordEventInternal(type, s.EventTypeId)) validCount++;
            }
            
            writer.Write(validCount);

            foreach (var stream in _cachedNativeStreams)
            {
                Type? type = (stream as IEventStreamInspector)?.EventType;
                if (!ShouldRecordEventInternal(type, stream.EventTypeId)) continue;

                writer.Write(stream.EventTypeId);
                writer.Write(stream.ElementSize);  // CRITICAL: Store element size for replay!

                ReadOnlySpan<byte> eventBytes = serializeReadBuffer
                    ? stream.GetRawBytes()
                    : stream.GetPendingBytes();
                int count = eventBytes.Length / stream.ElementSize;
                
                writer.Write(count);  // Event count
                writer.Write(eventBytes);  // Raw data
            }
            
            // ========== MANAGED EVENTS ==========
            // Write managed events with type name for auto-recreation
            if (serializeReadBuffer)
                eventBus.PopulateCurrentManagedStreams(_cachedManagedStreams);
            else
                eventBus.PopulatePendingManagedStreams(_cachedManagedStreams);
            
            // Filter Managed
            int validManagedCount = 0;
            foreach (var streamInfo in _cachedManagedStreams) {
                if (ShouldRecordEventInternal(streamInfo.EventType, streamInfo.TypeId)) validManagedCount++;
            }
            
            writer.Write(validManagedCount);
            
            foreach (var streamInfo in _cachedManagedStreams)
            {
                if (!ShouldRecordEventInternal(streamInfo.EventType, streamInfo.TypeId)) continue;

                writer.Write(streamInfo.TypeId);
                writer.Write(0);  // ElementSize = 0 indicates Managed
                
                // ------------------------------------------------------------
                // [New] Block Size Tracking (Format Version 2)
                // Format: [BlockBytes: int] [TypeName] [Count] [Data...]
                // ------------------------------------------------------------
                
                // 1. Remember position of the size placeholder
                writer.Flush();
                long sizeFieldPos = writer.BaseStream.Position;
                
                // 2. Write Placeholder (0)
                writer.Write((int)0);
                
                // 3. Track start of data payload
                long payloadStartPos = writer.BaseStream.Position;

                // 4. Write Data (TypeName + Count + Events)
                var events = serializeReadBuffer ? streamInfo.CurrentEvents : streamInfo.PendingEvents;
                writer.Write(streamInfo.EventType.AssemblyQualifiedName!);
                writer.Write(events.Count);
                
                // Get serializer for this type (cached reflection)
                var serializerMethod = typeof(FdpAutoSerializer)
                    .GetMethod(nameof(FdpAutoSerializer.Serialize), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!
                    .MakeGenericMethod(streamInfo.EventType);
                
                var args = new object[2];
                args[1] = writer;

                foreach (var evt in events)
                {
                    // FdpAutoSerializer.Serialize<T>(evt, writer);
                    args[0] = evt;
                    serializerMethod.Invoke(null, args);
                }
                
                // 5. Calculate Size
                writer.Flush();
                long payloadEndPos = writer.BaseStream.Position;
                int blockSize = (int)(payloadEndPos - payloadStartPos);
                
                // 6. Seek back and Patch
                writer.BaseStream.Position = sizeFieldPos;
                writer.Write(blockSize);
                
                // 7. Seek forward to continue
                writer.BaseStream.Position = payloadEndPos;
            }
            return validCount + validManagedCount;
        }


        private bool ShouldRecordEventInternal(Type? type, int typeId)
        {
             if (type == null) return true;
             
             var attr = System.Reflection.CustomAttributeExtensions.GetCustomAttribute<DataPolicyAttribute>(type);
             if (attr != null)
             {
                 return !attr.Policy.HasFlag(DataPolicy.NoReplay);
             }
             return true;
        }

        private void RecordSingletons(EntityRepository repo, BinaryWriter writer, uint prevTick)
        {
            if (!RecordSingletonTables) { writer.Write(0); return; }   // ⭐ B2 — a count of zero: the frame format is unchanged
            var slots = repo.SingletonSlotsForRecording;   // ⭐ CE-2045 — index loop: the iterator allocated per frame
            
            // We need to write the count first, but we don't know how many are dirty.
            // So we write a placeholder, write data, then patch count.
            long countPos = writer.BaseStream.Position;
            writer.Write(0); // Placeholder
            int actualCount = 0;

            for (int slot = 0; slot < slots.Length; slot++)
            {
                if (slots[slot] is not IComponentTable table) continue;
                if (SingletonsRecordedOnly ? !RecordableMask().IsSet(table.ComponentTypeId) : !Records(table.ComponentTypeId)) continue;

                // Check version (Singletons are always in Chunk 0)
                if (table.GetVersionForEntity(0) <= prevTick) 
                    continue;

                int typeId = table.ComponentTypeId;

                // Serialize based on Tier 1 vs Tier 2
                if (table is IUnmanagedComponentTable unmanaged)
                {
                    // Unmanaged: Copy raw bytes
                    int bytes = unmanaged.CopyChunkToBuffer(0, _scratchBuffer);
                    if (bytes > 0)
                    {
                        actualCount++;
                        writer.Write(typeId);
                        writer.Write(bytes);
                        writer.Write(_scratchBuffer, 0, bytes);
                    }
                }
                else
                {
                    // Managed: Use Serializer (Reflection for generic access)
                    // Accessing index 0 (Singleton)
                    object? val = table.GetRawObject(0);
                    
                    if (val != null)
                    {
                        using (var ms = new MemoryStream())
                        using (var bw = new BinaryWriter(ms))
                        {
                            FdpAutoSerializer.Serialize((dynamic)val, bw);
                            byte[] data = ms.ToArray();
                            
                            actualCount++;
                            writer.Write(typeId);
                            writer.Write(data.Length);
                            writer.Write(data);
                        }
                    }
                }
            }

            // Patch count
            long endPos = writer.BaseStream.Position;
            writer.BaseStream.Position = countPos;
            writer.Write(actualCount);
            writer.BaseStream.Position = endPos;
        }

        /// <summary>
        /// Sanitizes the scratch buffer by zeroing out data for dead entities.
        /// Does NOT modify the live component table.
        /// </summary>
        private unsafe void SanitizeScratchBuffer(byte[] buffer, int bytesWritten, int entitySize, ReadOnlySpan<bool> liveness)
        {
            fixed (byte* ptr = buffer)
            {
                // Iterate only up to what fits in liveness or bytesWritten
                // Note: liveness.Length is typically ChunkCapacity.
                for (int i = 0; i < liveness.Length; i++)
                {
                    // If the entity is dead, zero out its slot in the scratch buffer
                    if (!liveness[i])
                    {
                        int offset = i * entitySize;
                        
                        // Buffer safety check
                        if (offset + entitySize <= bytesWritten)
                        {
                            System.Runtime.CompilerServices.Unsafe.InitBlock(ptr + offset, 0, (uint)entitySize);
                        }
                    }
                }
            }
        }
    }
    
    /// <summary>⭐ CE-2397 — the recorder's reused managed-chunk buffer, one per component type and thread; all-null between uses.</summary>
    internal static class ManagedChunkBuffer<T> where T : class
    {
        [ThreadStatic] private static T?[]? s_buffer;

        public static T?[] Get(int size)
        {
            var b = s_buffer;
            if (b == null || b.Length != size) s_buffer = b = new T?[size];
            return b;
        }
    }

    /// <summary>
    /// Interface for unmanaged component tables that support raw chunk operations.
    /// </summary>
    public interface IUnmanagedComponentTable
    {
        void SanitizeChunk(int chunkIndex, ReadOnlySpan<bool> livenessMap);
        int CopyChunkToBuffer(int chunkIndex, Span<byte> destination);
        /// <summary>⭐ CE-2392 — the first <paramref name="maxBytes"/> bytes of the chunk only (may return more; the caller trims).</summary>
        int CopyChunkToBuffer(int chunkIndex, Span<byte> destination, int maxBytes) => CopyChunkToBuffer(chunkIndex, destination);
        void RestoreChunkFromBuffer(int chunkIndex, ReadOnlySpan<byte> source);
        /// <summary>⭐ CE-1478 P6 — copies <paramref name="source"/> to <paramref name="byteOffset"/> bytes into the chunk (a block run of a v8 delta) and stamps the chunk changed.</summary>
        void RestoreChunkRangeFromBuffer(int chunkIndex, int byteOffset, ReadOnlySpan<byte> source) => throw new NotSupportedException();
    }
}
