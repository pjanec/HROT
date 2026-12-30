using Hrot.AiEditor.Persistence;
using Hrot.AiEditor.Persistence.BTree;
using Hrot.BTree.Editor;
using Hrot.Editor.AiShared;
using Hrot.Editor.AiShared.Browser;
using Hrot.Editor.AiShared.Documents;
using Hrot.Editor.AiShared.Recipes;
using NodeEditor.Core.Action;
using NodeEditor.Primitives;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Recipes;

// ─────────────────────────────────────────────────────────────────────────────
// MTB-P6-T6 — SaveAsDialog headless tests
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Tests for <see cref="SaveAsDialog"/> model logic: fresh-id minting,
/// rel-path respect, collision guard, and the <c>EmptySourcePath→SaveAs</c>
/// routing handshake (DEC-9 cross-check with MTB-P2-T4).
/// </summary>
public sealed class SaveAsDialogTests
{
    // ── Fakes ───────────────────────────────────────────────────────────────

    /// <summary>Minimal fake asset for headless tests.</summary>
    private sealed class FakeAsset : IEditableAsset
    {
        public Guid AssetId { get; init; } = Guid.NewGuid();
        public string Name { get; init; } = "";
        public AssetKind Kind { get; init; }
        public string SourceFilePath { get; init; } = "";
        public bool IsDirty => false;
        public bool IsEditorOwned => true;
#pragma warning disable CS0067
        public event Action? Changed;
#pragma warning restore CS0067
    }

    /// <summary>
    /// Fake <see cref="INewAssetService"/> that records calls and returns
    /// predictable assets. Does not touch the filesystem.
    /// </summary>
    private sealed class FakeNewAssetService : INewAssetService
    {
        public AssetKind Kind { get; }
        public IEditableAsset? LastCreatedRecipe { get; private set; }
        public string? LastCreatedName { get; private set; }
        public string? LastCreatedRelPath { get; private set; }
        public int CreateCallCount { get; private set; }

        public FakeNewAssetService(AssetKind kind)
        {
            Kind = kind;
        }

        public IEditableAsset CreateNew(IEditableAsset? recipe, string name, string relPath)
        {
            CreateCallCount++;
            LastCreatedRecipe = recipe;
            LastCreatedName = name;
            LastCreatedRelPath = relPath;
            return new FakeAsset
            {
                AssetId = Guid.NewGuid(),
                Name = name,
                Kind = Kind,
                SourceFilePath = string.IsNullOrEmpty(relPath) ? "" : relPath + "/" + name,
            };
        }

        public IReadOnlyList<IEditableAsset> AvailableRecipes()
            => new List<IEditableAsset>
            {
                new FakeAsset { Name = "Empty", Kind = Kind },
            };
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static SaveAsDialog MakeDialog(
        IEditableAsset sourceAsset,
        INewAssetService service,
        IEnumerable<string>? knownFolders = null,
        Func<string, IEnumerable<string>>? fileLister = null,
        Action<IEditableAsset, string>? saveMintAsset = null,
        Action<string>? saveScenarioAs = null,
        string? assetRootOverride = null)
    {
        var dict = new Dictionary<AssetKind, INewAssetService>
        {
            [service.Kind] = service,
        };
        return new SaveAsDialog(
            sourceAsset, dict, knownFolders, fileLister,
            saveMintAsset, saveScenarioAs, assetRootOverride);
    }

    /// <summary>
    /// Creates a source BTree asset on disk under <paramref name="tempRoot"/>
    /// and returns the <see cref="IEditableAsset"/> adapter. The source is
    /// created via <see cref="BTreeNewAssetService.CreateNew"/> so it has a
    /// valid DTO and file path.
    /// </summary>
    private static IEditableAsset CreateSourceBTreeAsset(
        string tempRoot, string name, string relPath = "")
    {
        var svc = new BTreeNewAssetService(tempRoot);
        var emptyRecipe = svc.AvailableRecipes().First(r => r.Name == "Empty");
        return svc.CreateNew(emptyRecipe, name, relPath);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Test 1: SaveAs_WritesNewFile_WithFreshAssetId
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Save-As over a source BTree asset writes a NEW file whose
    /// <see cref="IEditableAsset.AssetId"/> differs from the source's
    /// (duplicate semantics per §18.5).
    /// </summary>
    [Fact]
    public void SaveAs_WritesNewFile_WithFreshAssetId()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"B20_T1_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            // 1. Create a source asset on disk.
            var sourceAsset = CreateSourceBTreeAsset(tempRoot, "SourceBTree");
            var sourceId = sourceAsset.AssetId;
            Assert.NotEqual(Guid.Empty, sourceId);

            // 2. Create SaveAsDialog with that source as the recipe.
            var svc = new BTreeNewAssetService(tempRoot);
            var dialog = MakeDialog(sourceAsset, svc,
                fileLister: _ => Array.Empty<string>(),
                assetRootOverride: tempRoot);
            dialog.Name = "ClonedBTree";
            dialog.FolderPicker.SelectedRelPath = "";

            // 3. Confirm Save-As.
            IEditableAsset? callbackAsset = null;
            var result = dialog.Confirm(a => callbackAsset = a);

            // 4. Assert success + fresh AssetId.
            Assert.True(result.IsSuccess, result.Error ?? "Expected success");
            Assert.NotNull(result.Asset);
            Assert.NotNull(callbackAsset);
            Assert.NotEqual(Guid.Empty, result.Asset!.AssetId);
            Assert.True(result.Asset.AssetId != sourceId,
                "Save-As MUST mint a fresh AssetId (≠ source) per §18.5 duplicate semantics.");

            // 5. File exists at the expected path.
            var expectedFile = Path.Combine(tempRoot, "ClonedBTree.btree.json");
            Assert.True(File.Exists(expectedFile),
                $"Expected file not found: {expectedFile}");

            // 6. Verify the file contains the fresh AssetId (not the source's).
            var json = File.ReadAllText(expectedFile);
            var deserialized = BTreeJsonServices.Deserialize(json);
            Assert.NotNull(deserialized);
            Assert.Equal(result.Asset.AssetId, deserialized!.AssetId);
            Assert.NotEqual(sourceId, deserialized.AssetId);
            Assert.Equal("ClonedBTree", deserialized.Name);

            // 7. Source file still exists unchanged.
            Assert.True(File.Exists(sourceAsset.SourceFilePath),
                "Source file must not be deleted by Save-As.");
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); }
            catch { /* best-effort */ }
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Test 2: SaveAs_RespectsPickedRelPath
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Save-As writes the new file under the picked relpath:
    /// <c>Assets/BTrees/combat/Guard/Patrol.btree.json</c>.
    /// </summary>
    [Fact]
    public void SaveAs_RespectsPickedRelPath()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"B20_T2_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            // 1. Create a source asset.
            var sourceAsset = CreateSourceBTreeAsset(tempRoot, "SourceBTree");

            // 2. SaveAsDialog with a nested relPath.
            var svc = new BTreeNewAssetService(tempRoot);
            var dialog = MakeDialog(sourceAsset, svc,
                knownFolders: new[] { "combat", "combat/Guard" },
                fileLister: _ => Array.Empty<string>(),
                assetRootOverride: tempRoot);
            dialog.Name = "Patrol";
            dialog.FolderPicker.SelectedRelPath = "combat/Guard";

            // 3. Confirm.
            var result = dialog.Confirm();

            // 4. Assert success.
            Assert.True(result.IsSuccess, result.Error ?? "Expected success");

            // 5. File is at the correct nested path.
            var expectedFile = Path.Combine(tempRoot, "combat", "Guard", "Patrol.btree.json");
            Assert.True(File.Exists(expectedFile),
                $"Expected file at '{expectedFile}' but it was not found.");

            // 6. Verify the file content.
            var json = File.ReadAllText(expectedFile);
            var deserialized = BTreeJsonServices.Deserialize(json);
            Assert.NotNull(deserialized);
            Assert.Equal("Patrol", deserialized!.Name);
            Assert.NotEqual(Guid.Empty, deserialized.AssetId);

            // 7. File is NOT at the root (was not saved flat).
            var rootPath = Path.Combine(tempRoot, "Patrol.btree.json");
            Assert.False(File.Exists(rootPath),
                "File must NOT be saved at the root when a relPath is picked.");
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); }
            catch { /* best-effort */ }
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Test 3: CollisionGuard_RejectsExistingBaseName
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// The target directory already contains a <c>.cs</c> file with the same
    /// logical base name → the collision guard rejects it. No file is written.
    /// </summary>
    [Fact]
    public void CollisionGuard_RejectsExistingBaseName()
    {
        // Simulate: the target directory contains "Guard.cs".
        var fileLister = new Func<string, IEnumerable<string>>(dir =>
            new[] { Path.Combine(dir, "Guard.cs"), Path.Combine(dir, "Other.btree.json") });

        var sourceAsset = new FakeAsset
        {
            AssetId = Guid.NewGuid(),
            Name = "Original",
            Kind = AssetKind.BTree,
        };
        var fakeService = new FakeNewAssetService(AssetKind.BTree);
        var dialog = MakeDialog(sourceAsset, fakeService,
            fileLister: fileLister);

        dialog.Name = "Guard";
        dialog.FolderPicker.SelectedRelPath = "";

        bool callbackCalled = false;
        var result = dialog.Confirm(_ => callbackCalled = true);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Error);
        Assert.Contains("[D5]", result.Error);
        Assert.Contains("Guard", result.Error);
        Assert.False(callbackCalled, "Callback must not be called on collision failure.");
        Assert.Equal(0, fakeService.CreateCallCount);
    }

    /// <summary>
    /// Collision guard also works when a subfolder contains a conflicting
    /// <c>.cs</c> file.
    /// </summary>
    [Fact]
    public void CollisionGuard_RejectsExistingBaseName_WhenCsExistsInSubfolder()
    {
        var fileLister = new Func<string, IEnumerable<string>>(dir =>
            new[] { Path.Combine(dir, "Patrol.cs") });

        var sourceAsset = new FakeAsset
        {
            AssetId = Guid.NewGuid(),
            Name = "Original",
            Kind = AssetKind.Hsm,
        };
        var fakeService = new FakeNewAssetService(AssetKind.Hsm);
        var dialog = MakeDialog(sourceAsset, fakeService,
            knownFolders: new[] { "machines" },
            fileLister: fileLister);

        dialog.Name = "Patrol";
        dialog.FolderPicker.SelectedRelPath = "machines";

        var result = dialog.Confirm();

        Assert.False(result.IsSuccess);
        Assert.Contains("Patrol", result.Error!);
        Assert.Equal(0, fakeService.CreateCallCount);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Test 4: EmptySourcePathSave_RoutesToSaveAs
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Cross-check with MTB-P2-T4: a <c>shell.save</c> whose active document
    /// has an empty <see cref="IEditableAsset.SourceFilePath"/> routes into the
    /// Save-As path via <c>requestSaveAs</c> → <see cref="SaveAsDialog"/>.
    ///
    /// This test verifies the full handshake: <c>ShellSaveCommands</c> detects
    /// the empty path, calls <c>requestSaveAs</c>, which creates a
    /// <see cref="SaveAsDialog"/> seeded from the document's asset, confirms
    /// it with a fresh name, and produces a new asset with a fresh
    /// <see cref="AssetId"/>.
    /// </summary>
    [Fact]
    public void EmptySourcePathSave_RoutesToSaveAs()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"B20_T4_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            // 1. Create an "unsaved" BTree source asset with empty SourceFilePath.
            //    We use BTreeNewAssetService to get a proper BTreeEditableAssetAdapter
            //    with a valid DTO, then manually clear SourceFilePath to simulate
            //    an in-memory-only asset that hasn't been persisted yet.
            var tempSvc = new BTreeNewAssetService(tempRoot);
            var emptyRecipe = tempSvc.AvailableRecipes().First(r => r.Name == "Empty");
            var sourceAsset = (BTreeEditableAssetAdapter)tempSvc.CreateNew(emptyRecipe, "UnsavedAsset", "");
            // Simulate "not yet persisted" by giving it an empty path.
            // CreateNew writes the file, so we delete it to create a true empty-path situation.
            var sourceFilePath = sourceAsset.SourceFilePath;
            if (File.Exists(sourceFilePath))
                File.Delete(sourceFilePath);

            // Create an adapter with empty SourceFilePath but valid DTO.
            var unsavedAdapter = new BTreeEditableAssetAdapter(sourceAsset.Dto, "");
            var sourceId = unsavedAdapter.AssetId;

            // 2. Open it as a document.
            var docManager = new AiDocumentManager(_ => { });
            var doc = docManager.Open(unsavedAdapter);
            doc.MarkDirty();

            // 3. Set up ShellSaveCommands. The requestSaveAs seam creates a
            //    SaveAsDialog, feeds it a new name, confirms, and records the
            //    result.
            IEditableAsset? saveAsResult = null;
            ConfirmResult? confirmResult = null;

            var (descriptors, actions) = MakeRecordingRegister();

            var btreeService = new BTreeNewAssetService(tempRoot);

            ShellSaveCommands.Register(
                register:      RecordingRegister(descriptors, actions),
                docManager:    docManager,
                saveBlueprint: null,
                saveBTree:     null, // Not called — routes to Save-As instead.
                saveHsm:       null,
                saveScenario:  null,
                requestSaveAs: d =>
                {
                    // DEC-9: the SaveAsDialog is seeded from the document's asset.
                    var dialog = new SaveAsDialog(
                        d.Asset,
                        new Dictionary<AssetKind, INewAssetService>
                        {
                            [AssetKind.BTree] = btreeService,
                        },
                        knownFolderPaths: Array.Empty<string>(),
                        listFilesInDir: _ => Array.Empty<string>(),
                        assetRootOverride: tempRoot);

                    // The UI would populate these; in this test we simulate
                    // the user entering a new name.
                    dialog.Name = "SavedFromEmpty";
                    dialog.FolderPicker.SelectedRelPath = "";

                    confirmResult = dialog.Confirm(a => saveAsResult = a);
                },
                report: null);

            // 4. Invoke shell.save — must route to requestSaveAs (empty path).
            InvokeAction(descriptors, actions, ShellSaveCommands.SaveId);

            // 5. Assert the SaveAsDialog was invoked and succeeded.
            Assert.NotNull(confirmResult);
            Assert.True(confirmResult!.IsSuccess,
                confirmResult.Error ?? "SaveAsDialog.Confirm should succeed");
            Assert.NotNull(saveAsResult);
            Assert.NotEqual(Guid.Empty, saveAsResult!.AssetId);
            Assert.True(saveAsResult!.AssetId != sourceId,
                "Save-As MUST mint a fresh AssetId (≠ source).");
            Assert.Equal("SavedFromEmpty", saveAsResult.Name);

            // 6. The new file exists on disk.
            var expectedFile = Path.Combine(tempRoot, "SavedFromEmpty.btree.json");
            Assert.True(File.Exists(expectedFile),
                $"Expected Save-As output at '{expectedFile}'.");
            var json = File.ReadAllText(expectedFile);
            var deserialized = BTreeJsonServices.Deserialize(json);
            Assert.NotNull(deserialized);
            Assert.Equal(saveAsResult.AssetId, deserialized!.AssetId);

            // 7. The original document is still dirty (Save-As doesn't automatically
            //    replace the document's backing asset — the caller does that).
            Assert.True(doc.IsDirty,
                "Document should remain dirty after Save-As " +
                "(the caller replaces the backing asset separately).");
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); }
            catch { /* best-effort */ }
        }
    }

    // ── CanConfirm seam ───────────────────────────────────────────────────

    [Fact]
    public void CanConfirm_NameSetServiceRegistered_ReturnsTrue()
    {
        var source = new FakeAsset { Name = "Src", Kind = AssetKind.BTree };
        var fakeService = new FakeNewAssetService(AssetKind.BTree);
        var dialog = MakeDialog(source, fakeService);
        dialog.Name = "NewName";

        Assert.True(dialog.CanConfirm());
    }

    [Fact]
    public void CanConfirm_EmptyName_ReturnsFalse()
    {
        var source = new FakeAsset { Name = "Src", Kind = AssetKind.BTree };
        var fakeService = new FakeNewAssetService(AssetKind.BTree);
        var dialog = MakeDialog(source, fakeService);
        dialog.Name = "";

        Assert.False(dialog.CanConfirm());
    }

    [Fact]
    public void CanConfirm_UnregisteredKind_ReturnsFalse()
    {
        var source = new FakeAsset { Name = "Src", Kind = AssetKind.Hsm };
        var fakeService = new FakeNewAssetService(AssetKind.BTree); // BTree registered, not HSM
        var dialog = MakeDialog(source, fakeService);
        dialog.Name = "NewName";

        Assert.False(dialog.CanConfirm());
    }

    [Fact]
    public void Confirm_WhenCannotConfirm_ReturnsFailure()
    {
        var source = new FakeAsset { Name = "Src", Kind = AssetKind.BTree };
        var fakeService = new FakeNewAssetService(AssetKind.BTree);
        var dialog = MakeDialog(source, fakeService);
        dialog.Name = ""; // Cannot confirm.

        var result = dialog.Confirm();

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Error);
        Assert.Equal(0, fakeService.CreateCallCount);
    }

    // ── Scenario Save-As path ─────────────────────────────────────────────

    [Fact]
    public void Confirm_Scenario_CallsSaveScenarioAs_WithFreshId()
    {
        var source = new FakeAsset
        {
            AssetId = Guid.NewGuid(),
            Name = "LoadedScenario",
            Kind = AssetKind.Scenario,
        };
        string? savedName = null;
        var fakeService = new FakeNewAssetService(AssetKind.Scenario);

        var dialog = MakeDialog(source, fakeService,
            saveScenarioAs: name => savedName = name);
        dialog.Name = "ClonedScenario";
        dialog.FolderPicker.SelectedRelPath = "";

        IEditableAsset? callbackAsset = null;
        var result = dialog.Confirm(a => callbackAsset = a);

        Assert.True(result.IsSuccess, result.Error ?? "Expected success");
        Assert.Equal("ClonedScenario", savedName);
        Assert.NotNull(callbackAsset);
        Assert.Equal("ClonedScenario", callbackAsset!.Name);
        Assert.Equal(AssetKind.Scenario, callbackAsset.Kind);
        Assert.NotEqual(Guid.Empty, callbackAsset.AssetId);
        Assert.True(callbackAsset.AssetId != source.AssetId,
            "Scenario Save-As MUST mint a fresh AssetId.");

        // Scenario Save-As does NOT call CreateNew (it uses saveScenarioAs).
        Assert.True(fakeService.CreateCallCount == 0,
            "Scenario Save-As must NOT call CreateNew (uses saveScenarioAs delegate).");
    }

    [Fact]
    public void Confirm_Scenario_WithNestedRelPath()
    {
        var source = new FakeAsset
        {
            AssetId = Guid.NewGuid(),
            Name = "LoadedScenario",
            Kind = AssetKind.Scenario,
        };
        string? savedName = null;
        var fakeService = new FakeNewAssetService(AssetKind.Scenario);

        var dialog = MakeDialog(source, fakeService,
            knownFolders: new[] { "combat", "combat/Guard" },
            saveScenarioAs: name => savedName = name);
        dialog.Name = "Patrol";
        dialog.FolderPicker.SelectedRelPath = "combat/Guard";

        var result = dialog.Confirm();

        Assert.True(result.IsSuccess, result.Error ?? "Expected success");
        Assert.Equal("combat/Guard/Patrol", savedName);
    }

    [Fact]
    public void Confirm_Scenario_NoSaveDelegate_ReturnsFailure()
    {
        var source = new FakeAsset
        {
            AssetId = Guid.NewGuid(),
            Name = "LoadedScenario",
            Kind = AssetKind.Scenario,
        };
        var fakeService = new FakeNewAssetService(AssetKind.Scenario);
        var dialog = MakeDialog(source, fakeService,
            saveScenarioAs: null); // No scenario save delegate.

        dialog.Name = "ClonedScenario";

        var result = dialog.Confirm();

        Assert.False(result.IsSuccess);
        Assert.Contains("No scenario save delegate", result.Error!);
    }

    // ── Blueprint Save-As (saveMintOnlyAsset delegate) ────────────────────

    [Fact]
    public void Confirm_Blueprint_CallsSaveMintOnlyAsset()
    {
        var source = new FakeAsset
        {
            AssetId = Guid.NewGuid(),
            Name = "SourceBP",
            Kind = AssetKind.Blueprint,
        };
        var fakeService = new FakeNewAssetService(AssetKind.Blueprint);
        bool saveCalled = false;
        string? savedPath = null;
        IEditableAsset? savedAsset = null;

        var dialog = MakeDialog(source, fakeService,
            fileLister: _ => Array.Empty<string>(),
            saveMintAsset: (a, p) =>
            {
                saveCalled = true;
                savedAsset = a;
                savedPath = p;
            });
        dialog.Name = "ClonedBP";

        var result = dialog.Confirm();

        Assert.True(result.IsSuccess, result.Error ?? "Expected success");
        Assert.True(saveCalled, "saveMintOnlyAsset must be called for Blueprint Save-As.");
        Assert.NotNull(savedAsset);
        Assert.NotNull(savedPath);
        Assert.EndsWith("ClonedBP.bp.json", savedPath!);
        Assert.True(savedAsset!.AssetId != source.AssetId,
            "Blueprint Save-As MUST mint a fresh AssetId.");
    }

    // ── Caller callback ───────────────────────────────────────────────────

    [Fact]
    public void Callback_ReceivesNewAsset_OnSuccess()
    {
        var source = new FakeAsset
        {
            AssetId = Guid.NewGuid(),
            Name = "Source",
            Kind = AssetKind.BTree,
        };
        var fakeService = new FakeNewAssetService(AssetKind.BTree);
        var dialog = MakeDialog(source, fakeService,
            fileLister: _ => Array.Empty<string>());
        dialog.Name = "Dest";

        IEditableAsset? callbackAsset = null;
        var result = dialog.Confirm(a => callbackAsset = a);

        Assert.True(result.IsSuccess);
        Assert.NotNull(callbackAsset);
        Assert.Equal("Dest", callbackAsset!.Name);
        Assert.NotEqual(source.AssetId, callbackAsset.AssetId);
    }

    // ── Kind is fixed to source ───────────────────────────────────────────

    [Fact]
    public void Kind_MatchesSourceAssetKind()
    {
        var source = new FakeAsset { Name = "Src", Kind = AssetKind.Hsm };
        var fakeService = new FakeNewAssetService(AssetKind.Hsm);
        var dialog = MakeDialog(source, fakeService);

        Assert.Equal(AssetKind.Hsm, dialog.Kind);
    }

    // ── Name defaults to source name ──────────────────────────────────────

    [Fact]
    public void Name_DefaultsToSourceAssetName()
    {
        var source = new FakeAsset { Name = "MyAsset", Kind = AssetKind.BTree };
        var fakeService = new FakeNewAssetService(AssetKind.BTree);
        var dialog = MakeDialog(source, fakeService);

        Assert.Equal("MyAsset", dialog.Name);
    }

    // ── Exact file exists collision ───────────────────────────────────────

    [Fact]
    public void Confirm_FileAlreadyExists_ReturnsFailure()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"B20_Exist_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            // Create a file at the target path BEFORE confirming.
            var targetPath = Path.Combine(tempRoot, "Existing.btree.json");
            var dto = new BehaviorTreeAssetDto
            {
                AssetId            = Guid.NewGuid(),
                Name               = "Existing",
                TargetNamespace    = "",
                BlackboardTypeName = "",
                ContextTypeName    = "",
                Canvas             = new CanvasDto { Zoom = 1.0f },
                Nodes              = new List<BTreeNodeDto>(),
                Pills              = new List<BTreePillDto>(),
                SubtreeSyncBindings = new Dictionary<string, List<SubtreeSyncBindingDto>>(),
                Suppressions       = new SuppressionsDto(),
                Blackboard         = new BlackboardBlockDto(),
            };
            File.WriteAllText(targetPath, BTreeJsonServices.Serialize(dto));

            var sourceAsset = CreateSourceBTreeAsset(tempRoot, "Source");
            var svc = new BTreeNewAssetService(tempRoot);
            var dialog = MakeDialog(sourceAsset, svc,
                fileLister: _ => new[] { targetPath },
                assetRootOverride: tempRoot);
            dialog.Name = "Existing";

            var result = dialog.Confirm();

            Assert.False(result.IsSuccess);
            Assert.Contains("already exists", result.Error!);
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); }
            catch { /* best-effort */ }
        }
    }

    // ── ⭐ B-9 N3 — Replace? answered in the browser ⇒ the exact-path refusal steps aside ─────────────

    /// <summary>
    /// ⭐ B-9 N3 — a BTree Save-As over an EXISTING file, after the user confirmed Replace? (<see cref="SaveAsDialog.Overwrite"/>), writes over it with a fresh
    /// AssetId; without the flag the same call is still refused. ✅ Red-proof: the <c>!Overwrite &amp;&amp;</c> guard removed from the File.Exists refusal ⇒ the refused arm is red;
    /// the refusal kept unconditional ⇒ the replaced arm is red.
    /// </summary>
    [Fact]
    public void N3_BTree_SaveAsOverAnExistingFile_IsReplaced_OnlyAfterTheUserConfirmed()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"N3_BT_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var existing = CreateSourceBTreeAsset(tempRoot, "Existing");
            var targetPath = Path.Combine(tempRoot, "Existing.btree.json");
            var before = File.ReadAllText(targetPath);
            var source = CreateSourceBTreeAsset(tempRoot, "Source");
            var svc = new BTreeNewAssetService(tempRoot);

            var asked = MakeDialog(source, svc, fileLister: _ => new[] { targetPath }, assetRootOverride: tempRoot);
            asked.Name = "Existing";
            Assert.False(asked.Confirm().IsSuccess);                      // nobody confirmed Replace?: still refused
            Assert.Equal(before, File.ReadAllText(targetPath));

            var confirmed = MakeDialog(source, svc, fileLister: _ => new[] { targetPath }, assetRootOverride: tempRoot);
            confirmed.Name = "Existing";
            confirmed.Overwrite = true;
            var result = confirmed.Confirm();
            Assert.True(result.IsSuccess, result.Error ?? "Expected success");
            Assert.NotEqual(before, File.ReadAllText(targetPath));        // written over (a fresh AssetId)
            Assert.NotEqual(existing.AssetId, result.Asset!.AssetId);
        }
        finally { try { Directory.Delete(tempRoot, recursive: true); } catch { /* best-effort */ } }
    }

    /// <summary>⭐ B-9 N3 — the same for a Blueprint (mint-only: the dialog's save delegate writes the path) and an HSM: Replace? confirmed ⇒ saved to the existing path; not confirmed ⇒ refused.
    /// ✅ Red-proof: as above.</summary>
    [Theory]
    [InlineData(AssetKind.Blueprint, "Taken.bp.json")]
    [InlineData(AssetKind.Hsm, "Taken.hsm.json")]
    public void N3_BlueprintAndHsm_SaveAsOverAnExistingFile_IsReplaced_OnlyAfterTheUserConfirmed(AssetKind kind, string file)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"N3_{kind}_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var targetPath = Path.Combine(tempRoot, file);
            File.WriteAllText(targetPath, "old");
            var source = new FakeAsset { AssetId = Guid.NewGuid(), Name = "Source", Kind = kind };
            var service = new FakeNewAssetService(kind);
            string? savedTo = null;

            var refused = MakeDialog(source, service, fileLister: _ => new[] { targetPath }, saveMintAsset: (_, p) => savedTo = p, assetRootOverride: tempRoot);
            refused.Name = "Taken";
            Assert.Contains("already exists", refused.Confirm().Error!);
            Assert.Null(savedTo);

            var confirmed = MakeDialog(source, service, fileLister: _ => new[] { targetPath }, saveMintAsset: (_, p) => savedTo = p, assetRootOverride: tempRoot);
            confirmed.Name = "Taken";
            confirmed.Overwrite = true;
            Assert.True(confirmed.Confirm().IsSuccess);
            if (kind == AssetKind.Blueprint) Assert.Equal(targetPath, savedTo);   // the mint-only kinds are saved by the dialog; BTree / HSM by their service
            Assert.Equal(1, service.CreateCallCount);
        }
        finally { try { Directory.Delete(tempRoot, recursive: true); } catch { /* best-effort */ } }
    }

    /// <summary>⭐ B-9 N3 — Overwrite does NOT lift the D5 CS↔JSON base-name guard: a Replace? over <c>Foo.bp.json</c> is still refused while <c>Foo.cs</c> sits beside it.
    /// ✅ Red-proof: the guard skipped when Overwrite ⇒ red.</summary>
    [Fact]
    public void N3_Overwrite_DoesNotLiftTheD5BaseNameGuard()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"N3_D5_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var json = Path.Combine(tempRoot, "Foo.bp.json"); var cs = Path.Combine(tempRoot, "Foo.cs");
            File.WriteAllText(json, "old"); File.WriteAllText(cs, "// x");
            var dialog = MakeDialog(new FakeAsset { AssetId = Guid.NewGuid(), Name = "Source", Kind = AssetKind.Blueprint }, new FakeNewAssetService(AssetKind.Blueprint),
                fileLister: _ => new[] { json, cs }, assetRootOverride: tempRoot);
            dialog.Name = "Foo";
            dialog.Overwrite = true;
            var result = dialog.Confirm();
            Assert.False(result.IsSuccess);
            Assert.Contains("D5", result.Error!);
        }
        finally { try { Directory.Delete(tempRoot, recursive: true); } catch { /* best-effort */ } }
    }

    /// <summary>
    /// ⭐ B-9 N3 ③ — a SCENARIO Save-As needs no <c>Overwrite</c> plumbing: the browser's request says <c>NameExists</c> for a scenario already in the catalog (so it asks Replace? once)
    /// and for a new name does not; the dialog's scenario arm has no file refusal and saves under the chosen name either way. ✅ Red-proof: the scenario arm given the File.Exists refusal ⇒ red.
    /// </summary>
    [Fact]
    public void N3_ScenarioSaveAs_AsksOnlyForAnExistingName_AndSavesOverIt()
    {
        var existing = new FakeAsset { AssetId = Guid.NewGuid(), Name = "Alpha", Kind = AssetKind.Scenario };
        var catalog = new StubCatalog(existing);
        var request = AssetSaveAsRequests.Build(catalog, AssetKind.Scenario, "Save Scenario As", "Alpha", "", "Save", new FolderPickerState(Array.Empty<string>()));
        Assert.True(request.NameExists!("Alpha", ""));
        Assert.False(request.NameExists!("Beta", ""));

        var saved = new List<string>();
        var dialog = MakeDialog(existing, new FakeNewAssetService(AssetKind.Scenario), saveScenarioAs: saved.Add);
        dialog.Name = "Alpha";
        Assert.True(dialog.Confirm().IsSuccess);
        Assert.Equal(new[] { "Alpha" }, saved);
    }

    /// <summary>
    /// ⭐ B-9 N3 — <i>Save Scenario as Recipe…</i>: the scenario browser's request, turned by <c>RecipeFiles.AsScenarioRecipeRequest</c>, asks Replace? about the RECIPE
    /// (<c>recipes/scenarios/&lt;folder&gt;/&lt;name&gt;</c>, the list New Scenario reads): an existing recipe ⇒ <c>NameExists</c>; a scenario of that name with no recipe ⇒ it does not ask;
    /// a recipe with no such scenario ⇒ it asks. ✅ Red-proof: <c>NameExists</c> left as the scenario catalog's ⇒ the scenario-only arm asks ⇒ red.
    /// </summary>
    [Fact]
    public void N3_ScenarioAsRecipe_AsksAboutTheRecipe_NotAboutAScenarioOfTheSameName()
    {
        var root = Path.Combine(Path.GetTempPath(), "n3scr_" + Guid.NewGuid().ToString("N"));
        var saved = AssetRoots.ConfiguredRoot;
        Directory.CreateDirectory(root);
        AssetRoots.Configure(root);
        try
        {
            var seed = Path.Combine(AssetRoots.ScenariosRecipesRoot, "combat", "mine");
            Directory.CreateDirectory(seed);
            File.WriteAllText(Path.Combine(seed, Fdp.Toolkit.Orchestration.ContentLayout.ScenarioFileName), "{}");

            // the catalog holds a SCENARIO "combat/dup" (no recipe of that name); the recipe "combat/mine" has no scenario
            var scenario = new FakeAsset { AssetId = Guid.NewGuid(), Name = "dup", Kind = AssetKind.Scenario };
            var plain = AssetSaveAsRequests.Build(new StubCatalog(scenario), AssetKind.Scenario, "Save Scenario As", "x", "", "Save", new FolderPickerState(Array.Empty<string>()));
            var asRecipe = RecipeFiles.AsScenarioRecipeRequest(plain);

            Assert.True(plain.NameExists!("dup", ""));                  // the scenario Save-As asks about the scenario ...
            Assert.False(asRecipe.NameExists!("dup", ""));              // ... the recipe Save-As does not
            Assert.True(asRecipe.NameExists!("mine", "combat"));        // an existing recipe asks (once, in the browser) ...
            Assert.True(asRecipe.NameExists!("mine", "/combat"));
            Assert.False(asRecipe.NameExists!("mine", ""));             // ... only at its own path
            Assert.False(asRecipe.NameExists!("fresh", "combat"));
            Assert.Equal(new[] { "mine" }, asRecipe.GetFolderContents!("combat").Select(i => i.Name));
            Assert.Contains("Recipe", asRecipe.Title);
        }
        finally
        {
            AssetRoots.Configure(saved);
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// ⭐ CE-6592 ② (ui; tutorials T9 / T12) — <i>Save Scenario As</i> on a scenario opened from <c>tutorials/</c> opens IN <c>tutorials</c> with its leaf as the name (both hosts build it
    /// through <c>AssetSaveAsRequests.ForScenario</c>); a root scenario opens at the root. 📌 Before: the destination was always <c>""</c> (the library root).
    /// 🔴 Red-proof (compiles): <c>ForScenario</c> passing <c>""</c> as the destination ⇒ red.
    /// </summary>
    [Fact]
    public void CE6592_SaveScenarioAs_OpensInTheScenariosOwnFolder()
    {
        var catalog = new StubCatalog();
        var r = AssetSaveAsRequests.ForScenario(catalog, "tutorials/tut-12-mines-and-weather");
        Assert.Equal("tutorials", r.InitialDestination);
        Assert.Equal("tut-12-mines-and-weather", r.InitialName);
        var root = AssetSaveAsRequests.ForScenario(catalog, "city-battle");
        Assert.Equal("", root.InitialDestination);
        Assert.Equal("city-battle", root.InitialName);
        Assert.Equal(("a/b", "c"), AssetSaveAsRequests.SplitScenarioName("/a/b/c"));
        Assert.Equal(("", ""), AssetSaveAsRequests.SplitScenarioName(null));
    }

    /// <summary>⭐ CE-15012 (found walking tutorial T65) — the scenarios filed in a folder are LISTED there and their names are TAKEN there. 📌 Before: "(empty)" for <c>tutorials</c> with 40
    /// scenarios in it, and no warning before a new one replaced one of them. 🔴 Red-proof (compiles): <c>FolderOf</c> without the category ⇒ red.</summary>
    [Fact]
    public void CE15012_AFoldersScenariosAreListedInIt_AndTheirNamesAreTaken()
    {
        var root = Path.Combine(Path.GetTempPath(), "ce15012-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var n in new[] { "tutorials/tut-1", "city" })
            {
                Directory.CreateDirectory(Path.Combine(root, n));
                File.WriteAllText(Path.Combine(root, n, "scenario.json"), "{}");
            }
            var assets = new Hrot.Editor.AiShared.Catalog.ScenarioCatalogContributor(() => new[] { "tut-1", "city" }, () => root).Enumerate();
            var r = AssetSaveAsRequests.ForScenario(new StubCatalog(assets.ToArray()), "city");
            Assert.Equal(new[] { "tut-1" }, r.GetFolderContents!("tutorials").Select(i => i.Name));
            Assert.Equal(new[] { "city" }, r.GetFolderContents!("").Select(i => i.Name));
            Assert.True(r.NameExists!("tut-1", "tutorials"));
            Assert.False(r.NameExists!("tut-1", ""));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    }

    /// <summary>⭐ CE-6663 (ui; found walking tutorial T48) — a scenario opened by its LEAF name (Open scenario…, the recent list) still saves-as into the folder it is filed in.
    /// 🔴 Red-proof: <c>ForScenario</c> not looking the category up ⇒ destination <c>""</c> ⇒ red.</summary>
    [Fact]
    public void CE6663_SaveScenarioAs_OfALeafName_OpensInItsCatalogFolder()
    {
        var catalog = new StubCatalog(new FiledScenario("tut-46", "tutorials"));
        var r = AssetSaveAsRequests.ForScenario(catalog, "tut-46");
        Assert.Equal("tutorials", r.InitialDestination);
        Assert.Equal("tut-46", r.InitialName);
        Assert.True(r.NameExists("tut-46", "tutorials"));   // the folder's own file is seen, so Save asks before it overwrites
        Assert.False(r.NameExists("tut-46", ""));
        Assert.Equal("tut-46", Assert.Single(r.GetFolderContents("tutorials")).Name);
    }

    private sealed class FiledScenario : IEditableAsset, Hrot.Editor.AiShared.Catalog.ICategorizedAsset
    {
        public FiledScenario(string name, string category) { Name = name; Category = category; }
        public string? Category { get; }
        public Guid AssetId { get; } = Guid.NewGuid();
        public string Name { get; }
        public AssetKind Kind => AssetKind.Scenario;
        public string SourceFilePath => "";
        public bool IsDirty => false;
        public bool IsEditorOwned => false;
#pragma warning disable CS0067
        public event Action? Changed;
#pragma warning restore CS0067
    }

    private sealed class StubCatalog : Hrot.Editor.AiShared.Catalog.IAssetCatalog
    {
        private readonly IReadOnlyList<IEditableAsset> _all;
        public StubCatalog(params IEditableAsset[] all) => _all = all;
        public IReadOnlyList<IEditableAsset> All => _all;
        public IEditableAsset? FindByAssetId(Guid assetId) => _all.FirstOrDefault(a => a.AssetId == assetId);
        public IEditableAsset? FindByName(string name) => _all.FirstOrDefault(a => a.Name == name);
        public IReadOnlyList<IEditableAsset> WhereDependsOn(Guid assetId) => Array.Empty<IEditableAsset>();
#pragma warning disable CS0067
        public event Action<AssetKind>? Changed;
#pragma warning restore CS0067
    }

    // ── Test infrastructure helpers ───────────────────────────────────────

    private static (List<EditorCommandDescriptor> descriptors,
                    List<Action<EditorCommandContext>> actions)
        MakeRecordingRegister()
    {
        var descriptors = new List<EditorCommandDescriptor>();
        var actions = new List<Action<EditorCommandContext>>();
        return (descriptors, actions);
    }

    private static Action<EditorCommandDescriptor, Action<EditorCommandContext>>
        RecordingRegister(List<EditorCommandDescriptor> descriptors,
                          List<Action<EditorCommandContext>> actions)
    {
        return (d, a) => { descriptors.Add(d); actions.Add(a); };
    }

    private static void InvokeAction(
        List<EditorCommandDescriptor> descriptors,
        List<Action<EditorCommandContext>> actions,
        string id)
    {
        int idx = descriptors.FindIndex(x => x.Id == id);
        Assert.True(idx >= 0, $"Command '{id}' not found in recorded descriptors");
        actions[idx](default);
    }
}
