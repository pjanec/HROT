using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Navigation;

namespace Fdp.Toolkit.Behavior.Possession
{
    /// <summary>How a station holds a unit (C-3: one station per unit, FPS only for now; ⭐ R-4096 C-3′: and no other station takes it from it).</summary>
    public enum PossessionMode : byte
    {
        None = 0,
        /// <summary>First person: the station drives the body and fires its weapon.</summary>
        Fps = 1,
        /// <summary>⭐ CE-1156 (DESIGN_Entity_Control §8h U-4, O-2) — held while its human drives a vehicle: the station keeps the unit, so its
        /// task stays paused under origin Possession, but no control frame reaches it (the vehicle is the one being driven). A change
        /// between Fps and Riding on the same station is a take-over: the operator behaviour keeps running.</summary>
        Riding = 2,
        /// <summary>⭐ Simulated devices S1b-1 (DESIGN_Simulated_Devices §3.3, D-73) — a DEVICE the station operates through one of its operator's bodies:
        /// CONTROL without a body (<c>StationBody.IsBodyMode</c> is false). ⭐ Written ONLY by the device tick (<c>DeviceOperators.Sync</c>); the possession
        /// core never releases it (no behaviour swap, no clear) and never applies its frames (the device tick ingests them every frame).</summary>
        Operated = 3,
    }

    /// <summary>Event ids of possession (range 5200–5299; free by a census of every event id on all lanes, <c>2026-10-11</c>).</summary>
    public static class PossessionEventIds
    {
        public const int PossessRequest = 5200;
        public const int ReleasePossession = 5201;
        public const int ControlFrame = 5202;
        /// <summary>⭐ CE-11027 S12-3 — 5203 (free by a census of every <c>[EventId]</c> in the tree, <c>2026-11-21</c>).</summary>
        public const int ReleaseStation = 5203;
        /// <summary>⭐ Simulated devices SD-S5v — one source's SPARSE input for ONE device (<c>DeviceInputEvent</c>; ⛔ reuses S1b-2's <c>DeviceFrameEvent</c>
        /// id — R-4301, no recording compatibility).</summary>
        public const int DeviceInput = 5204;
        /// <summary>⭐ Simulated devices SD-S5b (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13d D-119) — a MESSAGE from one device to another
        /// (<c>DeviceMessageEvent</c>, the binary form of D-58); 5205 free by a census of the tree (2026-11-28).</summary>
        public const int DeviceMessage = 5205;
    }

    /// <summary>
    /// ⭐ <c>CE-3172</c> (<c>docs/DESIGN_Entity_Control.md</c> §2.3, §8b) — a station asks to possess <see cref="Unit"/>. Published on the
    /// station's own bus; the unit's BRAIN OWNER applies it (<see cref="PossessionSystem"/>), and on any other node the interaction
    /// translators carry it there (S4e), republished with <see cref="IsRemote"/> set.
    /// </summary>
    [EventId(PossessionEventIds.PossessRequest)]
    [StructLayout(LayoutKind.Sequential)]
    public struct PossessRequestEvent
    {
        public Entity Unit;
        public PossessionMode Mode;
        /// <summary>The station — ⭐ CE-11027 (Q114 A): a <see cref="StationId"/>, the node plus the seat on it (a node that hosts one station is its own id, so old recordings read unchanged).</summary>
        public StationId StationNodeId;
        public bool IsRemote;
        /// <summary>⭐ Edit framework F4 (📄 docs/UX/DESIGN_Edit_Framework.md §3, Q2) — the user's request id (<c>Edits.Submit</c>); the applying node answers with
        /// <c>EntityEditOutcome</c> under it (accepted or refused + why). <see cref="System.Guid.Empty"/> = nobody asked. APPENDED.</summary>
        public System.Guid RequestId;
    }

    /// <summary>⭐ <c>CE-3172</c> — the station lets the unit go; its earlier task resumes (C-4).</summary>
    [EventId(PossessionEventIds.ReleasePossession)]
    [StructLayout(LayoutKind.Sequential)]
    public struct ReleasePossessionEvent
    {
        public Entity Unit;
        public StationId StationNodeId;
        public bool IsRemote;
        /// <summary>⭐ Edit framework F4 (📄 docs/UX/DESIGN_Edit_Framework.md §3, Q2) — the user's request id (<c>Edits.Submit</c>); the applying node answers with
        /// <c>EntityEditOutcome</c> under it (accepted or refused + why). <see cref="System.Guid.Empty"/> = nobody asked. APPENDED.</summary>
        public System.Guid RequestId;
    }

    /// <summary>
    /// ⭐ <c>CE-11027</c> S12-3 (<c>docs/DESIGN_Player_Join.md</c> §12.2, Q114 E) — a STATION LEFT (its deploy server freed its slot): <see cref="PossessionSystem"/> releases EVERY unit it holds — the man it rides AND the vehicle
    /// it drives — by the path of Esc, so each paused task resumes. A station that holds nothing: a no-op.
    /// </summary>
    [EventId(PossessionEventIds.ReleaseStation)]
    [StructLayout(LayoutKind.Sequential)]
    public struct ReleaseStationEvent
    {
        public StationId StationNodeId;
    }

    /// <summary>
    /// ⭐ <c>CE-3172</c> / <c>CE-3173</c> — one frame of the station's controls: the motion axes (<see cref="ManualDrive"/>'s fields),
    /// where it aims and whether it fires. The brain keeps the newest by <see cref="Seq"/> (M-6).
    /// </summary>
    [EventId(PossessionEventIds.ControlFrame)]
    [StructLayout(LayoutKind.Sequential)]
    public struct OperatorControlFrameEvent
    {
        public Entity Unit;
        public StationId StationNodeId;
        public uint Seq;
        public float Forward, Lateral, Steer, Yaw;
        /// <summary>⭐ CE-2168 (MD-D) — a flyer's climb axis ∈ [−1, 1].</summary>
        public float Vertical;
        public byte Gait;
        /// <summary>1 = the trigger is held.</summary>
        public byte Trigger;
        /// <summary>The weapon mount fired (its index; 0 = the main one).</summary>
        public byte Mount;
        /// <summary>Where the station aims (world metres).</summary>
        public Vector3 AimPoint;
        /// <summary>⭐ CE-1074 — the stance the operator wants, as <c>StanceId + 1</c> (1 standing, 2 crouched, 3 prone); 0 = no request
        /// (a frame that does not care keeps whatever stance the unit has).</summary>
        public byte Stance;
        /// <summary>⭐ CE-1078 (DESIGN_Entity_Control §8e D-1) — the operator's trigger PRESSES, counted (wraps): a new value locks one
        /// shot on <see cref="ShotTarget"/> (or the aim point). A counter, not a level, so a click inside one brain tick — or two frames
        /// coalesced on the wire — is never lost (the brain keeps only the newest frame).</summary>
        public byte ShotSeq;
        /// <summary>⭐ CE-1078 — RMB presses, counted: a new value cancels the locked shot.</summary>
        public byte CancelSeq;
        /// <summary>⭐ CE-1079 (D-2) — <c>F</c> presses, counted: each one moves the selected weapon to its next round.</summary>
        public byte AmmoSeq;
        /// <summary>⭐ CE-1078 / CE-1080 — the network id of the unit under the crosshair at the last press (0 = the ground point).</summary>
        public int ShotTarget;
        public bool IsRemote;
        /// <summary>⭐ CE-1151 (§8h U-2, appended) — the operator's USE presses, counted (wraps): a new value asks the brain to act on
        /// <see cref="UseTarget"/> (a door, a man who is down, a vehicle, a standalone weapon).</summary>
        public byte UseSeq;
        /// <summary>⭐ CE-1151 — which verb of the target's list (0 = the primary).</summary>
        public byte UseVerb;
        /// <summary>⭐ CE-1151 — the network id of what the crosshair rested on at the last use press (0 = nothing).</summary>
        public int UseTarget;
        /// <summary>⭐ CE-1212 (DESIGN_Entity_Control §8j L-1, appended) — the lean the operator holds (<c>LeanSide</c>: 0 none, 1 left, 2
        /// right) — a LEVEL, every frame: it lasts while Q / E is held.</summary>
        public byte Lean;
        /// <summary>⭐ <c>CE-4143</c> (DESIGN_Entity_Control §8r, appended) — the look ray's origin (the camera eye, world metres).</summary>
        public Vector3 LookFrom;
        /// <summary>⭐ CE-4143 — the look ray's direction (unit): the crosshair ray, which a SIGHT shot on a turret follows at the zero range.</summary>
        public Vector3 LookDir;
        /// <summary>⭐ CE-4143 (R-2) — the operator's fire-mode preference for the selected weapon: 0 = the default, 1 = SIGHT, 2 = LOCK
        /// (<c>OperatorFireModes.Of</c> applies it only where <c>CanChoose</c>).</summary>
        public byte FirePref;
        /// <summary>⭐ <c>CE-11100</c> (DD-040 D-4; appended) — a round PICK by index: the press counter (wraps; a new value asks the weapon in <see cref="RoundPickSlot"/> to load loadout entry <see cref="RoundPickIndex"/> — one
        /// reload, as a switch; an empty, unknown or already-loaded round is ignored). A counter, so a pick inside one brain tick, or coalesced on the wire, is never lost. 0 from an older station changes nothing.</summary>
        public byte RoundPickSeq;
        /// <summary>⭐ CE-11100 — the weapon the pick is for (the frame's <c>Mount</c> numbering: 0 = the main one).</summary>
        public byte RoundPickSlot;
        /// <summary>⭐ CE-11100 — the loadout entry to load (the weapon's <c>AmmoLoadout</c> order).</summary>
        public byte RoundPickIndex;
    }

    /// <summary>
    /// ⭐ <c>CE-3172</c> — WHO HOLDS this unit: written by <see cref="PossessionSystem"/> only (the one writer), Brain group, read by every
    /// station (S4e replicates it). A station that sees another station's id here has lost the unit — no revoke message exists to get
    /// lost.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.PossessedBy)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct PossessedBy
    {
        public StationId StationNodeId;
        public PossessionMode Mode;
        /// <summary>Bumped on every take-over.</summary>
        public uint Epoch;
    }

    /// <summary>⭐ <c>CE-3172</c> — the newest control frame of the possessing station, on the brain only (the <c>OperatorControl</c>
    /// behaviour reads it).</summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.OperatorInput)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct OperatorInput
    {
        public uint Seq;
        public float Forward, Lateral, Steer, Yaw;
        public float Vertical;   // ⭐ CE-2168
        public byte Gait;
        public byte Trigger;
        public byte Mount;
        public Vector3 AimPoint;
        /// <summary>⭐ CE-1074 — the operator's stance request (<see cref="OperatorControlFrameEvent.Stance"/>; 0 = none).</summary>
        public byte Stance;
        /// <summary>⭐ CE-1078 / CE-1079 — the frame's press counters and the shot's target (<see cref="OperatorControlFrameEvent"/>).</summary>
        public byte ShotSeq, CancelSeq, AmmoSeq;
        public int ShotTarget;
        /// <summary>⭐ CE-1151 (§8h U-2, appended) — the use press counter, its verb (0 = primary) and its target network id
        /// (<see cref="OperatorControlFrameEvent.UseSeq"/>).</summary>
        public byte UseSeq, UseVerb;
        public int UseTarget;
        /// <summary>⭐ CE-1212 (§8j L-1, appended) — the lean the operator holds (<see cref="OperatorControlFrameEvent.Lean"/>).</summary>
        public byte Lean;
        /// <summary>⭐ <c>CE-4143</c> (§8r) — the frame's look ray and fire-mode preference (<see cref="OperatorControlFrameEvent"/>).</summary>
        public Vector3 LookFrom;
        /// <summary>⭐ CE-4143 — the look ray's direction (unit): the crosshair ray, which a SIGHT shot on a turret follows at the zero range.</summary>
        public Vector3 LookDir;
        /// <summary>⭐ CE-4143 (R-2) — the operator's fire-mode preference for the selected weapon: 0 = the default, 1 = SIGHT, 2 = LOCK
        /// (<c>OperatorFireModes.Of</c> applies it only where <c>CanChoose</c>).</summary>
        public byte FirePref;
        /// <summary>⭐ <c>CE-11100</c> (DD-040 D-4; appended) — a round PICK by index: the press counter (wraps; a new value asks the weapon in <see cref="RoundPickSlot"/> to load loadout entry <see cref="RoundPickIndex"/> — one
        /// reload, as a switch; an empty, unknown or already-loaded round is ignored). A counter, so a pick inside one brain tick, or coalesced on the wire, is never lost. 0 from an older station changes nothing.</summary>
        public byte RoundPickSeq;
        /// <summary>⭐ CE-11100 — the weapon the pick is for (the frame's <c>Mount</c> numbering: 0 = the main one).</summary>
        public byte RoundPickSlot;
        /// <summary>⭐ CE-11100 — the loadout entry to load (the weapon's <c>AmmoLoadout</c> order).</summary>
        public byte RoundPickIndex;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3172</c> (M-6, M-7; <c>docs/DESIGN_Entity_Control.md</c> §8b) — the BRAIN OWNER's side of possession, the one writer of
    /// <see cref="PossessedBy"/>: a request starts the operator behaviour at origin <see cref="BehaviorOrigin.Possession"/> (which pauses
    /// the unit's task); ⭐ R-4096 (C-3′) no later station takes it over — a request for a unit another live station holds is refused; frames from the holding station become <see cref="OperatorInput"/>
    /// (newest seq wins); a release — or the unit's death — clears the behaviour at origin Possession, which RESUMES the paused task
    /// (C-4), and a body left in Manual with no possession running is let go (<see cref="LetGoOfManual"/>). ⭐ Q91 §4-F: the holding
    /// station's node leaving (<c>NodeDeparted</c>) releases its units the same way. Events about units this
    /// node does not own are left to the translators.
    /// </summary>
    [UpdateInPhase(SystemPhase.Input)]
    [UpdateBefore(typeof(Fdp.Toolkit.Behavior.Systems.BehaviorIngressSystem))]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class PossessionSystem : IEcsModuleSystem
    {
        private readonly string _operatorBehavior;

        /// <param name="operatorBehavior">The behaviour a possessed unit runs (the host's <c>OperatorControl</c>).</param>
        public PossessionSystem(string operatorBehavior)
        {
            _operatorBehavior = string.IsNullOrWhiteSpace(operatorBehavior)
                ? throw new System.ArgumentException("an operator behaviour name is required", nameof(operatorBehavior))
                : operatorBehavior;
        }

        /// <summary>Possessions started (a rail and diagnostics read it).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Possessed { get; private set; }

        /// <summary>⭐ R-4096 — requests refused because another live station holds the unit, or it carries a player of another side.</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Refused { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<BehaviorState>()) return;
            Ensure(repo);

            // ⭐ R-4096 (C-3′) — the holders that are GONE are let go BEFORE the requests are read: a holder killed or departed this tick must
            //   not make the next player's request for its unit look like a take-over (the sweeps key on facts, not on event order)
            ReleaseKilled(repo);
            ReleaseDeparted(repo);
            ReleaseLeft(repo);

            if (repo.Bus.IsRegistered<PossessRequestEvent>())
                foreach (ref readonly var req in repo.ReadEvents<PossessRequestEvent>())
                    if (OwnsBrain(repo, req.Unit) && Alive(repo, req.Unit))
                    {
                        // ⭐ R-4096 (C-3′) — NEVER a take-over: a unit another live station holds stays with it, and a vehicle carrying a player
                        //   of another side is not for this station. The station answers 409 first; this is the arbiter for the race of two.
                        var claim = StationClaims.ForPossess(repo, req.Unit, req.StationNodeId, out _);
                        if (claim != ClaimRefusal.None)
                        {
                            Refused++;
                            Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Refused(repo, req.RequestId, req.Unit, claim switch
                            {
                                ClaimRefusal.HeldByAnotherStation => "another station holds this unit",
                                ClaimRefusal.OtherSide => "the unit carries a player of another side",
                                ClaimRefusal.ReservedForAnother => "the unit is reserved for another player",
                                _ => claim.ToString(),
                            });
                            continue;
                        }
                        Possess(repo, req.Unit, req.StationNodeId, req.Mode);
                        Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Applied(repo, req.RequestId, req.Unit);   // ⭐ edit framework F4
                    }
                    else if (OwnsBrain(repo, req.Unit))
                        Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Refused(repo, req.RequestId, req.Unit, "the unit is out of the fight");

            if (repo.Bus.IsRegistered<OperatorControlFrameEvent>())
                foreach (ref readonly var f in repo.ReadEvents<OperatorControlFrameEvent>())
                {
                    if (!OwnsBrain(repo, f.Unit) || !HeldBy(repo, f.Unit, f.StationNodeId)) continue;
                    var frameMode = repo.GetComponentRO<PossessedBy>(f.Unit).Mode;
                    if (frameMode == PossessionMode.Riding) continue;   // ⭐ CE-1156 — a rider takes no frames
                    if (frameMode == PossessionMode.Operated) continue; // ⭐ devices S1b-1 — a device's frame is the device tick's (every frame, D-72)
                    ApplyFrame(repo, in f);   // ⭐ devices S1b-2 — the ONE frame-apply routine (the device tick calls it too)
                }

            if (repo.Bus.IsRegistered<ReleasePossessionEvent>())
                foreach (ref readonly var rel in repo.ReadEvents<ReleasePossessionEvent>())
                    if (OwnsBrain(repo, rel.Unit) && HeldBy(repo, rel.Unit, rel.StationNodeId) && !IsOperatedRow(repo, rel.Unit))
                    {
                        Release(repo, rel.Unit);
                        Fdp.Toolkit.Replication.Edits.InteractionOutcomes.Applied(repo, rel.RequestId, rel.Unit);   // ⭐ edit framework F4
                    }

            LetGoOfManual(repo);
        }

        /// <summary>C-3 / §4.3 — a killed unit is released on its own. ⭐ R-4096 — and a killed PLAYER who was aboard a vehicle leaves his seat
        /// (his body steps out beside the hull, as <see cref="Embarkation.Disembark"/> places any man), so the seat is FREE for the next player.
        /// ⚠ Only a killed unit THIS release lets go: a dead AI man keeps his seat as ever (the body stays aboard).</summary>
        private static void ReleaseKilled(EntityRepository repo)
        {
            foreach (var unit in repo.Query().With<PossessedBy>().Build())
                if (repo.HasComponent<PossessedBy>(unit) && OwnsBrain(repo, unit) && !Alive(repo, unit) && !IsOperatedRow(repo, unit))   // (an earlier release of this sweep may have taken it)
                {
                    var held = repo.GetComponentRO<PossessedBy>(unit);
                    if (StationBody.IsBodyMode(held.Mode)) FreeSeatOf(repo, unit);   // ⭐ C3 CC-11 — a killed BODY steps out of its seat
                    Release(repo, unit);
                    // ⭐ CE-11027 S12-3 (Q114 G) — a RIDER killed: his station let go of the man only; the vehicle he drove is still held by it
                    if (held.Mode == PossessionMode.Riding) ReleaseStation(repo, held.StationNodeId);
                }
        }

        /// <summary>⭐ CE-11027 S12-3 — a station LEFT (<see cref="ReleaseStationEvent"/>): every unit it holds is released, as for a departed node.</summary>
        private static void ReleaseLeft(EntityRepository repo)
        {
            if (!repo.Bus.IsRegistered<ReleaseStationEvent>()) return;
            foreach (ref readonly var left in repo.ReadEvents<ReleaseStationEvent>())
                ReleaseStation(repo, left.StationNodeId);
        }

        /// <summary>
        /// ⭐ CE-11027 S12-3 (Q114 E) — releases EVERY unit this node runs the brain of whose <see cref="PossessedBy"/> names <paramref name="station"/> (the man it rides and the vehicle it drives), by <see cref="Release"/>: the paused task
        /// resumes. A station that holds nothing is a no-op.
        /// </summary>
        public static void ReleaseStation(EntityRepository repo, StationId station)
        {
            if (!repo.IsComponentTypeRegistered<PossessedBy>()) return;
            foreach (var unit in repo.Query().With<PossessedBy>().Build())
                if (repo.HasComponent<PossessedBy>(unit) && OwnsBrain(repo, unit) && repo.GetComponentRO<PossessedBy>(unit).StationNodeId == station && !IsOperatedRow(repo, unit)) Release(repo, unit);
        }

        /// <summary>
        /// ⭐ Q91 §4-F (F1) — the station's NODE left (a Player node is disposable: it may crash or disconnect at any time): every
        /// unit it holds is released by the SAME path as Esc, so its paused task resumes. ⛔ No timer (R-4001) — the release keys on
        /// the departure itself (NodeDeparted, raised on every node when a node's capability descriptor goes not-alive).
        /// </summary>
        private static void ReleaseDeparted(EntityRepository repo)
        {
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Replication.Messages.NodeDeparted>()) return;
            foreach (ref readonly var gone in repo.ReadEvents<Fdp.Toolkit.Replication.Messages.NodeDeparted>())
                foreach (var unit in repo.Query().With<PossessedBy>().Build())
                    if (OwnsBrain(repo, unit) && repo.GetComponentRO<PossessedBy>(unit).StationNodeId.Node == gone.NodeId && !IsOperatedRow(repo, unit)) Release(repo, unit);   // ⭐ CE-11027 A′ — every station ON the node, not only its station 0
        }

        /// <summary>⭐ R-4096 — a killed man that sits in a vehicle is asked to step out: <see cref="DisembarkEntityCommand"/> reaches the
        /// vehicle's owner (this node, or another through the interaction transport), the one node that may empty the seat.</summary>
        private static void FreeSeatOf(EntityRepository repo, Entity unit)
        {
            if (!repo.IsComponentTypeRegistered<IsEmbarkedTag>() || !repo.HasComponent<IsEmbarkedTag>(unit)) return;
            var vehicle = repo.GetComponentRO<IsEmbarkedTag>(unit).VehicleEntity;
            if (vehicle.IsNull || !repo.IsAlive(vehicle)) return;
            if (!repo.Bus.IsRegistered<DisembarkEntityCommand>()) repo.Bus.Register<DisembarkEntityCommand>();
            repo.Bus.Publish(new DisembarkEntityCommand { Passenger = unit, Vehicle = vehicle });
        }

        /// <summary>
        /// ⭐ The invariant: Manual motion lives only under a running possession. A unit whose operator behaviour ended — released,
        /// killed, faulted, however — still has <see cref="NavigationMode.Manual"/> and its last axes; here its body stops and the
        /// motion request is let go, so the resumed task starts from idle. ⚠ Not a BTree deactivator: a ROOT behaviour's deactivators
        /// do not run when it is cleared (rejected in <c>docs/blueprints/DESIGN_Behaviour_Fault_And_Teardown.md</c>, "fire BTree
        /// deactivators on clear").
        /// </summary>
        private static void LetGoOfManual(EntityRepository repo)
        {
            if (!repo.IsComponentTypeRegistered<ManualDrive>() || !repo.IsComponentTypeRegistered<NavigationIntent>()) return;
            foreach (var unit in repo.Query().With<ManualDrive>().With<NavigationIntent>().Build())
            {
                if (!OwnsBrain(repo, unit) || repo.GetComponentRO<BehaviorState>(unit).Origin == BehaviorOrigin.Possession) continue;
                // ⭐ devices SD-S2c (§3.13c D-104) — the invariant's second owner: a unit a DEVICE commands (a drone flown through its ground station) is driven
                //   on the Manual axes by its own brain (RemotePilot) — not an operator's leftover. 📐 Measured: without this the drone's take-off was undone every frame
                if (!Fdp.Toolkit.Behavior.Devices.ControlledBy.Of(repo, unit).IsNull) continue;
                // ⭐ CE-4748 (training stations §21) — and a CABIN vehicle, driven on the Manual axes by its own brain from the driver device in its station
                if (!Fdp.Toolkit.Behavior.Devices.DriverDevices.Of(repo, unit).IsNull) continue;
                ref var intent = ref repo.GetComponentRW<NavigationIntent>(unit);
                if (intent.Mode != NavigationMode.Manual) continue;
                intent.Mode = NavigationMode.None;
                unchecked { intent.IntentId++; }
                repo.SetComponent(unit, new ManualDrive { Yaw = repo.GetComponentRO<ManualDrive>(unit).Yaw });
                // ⭐ CE-1212 (§8j L-1) — and stands straight: an operator's lean does not outlive him (his task leans again if it wants)
                if (Fdp.Toolkit.Combat.Leans.Of(repo, unit) != Fdp.Toolkit.Combat.LeanSide.LeanNone)
                    Fdp.Toolkit.Combat.Leans.Set(repo, unit, Fdp.Toolkit.Combat.LeanSide.LeanNone);
                if (Fdp.Toolkit.Combat.HeldItems.BinocularsUp(repo, unit))                         // ⭐ CE-1219 / S1d-3 — and puts his binoculars away (raised by a viewed device, D-63)
                    Fdp.Toolkit.Combat.HeldItems.Set(repo, unit, Fdp.Toolkit.Combat.Components.HeldItemKind.None);
            }
        }

        private void Possess(EntityRepository repo, Entity unit, int station, PossessionMode mode)
        {
            uint epoch = repo.HasComponent<PossessedBy>(unit) ? repo.GetComponentRO<PossessedBy>(unit).Epoch + 1 : 1;
            var held = new PossessedBy { StationNodeId = (Fdp.Core.StationId)station, Mode = mode == PossessionMode.None ? PossessionMode.Fps : mode, Epoch = epoch };
            bool already = repo.GetComponentRO<BehaviorState>(unit).Origin == BehaviorOrigin.Possession;
            if (repo.HasComponent<PossessedBy>(unit)) repo.SetComponent(unit, held);
            else repo.AddComponent(unit, held);
            if (repo.HasComponent<OperatorInput>(unit)) repo.RemoveComponent<OperatorInput>(unit);   // the new station starts clean
            Possessed++;
            if (!already && StationBody.IsBodyMode(held.Mode))   // a take-over keeps the running operator behaviour; ⭐ C3 CC-12 — only a BODY hold gets the operator's behaviour
                repo.Bus.PublishManaged(new AssignBehaviorEvent
                {
                    Entity = unit, BehaviorName = _operatorBehavior, JsonParams = "{}", Origin = BehaviorOrigin.Possession,
                });
        }

        /// <summary>⭐⭐ Devices S1b-2 — THE frame-apply routine, for a unit AND a device: the newest frame by <c>Seq</c> becomes the target's own
        /// <see cref="OperatorInput"/>. The caller authorises (the brain's owner, <c>HeldBy</c> the sending station) — and nothing else applies a frame.</summary>
        public static void ApplyFrame(EntityRepository repo, in OperatorControlFrameEvent f)
        {
            if (repo.HasComponent<OperatorInput>(f.Unit) && f.Seq <= repo.GetComponentRO<OperatorInput>(f.Unit).Seq) return;
            var input = new OperatorInput
            {
                Seq = f.Seq, Forward = f.Forward, Lateral = f.Lateral, Steer = f.Steer, Yaw = f.Yaw, Vertical = f.Vertical, Gait = f.Gait,
                Trigger = f.Trigger, Mount = f.Mount, AimPoint = f.AimPoint, Stance = f.Stance,
                ShotSeq = f.ShotSeq, CancelSeq = f.CancelSeq, AmmoSeq = f.AmmoSeq, ShotTarget = f.ShotTarget,
                UseSeq = f.UseSeq, UseVerb = f.UseVerb, UseTarget = f.UseTarget,   // ⭐ CE-1151
                Lean = f.Lean,                                                     // ⭐ CE-1212
                LookFrom = f.LookFrom, LookDir = f.LookDir, FirePref = f.FirePref, // ⭐ CE-4143
                RoundPickSeq = f.RoundPickSeq, RoundPickSlot = f.RoundPickSlot, RoundPickIndex = f.RoundPickIndex,   // ⭐ CE-11100
            };
            if (repo.HasComponent<OperatorInput>(f.Unit)) repo.SetComponent(f.Unit, input);
            else repo.AddComponent(f.Unit, input);
        }

        /// <summary>⭐ Devices S1b-1 — an <see cref="PossessionMode.Operated"/> row is the device tick's (<c>DeviceOperators.Sync</c>): the possession core never releases it.</summary>
        private static bool IsOperatedRow(EntityRepository repo, Entity unit)
            => repo.HasComponent<PossessedBy>(unit) && repo.GetComponentRO<PossessedBy>(unit).Mode == PossessionMode.Operated;

        private static void Release(EntityRepository repo, Entity unit)
        {
            // ⭐ CE-11108 (DESIGN_Simulated_Devices D-150 as-built) — a man who stops being possessed stops operating his station weapon: its turret is released (task Idle, the pose holds hull-relative)
            //   NOW, while he still controls it — once PossessedBy is gone the gun's controller is the host and nobody's OnExit reaches its part, so the last world aim stayed for good
            if (repo.HasComponent<PossessedBy>(unit)) Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.ReleaseTurrets(repo, unit);
            if (repo.HasComponent<PossessedBy>(unit)) repo.RemoveComponent<PossessedBy>(unit);
            if (repo.HasComponent<OperatorInput>(unit)) repo.RemoveComponent<OperatorInput>(unit);
            repo.Bus.Publish(new ClearBehaviorEvent { Entity = unit, Origin = BehaviorOrigin.Possession });
        }

        /// <summary>The station holding <paramref name="unit"/> (null = nobody).</summary>
        public static int? HolderOf(EntityRepository repo, Entity unit)
            => repo.IsComponentTypeRegistered<PossessedBy>() && repo.HasComponent<PossessedBy>(unit)
                ? repo.GetComponentRO<PossessedBy>(unit).StationNodeId : null;

        internal static bool HeldBy(EntityRepository repo, Entity unit, int station)
            => repo.HasComponent<PossessedBy>(unit) && repo.GetComponentRO<PossessedBy>(unit).StationNodeId == station;

        /// <summary>This node runs <paramref name="unit"/>'s brain — it applies possession events about it (the interaction codecs
        /// send the rest to the node that does).</summary>
        public static bool OwnsBrain(EntityRepository repo, Entity unit)
            => repo.IsAlive(unit) && repo.HasComponent<BehaviorState>(unit) && repo.HasAuthority<BehaviorState>(unit);

        /// <summary>A unit is live while it has no health to lose or some left (⭐ R-4096 — also <see cref="StationClaims"/>' test of a holder).</summary>
        public static bool Alive(EntityRepository repo, Entity unit)
            => !repo.IsComponentTypeRegistered<Health>() || !repo.HasComponent<Health>(unit) || repo.GetComponentRO<Health>(unit).Current > 0f;

        private static void Ensure(EntityRepository repo)
        {
            if (!repo.IsComponentTypeRegistered<PossessedBy>()) repo.RegisterComponent<PossessedBy>();
            if (!repo.IsComponentTypeRegistered<OperatorInput>()) repo.RegisterComponent<OperatorInput>();
            if (!repo.Bus.IsRegistered<PossessRequestEvent>()) repo.Bus.Register<PossessRequestEvent>();
            if (!repo.Bus.IsRegistered<ReleasePossessionEvent>()) repo.Bus.Register<ReleasePossessionEvent>();
            if (!repo.Bus.IsRegistered<OperatorControlFrameEvent>()) repo.Bus.Register<OperatorControlFrameEvent>();
            if (!repo.Bus.IsRegistered<ReleaseStationEvent>()) repo.Bus.Register<ReleaseStationEvent>();
        }
    }
}
