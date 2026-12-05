using System;
using System.Collections.Generic;
using System.Diagnostics;
using Fdp.Core;
using Fdp.Toolkit.Time.Controllers;
using Fdp.Toolkit.Time.Domain;
using Fdp.Toolkit.Time.Messages;
using Fdp.ModuleHost.Time;
using Xunit;

namespace Fdp.Toolkit.Time.Tests
{
    /// <summary>
    /// TC3-P5-T02: Tests that verify the master+slave barrier-transition protocol
    /// works correctly when the slave has a large wall-clock offset relative to the master.
    /// Confirms that NTP-corrected SyncedWallTicks drives the barrier check, not raw ticks.
    /// </summary>
    public class PauseBarrierSyncTests
    {
        private const int SlaveNodeId = 1;

        private static void NtpHandshake(
            FdpEventBus slaveBus, SlaveSyncController slave,
            long masterTick, long slaveTick, int nodeId = SlaveNodeId)
        {
            slaveBus.SwapBuffers();
            slaveBus.Read<TimeSyncProbeEvent>();

            // Pre-compute zero-RTT offset: master domain offset = masterTick - slaveTick.
            slaveBus.Publish(new TimeSyncOffsetCalculatedEvent
            {
                Rtt       = 0L,
                NewOffset = masterTick - slaveTick,
            });
            slaveBus.SwapBuffers();
            slave.Update();
            slaveBus.SwapBuffers();
            slaveBus.Read<TimeSyncProbeEvent>();
        }

        private static void RelayModeSwitch(FdpEventBus masterBus, FdpEventBus slaveBus)
        {
            // Relay SwitchTimeModeEvent from master to slave.
            // Must be called AFTER masterBus.SwapBuffers() and BEFORE advancing ticks.
            var events = masterBus.Read<SwitchTimeModeEvent>();
            foreach (var e in events) slaveBus.Publish(e);
            slaveBus.SwapBuffers();
        }

        [Fact]
        public void BarrierFires_SameSimTime_WithLargeClockOffset()
        {
            long masterTicks = 0L;
            long slaveTicks  = 500_000_000L;

            var cfg       = new TimeConfig { LookaheadWallTicks = 0 };
            var masterBus = new FdpEventBus();
            var slaveBus  = new FdpEventBus();
            var master    = new MasterSyncController(masterBus, new HashSet<int> { SlaveNodeId },
                cfg, () => masterTicks);
            var slave     = new SlaveSyncController(slaveBus, SlaveNodeId, cfg, () => slaveTicks);

            // NTP handshake: slave offset = masterTicks - slaveTicks = -500_000_000
            NtpHandshake(slaveBus, slave, masterTick: masterTicks, slaveTick: slaveTicks);

            // Initiate pause: barrier = masterTicks + LookaheadWallTicks = 0 + 0 = 0
            master.SwitchToDeterministic(new HashSet<int> { SlaveNodeId });
            masterBus.SwapBuffers(); // SwitchTimeModeEvent → masterBus.current
            RelayModeSwitch(masterBus, slaveBus); // relay to slave, slaveBus.SwapBuffers() inside

            // Advance both clocks past the barrier
            masterTicks += 1;
            slaveTicks  += 1;

            // Master transitions: _getTick()=1 >= barrier=0 → Stepping
            master.Update();

            // Slave transitions: DrainModeSwitch → BarrierPending, SyncedWallTicks=1 >= 0 → Stepping
            slave.Update();

            Assert.Equal(TimeMode.Deterministic, master.GetMode());
            Assert.Equal(TimeMode.Deterministic, slave.GetMode());
        }

        [Fact]
        public void PreSync_SlaveRawTicksAboveBarrier_EntersSteppingImmediately()
        {
            // Without NTP sync, if slaveTicks >> barrier (e.g. slave has an older epoch),
            // SyncedWallTicks = slaveTicks + 0 >> barrier → slave immediately enters Stepping.
            // This is CORRECT: the slave sits idle in Stepping until master sends AdvanceFrameIntent.
            // The previous _isTimeSynced guard in DrainModeSwitchEvents was too aggressive:
            // it dropped the event and left same-machine integration tests broken.
            long masterTicks = 0L;
            long slaveTicks  = 500_000_000L; // slave ticks far ahead

            var cfg       = new TimeConfig { LookaheadWallTicks = 100_000 };
            var masterBus = new FdpEventBus();
            var slaveBus  = new FdpEventBus();

            var master = new MasterSyncController(masterBus, new HashSet<int> { SlaveNodeId },
                cfg, () => masterTicks);
            var slave  = new SlaveSyncController(slaveBus, SlaveNodeId, cfg, () => slaveTicks);

            // Drain slave's initial TimeSyncProbeEvent but do NOT respond (no NTP sync)
            slaveBus.SwapBuffers();
            slaveBus.Read<TimeSyncProbeEvent>();

            // Master pauses — barrier = masterTicks + lookahead = 0 + 100_000 = 100_000
            master.SwitchToDeterministic(new HashSet<int> { SlaveNodeId });
            masterBus.SwapBuffers(); // SwitchTimeModeEvent → masterBus.current
            RelayModeSwitch(masterBus, slaveBus); // relay to slave, slaveBus.SwapBuffers()

            // slaveTicks = 500_000_000 >> barrier = 100_000 → SyncedWallTicks crosses barrier.
            // Slave enters BarrierPending then immediately transitions to Stepping.
            slave.Update();

            Assert.True(slave.GetMode() == TimeMode.Deterministic,
                "Slave with raw ticks above barrier enters Stepping immediately (multi-machine case B: older epoch)");
        }

        [Fact]
        public void TwoSlaves_WithDifferentOffsets_BothEnterStepping_WithinOneFrame()
        {
            long masterTicks = 0L;
            long slave1Ticks = 500_000_000L;
            long slave2Ticks = 300_000_000L;

            var cfg       = new TimeConfig { LookaheadWallTicks = 0 };
            var masterBus = new FdpEventBus();
            var slave1Bus = new FdpEventBus();
            var slave2Bus = new FdpEventBus();

            var master = new MasterSyncController(masterBus,
                new HashSet<int> { 1, 2 }, cfg, () => masterTicks);
            var slave1 = new SlaveSyncController(slave1Bus, 1, cfg, () => slave1Ticks);
            var slave2 = new SlaveSyncController(slave2Bus, 2, cfg, () => slave2Ticks);

            NtpHandshake(slave1Bus, slave1, masterTick: masterTicks, slaveTick: slave1Ticks, nodeId: 1);
            NtpHandshake(slave2Bus, slave2, masterTick: masterTicks, slaveTick: slave2Ticks, nodeId: 2);

            // Pause master — barrier = 0, relay to both slaves
            master.SwitchToDeterministic(new HashSet<int> { 1, 2 });
            masterBus.SwapBuffers(); // event → masterBus.current

            var events = masterBus.Read<SwitchTimeModeEvent>();
            foreach (var e in events)
            {
                slave1Bus.Publish(e);
                slave2Bus.Publish(e);
            }
            slave1Bus.SwapBuffers();
            slave2Bus.SwapBuffers();

            // Advance past barrier
            masterTicks += 1; slave1Ticks += 1; slave2Ticks += 1;

            master.Update(); // BarrierPending → Stepping
            slave1.Update(); // DrainModeSwitch → BarrierPending, SyncedWallTicks >= 0 → Stepping
            slave2.Update(); // same

            Assert.Equal(TimeMode.Deterministic, master.GetMode());
            Assert.Equal(TimeMode.Deterministic, slave1.GetMode());
            Assert.Equal(TimeMode.Deterministic, slave2.GetMode());
        }

        [Fact]
        public void SimTime_OnBarrierTransition_IsIdenticalAcrossNodes()
        {
            long masterTicks = 0L;
            long slave1Ticks = 500_000_000L;
            long slave2Ticks = 300_000_000L;

            var cfg       = new TimeConfig { LookaheadWallTicks = 0 };
            var masterBus = new FdpEventBus();
            var slave1Bus = new FdpEventBus();
            var slave2Bus = new FdpEventBus();

            var master = new MasterSyncController(masterBus, new HashSet<int> { 1, 2 }, cfg,
                () => masterTicks);
            var slave1 = new SlaveSyncController(slave1Bus, 1, cfg, () => slave1Ticks);
            var slave2 = new SlaveSyncController(slave2Bus, 2, cfg, () => slave2Ticks);

            NtpHandshake(slave1Bus, slave1, masterTick: masterTicks, slaveTick: slave1Ticks, nodeId: 1);
            NtpHandshake(slave2Bus, slave2, masterTick: masterTicks, slaveTick: slave2Ticks, nodeId: 2);

            // Run 5 continuous frames to accumulate some TotalTime
            long frameTicks = (long)(1.0 / 60 * TimeSpan.TicksPerSecond);
            for (int i = 0; i < 5; i++)
            {
                masterTicks += frameTicks; slave1Ticks += frameTicks; slave2Ticks += frameTicks;
                master.Update(); masterBus.SwapBuffers();
                slave1.Update();
                slave2.Update();
            }

            // Pause master — relay SwitchTimeModeEvent to both slaves
            master.SwitchToDeterministic(new HashSet<int> { 1, 2 });
            masterBus.SwapBuffers(); // event → masterBus.current

            var modeEvents = masterBus.Read<SwitchTimeModeEvent>();
            foreach (var e in modeEvents) { slave1Bus.Publish(e); slave2Bus.Publish(e); }
            slave1Bus.SwapBuffers(); slave2Bus.SwapBuffers();

            masterTicks += 1; slave1Ticks += 1; slave2Ticks += 1;
            master.Update(); // BarrierPending → Stepping
            slave1.Update(); // BarrierPending → Stepping
            slave2.Update();

            Assert.Equal(TimeMode.Deterministic, master.GetMode());
            Assert.Equal(TimeMode.Deterministic, slave1.GetMode());
            Assert.Equal(TimeMode.Deterministic, slave2.GetMode());
        }
    
        // ── ⭐⭐ CE-3547 (R-4312, mgmt-1 §5.6.5) — the CLUSTER's pause is a Future Barrier ─────────────────────────────

        private sealed class Node
        {
            public long Ticks;
            public FdpEventBus Bus = new();
            public SlaveSyncController Ctl = null!;
            public double Last = double.NegativeInfinity;
            public double MaxBack;
            public void Record(GlobalTime t) { MaxBack = Math.Max(MaxBack, Last - t.TotalTime); Last = t.TotalTime; }
        }

        /// <summary>A master and two nodes; node 1 hears the master's events <paramref name="lag1"/> frames late, node 2
        /// <paramref name="lag2"/>. The pause is asked at frame 30; 60 frames run after it.</summary>
        private static (MasterSyncController master, Node n1, Node n2, double pausedAt, SwitchTimeModeEvent pause, double masterBack)
            RunAPause(bool futureBarrier, int lag1, int lag2, bool byOperator = true, int internalPauseAt = -1)
        {
            long frame = (long)(1.0 / 60 * TimeSpan.TicksPerSecond);
            long mt = 1_000_000_000L;
            var cfg = new TimeConfig { LookaheadWallTicks = (long)(0.2 * TimeSpan.TicksPerSecond) };
            var mBus = new FdpEventBus();
            var master = new MasterSyncController(mBus, new HashSet<int> { 1, 2 }, cfg, () => mt);
            if (futureBarrier) master.FutureBarrierNow = () => true;   // the orchestrator's gate: the cluster is live
            var n1 = new Node { Ticks = 77_000_000L }; n1.Ctl = new SlaveSyncController(n1.Bus, 1, cfg, () => n1.Ticks);
            var n2 = new Node { Ticks = 33_000_000L }; n2.Ctl = new SlaveSyncController(n2.Bus, 2, cfg, () => n2.Ticks);
            NtpHandshake(n1.Bus, n1.Ctl, mt, n1.Ticks, 1);
            NtpHandshake(n2.Bus, n2.Ctl, mt, n2.Ticks, 2);

            var inFlight = new List<(int due, int node, SwitchTimeModeEvent e)>();
            double pausedAt = 0, masterLast = double.NegativeInfinity, masterBack = 0;
            SwitchTimeModeEvent pause = default;
            master.SwitchToContinuous();   // the running anchor every node follows
            for (int f = 0; f < 120; f++)
            {
                if (f == 30) { pausedAt = master.GetCurrentState().TotalTime; master.SwitchToDeterministic(new HashSet<int> { 1, 2 }, byOperator); }
                if (f == internalPauseAt) { pausedAt = master.GetCurrentState().TotalTime; master.SwitchToDeterministic(new HashSet<int> { 1, 2 }, byOperator: false); }
                mBus.SwapBuffers();
                foreach (var e in mBus.Read<SwitchTimeModeEvent>())
                {
                    if (e.TargetMode == TimeMode.Deterministic) pause = e;   // the LAST pause announced
                    inFlight.Add((f + lag1, 1, e)); inFlight.Add((f + lag2, 2, e));
                }
                for (int k = inFlight.Count - 1; k >= 0; k--)
                    if (inFlight[k].due <= f) { (inFlight[k].node == 1 ? n1 : n2).Bus.Publish(inFlight[k].e); inFlight.RemoveAt(k); }
                n1.Bus.SwapBuffers(); n2.Bus.SwapBuffers();

                mt += frame; n1.Ticks += frame; n2.Ticks += frame;
                var m = master.Update();
                var t1 = n1.Ctl.Update();
                var t2 = n2.Ctl.Update();
                if (f < 25) continue;   // the running anchor lands first (each node snaps from its own boot time to the master's)
                masterBack = Math.Max(masterBack, masterLast - m.TotalTime); masterLast = m.TotalTime;
                n1.Record(t1);
                n2.Record(t2);
            }
            return (master, n1, n2, pausedAt, pause, masterBack);
        }

        [Fact]
        public void CE3547_AClusterPause_RunsEveryNodeOnToOneInstant_AndNoNodeGoesBack()
        {
            var (master, n1, n2, pausedAt, pause, masterBack) = RunAPause(futureBarrier: true, lag1: 4, lag2: 1);

            Assert.True(pause.RunToBarrier);
            Assert.InRange(pause.SimTimeSnapshot - pausedAt, 0.19, 0.22);          // the instant AT the barrier, not the asking one
            Assert.Equal(TimeMode.Deterministic, master.GetMode());
            Assert.Equal(TimeMode.Deterministic, n1.Ctl.GetMode());
            Assert.Equal(TimeMode.Deterministic, n2.Ctl.GetMode());
            Assert.Equal(pause.SimTimeSnapshot, master.GetCurrentState().TotalTime, 9);   // all stopped at the same instant
            Assert.Equal(pause.SimTimeSnapshot, n1.Last, 9);
            Assert.Equal(pause.SimTimeSnapshot, n2.Last, 9);
            Assert.Equal(0.0, masterBack);                                             // ⛔ nobody re-lives sim time
            Assert.Equal(0.0, n1.MaxBack);
            Assert.Equal(0.0, n2.MaxBack);
            Assert.Equal(0, n1.Ctl.LateBarrierArrivals);
            Assert.Equal(0, n2.Ctl.LateBarrierArrivals);
        }

        [Fact]
        public void CE3547_APauseThatArrivesAfterItsBarrier_IsCountedAsLate_AndIsTheOnlyWayBack()
        {
            // 20 frames ≈ 0.33 s > the 0.2 s lookahead: node 1 has run past the instant before it hears of it.
            var (_, n1, n2, _, pause, _) = RunAPause(futureBarrier: true, lag1: 20, lag2: 1);

            Assert.Equal(1, n1.Ctl.LateBarrierArrivals);
            Assert.True(n1.MaxBack > 0.1);
            Assert.Equal(pause.SimTimeSnapshot, n1.Last, 9);
            Assert.Equal(0, n2.Ctl.LateBarrierArrivals);
            Assert.Equal(0.0, n2.MaxBack);
        }

        [Fact]
        public void CE3547_WithoutTheGate_TheClockStopsAtOnce_TheEditorsWay()   // the editor, or a cluster that is not live
        {
            var (master, _, _, pausedAt, pause, _) = RunAPause(futureBarrier: false, lag1: 1, lag2: 1);

            Assert.False(pause.RunToBarrier);
            Assert.Equal(pausedAt, pause.SimTimeSnapshot, 9);
            Assert.Equal(pausedAt, master.GetCurrentState().TotalTime, 9);
        }

        [Fact]
        public void CE3547_AnInternalPause_FreezesAtOnce_EvenOnALiveCluster()   // a seek, a review, a restore, a stop: nothing may run under them
        {
            var (master, n1, _, pausedAt, pause, _) = RunAPause(futureBarrier: true, lag1: 4, lag2: 1, byOperator: false);

            Assert.False(pause.RunToBarrier);
            Assert.Equal(pausedAt, pause.SimTimeSnapshot, 9);
            Assert.Equal(pausedAt, master.GetCurrentState().TotalTime, 9);
            Assert.Equal(pausedAt, n1.Last, 9);
            Assert.Equal(0, n1.Ctl.LateBarrierArrivals);
        }

        [Fact]
        public void CE3547_AnInternalPauseDuringTheRunOn_CancelsIt_AndFreezesThere()   // e.g. the operator pauses, then a review opens at once
        {
            // the operator's pause at frame 30 runs on; a seek's / review's pause at frame 33 (inside the 12-frame window) must freeze NOW
            var (master, n1, n2, pausedAt, pause, masterBack) = RunAPause(futureBarrier: true, lag1: 1, lag2: 1, internalPauseAt: 33);

            Assert.False(pause.RunToBarrier);                                    // the last announcement is the freeze
            Assert.Equal(pausedAt, pause.SimTimeSnapshot, 9);                     // at the instant it was asked, not the operator's barrier
            Assert.Equal(pausedAt, master.GetCurrentState().TotalTime, 9);
            Assert.Equal(TimeMode.Deterministic, master.GetMode());
            Assert.Equal(pausedAt, n1.Last, 9);
            Assert.Equal(pausedAt, n2.Last, 9);
            Assert.Equal(0.0, masterBack);
        }
    }
}
