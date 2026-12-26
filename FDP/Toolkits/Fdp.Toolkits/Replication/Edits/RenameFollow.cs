using System;
using System.Collections.Generic;
using System.Text.Json;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Replication.Patching;

namespace Fdp.Toolkit.Replication.Edits
{
    /// <summary>
    /// ⭐ CE-6592 (R-4443 leans) — what follows a RENAME, in the ONE edit route (<see cref="Edits"/>) so the ORBAT tree, the Details form and the debug API all
    /// get it: a member of the renamed unit (at any depth) whose name still starts with the unit's old name keeps its suffix under the new one; an entity's
    /// Playable slot name that still says its old name takes the new one. ⛔ A name or slot a person typed by hand is left alone.
    /// <para>The originator computes it from its own world and writes each follow-up as an ordinary attribute edit, so each is routed to its owner. A user
    /// action: it may allocate.</para>
    /// </summary>
    public static class RenameFollow
    {
        /// <summary>The new name in <paramref name="op"/>, when it is a write that renames its target.</summary>
        public static string? RenameOf(EditOp op)
        {
            if (op.Kind != EditKind.Write || op.IsCommanderWrite) return null;
            if (op.Changes is { } changes)
            {
                for (int i = 0; i < changes.Count; i++)
                    if (changes[i].AttributeId == AttributeIds.Name) return changes[i].Value.StringValue ?? string.Empty;
                return null;
            }
            return NameIn(op.PatchJson);
        }

        /// <summary>The top-level <c>"Name"</c> string of a JSON patch, or null.</summary>
        public static string? NameIn(string? patchJson)
        {
            if (string.IsNullOrEmpty(patchJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(patchJson);
                return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("Name", out var n) && n.ValueKind == JsonValueKind.String
                    ? n.GetString() : null;
            }
            catch (JsonException) { return null; }
        }

        /// <summary>The entity's name now ("" when it has none) — read it BEFORE the rename is written.</summary>
        public static string NameOf(EntityRepository repo, Entity e)
            => repo.IsAlive(e) && repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(e)
                ? repo.GetComponentRO<EntityInfo>(e).Name.ToString() : string.Empty;

        /// <summary>Writes what follows <paramref name="target"/>'s rename from <paramref name="oldName"/> to <paramref name="newName"/>.</summary>
        public static void Apply(EntityRepository repo, Entity target, string oldName, string newName)
        {
            if (oldName.Length == 0 || newName.Length == 0 || oldName == newName || !repo.IsAlive(target)) return;

            SlotFollows(repo, target, oldName, newName);

            var members = new List<Entity>();
            UnitRoster.CollectMembers(repo, target, members, new HashSet<Entity> { target });
            string prefix = oldName + " ";   // the space: renaming "Squad 1" must not touch "Squad 10 Leader"
            foreach (var member in members)
            {
                string was = NameOf(repo, member);
                if (!was.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string now = newName + was.Substring(oldName.Length);
                Write(repo, member, AttributeIds.Name, now);
                SlotFollows(repo, member, was, now);
            }
        }

        // A slot born from the name is the name cut to the slot's 31 bytes (PlayableBirth).
        private static void SlotFollows(EntityRepository repo, Entity e, string oldName, string newName)
        {
            if (!repo.IsComponentTypeRegistered<Hrot.Common.Playable>() || !repo.HasComponent<Hrot.Common.Playable>(e)) return;
            if (!repo.GetComponentRO<Hrot.Common.Playable>(e).SlotName.Equals(new FixedString32(oldName))) return;
            Write(repo, e, AttributeIds.PlayableSlotName, newName);
        }

        private static void Write(EntityRepository repo, Entity e, ushort attributeId, string value)
            => EditRequests.Write(repo, e, new[] { new EntityAttributeChange { AttributeId = attributeId, Value = AttributeValue.FromString(value) } });
    }
}
