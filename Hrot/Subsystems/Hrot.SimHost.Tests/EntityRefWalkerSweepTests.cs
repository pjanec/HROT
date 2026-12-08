using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Fdp.Core;
using Fdp.Toolkit.Replication;
using Hrot.Map.Common;
using Hrot.Core.Network;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ CE-4856 — the SWEEP over every registered component type: an INDEPENDENT reflection of each type (every public readable member, through arrays, lists, read-only collection interfaces and nested
    /// classes / structs) finds the fields of the reference types (<see cref="EntityRef"/> / <see cref="EntityLink"/> / <see cref="AreaLink"/>) — and the ONE walker's plan (<see cref="EntityRefRemap.LeafPaths"/>)
    /// must reach every one. 📌 Why: <c>RoutePlan.Waypoints</c> is an <c>IReadOnlyList</c> the plan builder did not enter, so a pasted route's <c>HoldUnit</c> kept the SOURCE scenario's GUID (the paste remaps through this
    /// walker). A new component whose reference sits in a shape the walker skips fails HERE, not in a user's scenario.
    /// ⛔ A member typed as a polymorphic <c>BindableNode</c> is walked by its runtime type's own plan and is not claimed here. A map / dictionary is not a sequence the walker enters (none holds a reference today — the rail
    /// would list it).
    /// </summary>
    [Collection(ComponentTypeRegistryMutatorCollection.Name)]
    public sealed class EntityRefWalkerSweepTests
    {
        private static readonly Type[] IdLeaves = { typeof(EntityRef), typeof(EntityLink), typeof(AreaLink) };

        /// <summary>Every registered component type, from a repository the production registries fill.</summary>
        private static IReadOnlyList<Type> RegisteredComponentTypes()
        {
            using var repo = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(repo);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(repo);
            return ComponentTypeRegistry.GetAllTypes().ToList();
        }

        [Fact]
        public void EveryReferenceFieldOfEveryRegisteredComponent_IsReachedByTheWalkersPlan()
        {
            var types = RegisteredComponentTypes();
            Assert.True(types.Count > 100, $"only {types.Count} component types registered — the sweep would prove nothing");

            var missed = new List<string>();
            int withRefs = 0, leaves = 0;
            foreach (var t in types)
            {
                var expected = new SortedSet<string>(StringComparer.Ordinal);
                Reflect(t, "", expected, new HashSet<Type>());
                if (expected.Count == 0) continue;
                withRefs++; leaves += expected.Count;
                var reached = new HashSet<string>(EntityRefRemap.LeafPaths(t).Select(p => p.Substring(0, p.IndexOf(':'))), StringComparer.OrdinalIgnoreCase);
                foreach (var path in expected)
                    if (!reached.Contains(path)) missed.Add($"{t.FullName}: {path}");
            }
            Assert.True(withRefs > 10, $"only {withRefs} component types hold a reference ({leaves} leaves) — the independent reflection is not finding them");
            Assert.True(missed.Count == 0, "reference fields the ONE walker's plan does not reach (a paste / load would leave them pointing at the source):\n  " + string.Join("\n  ", missed));
        }

        /// <summary>⭐ The shape that was missed: a route's waypoint array is found, with its <c>HoldUnit</c>.</summary>
        [Fact]
        public void TheRoutePlansWaypointHoldUnit_IsAReachedLeaf()
        {
            Assert.Contains("Waypoints[].HoldUnit:EntityLink", EntityRefRemap.LeafPaths(typeof(Hrot.Map.Common.Components.RoutePlan)));
            Assert.True(EntityRefRemap.HoldsRefs(typeof(Hrot.Map.Common.Components.RoutePlan)));
        }

        /// <summary>⭐ CE-4855 — every member marked <c>[HeadingDegrees]</c> / <c>[RelativeOffsets]</c> on a registered component is reached (a mark on a shape the plan skips would turn nothing), and the known ones are marked.</summary>
        [Fact]
        public void EveryMarkedHeadingAndOffsetMember_IsAReachedLeaf_AndTheKnownOnesAreMarked()
        {
            var missed = new List<string>(); int marked = 0;
            foreach (var t in RegisteredComponentTypes())
            {
                var reached = new HashSet<string>(EntityRefRemap.LeafPaths(t).Select(p => p.Substring(0, p.IndexOf(':'))), StringComparer.OrdinalIgnoreCase);
                foreach (var m in t.GetMembers(BindingFlags.Public | BindingFlags.Instance).Where(m => m is FieldInfo or PropertyInfo))
                    if (m.IsDefined(typeof(HeadingDegreesAttribute), true) || m.IsDefined(typeof(RelativeOffsetsAttribute), true))
                    { marked++; if (!reached.Contains(m.Name + (m.IsDefined(typeof(RelativeOffsetsAttribute), true) ? "[]" : ""))) missed.Add($"{t.FullName}.{m.Name}"); }
            }
            Assert.True(missed.Count == 0, "marked members the plan does not reach:\n  " + string.Join("\n  ", missed));
            Assert.True(marked >= 4, $"only {marked} marked members (TerrainFeature.HeadingDeg, TerrainBlock.HeadingDeg, SpawnArea.FacingDeg, EditablePolyline.Points expected)");
        }

        private static void Reflect(Type type, string prefix, SortedSet<string> into, HashSet<Type> open)
        {
            if (!IsUserType(type) || !open.Add(type)) return;
            const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance;
            var members = new List<(string Name, Type Type)>();
            foreach (var p in type.GetProperties(Public)) if (p.CanRead && p.GetIndexParameters().Length == 0) members.Add((p.Name, p.PropertyType));
            foreach (var f in type.GetFields(Public)) members.Add((f.Name, f.FieldType));
            foreach (var (name, mt) in members)
            {
                if (typeof(Fdp.Toolkit.Scenario.BindableNode).IsAssignableFrom(mt)) continue;
                string at = prefix + name;
                if (Array.IndexOf(IdLeaves, mt) >= 0) { into.Add(at); continue; }
                if (SequenceElement(mt) is { } el)
                {
                    if (typeof(Fdp.Toolkit.Scenario.BindableNode).IsAssignableFrom(el)) continue;
                    if (Array.IndexOf(IdLeaves, el) >= 0) into.Add(at + "[]");
                    else Reflect(el, at + "[].", into, open);
                    continue;
                }
                Reflect(mt, at + ".", into, open);
            }
            open.Remove(type);
        }

        /// <summary>The element of an array, a list, or a generic collection INTERFACE (<c>IReadOnlyList&lt;T&gt;</c>, <c>IEnumerable&lt;T&gt;</c> …), else null — written here without the walker's own helper.</summary>
        private static Type? SequenceElement(Type t)
        {
            if (t.IsArray) return t.GetElementType();
            if (t == typeof(string)) return null;
            var enumerable = t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEnumerable<>) ? t
                           : t.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
            var el = enumerable?.GetGenericArguments()[0];
            return el is { IsGenericType: true } && el.GetGenericTypeDefinition() == typeof(KeyValuePair<,>) ? null : el;   // a map is not a sequence
        }

        private static bool IsUserType(Type t)
            => !t.IsPrimitive && !t.IsEnum && !t.IsPointer && t != typeof(string) && t != typeof(decimal) && !t.IsGenericTypeDefinition
               && Array.IndexOf(IdLeaves, t) < 0 && t.Namespace is { } ns && ns != "System" && !ns.StartsWith("System.", StringComparison.Ordinal)
               && t != typeof(RefSpec) && t != typeof(FixedString32)
               && t != typeof(WorldPoint) && t != typeof(PointLink) && t != typeof(WorldRotation) && t != typeof(Bearing);
    }
}
