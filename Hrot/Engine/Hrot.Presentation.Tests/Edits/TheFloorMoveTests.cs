using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replay;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.World;
using Hrot.Presentation.Edits;
using Hrot.UI.Common.AddEntity;
using Xunit;

namespace Hrot.Presentation.Tests.Edits;

/// <summary>
/// ⭐⭐ CE-4961 (LC-34; Add Entity D6c) — a placed man's FLOOR through the edit framework: <c>MoveToSurfaceLevel(n)</c> sets his Z to the n-th surface of the building he stands in and he STAYS there; PgUp / PgDn on the selection
/// (<see cref="FloorOps.Step"/>) is ONE undo step for the whole selection; a man outside any building is skipped; the top / bottom floor says so; the Level row reads only inside a building. The building is three slabs over a 10 × 10 m square
/// (surfaces 0 · 3 · 6 at x, y ∈ (0, 10)); open ground elsewhere.
/// </summary>
public sealed class TheFloorMoveTests
{
    private const string Building = """
        { "type": "FeatureCollection", "features": [
            { "type": "Feature", "properties": { "kind": "slab" }, "geometry": { "type": "Polygon", "coordinates": [[[0,0,3],[10,0,3],[10,10,3],[0,10,3],[0,0,3]]] } },
            { "type": "Feature", "properties": { "kind": "slab" }, "geometry": { "type": "Polygon", "coordinates": [[[0,0,6],[10,0,6],[10,10,6],[0,10,6],[0,0,6]]] } } ] }
        """;

    private sealed class World : IDisposable
    {
        public readonly EntityRepository Repo = new();
        public readonly EditHistory History = new();
        private double _clock;   // 5 s a call: two edits never COALESCE into one step by their labels (WorldUndoRecorder joins a repeat within 1 s) — what makes ONE step is the bracket
        public World()
        {
            Repo.RegisterComponent<SimTransform>(); Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            Repo.SetSingletonManaged(TerrainWorldParser.Parse(Building, "range"));
            EditSteps.Install(Repo, new WorldUndoRecorder(History, new WorldSnapshotRing(maxDepth: 8), () => true, () => _clock += 5.0));
        }
        public Entity Man(float x, float y, float z)
        {
            var e = Repo.CreateEntity();
            Repo.AddComponent(e, new SimTransform { Position = new Vector3(x, y, z), Rotation = Quaternion.Identity });
            Repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
            Repo.SetAuthority<SimTransform>(e, true);
            return e;
        }
        public float Z(Entity e) => Repo.GetComponentRO<SimTransform>(e).Position.Z;
        public void Dispose() => Repo.Dispose();
    }

    /// <summary>⭐ (rail b) — <c>MoveToSurfaceLevel(1)</c>: the man at z 0 stands at z 3, the outcome is Applied, ONE step is recorded and Ctrl+Z puts him back; a level the building has not is Refused with the reason and nothing moves.
    /// ✅ Red-proofs (compile): <c>SpawnLevels.MoveToLevel</c> not writing the Z ⇒ 0 ⇒ red; the <c>EditKind.MoveToLevel</c> route missing from <c>RoutesOnTheSimWorld</c> / <c>Route</c> ⇒ throws ⇒ red.</summary>
    [Fact]
    public void CE4961_MoveToSurfaceLevel_PutsTheManOnTheFloor_OneUndoStepRestoresHim_ANonexistentLevelIsRefused()
    {
        using var w = new World();
        var man = w.Man(5, 5, 0);
        Assert.Null(FloorOps.MoveTo(w.Repo, man, 1));
        Assert.Equal(3f, w.Z(man), 2);
        Assert.Equal(1, w.History.Count);
        w.History.Undo();
        Assert.Equal(0f, w.Z(man), 2);

        var ticket = Fdp.Toolkit.Replication.Edits.Edits.Submit(w.Repo, EditOp.MoveToSurfaceLevel(man, 9));
        Assert.Equal(Fdp.Toolkit.Replication.Patching.EntityWriteRoute.Refused, ticket.Route);
        Assert.True(EditOutcomeLog.Of(w.Repo).TryGet(ticket.RequestId, out var refused));
        Assert.Equal((EditStatus.Refused, "there is no such level here"), (refused.Status, refused.Reason));
        Assert.Equal(0f, w.Z(man), 2);
    }

    /// <summary>⭐ (rail b, multi) — PgUp with THREE men selected: the two inside the building go up a floor, the one outside is skipped (no result, no move); it is ONE undo step for the selection; Ctrl+Z brings both back; the next PgUp takes them to the roof
    /// and the one after says <i>already on the top floor</i> and moves nobody. ✅ Red-proof (compiles): <c>Step</c> without its <c>EditSteps</c> bracket ⇒ two steps ⇒ <c>History.Count == 2</c> ⇒ red.</summary>
    [Fact]
    public void CE4961_PgUpOnASelection_MovesEachManOneFloor_OneUndoStep_OutsideABuildingNothing_TopFloorSaysSo()
    {
        using var w = new World();
        var a = w.Man(2, 2, 0); var b = w.Man(8, 8, 0); var outside = w.Man(50, 50, 0);
        var up1 = FloorOps.Step(w.Repo, new[] { a, b, outside }, +1);
        Assert.Equal(2, up1.Count);                                                    // the man outside got no result
        Assert.All(up1, r => { Assert.True(r.Moved); Assert.Equal("1st floor above ground (1 of 2) · Ctrl+Z undoes", r.Notice); });
        Assert.Equal((3f, 3f, 0f), (w.Z(a), w.Z(b), w.Z(outside)));
        Assert.Equal(1, w.History.Count);                                              // ONE step for the whole selection
        w.History.Undo();
        Assert.Equal((0f, 0f), (w.Z(a), w.Z(b)));

        var again = FloorOps.Step(w.Repo, new[] { a, b }, +1);
        Assert.True(again.All(r => r.Moved));
        Assert.Equal(3f, w.Z(a), 2);
        var roof = FloorOps.Step(w.Repo, new[] { a, b }, +1);
        Assert.All(roof, r => Assert.Equal("Roof (2 of 2) · Ctrl+Z undoes", r.Notice));
        Assert.Equal(6f, w.Z(a), 2);
        var top = FloorOps.Step(w.Repo, new[] { a, b }, +1);
        Assert.All(top, r => { Assert.False(r.Moved); Assert.Equal("already on the top floor", r.Notice); });
        Assert.Equal(6f, w.Z(a), 2);
        var down = FloorOps.Step(w.Repo, new[] { a }, -1);
        Assert.Equal(3f, w.Z(a), 2);
        Assert.Equal("1st floor above ground (1 of 2) · Ctrl+Z undoes", down.Single().Notice);
        FloorOps.Step(w.Repo, new[] { a }, -1);
        Assert.Equal("already on the bottom floor", FloorOps.Step(w.Repo, new[] { a }, -1).Single().Notice);
    }

    /// <summary>⭐ (rail d, model) — the Level row's facts: present only where the terrain stacks more than one level at his feet; its text his floor and its height; the list TOP FIRST; a pick moves him (the same command). A scenery piece with no
    /// <c>Health</c> (not a body) has no floor. ✅ Red-proof (compiles): <c>Has</c> returning true on open ground ⇒ the outside assert reds.</summary>
    [Fact]
    public void CE4961_TheLevelRow_IsOnlyInsideABuilding_TopFirst_AndAPickMovesHim()
    {
        using var w = new World();
        var inside = w.Man(5, 5, 0); var outside = w.Man(50, 50, 0);
        Assert.True(Hrot.Presentation.Forms.LevelFacts.Has(w.Repo, inside));
        Assert.False(Hrot.Presentation.Forms.LevelFacts.Has(w.Repo, outside));
        Assert.Equal("Ground  0.0 m", Hrot.Presentation.Forms.LevelFacts.Text(w.Repo, inside).ToString());
        var items = Hrot.Presentation.Forms.LevelFacts.Items(w.Repo, inside);
        Assert.Equal(new[] { "Roof  6.0 m", "1st floor above ground  3.0 m", "Ground  0.0 m" }, items.Select(i => i.Label));
        Assert.Null(Hrot.Presentation.Forms.LevelFacts.Apply(w.Repo, inside, items[1].Value));
        Assert.Equal(3f, w.Z(inside), 2);
        Assert.True(Hrot.Presentation.Forms.LevelFacts.Has(w.Repo, inside));
        Assert.Equal("1st floor above ground  3.0 m", Hrot.Presentation.Forms.LevelFacts.Text(w.Repo, inside).ToString());   // the cache follows the move

        var prop = w.Repo.CreateEntity();
        w.Repo.AddComponent(prop, new SimTransform { Position = new Vector3(5, 5, 0), Rotation = Quaternion.Identity });
        Assert.False(Hrot.Presentation.Forms.LevelFacts.Has(w.Repo, prop));
    }
}
