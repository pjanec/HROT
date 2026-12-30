using System;
using System.Numerics;
using StructEdit.Reflection;

namespace Fdp.Presentation.Editing
{
    /// <summary>
    /// ⭐⭐ <c>CE-1023</c> (📄 <c>docs/DESIGN_Sensors_And_Doctrine.md</c> §7.6b F1) — THE standard leaves every value form draws with:
    /// fixed strings, a quaternion as Euler angles, a <see cref="Guid"/>, and the picked types (<c>EntityRef</c>,
    /// <c>PickableGeoPoint</c>, <c>UtilityDecisionRef</c> — "the type makes a field pickable", DESIGN_Entity_Reference D5).
    /// <para>⛔ The list lived privately in <c>ComponentReflector</c>, so the behaviour params form's service (<c>AiFacetEditService</c>)
    /// had none of it: an <c>EntityRef</c> param was a container — drawn read-only, never picked. Every builder starts here.</para>
    /// </summary>
    public static class ComponentEditServices
    {
        /// <summary>A builder with the standard leaves registered — a host adds its own on top.</summary>
        /// <remarks>⭐ S3 (CE-3378) — the list lives in ONE place now, <see cref="Types.TypeCatalogue.Standard"/> (<c>StandardTypes</c>): the leaves AND their cells.</remarks>
        public static ComponentEditServiceBuilder CreateBuilder() => Types.TypeCatalogue.Standard.CreateBuilder();
    }

    /// <summary>
    /// ⭐ <c>CE-1023</c> (§7.6b F2) — one form's view of a SHARED pick context: the form keys a pick on its own
    /// <c>$.Member</c>, this rewrites it to <c>scope.Member</c>. ⛔ The broker holds ONE pending pick keyed by path, so two forms on
    /// one screen (a task and an SOP; N mission tasks) would otherwise answer each other's picks.
    /// </summary>
    public sealed class ScopedMapPickContext : IMapPickContext
    {
        private readonly IMapPickContext _inner;
        private readonly string _scope;

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IMapPickContext, System.Collections.Concurrent.ConcurrentDictionary<string, ScopedMapPickContext>> Shared = new();

        /// <summary>
        /// ⭐ CE-18097 (tutorial T88) — THE scoped context of <paramref name="inner"/> for <paramref name="scope"/>: the same object on every call. ⛔ A form that asks each frame must use this:
        /// a drawer is kept only while its pick context is the same object, so a new one per call threw the drawer away every frame — in the Rules window <i>By key (@name)</i> never opened its box.
        /// </summary>
        public static ScopedMapPickContext Of(IMapPickContext inner, string scope)
        {
            var byScope = Shared.GetValue(inner, static _ => new(StringComparer.Ordinal));
            return byScope.TryGetValue(scope, out var s) ? s : byScope.GetOrAdd(scope, new ScopedMapPickContext(inner, scope));
        }

        /// <param name="inner">The shared context (the host's broker).</param>
        /// <param name="scope">A path such as <c>$.tasks[2]</c>; a form's <c>$.X</c> becomes <c>$.tasks[2].X</c>.</param>
        public ScopedMapPickContext(IMapPickContext inner, string scope)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _scope = scope ?? throw new ArgumentNullException(nameof(scope));
        }

        /// <summary>The shared path of a form path: <c>$</c> ⇒ the scope, <c>$.X</c> ⇒ <c>scope.X</c>.</summary>
        public string Path(string jsonPath)
            => jsonPath == "$" ? _scope
             : jsonPath.StartsWith("$", StringComparison.Ordinal) ? _scope + jsonPath.Substring(1)
             : _scope + "." + jsonPath;

        public bool IsPickPendingFor(string jsonPath) => _inner.IsPickPendingFor(Path(jsonPath));
        public void RequestEntityPick(string jsonPath, string[]? filterPresets) => _inner.RequestEntityPick(Path(jsonPath), filterPresets);
        public void RequestLocationPick(string jsonPath) => _inner.RequestLocationPick(Path(jsonPath));
        public bool TryConsumeEntityPick(string jsonPath, out Fdp.Toolkit.Replication.EntityRef picked)
            => _inner.TryConsumeEntityPick(Path(jsonPath), out picked);
        public bool TryConsumeLocationPick(string jsonPath, out Fdp.Toolkit.Replication.PointLink location)
            => _inner.TryConsumeLocationPick(Path(jsonPath), out location);
        public bool CanListEntities => _inner.CanListEntities;   // ⭐ CE-1059
        public void RequestEntityListPick(string jsonPath, string[]? filterPresets) => _inner.RequestEntityListPick(Path(jsonPath), filterPresets);
        public bool TryConsumeEntityGroupPick(string jsonPath, out System.Collections.Generic.IReadOnlyList<int> networkIds) => _inner.TryConsumeEntityGroupPick(Path(jsonPath), out networkIds);   // ⭐ CE-18047
        public bool CanPickTypes => _inner.CanPickTypes;   // ⭐ SD-S5e — the type chooser (a form list's Equip…)
        public void RequestTypePick(string jsonPath, string? group, string title, string actionLabel) => _inner.RequestTypePick(Path(jsonPath), group, title, actionLabel);
        public bool TryConsumeTypePick(string jsonPath, out long tkbType) => _inner.TryConsumeTypePick(Path(jsonPath), out tkbType);
        public Fdp.Toolkit.Scenario.LiveRefScope? References => _inner.References;
        public bool CanShowOnMap => _inner.CanShowOnMap;   // ⭐ CE-4206 R3
        public MapPreview? Preview => _inner.Preview;   // ⭐ U-10 — a form's view shares the host's preview
        public void ShowOnMap(Fdp.Toolkit.Replication.EntityRef entity) => _inner.ShowOnMap(entity);
        public void ShowOnMap(Fdp.Core.WorldPoint point) => _inner.ShowOnMap(point);
        public void RequestAreaEdit(string jsonPath, Fdp.Toolkit.Replication.AreaLink start) => _inner.RequestAreaEdit(Path(jsonPath), start);   // ⭐ CE-4206 R2
        public bool TryConsumeAreaEdit(string jsonPath, out Fdp.Toolkit.Replication.AreaLink area) => _inner.TryConsumeAreaEdit(Path(jsonPath), out area);   // ⭐ CE-4206 — a form's view shares the host's scope
        public void RequestSectorPick(string jsonPath, Fdp.Core.WorldPoint apex, bool withRange) => _inner.RequestSectorPick(Path(jsonPath), apex, withRange);   // ⭐ CE-4979
        public bool TryConsumeSectorPick(string jsonPath, out Fdp.Toolkit.Vis2D.Gizmos.PickedSector sector) => _inner.TryConsumeSectorPick(Path(jsonPath), out sector);   // ⭐ CE-4979
        public bool TryGetSelectionPosition(out Fdp.Core.WorldPoint position) => _inner.TryGetSelectionPosition(out position);   // ⭐ N-5 — the picker's distance column
        public bool TryGetSelectionId(out int networkId) => _inner.TryGetSelectionId(out networkId);   // ⭐ CE-4973 — the picker leaves the selection out
    }
}
