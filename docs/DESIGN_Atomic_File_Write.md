<!--STATUS
state: LIVE
updated: 2026-11-30
build-state: BUILT (slice 1, 2026-11-30) - see the AS BUILT in section 3
current-answer: §1 (the decision) · §2 (the diagrams) · §3 (the routes)
stale-below: none
known-rot: none
related-designs:
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md §19 ST-6 / §22 — the training store's versioned write and the content seed, two of the routed callers
  - FDP/Engine/Fdp.Core/Layout/ManagedLayout.cs header — the precedent this copies (one internal source, compiled into Fdp.Core and LINKED into assemblies that cannot reference it)
-->
# One atomic file write: `AtomicFile` *(coordinator, `2026-11-30`; CE-4756; ruling 9)*

## 1. The decision

**Decision:** one source file, `FDP/Engine/Fdp.Core/IO/AtomicFile.cs`, holds an `internal static class AtomicFile`. It is BCL-only and compiles on netstandard2.0 and net8.0. It is compiled into `Fdp.Core` and LINKED as source into every assembly that cannot reference Fdp.Core, exactly as `ManagedLayout.cs` already is (`Fbt.Compiler`, `StructEdit.Core`).

What it does: it writes a temp file in the same folder, then moves it over the target. The move is `File.Move(overwrite: true)` on net5+ and `File.Replace` / `File.Move` on netstandard2.0. ⛔ It never deletes the target before moving. It removes the temp file if it fails, and it throws. The policies stay in the callers' wrappers: *never throws* (`SafeTextFile`), *write only if different* (`ContentSeed`, `AiEmitCoreBase`), and *all or nothing over N files* (`AtomicMultiFileWriter`).

**Rejected:**
- A new BCL-only netstandard2.0 project. That is one more project in `HROT.sln` and one more reference edge for a 30-line helper, and the repo already solves this case with linked source.
- Putting it in `Hrot.AiEditor.Persistence`. FDP and ExtDeps must not reference a Hrot assembly.
- Putting it in `NodeEditor.Primitives`. That assembly is node-editor vocabulary, and `Hrot.AiEditor.Persistence` (netstandard2.0) cannot reference it.

**Design docs checked:**
- The `ManagedLayout.cs` header *applies*: same wall, same answer.
- Training data-and-rules §19 ST-6 *applies*: the store's versioned temp + move, whose unique temp name is kept as an option.
- The `BATCH-03-REPORT.md:100` netstandard/net8 wall *applies*: that is why the source is linked rather than referenced.

**INVENTORY:**
- `search_graph name_pattern=".*Atomic.*" label=Class` → total 5: `AtomicFileWriter`, `AtomicMultiFileWriter`, `AtomicWriteResult` and two test classes.
- `search_code "File.Move("` → 34 results across ~20 production files, listed in §3.
- grep `File.Move(|File.Replace(` → 21 production files.
- The named writers are `AtomicFileWriter`, `SafeTextFile`, `AiEmitCoreBase.WriteAtomic`, `AtomicMultiFileWriter`, `ContentSeed.ReplaceIfDifferent` and `JsonFolderTrainingStore` (its write at :358).
- Coverage could not be checked: `check_index_coverage` is not available through the CLI.

## 2. The diagrams

```mermaid
classDiagram
  class AtomicFile {
    <<internal static, ONE source>>
    +WriteAllText(path, text, encoding?, uniqueTemp?) void
    +WriteAllBytes(path, bytes, uniqueTemp?) void
  }
  class AtomicFileWriter { <<existing, Hrot.AiEditor.Persistence>> +Write(path, content) void }
  class SafeTextFile { <<existing, NodeEditor.Core>> +TryWrite(path, text) bool }
  class AiEmitCoreBase { <<existing>> +WriteAtomic(path, content) bool }
  class AtomicMultiFileWriter { <<existing, Hrot.Editor.AiShared>> +Write(map) AtomicWriteResult }
  class ContentSeed { <<existing, Fdp.Toolkits>> -ReplaceIfDifferent(src, dst) bool }
  class JsonFolderTrainingStore { <<existing, Hrot.Training>> -WriteVersioned(...) }
  AtomicFileWriter ..> AtomicFile : throws on failure
  SafeTextFile ..> AtomicFile : catches into false
  AiEmitCoreBase ..> AtomicFile : only if different
  ContentSeed ..> AtomicFile : only if different
  JsonFolderTrainingStore ..> AtomicFile : uniqueTemp
  AtomicMultiFileWriter ..> AtomicFile : per-file move step only
```

*What the class diagram shows that prose hid:* six owners and one mechanism. Each arrow's label is the policy that stays with its wrapper, which is why the wrappers are kept and only their bodies change.

```mermaid
graph TD
  SRC["FDP/Engine/Fdp.Core/IO/AtomicFile.cs"]
  SRC -->|compiled| FC[Fdp.Core]
  SRC -->|linked source| AIP["Hrot.AiEditor.Persistence (netstandard2.0)"]
  SRC -->|linked source| NEC["NodeEditor.Core (ExtDeps)"]
  SRC -->|linked source| TR["Hrot.Training (refs Contracts only)"]
  FC -->|InternalsVisibleTo? measure| FT[Fdp.Toolkits]
  SRC -.->|linked source if not visible| FT
  FC --> AIS["Hrot.Editor.AiShared (refs Fdp.Core)"]
  SRC -.->|linked source if not visible| AIS
```

*What the module diagram shows:* who can SEE the class. It is internal, so an assembly that references `Fdp.Core` still cannot use it unless Fdp.Core grants InternalsVisibleTo or the assembly links the source too. ⚠ If an assembly both links the source and has InternalsVisibleTo, it sees two copies (CS0436). The builder measures each dashed edge and chooses one or the other for every assembly, never both.

## 3. The routes (slice 1) and what is left

| caller | today | after |
|---|---|---|
| `AtomicFileWriter.Write` | deletes the target, then moves: ⛔ not atomic | `AtomicFile.WriteAllText` (UTF-8 without a BOM, as today) |
| `AiEmitCoreBase.WriteAtomic` | the same delete-then-move | compares, then `AtomicFile.WriteAllText` |
| `SafeTextFile.TryWrite` | temp + `Move(overwrite)` | `try { AtomicFile.WriteAllText } catch { false }` |
| `ContentSeed.ReplaceIfDifferent` | its own temp + move | compares, then `AtomicFile.WriteAllBytes` |
| `JsonFolderTrainingStore` :358 | a unique temp + `Move(overwrite)` | `AtomicFile.WriteAllBytes(…, uniqueTemp: true)` |
| `AtomicMultiFileWriter` | its own temp per file + move | keeps its two-phase loop; only the temp naming and the move go through `AtomicFile` (a `MoveOver(tmp, path)` member, if the builder needs one) |

**AS BUILT (2026-11-30, slice 1):** the six callers are routed; `AtomicFile` (`FDP/Engine/Fdp.Core/IO/AtomicFile.cs`, `Fdp.Core.IO`, `#nullable enable`) has `WriteAllText`, `WriteAllBytes`, and two members for the
two-phase caller: `TempPathFor(path, uniqueTemp)` and `MoveOver(tmp, path)` (`File.Move(overwrite)` on net5+; `File.Replace`, or `File.Move` with a Replace retry when the target appeared meanwhile, on netstandard2.0).
**Visibility, measured:** `Fdp.Core` grants InternalsVisibleTo to `Fdp.Toolkits` (already) ⇒ **Fdp.Toolkits uses IVT, no link** (`ContentSeed`). **Linked source** (a `<Compile Include Link="Shared\AtomicFile.cs">`, no IVT):
`Hrot.AiEditor.Persistence` (netstandard2.0), `NodeEditor.Core`, `Hrot.Training`, and `Hrot.Editor.AiShared` (references Fdp.Core but is NOT in its InternalsVisibleTo list - measured: the internal class is not visible - so it links
rather than gaining a new grant). Compiled into `Fdp.Core` itself. No assembly has both (no CS0436). Callers keep their policy: `AtomicFileWriter` throws (UTF-8, no BOM); `AiEmitCoreBase.WriteAtomic` compares first;
`SafeTextFile.TryWrite` catches into false; `ContentSeed.ReplaceIfDifferent` compares bytes first, `uniqueTemp: true`; `JsonFolderTrainingStore.WriteAtomic` (shared with `AttemptSpool`) `uniqueTemp: true`; `AtomicMultiFileWriter` keeps
its two phases (its temp names and its moves go through `TempPathFor` / `MoveOver`; it still writes its temps with UTF-8 + BOM as before). Behaviour changes: `AtomicFileWriter` and `AiEmitCoreBase` no longer delete the target
before the move (the CE-4756 defect); `SafeTextFile` and `AtomicFileWriter` now share one temp name (`path.tmp`), `ContentSeed` / the store / the multi-writer keep their unique temps. Rails: `AtomicFile_ReplacesAnExistingTarget`,
`AtomicFile_FailureLeavesTargetAndNoTemp` (Fdp.Core.Tests), `AtomicFile_NetstandardPath` (Hrot.AiEditor.Persistence.Tests).

⏳ **Left for the follow-up row (CE-4760):** the inline temp + move sites in
- `AccessTrace`, `EntityCensus`, `FileSystemMigrationStorage`;
- `LayoutPaths`, `NavTileCache`, `NavTilePack`, `ArchiveManifest`, `NodeShareProvider`;
- `TimelineSidecar`, `TerrainThumbnails`;
- `DownloadCache`, `OsmTileSource`, `OsmXmlMerge`;
- `DdsFileReceiver`, `StorageGatewayModule.PullToNasAsync`.

Several of these move a FILE THAT ALREADY EXISTS (a download or a received transfer), which is a different operation. Each one is classified as a write or a move before it is routed.

**The rails:**
- `AtomicFile_ReplacesAnExistingTarget`.
- `AtomicFile_FailureLeavesTargetAndNoTemp`: an unwritable target keeps its old bytes and leaves no `.tmp` behind.
- `AtomicFile_NetstandardPath`: compiled in `Hrot.AiEditor.Persistence`'s tests.
- Each routed caller's EXISTING suite stays green: `AtomicFileWriterTests`, `AtomicMultiFileWriterTests`, the SafeTextFile tests, `ContentSeed` training seed rails, and the `Hrot.Training.Tests` store rails, including `Store_OnlyTheStoreTouchesFiles`. That rail must still pass: the linked `AtomicFile` sits under the store's own call.
