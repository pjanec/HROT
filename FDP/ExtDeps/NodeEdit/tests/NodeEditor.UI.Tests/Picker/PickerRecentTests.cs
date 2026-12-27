using FluentAssertions;
using NodeEditor.Core.Interfaces;
using NodeEditor.UI.Picker;
using NodeEditor.UI.Picker.Layouts;
using Xunit;

namespace NodeEditor.UI.Tests.Picker;

/// <summary>
/// ⭐ CE-4098 (AQ108 D19) — the picker's <b>Recent</b> section: the items last picked, per kind, first, remembered in the user folder.
/// Red-proofs (each compiles): <c>RecentStore.Push</c> without <c>Save()</c> ⇒ the restart rail fails · <c>PickerState.RecordPick</c>
/// pushing to <c>ContextKey</c> instead of the entry's context ⇒ the kinds-do-not-mix rail fails · <c>RecentFilteredIndices</c> returning
/// <c>Filtered</c>'s order without the rank sort ⇒ the last-picked-first rail fails.
/// </summary>
public sealed class PickerRecentTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "recent-" + Guid.NewGuid().ToString("N"));
    private string FilePath => Path.Combine(_dir, "recent-picks.json");

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private static PickerEntry E(string id, string? recentContext = null, string? category = null)
        => new(id, id, null, category, null, null, id, RecentContext: recentContext);

    private static PickerState StateWith(RecentStore recent, string contextKey, params PickerEntry[] entries)
    {
        var state = new PickerState { Recent = recent };
        state.Reset(contextKey, "", PickerSelectionMode.Single);
        state.AllEntries = entries;
        state.Refilter();
        return state;
    }

    // ⭐ CE-6618 (tutorials T14 / M3) — while searching, a RECENT item that only has the query's letters in order never outranks one the query
    //   names: `recon` put a recent Mine Clearer above Recon drone. Recency still orders WITHIN a strength (two strong matches: the recent one first).
    //   🔴 Red-proof (compiles): in PickerState.Refilter's sort, make `searching` false ⇒ the recent Mine Clearer comes first ⇒ red.
    [Fact]
    public void CE6618_A_recent_weak_match_never_outranks_a_strong_one_while_searching()
    {
        var recent = RecentStore.Load(FilePath);
        recent.Push("entity", "Mine Clearer (engineer tank)");
        recent.Push("entity", "Recon pod");
        var state = StateWith(recent, "entity", E("Mine Clearer (engineer tank)", category: "Ground vehicles/Armored Utility Vehicle"), E("Recon drone", category: "Aircraft"), E("Recon pod", category: "Aircraft"), E("Rescue wagon", category: "Ground vehicles"));

        state.SearchText = "recon";
        state.Refilter();

        state.Filtered.Select(f => f.Entry.Name).Should().Equal(new[] { "Recon pod", "Recon drone", "Rescue wagon" },
            "the two Recon entries name the query (the recent one first); the Rescue wagon only spells it in order (the Mine Clearer only across folders: dropped, CE-6592)");
    }

    // ⭐ CE-15018 (walking T68) — `route` in the map graphics listed the whole folder "Areas & routes", the recently used Point first: the entry the query NAMES comes first, those found
    //   only through their folder after it (the recent one first among them).
    //   🔴 Red-proof (compiles): drop the ByName comparison in PickerState.Refilter's sort ⇒ Point comes first ⇒ red.
    [Fact]
    public void CE15018_An_entry_named_by_the_query_is_above_a_recent_one_found_only_through_its_folder()
    {
        var recent = RecentStore.Load(FilePath);
        recent.Push("graphic", "Point");
        var state = StateWith(recent, "graphic", E("Area", category: "Areas & routes"), E("Point", category: "Areas & routes"), E("Route", category: "Areas & routes"));

        state.SearchText = "route";
        state.Refilter();

        state.Filtered.Select(f => f.Entry.Name).Should().Equal("Route", "Point", "Area");
    }

    // ⭐ CE-6592 (walking T12) — `engineer` listed two insurgent machine gunners: the letters in order, collected from three folders of the path.
    //   🔴 Red-proof (compiles): drop IsScatteredAcrossFolders in PickerState.Refilter ⇒ the gunner is listed.
    [Fact]
    public void CE6592_A_weak_match_scattered_across_folders_is_not_a_match()
    {
        var state = StateWith(RecentStore.Load(FilePath), "entity",
            E("Mine Clearer (engineer tank)", category: "Ground vehicles/Armored"), E("MiddleEastMachineGunner", category: "Life Form/Land/Insurgent"), E("Grenadier", category: "Soldiers"));

        state.SearchText = "engineer";
        state.Refilter();
        state.Filtered.Select(f => f.Entry.Name).Should().Equal("Mine Clearer (engineer tank)");

        state.SearchText = "lifeinsmiddle";   // nothing names it strongly: a deep-path abbreviation still reaches it
        state.Refilter();
        state.Filtered.Select(f => f.Entry.Name).Should().Equal("MiddleEastMachineGunner");
    }

    // ── the store: persisted, per kind ───────────────────────────────────────

    [Fact]
    public void A_picked_item_is_first_after_a_restart_per_kind_and_kinds_do_not_mix()
    {
        var first = RecentStore.Load(FilePath);
        first.Push("scenario", "s-old");
        first.Push("scenario", "s-new");
        first.Push("recording", "r-1");

        // "restart": a brand-new store from the same file
        var second = RecentStore.Load(FilePath);

        second.GetRecent("scenario").Should().Equal("s-new", "s-old");
        second.GetRecent("recording").Should().Equal("r-1");
        second.IsRecent("recording", "s-new").Should().BeFalse("a scenario is not a recording");
        second.RankOf("scenario", "s-new").Should().Be(0);
    }

    [Fact]
    public void CE4958_A_groups_tiles_keep_their_order_when_one_is_picked()
    {
        var recent = RecentStore.Load(FilePath);
        var state = StateWith(recent, "ctx", E("a"), E("b"), E("c"));
        state.KeepEntryOrder = true;
        state.Refilter();
        recent.Push("ctx", "c");
        state.Refilter();

        state.Filtered[0].Entry.Id.Should().Be("c", "the ranked list still puts the last pick first (Recent & favourites and a search use it)");
        state.StableIndices().Select(i => state.Filtered[i].Entry.Id).Should().Equal(new[] { "a", "b", "c" }, "a group's tiles do not reorder by recency (CE-4958)");
    }

    [Fact]
    public void Move_to_front_and_the_cap_hold_through_a_restart()
    {
        var store = RecentStore.Load(FilePath);
        for (int i = 0; i < RecentStore.MaxItems + 4; i++) store.Push("k", $"item{i}");
        store.Push("k", "item10");   // re-pick an older one

        var reloaded = RecentStore.Load(FilePath);
        reloaded.GetRecent("k").Should().HaveCount(RecentStore.MaxItems);
        reloaded.GetRecent("k")[0].Should().Be("item10", "a re-pick moves to the front");
        reloaded.GetRecent("k").Count(x => x == "item10").Should().Be(1);
        reloaded.GetRecent("k").Should().NotContain("item0", "the cap dropped the oldest");
    }

    [Fact]
    public void A_missing_or_corrupt_file_gives_an_empty_store_and_never_throws()
    {
        RecentStore.Load(FilePath).GetRecent("k").Should().BeEmpty();

        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, "{ not json");
        var store = RecentStore.Load(FilePath);
        store.GetRecent("k").Should().BeEmpty();
        store.Push("k", "a");   // and it recovers by overwriting
        RecentStore.Load(FilePath).GetRecent("k").Should().Equal("a");
    }

    [Fact]
    public void An_in_memory_store_writes_nothing()
    {
        var store = new RecentStore();
        store.Push("k", "a");
        store.PersistPath.Should().BeNull();
        store.Save().Should().BeFalse();
        Directory.Exists(_dir).Should().BeFalse();
    }

    // ── the picker model: Recent first, resolved, per kind ───────────────────

    [Fact]
    public void Recent_entries_come_first_the_last_picked_first()
    {
        var recent = new RecentStore();
        recent.Push("ctx", "a");
        recent.Push("ctx", "c");   // c is the newest, then a
        var state = StateWith(recent, "ctx", E("a"), E("b"), E("c"), E("d"));

        var section = state.RecentFilteredIndices().Select(i => state.Filtered[i].Entry.Id).ToList();
        section.Should().Equal("c", "a");
        state.Filtered.Take(2).Select(r => r.Entry.Id).Should().Equal("c", "a");
        TreeLayout.RecentSectionRows(state).Should().Equal(state.RecentFilteredIndices(), "the Tree layout draws exactly this model");
    }

    [Fact]
    public void A_remembered_entry_that_no_longer_resolves_is_not_shown()
    {
        var recent = new RecentStore();
        recent.Push("ctx", "gone");
        recent.Push("ctx", "b");
        var state = StateWith(recent, "ctx", E("a"), E("b"));   // "gone" was deleted / left the inventory

        var section = state.RecentFilteredIndices().Select(i => state.Filtered[i].Entry.Id).ToList();
        section.Should().Equal("b");
        state.Filtered.Select(r => r.Entry.Id).Should().NotContain("gone");
    }

    [Fact]
    public void A_pick_pushes_to_the_entrys_kind_list_so_pickers_share_one_list_per_kind()
    {
        var recent = new RecentStore();
        // an "all kinds" picker whose entries name their own kind
        var state = StateWith(recent, "assets.open.All", E("s1", "scenario"), E("b1", "asset.Blueprint"), E("plain"));

        state.RecordPick(state.Filtered.Where(r => r.Entry.Id is "s1" or "plain"));

        recent.GetRecent("scenario").Should().Equal("s1");
        recent.GetRecent("asset.Blueprint").Should().BeEmpty("b1 was not picked");
        recent.GetRecent("assets.open.All").Should().Equal("plain");

        // a second picker (another context) over the same store sees the scenario as Recent
        var other = StateWith(recent, "scenario.open", E("s1", "scenario"), E("s2", "scenario"));
        other.RecentFilteredIndices().Select(i => other.Filtered[i].Entry.Id).Should().Equal("s1");
    }

    [Fact]
    public void The_registry_hands_its_store_to_the_window_so_a_host_can_persist_it()
    {
        var registry = new PickerRegistry();
        var persisted = RecentStore.Load(FilePath);
        persisted.Push("ctx", "b");
        registry.Recent = persisted;

        registry.OpenPicker(new PickerRequest
        {
            ContextKey = "ctx",
            Title = "t",
            ItemsProvider = () => new[] { E("a"), E("b") },
        }, _ => { });

        registry.Window.State.RecentFilteredIndices().Select(i => registry.Window.State.Filtered[i].Entry.Id).Should().Equal("b");
        registry.Window.State.RecordPick(registry.Window.State.Filtered.Where(r => r.Entry.Id == "a"));
        RecentStore.Load(FilePath).GetRecent("ctx").Should().Equal("a", "b");
    }
}
