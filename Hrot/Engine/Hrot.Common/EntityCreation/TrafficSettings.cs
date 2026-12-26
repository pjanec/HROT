using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Traffic;
using Hrot.Map.Common;

namespace Hrot.Common.EntityCreation
{
    /// <summary>
    /// ⭐ CE-18040 (docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md §16; found walking tutorial T35) — the scenario's civilian traffic as a person edits it: the ONE
    /// settings entity (R-4021, <see cref="TrafficDemand"/>) added, taken out, and its values written — each an edit command (<see cref="Edits"/>: the owner applies it, one undo step).
    /// Every action answers null when sent, else why not. ⛔ Traffic runs only where the terrain names a traffic net (R-4047), so it is offered only there. Queries: 0 B.
    /// </summary>
    public static class TrafficSettings
    {
        public const string NoNet = "this terrain has no traffic net";

        [ThreadStatic] private static EntityRepository? t_world;
        [ThreadStatic] private static EntityQuery? t_query;

        /// <summary>Does the loaded terrain name a traffic net?</summary>
        public static bool HasNet(EntityRepository world)
            => world.HasSingletonManaged<TerrainDefinition>() && world.GetSingletonManaged<TerrainDefinition>() is { SumoNet: not null };

        /// <summary>The settings entity, or <see cref="Entity.Null"/>.</summary>
        public static Entity Find(EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<TrafficDemand>()) return Entity.Null;
            if (!ReferenceEquals(world, t_world) || t_query == null) { t_query = world.Query().With<TrafficDemand>().Build(); t_world = world; }
            foreach (var e in t_query) return e;
            return Entity.Null;
        }

        /// <summary>Adds the settings (<see cref="TrafficDemand.Default"/>) or takes them out; already so ⇒ nothing is sent.</summary>
        public static string? Set(EntityRepository world, bool on)
        {
            ArgumentNullException.ThrowIfNull(world);
            var now = Find(world);
            if (on == !now.IsNull) return null;
            if (!on) return RefusalOf(world, Edits.Submit(world, EditOp.Delete(now, "Remove civilian traffic")));
            if (!HasNet(world)) return NoNet;
            return RefusalOf(world, Edits.Submit(world, EditOp.Create(id => world.Bus.PublishManaged(new EntityCreationRequest
            {
                RequestId = id,
                TkbType = (TkbTypeId)TkbEntityTypes.TrafficDemand,
                InitialComponents = new List<object> { TrafficDemand.Default },
            }), "Add civilian traffic")));
        }

        /// <summary>Writes one value (an <see cref="AttributeIds"/> <c>Traffic*</c>); clamped where it is applied (<c>FormAttributes.SetTraffic</c>).</summary>
        public static string? Write(EntityRepository world, ushort attribute, double value, string label)
        {
            ArgumentNullException.ThrowIfNull(world);
            var e = Find(world);
            if (e.IsNull) return "there is no civilian traffic";
            return RefusalOf(world, Edits.Submit(world, EditOp.Write(e, new EntityAttributeChange { AttributeId = attribute, Value = AttributeValue.FromDouble(value) }, label)));
        }

        private static string? RefusalOf(EntityRepository world, EditTicket ticket)
        {
            if (ticket.Route != EntityWriteRoute.Refused) return null;
            return EditJournal.Of(world).Find(ticket.RequestId) is { Reason.Length: > 0 } entry ? entry.Reason : "refused";
        }
    }
}
