using System;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Navigation;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-3172</c> / <c>CE-3173</c> (M-1, M-7; 📄 docs/DESIGN_Entity_Control.md §8b) — <c>OperatorControl</c>, what a POSSESSED
    /// unit runs: <see cref="PossessionSystem"/> assigns it at origin <c>Possession</c> (which pauses the unit's task), and its one node
    /// hands the station's newest frame (<see cref="OperatorInput"/>) to the body as <see cref="ManualDrive"/>, with the motion request
    /// in <see cref="NavigationMode.Manual"/>. ⛔ Not an AI-off switch (R-270): it is a behaviour like any other, and clearing it resumes
    /// the paused task.
    /// </summary>
    public static class OperatorControlBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ManualControlParams
        {
            /// <summary>Unused — the node takes its axes from <see cref="OperatorInput"/>.</summary>
            public byte Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ManualControlState
        {
            /// <summary>The frame last handed to the body.</summary>
            public uint Seq;
            /// <summary>⭐ CE-1078 / CE-1079 (DESIGN_Entity_Control §8e) — the press counters already acted on.</summary>
            public byte ShotSeq, CancelSeq, AmmoSeq;
            /// <summary>⭐ CE-1078 — 1 while a LOCKED shot waits for its round to leave; ⭐ CE-1127 (§8g F-2) — 2 while a SIGHT shot does (its
            /// point is the crosshair of the tick it leaves, never held).</summary>
            public byte Pending;
            /// <summary>⭐ CE-1078 — the locked shot's unit (null = <see cref="PendingPoint"/>).</summary>
            public Entity PendingTarget;
            /// <summary>The locked shot's point: in the world, or ⭐ CE-1125 in <see cref="PendingTarget"/>'s own frame when it is on a unit.</summary>
            public System.Numerics.Vector3 PendingPoint;
            /// <summary>⭐ CE-1078 — the weapon action's round count at which the locked shot has left (counted when it was locked).</summary>
            public int Cap;
            /// <summary>⭐ CE-1154 (DESIGN_Entity_Control §8h U-2) — the use presses already acted on.</summary>
            public byte UseSeq;
            /// <summary>⭐ CE-1154 — the interaction action the last use press started (0 = none running).</summary>
            public ushort UseAction;
            /// <summary>⭐ CE-1154 — its <see cref="InteractionChannel.ActionInstanceId"/>, so the answer is read only from OUR action.</summary>
            public uint UseStarted;
            /// <summary>⭐ <c>CE-1298</c> (§8s) — when an empty-handed operator may strike again (<see cref="Melee.CooldownSeconds"/>). Appended.</summary>
            public Fdp.Core.SimInstant NextStrikeAt;
            /// <summary>SD-S4 (devices sec 3.13b D-94) - the fire-control device's <c>LaunchSeq</c> already acted on, and the device it belongs to (a different device re-bases it: no launch). Appended.</summary>
            public uint DeviceSeq;
            /// <inheritdoc cref="DeviceSeq"/>
            public Entity DeviceSeen;
            /// <summary>⭐ SD-S7 R-3 (CE-4785; D-200) — the rifle device's <c>WeaponDeviceAim.ReloadSeq</c> last seen: a step is a magazine inserted ⇒ HIS weapon reloads.</summary>
            public uint DeviceReloadSeq;
            /// <summary>⭐ <c>CE-11097</c> (§8e D-8) — the <c>PossessedBy.Epoch</c> whose TAKEOVER of the weapon was already ordered (0: none yet; a fresh behaviour state starts at 0, a take-over by another station bumps the epoch). Appended.</summary>
            public uint TakeoverEpoch;
            /// <summary>⭐ <c>CE-11100</c> (DD-040 D-4) — the round-pick press counter already acted on. Appended.</summary>
            public byte RoundPickSeq;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct OperatorControlBlackboard
        {
            public ManualControlParams Control;
            public ManualControlState ControlState;
        }

        /// <summary>
        /// Every tick: the motion request is <see cref="NavigationMode.Manual"/> (entered once — and again whenever anything else
        /// cleared it, e.g. the paused task's move leaving), and the newest frame becomes <see cref="ManualDrive"/>. No frame yet ⇒ the
        /// body holds still. Runs until the possession is released; ⚠ the let-go on release is <c>PossessionSystem</c>'s (a root
        /// behaviour's deactivators do not run when it is cleared — DESIGN_Behaviour_Fault_And_Teardown, rejected alternatives).
        /// </summary>
        [SharedAiAction]
        public static NodeStatus ManualControl(ref ManualControlParams p, ref ManualControlState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<NavigationIntent>(self)) return NodeStatus.Running;   // nothing to drive
            ref var intent = ref world.GetComponentRW<NavigationIntent>(self);
            if (intent.Mode != NavigationMode.Manual)
            {
                intent.Mode = NavigationMode.Manual;
                intent.TargetSpeed = 0f;
                unchecked { intent.IntentId++; }   // the bridge applies a mode only on a new IntentId
            }

            if (!world.IsComponentTypeRegistered<ManualDrive>()) world.RegisterComponent<ManualDrive>();
            uint lastSeq = ws.Seq;
            var drive = default(ManualDrive);
            if (world.IsComponentTypeRegistered<OperatorInput>() && world.HasComponent<OperatorInput>(self))
            {
                var input = world.GetComponentRO<OperatorInput>(self);
                // ⭐ SD-S2c (devices §3.13c, ruling 9) — the ONE axes → drive mapping, shared with the remote pilot (a drone flown through a ground station)
                drive = ManualFlight.FromAxes(input.Forward, input.Lateral, input.Yaw, input.Vertical, input.Steer, input.Gait, input.Seq);
                // ⭐ CE-1074 (DESIGN_Entity_Control.md §13.5) — the operator's stance, through the brain's one way to ask for it
                //   (StanceRequest: a version bump only on a change, so a frame per tick is harmless). 🔒 User, 2026-10-14: "I will
                //   need to be able to switch the possessed character to crouched as well as lying pose (cycling using a key press)".
                if (input.Stance is >= 1 and <= 3)
                    Hrot.MuscleCharacter.Animation.Stance.StanceRequest.Set(world, self, (Fdp.Toolkit.Tkb.Domain.StanceId)(input.Stance - 1), OperatorStanceBlendSeconds);
                // ⭐ CE-1212 (DESIGN_Entity_Control §8j L-1) — the lean the operator holds (Q / E), through its one writer; written only on a
                //   change, so a frame per tick does not re-send dtLean. A prone man does not lean (the sim's rule, Leans.SignOf).
                if (input.Lean <= (byte)LeanSide.LeanRight && Leans.Of(world, self) != (LeanSide)input.Lean)
                    Leans.Set(world, self, (LeanSide)input.Lean);
            }
            else if (world.HasComponent<ManualDrive>(self))
                drive.Yaw = world.GetComponentRO<ManualDrive>(self).Yaw;   // no frame: stop, keep facing
            // ⭐⭐ Devices S1d-3 (DESIGN_Simulated_Devices §3.10 D-63 / D-75 — replaces CE-1219's B level) — he RAISES the optic while a view of his
            //   station shows a hand-held device he carries (its frame's Viewed, CarriedDevices — a declared tick-start read), and lowers it after;
            //   through the one writer (HeldItems.Set refuses a man who carries none) — only the binoculars pose, never another held item
            bool viewed = Fdp.Toolkit.Behavior.Devices.CarriedDevices.AnyViewed(world, self);
            bool up = HeldItems.BinocularsUp(world, self);
            if (viewed && !up) HeldItems.Set(world, self, Fdp.Toolkit.Combat.Components.HeldItemKind.Binoculars);
            else if (!viewed && up) HeldItems.Set(world, self, Fdp.Toolkit.Combat.Components.HeldItemKind.None);
            // ⭐ CE-1157 — no frame (a RIDER: the possession takes his frames while the station drives his vehicle) keeps the last frame
            //   number, so a station that restarts its frames after the ride (Seq 1 again, counters from 0) still reads as a NEW station and
            //   resets the press counters; zeroing it swallowed the first press after the ride (its counter equal to the last one acted on)
            if (drive.Seq != 0) ws.Seq = drive.Seq;
            if (world.HasComponent<ManualDrive>(self)) world.SetComponent(self, drive);
            else world.AddComponent(self, drive);
            OperateWeapon(world, self, ref ws, lastSeq);
            OperateUse(world, self, ref ws, lastSeq);
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1154</c> (📄 docs/DESIGN_Entity_Control.md §8h U-1, U-2, U-6, U-7, §8h.6) — the operator's USE key, the
        /// <see cref="OperateWeapon"/> shape for the interaction channel: a new <see cref="OperatorInput.UseSeq"/> asks the ONE rule
        /// (<c>OperatorUseActions.For</c> — the same the station's HUD prompt calls) what the crosshair's target offers, takes the
        /// verb <see cref="OperatorInput.UseVerb"/> names (0 = the primary) and, if it is available, starts its executor on the
        /// <see cref="InteractionChannel"/> with the params <see cref="OperatorUseActions.WriteParams"/> packs. The executor keeps the
        /// reach, the time and the networked command; ⛔ no walk-to (U-3). The verdict goes back to the station as STATE
        /// (<see cref="OperatorUseStatus"/>, replicated as <c>dtOperatorUseStatus</c>): Running when it starts, Done or Refused + Reason
        /// when it ends — the reason from the rule when it refuses, <see cref="UseReason.Failed"/> when the executor fails after the start.
        /// <para>A press while an earlier use action runs replaces it (a new action instance — the executor starts over). A stale frame
        /// (a new station's <c>Seq</c> going back) resets the counter, as for the trigger.</para>
        /// </summary>
        private static unsafe void OperateUse(EntityRepository world, Entity self, ref ManualControlState ws, uint lastSeq)
        {
            if (!world.HasComponent<InteractionChannel>(self) || !world.IsComponentTypeRegistered<OperatorInput>()
                || !world.HasComponent<OperatorInput>(self)) return;
            var input = world.GetComponentRO<OperatorInput>(self);
            if (input.Seq < lastSeq) ws.UseSeq = 0;   // a new station's counters start from 0

            // the action our last press started: forward its answer once, then hand the channel back (the DoorNodes rule)
            if (ws.UseStarted != 0)
            {
                if (EmbarkNodes.OwnsInteraction(world, self, ws.UseStarted, ws.UseAction))
                {
                    var status = world.GetComponentRO<InteractionChannel>(self).Status;
                    if (status != NodeStatus.Running)
                    {
                        EmbarkNodes.Release(world, self);
                        WriteUseStatus(world, self, ws.UseSeq, ws.UseAction,
                            status == NodeStatus.Success ? UseOutcome.Done : UseOutcome.Refused,
                            status == NodeStatus.Success ? UseReason.Ok : UseReason.Failed);
                        ws.UseStarted = 0;
                        ws.UseAction = 0;
                    }
                }
                else { ws.UseStarted = 0; ws.UseAction = 0; }   // someone else took the channel (the possession ended, a new run)
            }

            if (input.UseSeq == ws.UseSeq) return;
            ws.UseSeq = input.UseSeq;

            var actions = s_useActions ??= new UseAction[OperatorUseActions.MaxActions];   // a press is rare; no allocation per press
            int n = OperatorUseActions.For(world, self, UseTargetOf(world, self, input.UseTarget), actions);
            if (input.UseVerb >= n)
            {
                WriteUseStatus(world, self, ws.UseSeq, 0, UseOutcome.Refused, UseReason.NothingToDo);
                return;
            }
            var action = actions[input.UseVerb];
            if (!action.Available)
            {
                WriteUseStatus(world, self, ws.UseSeq, action.ActionId, UseOutcome.Refused, action.Reason);
                return;
            }
            // ⭐⭐ CE-13384 (S6 §14) — a press that is a CRIME is marked on HIMSELF (CrimeActs, the one table), so a passer-by who sees it can call it in
            var crime = CrimeActs.Of(world, self, in action);
            if (crime != Hrot.Map.Common.Components.CrimeActKind.NoCrime) CrimeActs.Mark(world, self, crime, CrimeActs.PlaceOf(world, self, action.Target));
            if (action.Verb == UseVerbKind.TakeBag)
            {
                // ⭐ the bag changes hands through the one way it does (aero's Bags, CE-13381): it writes BOTH men, so after the phase
                var from = action.Target;
                Objectives.RuleAfterPhase.Run(world, self, w => Fdp.Toolkit.Civilians.Bags.Take(w, self, from));
                WriteUseStatus(world, self, ws.UseSeq, 0, UseOutcome.Done, UseReason.Ok);
                return;
            }
            if (action.Verb == UseVerbKind.PullOut)   // ⭐ CE-13410 — events to the driver's and the car's owners; the car waits for its next driver
            {
                bool pulled = Carjacking.PullOut(world, self, action.Target);
                if (pulled) StealCarBehavior.Halt(world, action.Target);
                WriteUseStatus(world, self, ws.UseSeq, 0, pulled ? UseOutcome.Done : UseOutcome.Refused, pulled ? UseReason.Ok : UseReason.NothingToDo);
                return;
            }
            if (action.Verb == UseVerbKind.Drop && action.ActionId == 0)   // ⭐ CE-13395 — the bag he holds: he writes only himself
            {
                bool dropped = Fdp.Toolkit.Civilians.Bags.Drop(world, self);
                WriteUseStatus(world, self, ws.UseSeq, 0, dropped ? UseOutcome.Done : UseOutcome.Refused, dropped ? UseReason.Ok : UseReason.NothingToDo);
                return;
            }
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            EmbarkNodes.Start(world, self, ref channel, action.ActionId);
            OperatorUseActions.WriteParams(action, MemoryMarshal.CreateSpan(ref channel.Params[0], BehaviorConstants.ActionParamsByteSize));
            ws.UseStarted = channel.ActionInstanceId;
            ws.UseAction = action.ActionId;
            WriteUseStatus(world, self, ws.UseSeq, action.ActionId, UseOutcome.Running, UseReason.Ok);
        }

        /// <summary>⭐ CE-1154 — the rule's answer buffer (<see cref="UseAction"/> carries its label, so it cannot live on the stack).</summary>
        [ThreadStatic] private static UseAction[]? s_useActions;

        /// <summary>⭐ CE-1154 — what the use press aimed at (its network id), or null: the rule still offers Put down / Get out then.</summary>
        private static Entity UseTargetOf(EntityRepository world, Entity self, int networkId)
        {
            if (networkId == 0 || !world.HasSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()) return Entity.Null;
            return world.GetSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()!.TryGetEntity(networkId, out var e)
                   && world.IsAlive(e) ? e : Entity.Null;
        }

        private static void WriteUseStatus(EntityRepository world, Entity self, byte useSeq, ushort actionId, UseOutcome outcome, UseReason reason)
        {
            if (!world.IsComponentTypeRegistered<OperatorUseStatus>()) world.RegisterComponent<OperatorUseStatus>();
            var status = new OperatorUseStatus { UseSeq = useSeq, ActionId = actionId, Outcome = outcome, Reason = reason };
            if (world.HasComponent<OperatorUseStatus>(self)) world.SetComponent(self, status);
            else world.AddComponent(self, status);
        }

        /// <summary>⭐ <c>CE-3172</c> S4d — seconds between an operator's rounds for a mount that states NO rate of fire. ⭐ <c>CE-1358</c>
        /// (DESIGN_Weapon_Layers §5k) — a mount with a <c>RateOfFire</c> fires at it (<see cref="OperatorCooldownFor"/>); its barrel heat
        /// stops the bursts. ⛔ Before: always this constant — an M134 fired 9 rounds in 2 s against its 3000/min.</summary>
        public const float OperatorCooldownSeconds = 0.25f;

        /// <summary>⭐ <c>CE-1358</c> — the gap the operator asks: 0 ("the mount's own", <c>AimAndFireExecutor.CooldownFor</c>) when the
        /// mount states a rate of fire, else <see cref="OperatorCooldownSeconds"/>.</summary>
        public static float OperatorCooldownFor(Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount)
            => mount is { RateOfFire: > 0f } ? 0f : OperatorCooldownSeconds;

        /// <summary>⭐ CE-1074 — how long the operator's stance change blends (s).</summary>
        public const float OperatorStanceBlendSeconds = 0.4f;

        /// <summary>
        /// ⭐ <c>CE-3172</c> S4d (M-8) — the operator's weapon: the unit's weapon channel runs <c>AimAndFire</c> in OPERATOR mode,
        /// aimed at the frame's point (<c>AimAndFireExecutor</c> keeps ammunition, magazine, cooldown and the friendly line; it skips
        /// seen-now, aim time and the ROE — C-2). Started once, then steered in place each frame. Stamped with this run's id, so
        /// <c>ChannelArbitrationSystem</c> stops it the moment the possession ends.
        /// <para>⭐⭐ CE-1078 (§8e D-1) — the LATCH: a new trigger press (<see cref="OperatorInput.ShotSeq"/>) locks ONE shot on the unit
        /// under the crosshair (or the point) and caps the action's rounds at one more; the weapon slews and fires when it bears, then
        /// follows the crosshair again. RMB (<see cref="OperatorInput.CancelSeq"/>) drops it. A held trigger keeps firing only an
        /// automatic weapon (<see cref="WeaponBrainProfiles.FiresPerPress"/>). ⭐ CE-1079 (D-2/D-3) — <c>F</c>
        /// (<see cref="OperatorInput.AmmoSeq"/>) moves the selected weapon to its next round, costing one reload.</para>
        /// </summary>
        private static unsafe void OperateWeapon(EntityRepository world, Entity self, ref ManualControlState ws, uint lastSeq)
        {
            if (!world.HasComponent<WeaponChannel>(self) || !world.IsComponentTypeRegistered<OperatorInput>()) return;
            OperatorInput input;
            if (world.HasComponent<OperatorInput>(self)) input = world.GetComponentRO<OperatorInput>(self);
            else
            {
                // SD-S4 (devices sec 3.13b D-94) - a station that sends NO body frame (the scripted trainee, which drives only its devices) still fires the weapon whose fire-control
                //   device he operates: the first weapon he controls that has one; nothing else of the operator's weapon runs without a frame
                int deviceMount = DeviceFiredMountOf(world, self);
                if (deviceMount < 0 && !RifleDevices.Of(world, self).IsNull) deviceMount = 0;   // ⭐ SD-S7 R-1 — his RIFLE device fires his selected weapon
                if (deviceMount < 0) return;
                input = new OperatorInput { Mount = (byte)deviceMount };
            }
            OperateWeaponWith(world, self, ref ws, lastSeq, in input);
        }

        /// <summary>
        /// SD-S4e (devices sec 3.13f D-149) - <see cref="OperateWeapon"/> for a given input: the one weapon-order path, shared by the possessed gunner (his frame) and by an UNCREWED weapon that is its own
        /// controller (<c>RemoteOperated</c>: <paramref name="self"/> is the weapon, the input only names its mount 0 - everything else comes from its console's <see cref="FireControl"/>).
        /// </summary>
        public static unsafe void OperateWeaponWith(EntityRepository world, Entity self, ref ManualControlState ws, uint lastSeq, in OperatorInput input)
        {
            if (!world.HasComponent<WeaponChannel>(self)) return;
            ref var channel = ref world.GetComponentRW<WeaponChannel>(self);
            ref var p = ref System.Runtime.CompilerServices.Unsafe.As<byte, AimAndFireParams>(ref channel.Params[0]);
            bool restarted = false;
            if (channel.ActiveAction != CombatConstants.ActionIdAimAndFire || p.Operator == 0 || channel.Status != NodeStatus.Running)
            {
                if (world.HasComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(self))
                    channel.BehaviorInstanceId = world.GetComponentRO<Fdp.Toolkit.Behavior.Components.BehaviorState>(self).InstanceId;
                unchecked { channel.ActionInstanceId++; if (channel.ActionInstanceId == 0) channel.ActionInstanceId = 1; }
                channel.ActiveAction = CombatConstants.ActionIdAimAndFire;
                channel.Status = NodeStatus.Running;
                restarted = true;
            }
            // a new action counts its rounds from 0 (OnEnter), so a waiting shot needs one round of the NEW count
            int fired = restarted ? 0 : AimAndFireExecutor.RoundsFiredOf(ref channel);
            if (restarted && ws.Pending != 0) ws.Cap = 1;

            // a new station's frames start again from 1, and its counters from 0
            if (input.Seq < lastSeq) { ws.ShotSeq = ws.CancelSeq = ws.AmmoSeq = ws.RoundPickSeq = 0; ws.Pending = 0; }
            if (input.CancelSeq != ws.CancelSeq) { ws.CancelSeq = input.CancelSeq; ws.Pending = 0; }
            // ⭐⭐ CE-11097 (§8e D-8) — a person TAKES OVER the weapon: every possession (HROT's own station and the gateway's seats alike — PossessionSystem.Possess is the one place, and it stamps PossessedBy.Epoch,
            //   which a take-over by another station bumps too) is ORDERED once as a takeover; the weapon task loads the general-purpose round. An AI-run or an uncrewed weapon has no PossessedBy: nothing.
            if (world.IsComponentTypeRegistered<PossessedBy>() && world.HasComponent<PossessedBy>(self))
            {
                uint epoch = world.GetComponentRO<PossessedBy>(self).Epoch;
                if (epoch != ws.TakeoverEpoch) { ws.TakeoverEpoch = epoch; OrderWeapon(world, self, reloads: 0, ammoSteps: 0, takeovers: 1); }
            }
            // ⭐ CE-1155 (§8h U-5; Weapon Systems §6 WS-6) — a CONTROLLED index (32+k: the weapon whose gunner seat he holds) names
            //   that weapon's own mount 0: its type decides the fire mode and the per-press rule, and its WeaponState carries the ammo
            int mountIndex = OperatorSlots.Effective(world, self, input.Mount);   // ⭐ CE-11107 — a closed seat's station gunner fires the station's weapon whatever own-mount index was sent
            var (platform, platformMount) = OperatedMount(world, self, mountIndex);
            var mountDto = CombatTkb.MountOf(world, platform, platformMount);
            // ⭐ CE-1127 (§8g F-1) — a thrown / arc or a guided weapon LOCKS; a rifle, a mount with no turret, an unguided rocket fires by
            //   SIGHT (the round goes where the crosshair is when it leaves). ⭐ CE-4143 (§8r) — a rapid-fire TURRET weapon is SIGHT too
            //   (and the operator's L preference, input.FirePref, switches a direct-fire turret weapon between the two).
            var mode = OperatorFireModes.Of(world, platform, mountDto,
                AmmoChoice.LoadedAmmo(world, WeaponMountQuery.MountEntity(world, platform, platformMount)), input.FirePref);
            // ⭐ CE-4143 (R-3, R-4) — SIGHT on a TURRET weapon: aim along the look ray at the zero range, fire along the barrel
            //   (a frame with no look ray — an older station — keeps the crosshair point and the on-target gate)
            bool alongBarrel = mode == OperatorFireMode.Sight && input.LookDir.LengthSquared() > 0.5f
                && Fdp.Toolkit.Combat.WeaponBrainProfiles.For(mountDto?.Category ?? Fdp.Toolkit.Tkb.Domain.WeaponCategory.Unknown)
                       .UsesTurretTask(world, platform, mountDto);
            var lookPoint = OperatorFireModes.SightPoint(input.LookFrom, input.LookDir, input.AimPoint);   // ⭐ CE-1299 — zero at the crosshair's own distance
            // SD-S4 (devices sec 3.13b D-94) - a weapon with a FIRE-CONTROL DEVICE (FireControls.Of: a sight unit in its station, or the console commanding it) is fired by the
            //   device ALONE: its LaunchSeq passing the last this man saw, with Ready, is the shot; his own trigger does nothing on that mount. The turret follows the device's sight line.
            var fireControl = FireControls.Of(world, platform);
            bool deviceFires = !fireControl.IsNull;
            // SD-S4c (devices sec 3.13f D-150, sec 3.13g D-175 / D-181) - a CONTROL UNIT's weapon is aimed along the unit's sight LINE (FireControl.Aim = Line): the brain sends the ORDER only (the line, its held range or 0,
            //   the mode); the weapon MUSCLE ranges it, lays the gun on it and fires - the unit's own guide line (the missile sight) is not involved
            bool lineAim = deviceFires && world.GetComponentRO<FireControl>(fireControl).Aim == Hrot.AI.Behaviors.Devices.FireControlUnit.FireControlAims.Line;
            // SD-S4d (D-173 / D-175) - a LOCK: the unit holds a target (FireControl.Aim = Lock) and the MUSCLE leads it (AimMode LED); a target this node cannot resolve (or one that fell) is aimed along the line as before
            var lockTarget = Entity.Null;
            if (deviceFires && world.GetComponentRO<FireControl>(fireControl).Aim == Hrot.AI.Behaviors.Devices.FireControlUnit.FireControlAims.Lock)
            {
                var wanted = world.GetComponentRO<FireControl>(fireControl).Target.Resolve(world);
                if (!wanted.IsNull && wanted != self && Standing(world, wanted)) lockTarget = wanted;
                else lineAim = true;
            }
            bool ledAim = !lockTarget.IsNull;
            bool consoleAim = lineAim || ledAim;   // a control unit's weapon: its trigger, its burst and its lay are the console's whichever way it aims
            if (deviceFires)
            {
                ref readonly var fc = ref world.GetComponentRO<FireControl>(fireControl);
                if (ws.DeviceSeen != fireControl) { ws.DeviceSeen = fireControl; ws.DeviceSeq = fc.LaunchSeq; }   // a new device: the standing seq is not a press
                else if (fc.LaunchSeq != ws.DeviceSeq)
                {
                    bool launch = (int)(fc.LaunchSeq - ws.DeviceSeq) > 0 && fc.Ready != 0 && CanFireNow(world, platform, platformMount) && (consoleAim ? fc.LayDir.LengthSquared() > 0.5f : fc.GuideDir.LengthSquared() > 0.5f);
                    ws.DeviceSeq = fc.LaunchSeq;
                    if (launch)
                    {
                        ws.Pending = 1;
                        ws.PendingTarget = Entity.Null;
                        ws.PendingPoint = DeviceAimPoint(in fc);
                        ws.Cap = fired + (consoleAim && fc.FireMode == 1 ? Hrot.AI.Behaviors.Devices.FireControlUnit.FireControlUnitConsole.BurstRounds : 1);   // SD-S4c (D-157) - BURST: one press, a console burst
                    }
                }
            }
            // ⭐⭐ SD-S7 R-1 (devices sec 3.13g D-186 / D-193 / D-196) - a RIFLE DEVICE fires his OWN weapon: its press count passing the last he saw is the shot, along the device's
            //   BORE LINE (its world pose), as a HUMAN shot (no spread, no lock, no SightPoint); held on AUTO it fires at the weapon's rate. His station's own trigger does nothing on it
            //   ⭐ CE-3511 (training §22.6 R-2 ②) — or the weapon that IS his PRIMARY (an unarmed trainee body: the weapon in his hands — WeaponSystems.PrimaryMount, the
            //   executor's own rule), whichever index named it: mount 0 (the scripted station) or its controlled index 32 + k (a real FPS station's selected mount —
            //   📌 dv-rifle-window: excluding controlled indices fired nothing there)
            bool firesPrimary = platform == self
                || (platformMount == 0 && WeaponSystems.IsControlledIndex(WeaponSystems.PrimaryMount(world, self, out var primaryWeapon)) && platform == primaryWeapon);
            var rifle = firesPrimary && !deviceFires ? RifleDevices.Of(world, self) : Entity.Null;
            bool rifleFires = !rifle.IsNull && world.HasComponent<WeaponDeviceAim>(rifle);
            System.Numerics.Vector3 borePoint = default;
            // ⭐ SD-S7 R-2 (§3.13g-B2 B2-4 / B2-5) — the bore line raised by the ZERO (the same integrator the round flies), about the device's own pitch axis
            bool hasBore = rifleFires && RifleDevices.BorePoint(world, rifle, out borePoint, RifleDevices.ZeroAngle(world, platform, platformMount, rifle));   // ⭐ CE-3511 (R-2 ③, M-4) — the FIRED weapon's mount + the replica's sight height
            if (rifleFires)
            {
                ref readonly var aim = ref world.GetComponentRO<WeaponDeviceAim>(rifle);
                if (ws.DeviceSeen != rifle) { ws.DeviceSeen = rifle; ws.DeviceSeq = aim.Seq; ws.DeviceReloadSeq = aim.ReloadSeq; }   // a new device: the standing count is not a press
                else if (aim.Seq != ws.DeviceSeq)
                {
                    // ⭐ CE-3512 (RW-8, R-7) — the weapon's own action clamps AGAIN (authority): a weapon with no SEMI fires nothing on a press (the device already refuses it)
                    bool semiOk = mountDto is null || mountDto.FireModes == Fdp.Toolkit.Tkb.Domain.FireModes.Unstated || (mountDto.FireModes & Fdp.Toolkit.Tkb.Domain.FireModes.FireSemi) != 0;
                    bool shot = (int)(aim.Seq - ws.DeviceSeq) > 0 && hasBore && semiOk && CanFireNow(world, platform, platformMount);   // CE-4344's rule: a press while it cannot fire is dropped
                    ws.DeviceSeq = aim.Seq;
                    if (shot) { ws.Pending = 3; ws.PendingTarget = Entity.Null; ws.PendingPoint = borePoint; ws.Cap = fired + 1; }
                }
                // ⭐⭐ SD-S7 R-3 (§3.13g-B3, D-200 / TST-13) — a MAGAZINE INSERTED on the device: HIS weapon reloads through the one Magazine rule; the device never writes the weapon.
                //   ⭐ CE-3511 (training §22 RW-7, §22.6 R-3) — the brain ORDERS it (a count on himself); his weapon task applies it to the weapon it fires — his own or the one in
                //   his hands (⛔ the brain writing the carried weapon would be a cross-entity write)
                if (ws.DeviceSeen == rifle && aim.ReloadSeq != ws.DeviceReloadSeq)
                {
                    bool inserted = (int)(aim.ReloadSeq - ws.DeviceReloadSeq) > 0;
                    ws.DeviceReloadSeq = aim.ReloadSeq;
                    if (inserted) OrderWeapon(world, self, reloads: 1, ammoSteps: 0);
                }
            }
            if (input.ShotSeq != ws.ShotSeq && (deviceFires || rifleFires)) ws.ShotSeq = input.ShotSeq;   // his trigger is not the weapon's
            else if (input.ShotSeq != ws.ShotSeq)
            {
                ws.ShotSeq = input.ShotSeq;
                if (PersonHands.EmptyHanded(world, platform, mountDto))
                {
                    ws.Pending = 0;   // ⭐ CE-1298 (§8s) — EMPTY HANDS: the press is a blow on the man under the crosshair, when he is in reach
                    Strike(world, self, ShotTargetOf(world, self, input.ShotTarget), ref ws);
                }
                else if (!CanFireNow(world, platform, platformMount))
                    ws.Pending = 0;   // ⭐ CE-4344 — a press while the weapon reloads (or is empty / too hot) is DROPPED, never fired when it is ready again
                else if (mode == OperatorFireMode.Lock)
                {
                    ws.Pending = 1;
                    ws.PendingTarget = ShotTargetOf(world, self, input.ShotTarget);
                    // ⭐ CE-1125 — a point on a unit is held in HIS frame, so the shot goes where the crosshair was on him as he moves
                    ws.PendingPoint = ws.PendingTarget.IsNull ? input.AimPoint : AimPoint.ToUnitFrame(world, ws.PendingTarget, input.AimPoint);
                }
                else
                {
                    ws.Pending = 2;
                    ws.PendingTarget = Entity.Null;
                }
                ws.Cap = fired + 1;
            }
            // ⭐ CE-11100 (DD-040 D-4) — a round PICK by index: ORDERED on himself like the F steps (the newest pick wins); his weapon task loads it onto the weapon the pick names
            if (input.RoundPickSeq != ws.RoundPickSeq)
            {
                ws.RoundPickSeq = input.RoundPickSeq;
                OrderWeapon(world, self, reloads: 0, ammoSteps: 0, pickSlot: input.RoundPickSlot, pickIndex: input.RoundPickIndex, pick: true);
            }
            int ammoSteps = (byte)(input.AmmoSeq - ws.AmmoSeq);
            if (ammoSteps > 0)
            {
                ws.AmmoSeq = input.AmmoSeq;
                // ⭐ CE-3511 (§22.6 R-3) — ORDERED, applied by his weapon task to the weapon it fires (⛔ was AmmoChoice.Cycle on the controlled weapon from the brain: a
                //   cross-entity write, latent on the gunner path since CE-1155)
                OrderWeapon(world, self, reloads: 0, ammoSteps: (uint)ammoSteps);
            }
            if (ws.Pending != 0 && (fired >= ws.Cap || !ws.PendingTarget.IsNull && !Standing(world, ws.PendingTarget)))
                ws.Pending = 0;   // the round left — or the unit it was locked on is gone

            var category = mountDto?.Category ?? Fdp.Toolkit.Tkb.Domain.WeaponCategory.Unknown;
            bool held = input.Trigger != 0 && !WeaponBrainProfiles.FiresPerPress(category) && !deviceFires && !rifleFires;
            if (rifleFires) held = hasBore && world.GetComponentRO<WeaponDeviceAim>(rifle).Held != 0   // ⭐ SD-S7 R-1 (D-196) - AUTO: the device's held trigger
                && (mountDto is null || mountDto.FireModes == Fdp.Toolkit.Tkb.Domain.FireModes.Unstated || (mountDto.FireModes & Fdp.Toolkit.Tkb.Domain.FireModes.FireAuto) != 0);   // ⭐ CE-3512 (R-7) — no AUTO in the weapon ⇒ never held
            if (consoleAim) held = world.GetComponentRO<FireControl>(fireControl) is { Trigger: not 0, Ready: not 0 } && !WeaponBrainProfiles.FiresPerPress(category);   // SD-S4c (D-157) - AUTO: the console's held trigger
            // SD-S4 (D-94) - a device-fired mount's turret follows the device's sight line (the weapon bears where the operator looks), else the crosshair as ever
            var restPoint = hasBore ? borePoint   // ⭐ SD-S7 R-1 - the rifle: its bore line
                : deviceFires && world.GetComponentRO<FireControl>(fireControl).GuideDir.LengthSquared() > 0.5f
                ? DeviceAimPoint(in world.GetComponentRO<FireControl>(fireControl))
                : alongBarrel ? lookPoint : input.AimPoint;
            p = ws.Pending != 0
                ? new AimAndFireParams
                {
                    Operator = rifleFires ? AimAndFireParams.OperatorHuman   // ⭐ SD-S7 R-1 (D-193) - a human-aimed shot
                             : ws.Pending == 2 && alongBarrel ? AimAndFireParams.OperatorAlongBarrel : (byte)1,   // ⭐ CE-4143
                    Trigger = 1, Mount = (byte)mountIndex, Target = ws.PendingTarget, Rounds = ws.Cap,
                    Point = ws.Pending == 3 ? (hasBore ? borePoint : ws.PendingPoint)   // ⭐ SD-S7 R-1 - the rifle's shot: this tick's bore line
                          : ws.Pending == 2 ? (alongBarrel ? lookPoint : input.AimPoint)   // ⭐ CE-1127 — SIGHT: this tick's crosshair (CE-4143: a turret's look ray)
                          : ws.PendingTarget.IsNull ? ws.PendingPoint : AimPoint.FromUnitFrame(world, ws.PendingTarget, ws.PendingPoint),
                    CooldownSeconds = OperatorCooldownFor(mountDto),
                }
                : new AimAndFireParams
                {
                    Operator = rifleFires ? AimAndFireParams.OperatorHuman : alongBarrel ? AimAndFireParams.OperatorAlongBarrel : (byte)1,   // ⭐ CE-4143; SD-S7 R-1
                    Trigger = held ? (byte)1 : (byte)0, Mount = (byte)mountIndex, Point = restPoint,
                    CooldownSeconds = OperatorCooldownFor(mountDto),
                };
            if (lineAim)
            {
                // SD-S4c (D-175 / D-181) - the order: a sight LINE (the unit's lay and its held range, or 0 = the muscle measures it); a locked shot's target or point is not the console's
                ref readonly var line = ref world.GetComponentRO<FireControl>(fireControl);
                p.Operator = AimAndFireParams.OperatorLine;
                p.Target = Entity.Null;
                p.Point = AimAndFireParams.LineOrder(line.LayDir, line.RangeM);
            }
            else if (ledAim)
            {
                // SD-S4d (D-175) - the order: this target, LED - the muscle leads it (the pose and the round, one function); the console's trigger and burst as for the line
                p.Operator = AimAndFireParams.OperatorLed;
                p.Target = lockTarget;
                p.Point = default;
            }
        }

        /// <summary>
        /// ⭐ <c>CE-1298</c> (docs/DESIGN_Entity_Control.md §8s) — an empty-handed operator's press: the blow every brain strikes
        /// (<see cref="Melee.Strike"/>, the fist: its damage, knock-down, reach and cooldown — never an operator-only rule), on the unit the
        /// crosshair is on, when he is in reach, standing and not already down; a non-combatant's blow is his hostile act, as a civilian brain's is. Out of reach,
        /// on nothing, or inside the cooldown ⇒ nothing (the swing is not drawn for a blow that is not struck).
        /// </summary>
        private static void Strike(EntityRepository world, Entity self, Entity victim, ref ManualControlState ws)
        {
            double now = world.SimulationTime;
            if (victim.IsNull || now < ws.NextStrikeAt || !Standing(world, victim) || Effects.IsKnockedDown(world, victim)) return;
            if (!Melee.Strike(world, self, victim)) return;
            if (!Armament.IsCombatant(world, self))   // a possessed CIVILIAN's blow is his act, as his brain's is (CIV-4); a soldier's is not (AW-16)
                Fdp.Toolkit.Civilians.HostileActs.ByBlow(world, self, victim);   // ⭐ CE-13378 — at another civilian it is a brawl, no hostile act
            ws.NextStrikeAt = (Fdp.Core.SimInstant)(now + Melee.CooldownSeconds);
        }

        /// <summary>⭐ <c>CE-1155</c> — the entity and mount index a frame's <c>Mount</c> names: the man's own mount, or — for a controlled
        /// index (<see cref="WeaponSystems.IsControlledIndex"/>) — the weapon system he controls and ITS mount 0, as
        /// <c>AimAndFireExecutor</c> resolves it when it fires. A controlled index with no weapon behind it stays on the man.
        /// ⭐ CE-3511 (training §22.6 R-2 ①) — mount 0 (or auto) names his PRIMARY by the executor's own rule (<see cref="WeaponSystems.PrimaryMount"/>): a man with no mount of
        /// his own fires the weapon in his hands, so the brain's mode, cooldown, <c>CanFireNow</c> and zero read THAT weapon, as the executor fires it.</summary>
        private static (Entity Platform, int Mount) OperatedMount(EntityRepository world, Entity self, int mount)
        {
            if (!WeaponSystems.IsControlledIndex(mount))
            {
                if ((mount == 0 || mount == AimAndFireParams.MountAuto) && WeaponSystems.IsControlledIndex(WeaponSystems.PrimaryMount(world, self, out var primary))) return (primary, 0);
                return (self, mount);
            }
            var weapon = WeaponSystems.ControlledAt(world, self, mount);
            return weapon.IsNull ? (self, mount) : (weapon, 0);
        }

        /// <summary>⭐ CE-3511 (training §22 RW-7) — raises the operator's monotonic reload / ammo-switch ORDERS on HIMSELF (<see cref="Fdp.Toolkit.Combat.Components.OperatorWeaponOrders"/>);
        /// his weapon task applies them to the weapon it fires. Added WITH its value the first time (the parallel rule). 0 B.</summary>
        private static void OrderWeapon(EntityRepository world, Entity self, uint reloads, uint ammoSteps, uint takeovers = 0, bool pick = false, uint pickSlot = 0, uint pickIndex = 0)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.OperatorWeaponOrders>()) return;
            if (world.HasComponent<Fdp.Toolkit.Combat.Components.OperatorWeaponOrders>(self))
            {
                ref var o = ref world.GetComponentRW<Fdp.Toolkit.Combat.Components.OperatorWeaponOrders>(self);
                unchecked { o.ReloadSeq += reloads; o.AmmoSteps += ammoSteps; o.Takeovers += takeovers; if (pick) { o.PickSeq++; o.PickSlot = pickSlot; o.PickIndex = pickIndex; } }
            }
            else world.AddComponent(self, new Fdp.Toolkit.Combat.Components.OperatorWeaponOrders { ReloadSeq = reloads, AmmoSteps = ammoSteps, Takeovers = takeovers, PickSeq = pick ? 1u : 0u, PickSlot = pickSlot, PickIndex = pickIndex });
        }

        /// <summary>SD-S4 (D-94) - how far along the device's sight line the weapon is laid (m): the shot is a pending point on the line (the round flies the line itself, D-96).
        /// Near enough that the muzzle line is not masked by a distant ridge (<c>LineOfFire.MuzzleMasked</c> judges a point shot).</summary>
        public const float DeviceAimRangeM = 400f;

        private static System.Numerics.Vector3 DeviceAimPoint(in FireControl fc) => fc.GuideOrigin + fc.GuideDir * DeviceAimRangeM;

        /// <summary>SD-S4e (D-149) - an uncrewed weapon its console is NOT commanding now (unpaired, another weapon selected): its turret goes back to holding its pose and its operator action ends, so a
        /// press made while it was not selected is never carried to it (the next selection re-bases the seq).</summary>
        public static void HoldWeapon(EntityRepository world, Entity self, ref ManualControlState ws)
        {
            if (world.HasComponent<WeaponChannel>(self))
            {
                ref var channel = ref world.GetComponentRW<WeaponChannel>(self);
                if (channel.ActiveAction == CombatConstants.ActionIdAimAndFire)
                {
                    AimAndFireExecutor.ReleaseTurrets(world, self);
                    channel.ActiveAction = 0;
                }
            }
            ws.Pending = 0; ws.PendingTarget = Entity.Null; ws.DeviceSeen = Entity.Null;
        }

        /// <summary>SD-S4 (D-94) - the controlled-weapon mount index (<see cref="WeaponSystems.ControlledMountBase"/> + k) of the first weapon <paramref name="man"/> controls that
        /// has a fire-control device (<see cref="FireControls.Of"/>), or -1. 0 B.</summary>
        private static int DeviceFiredMountOf(EntityRepository world, Entity man)
        {
            Span<Entity> weapons = stackalloc Entity[WeaponSystems.MaxControlled];
            int n = WeaponSystems.Controlled(world, man, weapons);
            for (int k = 0; k < n; k++)
                if (!FireControls.Of(world, weapons[k]).IsNull) return WeaponSystems.ControlledMountBase + k;
            return -1;
        }

        /// <summary>⭐ CE-1078 — the unit a press locked on (its network id; never the operator's own unit), or null for the point.</summary>
        /// <summary>⭐ CE-4344 (backend's measurement: NOTE_Backend_To_Behaviors_Possessed_Shot_Through_Reload) — may a press fire NOW? Not while a
        /// reload runs, with no ammunition, or with the barrel too hot. ⚠ Not <see cref="Fdp.Toolkit.Combat.Magazine.Ready"/>: that is also false for one
        /// round in flight (the shot ledger), and a quick second press must still count. A mount with no <c>WeaponState</c> always may.</summary>
        private static bool CanFireNow(EntityRepository world, Entity platform, int platformMount)
        {
            var mount = WeaponMountQuery.MountEntity(world, platform, platformMount);
            if (!world.HasComponent<Fdp.Toolkit.Combat.Components.WeaponState>(mount)) return true;
            ref readonly var w = ref world.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponState>(mount);
            return w.Ammo > 0 && !Fdp.Toolkit.Combat.Magazine.Reloading(in w) && !Fdp.Toolkit.Combat.BarrelHeat.IsOverheated(w);
        }

        private static Entity ShotTargetOf(EntityRepository world, Entity self, int networkId)
        {
            if (networkId == 0 || !world.HasSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()) return Entity.Null;
            return world.GetSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()!.TryGetEntity(networkId, out var e)
                   && e != self && world.IsAlive(e) ? e : Entity.Null;
        }

        private static bool Standing(EntityRepository world, Entity unit)
            => world.IsAlive(unit) && (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() || !world.HasComponent<Fdp.Toolkit.Combat.Components.Health>(unit)
                                       || world.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(unit).Current > 0f);

        /// <summary>⭐ <c>CE-2135</c> (P3, B3b-1) — the operator's behaviour takes nothing: its block is internal (the possession sends
        /// <c>"{}"</c>, <c>Possession.cs</c>), so it names <see cref="NoParams"/> and this resolver starts the block clean (the Disembark shape).</summary>
        [BehaviorResolver(BehaviorNames.OperatorControl)]
        public static void Resolve(in NoParams authored, ref OperatorControlBlackboard block, EntityRepository world, Entity self)
            => block.Control = default;

        [Behavior(BehaviorNames.OperatorControl, Classes = new[] { "Person", "Platform" } /* CE-6558 */, Params = typeof(NoParams))]   // ⭐ CE-2135 (P3) — it takes nothing (P1: NoParams)
        [BTreeDefinition(BehaviorNames.OperatorControl, Curated = true, Group = "Operator", ParamsType = typeof(OperatorControlBlackboard))]
        public static BTreeBuilder<OperatorControlBlackboard, BTreeContext> BuildOperatorControlTree()
            => new BTreeBuilder<OperatorControlBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Control, bb => bb.ControlState, ManualControl);
    }
}
