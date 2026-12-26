using System;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Behavior.Devices;
using System.Linq;
using Fdp.Core;
using Xunit;
using System.Numerics;
using A = Fdp.Core.SimTransform;      // ⭐ CE-16024 — production, not a fixture
using B = Fdp.Core.SimVelocity;

namespace Fdp.Tests
{
    /// <summary>
    /// ⭐ <c>A-1</c> (CE-4436, the threaded-simulation analysis instruments) — the access tracer (<c>HROT_ACCESS_TRACE=1</c>, <see cref="AccessTrace"/>) is an
    /// instrument: with the switch OFF it must cost nothing. 📐 Every hook is <c>if (AccessTrace.On)</c> on a <c>static readonly bool</c>; the rail below runs
    /// a steady frame through every hooked world path — component read / RW / set / has / TryGet, singleton get / set / has (unmanaged and managed), a managed
    /// component, a query walk, the event bus publish / read / has, and a reader scope — and asserts 0 B allocated (R-2084).
    /// 🔴 Red-proof: an unconditional <c>AccessTrace.Scope</c> name concatenation in <c>Scope()</c> (the <c>On</c> guard removed) allocates a string per call ⇒ this fails.
    /// </summary>
    public class AccessTraceOffTests
    {
        // ⭐⭐ CE-16024 — PRODUCTION components, not fixtures, and this file mattered: its three ids were
        //   497 / 498 / 499 = RadarEmission / RadarSignature / RadarWarning, all LIVE.
        //   ⚠ 498 is the id that ACTUALLY DETONATED during this programme — ChangeCheckPos vs
        //   RadarSignature, invisible in two clean 6662-test runs and thrown only when a
        //   memory-pressured run perturbed the order (design §0). Same id, same bet, removed here too.
        //     DeviceParams(497)           -> DeviceParams        (managed record)
        //     SensorConfigPayload(498)  -> SensorConfigPayload (managed singleton)
        //     WeaponState(499)         -> WeaponState         (unmanaged singleton)
        //   ⚠ This is an ALLOCATION rail (0 B per steady frame) — re-run and still 0.
        [EventId(9971)] public struct TraceEvent { public int V; }

        private static bool SwitchOn => Environment.GetEnvironmentVariable("HROT_ACCESS_TRACE") == "1";

        [Fact]
        public void TheTracerIsOffByDefault()
        {
            if (SwitchOn) return;   // someone is tracing the suite on purpose
            Assert.False(AccessTrace.On);
        }

        /// <summary>Runs ONLY with <c>HROT_ACCESS_TRACE=1</c> (the switch is read once per process): counts land under the scope's context and reader, flow into a Parallel.For worker, and the JSON names them.</summary>
        [Fact]
        public void When_the_switch_is_on_accesses_are_counted_under_their_context_and_reader_even_in_a_parallel_worker()
        {
            if (!SwitchOn) return;
            var outFile = Environment.GetEnvironmentVariable("HROT_ACCESS_TRACE_OUT");
            Assert.False(string.IsNullOrEmpty(outFile));
            using var w = new EntityRepository();
            w.RegisterComponent<A>(); w.RegisterComponent<B>();
            var e = w.CreateEntity();
            w.AddComponent(e, new A { Position = new WorldPoint(1f, 0f, 0f) }); w.AddComponent(e, new B { Linear = new Vector3(1f, 0f, 0f) });
            using (AccessTrace.Scope("rail-reader", TraceContext.Tick))
            {
                _ = w.GetComponentRO<A>(e).Position.X;
                w.GetComponentRW<A>(e).Position.X = 2;
                System.Threading.Tasks.Parallel.For(0, 4, i => { float vx = w.GetComponentRO<B>(e).Linear.X; GC.KeepAlive(vx.ToString()); });   // a worker thread inherits the reader
            }
            AccessTrace.Dump();
            var json = System.IO.File.ReadAllText(outFile!);
            Assert.Contains("\"rail-reader\"", json);
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var readers = doc.RootElement.GetProperty("readers").EnumerateArray().Select(x => x.GetString()).ToList();
            int rid = readers.IndexOf("rail-reader");
            var kinds = doc.RootElement.GetProperty("kinds").EnumerateArray().Select(x => x.GetString()).ToList();
            long CountOf(string kind, string typeSuffix) => doc.RootElement.GetProperty("rows").EnumerateArray()
                .Where(r => r[0].GetInt32() == (int)TraceContext.Tick && r[2].GetInt32() == rid && kinds[r[1].GetInt32()] == kind && r[5].GetString()!.EndsWith(typeSuffix))
                .Sum(r => r[6].GetInt64());
            Assert.Equal(1, CountOf("Read", "SimTransform"));   // the read of A (SimTransform)
            Assert.Equal(1, CountOf("Write", "SimTransform"));
            Assert.Equal(4, CountOf("Read", "SimVelocity"));   // the four parallel reads, under the same reader
        }

        [Fact]
        public void A_steady_frame_through_every_hooked_path_allocates_nothing_when_the_switch_is_off()
        {
            if (SwitchOn) return;   // ON allocates by design
            using var w = new EntityRepository();
            w.RegisterComponent<A>(); w.RegisterComponent<B>(); w.RegisterManagedComponent<DeviceParams>();
            w.RegisterComponent<WeaponState>(); w.RegisterManagedComponent<SensorConfigPayload>();
            w.RegisterEvent<TraceEvent>();
            var e = w.CreateEntity();
            w.AddComponent(e, new A { Position = new WorldPoint(1f, 0f, 0f) }); w.AddComponent(e, new B { Linear = new Vector3(2f, 0f, 0f) });
            var managed = new DeviceParams { Json = "3" };
            w.SetManagedComponent(e, managed);
            w.SetSingletonUnmanaged(new WeaponState { Ammo = 1 });
            w.SetSingletonManaged(new SensorConfigPayload { Kind = "1" });
            var q = w.Query().With<A>().With<B>().Build();
            object reader = managed;

            double Frame()
            {
                double sum = 0;
                for (int i = 0; i < 50; i++)
                {
                    using (AccessTrace.Scope("rail: a reader", TraceContext.Tick))
                    using (AccessTrace.Scope(reader, "rail: "))
                    {
                        sum += w.GetComponentRO<A>(e).Position.X;
                        w.GetComponentRW<B>(e).Linear.X = i;
                        if (w.HasComponent<A>(e) && w.TryGetComponent<B>(e, out var b)) sum += b.Linear.X;
                        w.SetComponent(e, new A { Position = new WorldPoint(i, 0f, 0f) });
                        sum += w.GetSingletonUnmanaged<WeaponState>().Ammo;
                        w.SetSingletonUnmanaged(new WeaponState { Ammo = i });
                        if (w.HasSingletonManaged<SensorConfigPayload>()) sum += w.GetSingletonManaged<SensorConfigPayload>()!.Kind.Length;
                        sum += w.GetManagedComponent<DeviceParams>(e).Json.Length;
                        w.SetManagedComponent(e, managed);
                        foreach (var x in q) sum += x.Index;
                        sum += q.Count();
                        w.Bus.Publish(new TraceEvent { V = i });
                        sum += w.Bus.Read<TraceEvent>().Length;
                        if (w.Bus.HasEvent<TraceEvent>()) sum++;
                    }
                }
                return sum;
            }

            for (int i = 0; i < 3; i++) Frame();   // first-use work (JIT, stream creation) outside the window
            long before = GC.GetAllocatedBytesForCurrentThread();
            double s = Frame();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            GC.KeepAlive(s);
        }
    }
}
