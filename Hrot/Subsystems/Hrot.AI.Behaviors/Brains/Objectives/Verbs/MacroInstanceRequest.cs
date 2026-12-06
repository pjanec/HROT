using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Scenario;

namespace Hrot.AI.Behaviors.Brains.Objectives.Verbs
{
    /// <summary>
    /// ⭐ CE-4765 (DESIGN_Training_Data_And_Rules §40 EP-13) — the ONE shape of a macro instance's creation request, host-free: a TRANSIENT (SR-171) <c>ScenarioMacro</c> request carrying the
    /// instance's transform, name, GUID, <see cref="MacroInstance"/> and — when given — the EPISODE's tag in its CREATION components (CE-4740: never Added later; the expander then gives it
    /// to every entity the instance expands into). Extracted from <see cref="MacroInsertion.Request"/> (a brain: GUID from <c>self</c>, tag from <c>self</c>) so a COURSE episode's handler
    /// (GUID from the episode id, tag from the episode) builds the very same request. ⛔ Byte-identical to what <c>MacroInsertion</c> built before the extraction.
    /// </summary>
    public static class MacroInstanceRequest
    {
        public static EntityCreationRequest Build(string macro, WorldPoint at, Bearing heading, string argsJson, Guid instanceGuid, EpisodeTag? episode, Guid? drawSalt = null, int? drawVariant = null)
        {
            var rotation = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.WithHeadingDeg(System.Numerics.Quaternion.Identity, heading.Degrees);
            var initial = new List<object>
            {
                new SimTransform { Position = at, Rotation = rotation },
                new EntityInfo { Name = macro.Length > 60 ? macro.Substring(0, 60) : macro },
                new EntityGuid(instanceGuid),
                new MacroInstance { Macro = macro, ArgsJson = string.IsNullOrWhiteSpace(argsJson) ? "{}" : argsJson, DrawSalt = drawSalt, DrawVariant = drawVariant },   // ⭐ CE-2515 B — a repeated (or recorded) random draw, apart from the identity
            };
            if (episode is { } tag) initial.Add(tag);
            return new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(),
                OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
                TkbType = (TkbTypeId)Hrot.Map.Common.TkbEntityTypes.ScenarioMacro,
                InitType = ReliableInitType.None,
                IsTransient = true,   // SR-171
                InitialComponents = initial,
            };
        }
    }
}
