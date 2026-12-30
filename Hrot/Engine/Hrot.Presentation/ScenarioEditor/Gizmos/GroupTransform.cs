using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Vis2D.Abstractions;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>How a group rotate turns the selection: every unit about ITS OWN centre (heading only), or the whole group about its centre (positions too).</summary>
public enum GroupRotateMode
{
    /// <summary>Each unit's heading turns by the angle; positions stay.</summary>
    Each = 0,
    /// <summary>Positions swing round the group's centroid by the angle and every heading turns by it too.</summary>
    AboutCentre = 1,
}

/// <summary>
/// ⭐⭐ B-17 P5 (📄 docs/UX/DESIGN_Map_Interaction.md §2.1 <c>GroupTransform</c>, §2.5 "multi-select") — move and rotate the WHOLE SELECTION as ONE gesture.
/// <para>⭐ <c>CE-6708</c> — a vehicle with a DECK brings what stands on it (<see cref="DeckRiders"/>): a rider takes its carrier's move and turn, never its own.</para>
/// <para>The drag gizmo and the rotator gizmo both go through it, so a gesture means the same thing whichever gizmo started it: <see cref="Begin"/> brackets ONE
/// undo step (<see cref="EditSteps"/>), the preview writes the local components (as the single-unit drag always did), and <see cref="Commit"/> asks the OWNERS
/// through <see cref="IEntityComponentWriter"/> — one write per unit, all inside that one step. ⛔ Never N steps.</para>
/// <para>Angles are math yaw radians (counter-clockwise in the map's XY plane, the convention <c>SimMath.ExtractYaw</c> reads); a heading is written to the wire as compass degrees,
/// as <see cref="EntityRotatorGizmo"/> always did.</para>
/// </summary>
public sealed class GroupTransform
{
    private struct Member
    {
        public Entity Entity;
        public Vector3 Pos0, Pos;
        public float Yaw0, Yaw;
        public Quaternion Rot0;
        public int Carrier;          // ⭐ CE-6708 — the member whose deck it stands on (-1: none)
        public bool Moves, Turns;    // what the gesture changed of it
    }

    private readonly EntityRepository _repo;
    private readonly ISelectionState _selection;
    private readonly IEntityComponentWriter? _writer;
    private readonly List<Member> _members = new();
    private readonly Dictionary<Entity, Entity> _carrierOf = new();   // ⭐ CE-6708 — rider → the vehicle whose deck it stands on (rebuilt by Units)
    private int _chosen;                                             // how many of Units() the operator chose (riders come after them)
    private bool _open;
    private Vector2 _centre;
    private readonly bool _withMembers;
    private Entity _grabbed = Entity.Null;   // ⭐ CE-4977 — the unit the gesture began on (ForGrab)

    /// <param name="writer">The write router; null keeps the direct local write (correct on a one-node editor).</param>
    /// <param name="withMembers">⭐ CE-4977 (walk 5, V-1) — a selected unit brings its MEN (its <see cref="Fdp.Core.CommandHierarchy.UnitRoster"/>, down every echelon):
    /// a squad's position is the centroid of its men, so moving the squad alone snapped back on release. The drag asks for it; the rotator does not.</param>
    public GroupTransform(EntityRepository repo, ISelectionState selection, IEntityComponentWriter? writer = null, bool withMembers = false)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _selection = selection ?? throw new ArgumentNullException(nameof(selection));
        _writer = writer;
        _withMembers = withMembers;
    }

    /// <summary>The group a gesture on <paramref name="grabbed"/> means: the whole selection when <paramref name="grabbed"/> is part of a selection of two or more transformable units, else null (a single unit is the ordinary gizmo's).</summary>
    public static GroupTransform? ForGrab(EntityRepository repo, ISelectionState selection, IEntityComponentWriter? writer, Entity grabbed, bool withMembers = false)
    {
        var g = new GroupTransform(repo, selection, writer, withMembers) { _grabbed = grabbed };
        int count = 0; bool has = false;
        foreach (var e in g.Units())
        {
            count++;
            if (e == grabbed) has = true;
        }
        return has && count > 1 ? g : null;
    }

    /// <summary>The transformable units a gesture moves: the selection, plus (with <c>withMembers</c>) every unit under a selected commander, each once.
    /// Built when a gesture starts (a user action — allocation is fine here, never per frame).</summary>
    private List<Entity> Units()
    {
        var list = new List<Entity>(); var seen = new HashSet<Entity>();
        // ⭐ CE-4977 × CE-1954 — a press on an UNSELECTED unit drags that unit (the selection is replaced on the same press, so it may not be there yet):
        //   the roots are then the grabbed unit alone (with its men), never the stale selection
        bool grabbedOutside = !_grabbed.IsNull && !_selection.IsSelected(_grabbed);
        IEnumerable<Entity> roots = grabbedOutside ? new[] { _grabbed } : _selection.SelectedEntities;
        foreach (var e in roots)
        {
            if (e.IsNull || !_repo.IsAlive(e) || !seen.Add(e)) continue;
            if (IsMember(e)) list.Add(e);
            if (!_withMembers) continue;
            // ⭐ CE-4977 — a commander brings everyone under it (the ONE roster walk the squad delete shares)
            var under = new List<Entity>();
            Fdp.Core.CommandHierarchy.UnitRoster.CollectMembers(_repo, e, under, seen);
            foreach (var m in under) if (IsMember(m)) list.Add(m);
        }
        if (_withMembers)   // ⭐ CE-6695 — a station's BUILDING brings its post (a move; a rotate leaves it)
        {
            var posts = new List<Entity>();
            for (int i = 0; i < list.Count; i++) Hrot.UI.Common.AddEntity.StationBirth.PostsOf(_repo, list[i], posts);
            foreach (var p in posts) if (IsMember(p) && seen.Add(p)) list.Add(p);
        }
        _carrierOf.Clear();
        _chosen = list.Count;
        DeckRiders.Add(_repo, list, seen, _carrierOf);   // ⭐ CE-6708 — what stands on a moved vehicle's deck goes with it
        return list;
    }

    private bool IsMember(Entity e) => !e.IsNull && _repo.IsAlive(e) && _repo.HasComponent<SimTransform>(e);

    /// <summary>The units of the group (live while no gesture is open; the captured set during one).</summary>
    public IReadOnlyList<Entity> Members
    {
        get
        {
            var list = new List<Entity>();
            if (_open) { foreach (var m in _members) list.Add(m.Entity); return list; }
            return Units();
        }
    }

    /// <summary>Whether a gesture is open (between <see cref="Begin"/> and <see cref="Commit"/> / <see cref="Cancel"/>).</summary>
    public bool IsOpen => _open;

    /// <summary>⭐ <c>CE-6708</c> — how many units the operator chose (with their men and posts); what stands on their decks is not counted.</summary>
    public int ChosenCount
    {
        get
        {
            if (_open) { int n = 0; foreach (var m in _members) if (m.Carrier < 0) n++; return n; }
            Units();
            return _chosen;
        }
    }

    // the units that turn and give the gesture its centre: the chosen ones that stand on no moved deck
    private List<Entity> Leading()
    {
        var list = Units();
        list.RemoveAll(e => _carrierOf.ContainsKey(e));
        return list;
    }

    /// <summary>The centroid of the units as they were when the gesture began (or as they are now, before one).</summary>
    public Vector2 Centre
    {
        get
        {
            if (_open) return _centre;
            return CentroidOf(Leading(), _repo);
        }
    }

    /// <summary>The distance from <see cref="Centre"/> to the farthest unit — the radius of the ring drawn round a group rotate.</summary>
    public float Radius
    {
        get
        {
            var c = Centre; float r = 0f;
            foreach (var e in Leading())
            {
                var p = _repo.GetComponentRO<SimTransform>(e).Position;
                r = MathF.Max(r, Vector2.Distance(c, new Vector2(p.X, p.Y)));
            }
            return r;
        }
    }

    /// <summary>The current yaw (math radians) of <paramref name="e"/> in the open gesture's preview, or its live one.</summary>
    public float YawOf(Entity e)
    {
        foreach (var m in _members) if (_open && m.Entity == e) return m.Yaw;
        return _repo.IsAlive(e) && _repo.HasComponent<SimTransform>(e) ? SimMath.ExtractYaw(_repo.GetComponentRO<SimTransform>(e).Rotation) : 0f;
    }

    /// <summary>The position <paramref name="e"/> has in the open gesture's preview, or its live one.</summary>
    public Vector3 PositionOf(Entity e)
    {
        foreach (var m in _members) if (_open && m.Entity == e) return m.Pos;
        return _repo.IsAlive(e) && _repo.HasComponent<SimTransform>(e) ? _repo.GetComponentRO<SimTransform>(e).Position : default;
    }

    private static Vector2 CentroidOf(IReadOnlyList<Entity> es, EntityRepository repo)
    {
        if (es.Count == 0) return default;
        Vector2 sum = default;
        foreach (var e in es) { var p = repo.GetComponentRO<SimTransform>(e).Position; sum += new Vector2(p.X, p.Y); }
        return sum / es.Count;
    }

    /// <summary>
    /// Opens ONE gesture: captures the selection (its units' positions and headings are the gesture's "before") and begins the undo step BEFORE anything is written.
    /// Returns false (and opens nothing) when the selection holds no transformable unit.
    /// </summary>
    public bool Begin(string label)
    {
        if (_open) return true;
        _members.Clear();
        var units = Units();
        // carriers before their riders, so a rider reads its carrier's new pose
        var done = new Dictionary<Entity, int>(units.Count);
        var inSet = new HashSet<Entity>(units);
        void Capture(Entity e)
        {
            if (done.ContainsKey(e)) return;
            done[e] = -1;   // guards a ring of decks
            int carrier = -1;
            if (_carrierOf.TryGetValue(e, out var c) && inSet.Contains(c)) { Capture(c); carrier = done[c]; }
            ref readonly var tf = ref _repo.GetComponentRO<SimTransform>(e);
            float yaw = SimMath.ExtractYaw(tf.Rotation);
            done[e] = _members.Count;
            _members.Add(new Member { Entity = e, Pos0 = tf.Position, Pos = tf.Position, Yaw0 = yaw, Yaw = yaw, Rot0 = tf.Rotation, Carrier = carrier });
        }
        foreach (var e in units) Capture(e);
        if (_members.Count == 0) return false;
        var es = new List<Entity>(_members.Count);
        foreach (var m in _members) if (m.Carrier < 0) es.Add(m.Entity);
        _centre = CentroidOf(es, _repo);
        _open = true;
        EditSteps.Begin(_repo, label);
        return true;
    }

    /// <summary>Preview: every unit sits at its original position plus <paramref name="delta"/> (idempotent — always from the originals).</summary>
    public void PreviewMove(Vector2 delta)
    {
        if (!_open) return;
        for (int i = 0; i < _members.Count; i++)
        {
            var m = _members[i];
            if (m.Carrier >= 0) { Ride(i, ref m); continue; }
            m.Moves = true; m.Turns = false;
            m.Pos = new Vector3(m.Pos0.X + delta.X, m.Pos0.Y + delta.Y, m.Pos0.Z);
            m.Yaw = m.Yaw0;
            _members[i] = m;
            Apply(m);
        }
    }

    /// <summary>Preview: every heading turns by <paramref name="angleRad"/>; with <see cref="GroupRotateMode.AboutCentre"/> the positions also swing round the centroid.</summary>
    public void PreviewRotate(float angleRad, GroupRotateMode mode)
    {
        if (!_open) return;
        float cos = MathF.Cos(angleRad), sin = MathF.Sin(angleRad);
        for (int i = 0; i < _members.Count; i++)
        {
            var m = _members[i];
            if (m.Carrier >= 0) { Ride(i, ref m); continue; }
            m.Turns = true; m.Moves = mode == GroupRotateMode.AboutCentre;
            m.Yaw = m.Yaw0 + angleRad;
            if (mode == GroupRotateMode.AboutCentre)
            {
                float dx = m.Pos0.X - _centre.X, dy = m.Pos0.Y - _centre.Y;
                m.Pos = new Vector3(_centre.X + dx * cos - dy * sin, _centre.Y + dx * sin + dy * cos, m.Pos0.Z);
            }
            else m.Pos = m.Pos0;
            _members[i] = m;
            Apply(m);
        }
    }

    // ⭐ CE-6708 — a rider keeps its place and heading ON the deck: its carrier's move, and its swing about the carrier's origin
    private void Ride(int i, ref Member m)
    {
        var c = _members[m.Carrier];
        float turn = c.Yaw - c.Yaw0;
        float cos = MathF.Cos(turn), sin = MathF.Sin(turn);
        float dx = m.Pos0.X - c.Pos0.X, dy = m.Pos0.Y - c.Pos0.Y;
        m.Pos = new Vector3(c.Pos.X + dx * cos - dy * sin, c.Pos.Y + dx * sin + dy * cos, m.Pos0.Z + (c.Pos.Z - c.Pos0.Z));
        m.Yaw = m.Yaw0 + turn;
        m.Moves = c.Moves || c.Turns; m.Turns = c.Turns;
        _members[i] = m;
        Apply(m);
    }

    /// <summary>Move the whole selection by <paramref name="delta"/> — ONE gesture, ONE undo step.</summary>
    public bool Move(Vector2 delta)
    {
        if (!Begin("Move")) return false;
        PreviewMove(delta);
        Commit();
        return true;
    }

    /// <summary>Rotate the whole selection by <paramref name="angleRad"/> — ONE gesture, ONE undo step.</summary>
    public bool Rotate(float angleRad, GroupRotateMode mode)
    {
        if (!Begin("Rotate")) return false;
        PreviewRotate(angleRad, mode);
        Commit();
        return true;
    }

    /// <summary>
    /// Ends the gesture: each unit's result goes to its owner through the writer (position, heading, or both — what the gesture changed), then the ONE step closes.
    /// A unit the writer refuses is put back where it began (nothing was written, nobody asked).
    /// </summary>
    public void Commit()
    {
        if (!_open) return;
        try
        {
            if (_writer == null) return;   // the preview already wrote the local components: correct on a one-node editor
            for (int i = 0; i < _members.Count; i++)
            {
                var m = _members[i];
                if (!_repo.IsAlive(m.Entity)) continue;
                var changes = new List<EntityAttributeChange>(3);
                if (m.Moves)
                {
                    changes.Add(EntityAttributeChange.Double(AttributeIds.PositionX, m.Pos.X));
                    changes.Add(EntityAttributeChange.Double(AttributeIds.PositionY, m.Pos.Y));
                }
                if (m.Turns) changes.Add(EntityAttributeChange.Double(AttributeIds.Heading, SimMath.YawRadToCompassDeg(m.Yaw)));
                if (changes.Count == 0) continue;
                if (_writer.Write(m.Entity, changes) == EntityWriteRoute.Refused)
                {
                    var back = m; back.Pos = m.Pos0; back.Yaw = m.Yaw0;
                    Apply(back, restore: true);
                }
            }
        }
        finally { _open = false; EditSteps.End(_repo); }
    }

    /// <summary>Abandons the gesture: every unit goes back where it began, and the step records nothing.</summary>
    public void Cancel()
    {
        if (!_open) return;
        foreach (var m in _members)
        {
            var back = m; back.Pos = m.Pos0; back.Yaw = m.Yaw0;
            Apply(back, restore: true);
        }
        _open = false;
        EditSteps.Cancel(_repo);
    }

    /// <summary>The preview write — local, like the single-unit drag's (a moved unit is stationary: its speed resets).</summary>
    private void Apply(Member m, bool restore = false)
    {
        if (!_repo.IsAlive(m.Entity) || !_repo.HasComponent<SimTransform>(m.Entity)) return;
        ref var tf = ref _repo.GetComponentRW<SimTransform>(m.Entity);
        tf.Position = m.Pos;
        if (restore) tf.Rotation = m.Rot0;
        else if (m.Turns) tf.Rotation = SimMath.FromYaw(m.Yaw);
        if (m.Moves && _repo.HasComponent<VehicleState>(m.Entity))
        {
            ref var vs = ref _repo.GetComponentRW<VehicleState>(m.Entity);
            vs.Speed = 0;
        }
    }
}
