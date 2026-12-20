using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication;

namespace Fdp.Toolkit.World
{
    /// <summary>
    /// ⭐⭐ <c>CE-3713</c> (R-3150 — "zero height is a real height") — the point field keeps <see cref="WorldPoint.HeightNotGiven"/> through the parse,
    /// because the ORDER that owns it settles a missing height its own way later (📌 the move: <c>CgfNodes.OrderDestination</c> puts a 2-D destination on
    /// the surface nearest the mover when he gets there). ⛔ Without it the shared default (<see cref="OrderPointHeights"/>) puts the point on the ground
    /// nearest the unit at the parse.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class KeepsHeightNotGivenAttribute : Attribute { }

    /// <summary>
    /// ⭐⭐ <c>CE-3713</c> (R-3150) — the SHARED DEFAULT for an order point given as <c>[x, y]</c>: every <see cref="PointLink"/> of an authored params DTO
    /// whose height is <see cref="WorldPoint.HeightNotGiven"/> becomes the surface at (x, y) nearest the ordered unit's own height
    /// (<see cref="WorldQuery.HeightOr(ISimulationView, System.Numerics.Vector3, Entity)"/> — a floor, a deck or the ground, as a man standing there would be).
    /// ⭐ An order whose meaning differs marks the field <see cref="KeepsHeightNotGivenAttribute"/> and settles it itself. 🔒 User, <c>2026-12-20</c>:
    /// <i>"the order needs to resolve the missing height information on its own, as the interpretation might depend on the type of the order"</i> — and,
    /// asked which shape: <i>"shared default with opt-out"</i>.
    /// <para>⭐ Runs where every typed resolver is supplied (<c>BehaviorParams.FromBlockResolver</c> / <c>…Source</c>) — so a new behaviour cannot forget it.
    /// ⚠ A COLD path (once per behaviour activation): reflection, a cached plan per type; ⛔ never call it per frame.</para>
    /// <para>⛔ No world ⇒ the old meaning, 0 (a test host with no terrain) — the point never keeps the sentinel past the parse unless it opted out.</para>
    /// </summary>
    public static class OrderPointHeights
    {
        private const int MaxDepth = 6;
        private static readonly ConcurrentDictionary<Type, Member[]> Plans = new();

        private readonly struct Member
        {
            public readonly FieldInfo? Field;
            public readonly PropertyInfo? Property;
            public readonly Type Type;
            public Member(FieldInfo f) { Field = f; Property = null; Type = f.FieldType; }
            public Member(PropertyInfo p) { Field = null; Property = p; Type = p.PropertyType; }
            public object? Get(object o) => Field != null ? Field.GetValue(o) : Property!.GetValue(o);
            public void Set(object o, object? v) { if (Field != null) Field.SetValue(o, v); else Property!.SetValue(o, v); }
        }

        /// <summary>Settles every not-given height in <paramref name="authored"/> (see the type's summary).</summary>
        public static void Settle<T>(ref T authored, ISimulationView? view, Entity self)
        {
            if (authored is null || PlanOf(typeof(T)).Length == 0) return;   // cached: a DTO with no point costs one dictionary read
            object boxed = authored;
            Walk(boxed, view, self, 0);
            authored = (T)boxed;
        }

        /// <summary>⭐ The one point rule: given ⇒ as is; not given ⇒ the surface nearest <paramref name="self"/>; no world ⇒ 0 (the old meaning).</summary>
        public static PointLink Settle(PointLink point, ISimulationView? view, Entity self)
        {
            if (point.Local.HasHeight) return point;
            var l = point.Local;
            float z = view == null ? 0f : WorldQuery.HeightOr(view, new System.Numerics.Vector3(l.X, l.Y, l.Z), self).Z;
            return point.WithLocal(new WorldPoint(l.X, l.Y, z));
        }

        private static void Walk(object o, ISimulationView? view, Entity self, int depth)
        {
            foreach (var m in PlanOf(o.GetType()))
            {
                object? v = m.Get(o);
                if (v == null) continue;
                if (v is PointLink p) { m.Set(o, Settle(p, view, self)); continue; }
                if (v is IList list)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        object? e = list[i];
                        if (e is PointLink pe) list[i] = Settle(pe, view, self);
                        else if (e != null && depth < MaxDepth) { Walk(e, view, self, depth + 1); if (e.GetType().IsValueType) list[i] = e; }
                    }
                    continue;
                }
                if (depth < MaxDepth) { Walk(v, view, self, depth + 1); if (m.Type.IsValueType) m.Set(o, v); }
            }
        }

        private static Member[] PlanOf(Type t) => Plans.GetOrAdd(t, static type =>
        {
            var members = new List<Member>();
            foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (!f.IsInitOnly && !f.IsDefined(typeof(KeepsHeightNotGivenAttribute)) && MayHold(f.FieldType, 1)) members.Add(new Member(f));
            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                if (p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0 && !p.IsDefined(typeof(KeepsHeightNotGivenAttribute)) && MayHold(p.PropertyType, 1))
                    members.Add(new Member(p));
            return members.ToArray();
        });

        /// <summary>Whether a value of <paramref name="t"/> can hold a <see cref="PointLink"/> (itself, a list / array of it, or a DTO with one).</summary>
        private static bool MayHold(Type t, int depth)
        {
            if (t == typeof(PointLink)) return true;
            if (depth > MaxDepth || t.IsPrimitive || t.IsEnum || t == typeof(string) || t.IsPointer) return false;
            if (t.IsArray) return MayHold(t.GetElementType()!, depth + 1);
            if (t.IsGenericType && typeof(IList).IsAssignableFrom(t)) return MayHold(t.GetGenericArguments()[0], depth + 1);
            if (t.Namespace is { } ns && (ns.StartsWith("System", StringComparison.Ordinal))) return false;
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (f.FieldType != t && !f.IsDefined(typeof(KeepsHeightNotGivenAttribute)) && MayHold(f.FieldType, depth + 1)) return true;
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                if (p.PropertyType != t && p.CanWrite && p.GetIndexParameters().Length == 0 && MayHold(p.PropertyType, depth + 1)) return true;
            return false;
        }
    }
}
