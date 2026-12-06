using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ Weapon systems WS-1 (R-2016, docs/designs/weapons/DESIGN_Weapon_Systems.md §3, §5) — how a weapon-system entity is handled,
    /// projected from its TKB <see cref="WeaponSystemDto"/> (<c>Gen.WeaponSystem</c>) on every node. Its presence MAKES the entity a weapon
    /// system (<c>WeaponSystems.IsWeaponSystem</c>). A type fact: never saved, never replicated.
    /// ⭐ C1 (docs/DESIGN_Capability_Components.md CC-1): the ITEM facts (<c>MountKinds</c>, <c>Portable</c>, <c>CarrySpeedFactor</c>) moved to <see cref="Mountable"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.WeaponSystemParams)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct WeaponSystemParams
    {
        /// <summary>1 when it fires only while someone operates it; 0 = AUTOMATIC (W-E).</summary>
        public byte NeedsOperator;
        /// <summary>1 when it fires while carried (stowed).</summary>
        public byte FireWhileCarried;
        public SimDuration DeploySeconds;
        public SimDuration PackSeconds;
        /// <summary>⭐ <c>CE-3233</c> (B-11b) — 1 for an explosive charge: detonated, never fired.</summary>
        public byte Charge;

        public static WeaponSystemParams From(WeaponSystemDto d) => new()
        {
            NeedsOperator = (byte)(d.NeedsOperator ? 1 : 0),
            FireWhileCarried = (byte)(d.FireWhileCarried ? 1 : 0), DeploySeconds = d.DeploySeconds, PackSeconds = d.PackSeconds,
            Charge = (byte)(d.Charge ? 1 : 0),
        };
    }

    /// <summary>⭐ WS-1 (W-C) — a weapon system's deploy state.</summary>
    public enum WeaponDeploy : byte
    {
        /// <summary>Transport position: it can be carried; it does not fire unless <c>FireWhileCarried</c>.</summary>
        Stowed = 0,
        /// <summary>Being set up, until <see cref="WeaponSystemState.Until"/>.</summary>
        Deploying = 1,
        /// <summary>Ready to fire.</summary>
        Deployed = 2,
        /// <summary>Being packed up, until <see cref="WeaponSystemState.Until"/>.</summary>
        Packing = 3,
    }

    /// <summary>
    /// ⭐⭐ WS-1 (W-C, R-136) — a weapon system's deploy state: written by the node owning <c>dtWeaponSystemState</c> (the weapon's brain
    /// group, <see cref="WeaponDeploySystem"/>), replicated to every node, saved with the scenario. The drawing and the fire gate both read it.
    /// At ease / Ready / Aimed stays the GUNNER's weapon posture (R-272).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.WeaponSystemState)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct WeaponSystemState
    {
        public WeaponDeploy Deploy;
        /// <summary>Sim time (<c>GlobalTime.TotalTime</c>, s) a <see cref="WeaponDeploy.Deploying"/> or <see cref="WeaponDeploy.Packing"/> ends.</summary>
        public SimInstant Until;
    }

    /// <summary>
    /// ⭐ WS-1 — projects a weapon-system type's <see cref="WeaponSystemDto"/>: <see cref="WeaponSystemParams"/> and <see cref="Mountable"/> (type facts, always rewritten)
    /// and, the first time only, <see cref="WeaponSystemState"/> <see cref="WeaponDeploy.Deployed"/> — a placed weapon stands ready (a loaded
    /// scenario keeps the state it saved; a carried one is stowed by whoever picks it up).
    /// </summary>
    public sealed class WeaponSystemTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(WeaponSystemDto); }

        public IEnumerable<Type> GetProducedComponents()
        {
            yield return typeof(WeaponSystemParams);
            yield return typeof(Mountable);   // ⭐ C1 CC-1 — the item facts, written beside the fire facts for every weapon type
            yield return typeof(WeaponSystemState);
            yield return typeof(ChargeTimer);   // ⭐ CE-4621 M-5 — registered with the weapon system (a charge is one); added only when armed
            yield return typeof(Fdp.Toolkit.Behavior.Devices.GuidedFlight);   // SD-S4b — the flight of a device's round, written by the muscle ON THE WEAPON (a Muscle-group entity)
        }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            var dto = template.GetDescriptor<WeaponSystemDto>();
            if (dto == null) return;
            if (repo.IsComponentTypeRegistered<WeaponSystemParams>())
            {
                var p = WeaponSystemParams.From(dto);
                if (repo.HasComponent<WeaponSystemParams>(entity)) repo.SetComponent(entity, p);
                else repo.AddComponent(entity, p);
            }
            if (repo.IsComponentTypeRegistered<Mountable>())
            {
                var m = Mountable.From(dto);
                if (repo.HasComponent<Mountable>(entity)) repo.SetComponent(entity, m);
                else repo.AddComponent(entity, m);
            }
            if (repo.IsComponentTypeRegistered<WeaponSystemState>() && !repo.HasComponent<WeaponSystemState>(entity))
                repo.AddComponent(entity, new WeaponSystemState { Deploy = WeaponDeploy.Deployed });
            // SD-S4b — exists from creation (a cross-entity read cannot see a component another phase added this frame): the device reads it across entities, the muscle writes it
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.GuidedFlight>() && !repo.HasComponent<Fdp.Toolkit.Behavior.Devices.GuidedFlight>(entity))
                repo.AddComponent(entity, new Fdp.Toolkit.Behavior.Devices.GuidedFlight());
        }
    }

    /// <summary>
    /// ⭐⭐ WS-1 (W-C) — advances a weapon system's deploy state on the node that OWNS it (<c>dtWeaponSystemState</c>; one node, the editor,
    /// owns all): <see cref="WeaponDeploy.Deploying"/> ⇒ <see cref="WeaponDeploy.Deployed"/> and <see cref="WeaponDeploy.Packing"/> ⇒
    /// <see cref="WeaponDeploy.Stowed"/> once their time is up. The behaviours start them (<see cref="WeaponDeployment.Deploy"/>,
    /// <see cref="WeaponDeployment.Pack"/>). Composed on every node by <c>CoreInfrastructureCapabilities.Interactions</c>.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class WeaponDeploySystem : IEcsModuleSystem
    {
        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<WeaponSystemState>()) return;
            double now = WeaponDeployment.Now(repo);
            foreach (var e in repo.Query().With<WeaponSystemState>().Build())
            {
                var s = repo.GetComponentRO<WeaponSystemState>(e);
                if (s.Deploy is not (WeaponDeploy.Deploying or WeaponDeploy.Packing) || now < s.Until) continue;
                if (!WeaponDeployment.Owns(repo, e)) continue;
                repo.GetComponentRW<WeaponSystemState>(e) = new WeaponSystemState
                {
                    Deploy = s.Deploy == WeaponDeploy.Deploying ? WeaponDeploy.Deployed : WeaponDeploy.Stowed,
                };
            }
        }
    }

    /// <summary>⭐ WS-1 (W-C) — starting a deploy or a pack-up, on the weapon's owner (the behaviours' <c>SetUpWeapon</c> /
    /// <c>PackUpWeapon</c>, WS-6).</summary>
    public static class WeaponDeployment
    {
        /// <summary>⭐ NED's <c>dtWeaponSystemState</c>: the deploy state is published under this key and only its owner writes it. A rail pins
        /// it to <c>EDescriptorType</c>.</summary>
        public const long WeaponSystemStateDescriptorOrdinal = 132;

        public static readonly long StateKey = Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey(WeaponSystemStateDescriptorOrdinal, 0);

        /// <summary>Does this node write <paramref name="weapon"/>'s deploy state? (No <c>NetworkAuthority</c> — one node — always.)</summary>
        public static bool Owns(EntityRepository repo, Entity weapon)
            => Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, weapon, StateKey);

        /// <summary>Starts setting <paramref name="weapon"/> up (Stowed or Packing ⇒ Deploying for its <c>DeploySeconds</c>). False when this
        /// node does not own it, it is no weapon system, or it is already deploying / deployed.</summary>
        public static bool Deploy(EntityRepository repo, Entity weapon) => Begin(repo, weapon, deploy: true);

        /// <summary>Starts packing <paramref name="weapon"/> up (Deployed or Deploying ⇒ Packing for its <c>PackSeconds</c>).</summary>
        public static bool Pack(EntityRepository repo, Entity weapon) => Begin(repo, weapon, deploy: false);

        /// <summary>The sim clock the deploy times run on.</summary>
        public static double Now(EntityRepository repo) => repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;

        /// <summary>
        /// ⭐ <c>CE-3214</c> (hit location §11 S2b-7) — how far a weapon is deployed (0 stowed … 1 deployed) at <paramref name="now"/>: a deploy
        /// rises over its last <paramref name="seconds"/> before <paramref name="until"/>, a pack-up falls. The ONE formula: the drawing
        /// (ui's <c>WeaponKits.Deployment</c>) and the hit test both read it.
        /// </summary>
        public static float Fraction(WeaponDeploy deploy, double until, double now, float seconds)
        {
            float left = seconds > 0f ? Math.Clamp((float)((until - now) / seconds), 0f, 1f) : 0f;
            return deploy switch
            {
                WeaponDeploy.Deployed => 1f,
                WeaponDeploy.Deploying => 1f - left,
                WeaponDeploy.Packing => left,
                _ => 0f,
            };
        }

        /// <summary>⭐ <c>CE-3214</c> — how far <paramref name="weapon"/> is deployed now, from its replicated state; 1 without one.</summary>
        public static float FractionOf(EntityRepository repo, Entity weapon) => FractionOf(repo, weapon, Now(repo));

        /// <summary>⭐ C1 CC-4 — the same at a caller-supplied <paramref name="now"/> (the drawing's own sim time).</summary>
        public static float FractionOf(EntityRepository repo, Entity weapon, double now)
        {
            if (!repo.IsComponentTypeRegistered<WeaponSystemState>() || !repo.HasComponent<WeaponSystemState>(weapon)) return 1f;
            var state = repo.GetComponentRO<WeaponSystemState>(weapon);
            float seconds = 0f;
            if (repo.IsComponentTypeRegistered<WeaponSystemParams>() && repo.HasComponent<WeaponSystemParams>(weapon))
            {
                var p = repo.GetComponentRO<WeaponSystemParams>(weapon);
                seconds = state.Deploy == WeaponDeploy.Packing ? p.PackSeconds : p.DeploySeconds;
            }
            return Fraction(state.Deploy, state.Until, now, seconds);
        }

        /// <summary>⭐ <c>CE-3470</c> — would <see cref="Deploy"/> (<paramref name="deploy"/>) or <see cref="Pack"/> start now? READS only, so a brain in
        /// the parallel phase can decide here and leave the write to a follow-up after the phase (the weapon is another entity).</summary>
        public static bool CanBegin(EntityRepository repo, Entity weapon, bool deploy)
        {
            if (!repo.IsAlive(weapon) || !repo.IsComponentTypeRegistered<WeaponSystemState>() || !repo.HasComponent<WeaponSystemState>(weapon)
                || !repo.HasComponent<WeaponSystemParams>(weapon) || !Owns(repo, weapon)) return false;
            var now = repo.GetComponentRO<WeaponSystemState>(weapon).Deploy;
            return !(deploy ? now is WeaponDeploy.Deploying or WeaponDeploy.Deployed : now is WeaponDeploy.Packing or WeaponDeploy.Stowed);
        }

        private static bool Begin(EntityRepository repo, Entity weapon, bool deploy)
        {
            if (!CanBegin(repo, weapon, deploy)) return false;
            var p = repo.GetComponentRO<WeaponSystemParams>(weapon);
            repo.GetComponentRW<WeaponSystemState>(weapon) = new WeaponSystemState
            {
                Deploy = deploy ? WeaponDeploy.Deploying : WeaponDeploy.Packing,
                Until = (SimInstant)(Now(repo) + Math.Max(0f, deploy ? p.DeploySeconds : p.PackSeconds)),
            };
            return true;
        }
    }
}
