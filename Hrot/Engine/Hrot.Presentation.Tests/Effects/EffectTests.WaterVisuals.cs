using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Hrot.UI.Common.Effects;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Effects;

/// <summary>
/// ⭐⭐ <c>CE-3901</c> look (flame weapons §9.7, NOTE_Backend_To_Ui_Water_Stream_And_Fire_Crew; mockup <c>docs/UX/water-visuals.svg</c>) — the water stream of the flame
/// visuals' STATE source: the SIMULATION'S landing, its arc, the splash, the steam, a doused fire fading, 0 B steady; and the two new types' looks. The GL frame:
/// <c>FlameVisualsFrameRail.Water_…</c>. 🔴 Red-proofs: see each test.
/// </summary>
public sealed partial class EffectTests
{
    private static (EntityRepository World, ITkbDatabase Tkb, EffectLayer Layer, Entity Fireman) WaterWorld(Vector3 at, Vector3 aim)
    {
        var (world, tkb, layer) = FlameWorld();
        var man = Unit(world, TkbEntityTypes.Civilian_Firefighter, at);
        world.AddComponent(man, new WeaponPosture { Kind = WeaponPostureKind.Aimed, Target = Entity.Null, Point = aim, ActiveMount = 0 });
        world.AddComponent(man, new WeaponAmmo { Count = 1, LastShotAt0 = 100.0, BurstStartedAt0 = 99.0 });
        return (world, tkb, layer, man);
    }

    /// <summary>⭐ V-1 — a lit hose is ONE water item: from the nozzle (<c>FlameJets.Origin</c>) to where the SIMULATION says it lands (the <c>FireDouseEvent</c> the
    /// water system publishes), far beyond reach it falls short; its droplets fly the sim's own arc; its splash is the munition's radius; out ⇒ nothing.
    /// 🔴 Red-proof: the look aims straight at the aim point (no trace) ⇒ the landing differs from the sim's.</summary>
    [Theory]
    [InlineData(12f)]
    [InlineData(200f)]   // beyond a hose's reach: it falls short
    public void Water_V1_TheStreamLandsWhereTheSimulationSays_AndItsDropletsFlyTheArc(float away)
    {
        var (world, _, layer, man) = WaterWorld(Vector3.Zero, new Vector3(away, 3f, 0.5f));
        world.RegisterEvent<FireDouseEvent>();
        At(world, 100.1);
        new LiquidStreamSystem().Execute(world, 0.1f);   // ⭐ CE-3909 — the muscle traces the stream once; the water system and the look read it
        new WaterJetSystem().Execute(world, 0.1f);
        world.Bus.SwapBuffers();
        var events = world.ReadEvents<FireDouseEvent>();
        Assert.Equal(1, events.Length);
        var e = events[0];

        var water = Assert.Single(State(layer), r => r.Look.Kind == EffectKind.WaterStream);
        Assert.Equal(e.X, water.Toward.X, 3); Assert.Equal(e.Y, water.Toward.Y, 3); Assert.Equal(e.Z, water.Toward.Z, 3);
        Assert.Equal(e.Radius, water.Splash, 4);
        Assert.Equal(1.1f, water.Age, 3);
        Assert.True(water.FlightSeconds > 0f);
        var puffs = EffectLayer.Puffs(water);
        Assert.Equal(EffectLayer.WaterPuffs + EffectLayer.SplashPuffs, puffs.Count);
        for (int i = 0; i < EffectLayer.WaterPuffs; i++)
        {
            float best = float.MaxValue;
            for (int k = 0; k <= 200; k++) best = MathF.Min(best, Vector3.Distance(puffs[i].At, StreamArc.Point(water.At, water.Velocity, water.FlightSeconds * k / 200f)));
            Assert.True(best < 0.45f, $"droplet {i} left the arc: {best}");
        }
        for (int i = EffectLayer.WaterPuffs; i < puffs.Count; i++)
            Assert.True(Vector2.Distance(new(puffs[i].At.X, puffs[i].At.Y), new(water.Toward.X, water.Toward.Y)) <= water.Splash + 0.01f, "the spray stays in the splash");
        // the core is the arc's own pieces, joined, from the nozzle to the landing
        EffectLayer.WaterPiece(water, 0, out var from, out var first);
        EffectLayer.WaterPiece(water, EffectLayer.WaterCorePieces - 1, out _, out var to);
        Assert.Equal(water.At, from);
        Assert.True(Vector3.Distance(to, water.Toward) < 0.05f, $"the core ends where it lands: {to} vs {water.Toward}");
        Assert.True(first != from);
        _ = man;

        At(world, 100.0 + FlameJets.LitSeconds + 0.01);
        Assert.DoesNotContain(State(layer), r => r.Look.Kind == EffectKind.WaterStream);
    }

    /// <summary>⭐ V-2 — the trace is cached: it is taken again when the aim moves, and a flame jet never appears as water. 🔴 Red-proof: the cache keyed on nothing ⇒
    /// the old landing stays.</summary>
    [Fact]
    public void Water_V2_AMovedAim_IsTracedAgain()
    {
        var (world, _, layer, man) = WaterWorld(Vector3.Zero, new Vector3(12f, 0f, 0.5f));
        At(world, 100.1);
        var before = Assert.Single(State(layer), r => r.Look.Kind == EffectKind.WaterStream).Toward;
        world.SetComponent(man, new WeaponPosture { Kind = WeaponPostureKind.Aimed, Target = Entity.Null, Point = new Vector3(0f, 14f, 0.5f), ActiveMount = 0 });
        var after = Assert.Single(State(layer), r => r.Look.Kind == EffectKind.WaterStream).Toward;
        Assert.True(after.Y > 10f && before.X > 8f, $"{before} then {after}");
        Flamer(world, new Vector3(50f, 0f, 0f), lastShot: 100.0, burstStart: 99.0, point: new Vector3(60f, 0f, 0f));
        Assert.Single(State(layer), r => r.Look.Kind == EffectKind.WaterStream);
        Assert.Single(State(layer), r => r.Look.Kind == EffectKind.FlameJet);
    }

    /// <summary>⭐ V-4 — steam rises over a burning spot the water reaches, as strong as the spot; a spot out of reach, or out, has none. 🔴 Red-proof: every spot steams
    /// (the reach test dropped) ⇒ the far spot steams too.</summary>
    [Fact]
    public void Water_V4_SteamRisesOverTheSpotsTheWaterReaches()
    {
        var (world, _, layer, _) = WaterWorld(Vector3.Zero, new Vector3(12f, 0f, 0f));
        Holder(world, new Vector3(12f, 0f, 0f), 0f, Spots((0f, 0f, 0f, 2f, 0.0, 600f, 0.6f), (40f, 0f, 0f, 2f, 0.0, 600f, 1f), (0f, 1f, 0f, 2f, 0.0, 5f, 1f)));
        At(world, 100.1);
        var items = State(layer);
        var steam = Assert.Single(items, r => r.Look.Kind == EffectKind.Smoke && r.Colour.R == EffectLayer.SteamColour.R && r.Colour.G == EffectLayer.SteamColour.G);
        Assert.Equal(12f, steam.At.X, 3);
        Assert.Equal(0.8f * 0.6f, steam.Opacity, 3);
        world.RegisterEvent<FireDouseEvent>();
        At(world, 101.0);                                                  // the stream is out ⇒ no water, no steam
        Assert.DoesNotContain(State(layer), r => r.Look.Kind == EffectKind.Smoke && r.Colour.R == EffectLayer.SteamColour.R);
    }

    /// <summary>⭐ V-5 — a doused fire fades: the flames' and the smoke's alpha follow <c>FireSpot.Intensity</c> (a quarter of the heat, about a quarter of the alpha).
    /// 🔴 Red-proof: <c>AddSpot</c> ignores the intensity ⇒ the two draw alike.</summary>
    [Fact]
    public void Water_V5_ADousedSpot_FadesWithItsIntensity()
    {
        var (world, _, layer) = FlameWorld();
        var holder = Holder(world, new Vector3(10f, 0f, 0f), 0f, Spots((0f, 0f, 0f, 3f, 0.0, 600f, 1f)));
        At(world, 10.0);
        float Alpha(EffectKind kind) => State(layer).Where(r => r.Look.Kind == kind).Sum(r => EffectLayer.Puffs(r).Sum(p => (float)p.Colour.A));
        float fullFlame = Alpha(EffectKind.Fire), fullSmoke = Alpha(EffectKind.Smoke);
        world.SetComponent(holder, Spots((0f, 0f, 0f, 3f, 0.0, 600f, 0.25f)));
        Assert.InRange(Alpha(EffectKind.Fire) / fullFlame, 0.2f, 0.3f);
        Assert.InRange(Alpha(EffectKind.Smoke) / fullSmoke, 0.2f, 0.3f);
    }

    /// <summary>⭐ A-2 (R-2084) — a steady frame with a lit hose, its splash and steam allocates NOTHING (the trace is cached). 🔴 Red-proof: the trace taken every frame.</summary>
    [Fact]
    public void Water_A2_ASteadyFrame_AllocatesNothing()
    {
        var (world, _, layer, _) = WaterWorld(Vector3.Zero, new Vector3(12f, 0f, 0f));
        Holder(world, new Vector3(12f, 0f, 0f), 0f, Spots((0f, 0f, 0f, 2f, 0.0, 600f, 0.6f)));
        // a terrain, and a new world version every frame: a trace taken again would build the sight service again (as in a running game)
        world.SetSingletonManaged(Map3D.Map3DTests.TestTown());
        var list = new List<EffectLayer.Resolved>(32);
        var puffs = new List<EffectLayer.Puff>(128);
        void Frame()
        {
            world.Tick();
            list.Clear();
            layer.ResolveStateInto(list);
            EffectLayer.SortForDraw(list);
            for (int i = 0; i < list.Count; i++)
            {
                EffectLayer.PuffsInto(list[i], puffs);
                if (list[i].Look.Kind == EffectKind.WaterStream)
                    for (int k = 0; k < EffectLayer.WaterCorePieces; k++) EffectLayer.WaterPiece(list[i], k, out _, out _);
            }
        }
        At(world, 100.1); Frame(); Frame();
        Assert.Contains(list, r => r.Look.Kind == EffectKind.WaterStream);
        At(world, 100.2);
        long bytes = Hrot.Editor.UiFrameRail.UiFrameHarness.LeastOfThreeWindows(() =>
        {
            long b = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) Frame();
            return System.GC.GetAllocatedBytesForCurrentThread() - b;
        });
        Assert.Equal(0L, bytes);
    }

    /// <summary>⭐ V-6 / V-7 — the two new types: the firefighter wears the turnout outfit, holds a hose nozzle (no toy / less-lethal band), the engine is drawn with its
    /// own kit, red. 🔴 Red-proof: <c>KitOf</c> takes a style only for a wheeled car ⇒ the engine is the utility pickup.</summary>
    [Fact]
    public void Water_V6_TheFirefighterAndTheFireEngine_HaveTheirLooks()
    {
        var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
        var man = tkb.GetByType(TkbEntityTypes.Civilian_Firefighter);
        var outfit = man.GetDescriptor<OutfitDto>();
        Assert.Same(OutfitCatalog.Firefighter, outfit);
        var dressed = Outfits.For(7, TkbEntityTypes.Civilian_Firefighter, false, false, null, Fdp.Core.ForceId.Neutral,
                                                   wardrobe: Wardrobe.Of(outfit!));
        static uint Rgb(string hex) => uint.Parse(hex.TrimStart('#'), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
        static uint Of(Hrot.Look.Rgba c) => (uint)(c.R << 16 | c.G << 8 | c.B);   // the outfit's cloth, RGB
        Assert.Equal(Rgb(OutfitCatalog.FireCoat), Of(dressed.Top));
        Assert.Equal(OutfitOver.HiVisVest, dressed.OverKind);
        Assert.Equal(Rgb(OutfitCatalog.FireVest), Of(dressed.OverColour));
        Assert.Equal(Rgb(OutfitCatalog.FireCap), Of(dressed.HeadCloth));

        var mount = man.GetDescriptor<WeaponSuiteDto>()!.Mounts[0];
        Assert.Equal(HeldLook.Hose, HeldWeapons.LookOf(tkb, mount));
        var (world, _) = World();
        Assert.Equal(HeldMarking.None, HeldWeapons.MarkingOf(world, mount));

        var engine = EntityBodyLayer3D.Resolve(tkb.GetByType(TkbEntityTypes.Truck_FireEngine));
        Assert.Equal(CarBodyStyle.FireEngine, engine.Style);
        Assert.Same(CarKits.FireEngine, EntityBodyLayer3D.KitOf(engine));
        Assert.True(engine.TypeColoured && engine.Colour.R > 150 && engine.Colour.G < 80, $"red: {engine.Colour}");
        // its roof monitor stands at the TKB's pivot and its barrel ends at the muzzle the water leaves from
        var (parts, pivots) = KitFromTkb.For(CarKits.FireEngine, tkb.GetByType(TkbEntityTypes.Truck_FireEngine), engine.Size);
        var barrel = parts.Single(p => p.Role == PartRole.Gun);
        Assert.Equal(2.6f / engine.Size.Z, pivots.GunTrunnionXZ.Y, 2);   // ⭐ CE-3908 (backend, a cross-lane edit) — the monitor on the IG's cab-roof post (0.98, 0, 2.6), ⛔ was 3.4 on the 9.5 m box
        Assert.True(barrel.Extent.X > 0.02f && barrel.Centre.Z > 0.85f, $"the barrel on the roof: {barrel.Centre} {barrel.Extent}");   // ⭐ CE-3908 — on the CAB roof (2.6 of the 2.89 box: the hose rack stands higher), ⛔ was > 0.95 on the old box

        // the firefighter is no soldier, and holds his nozzle all the same
        var person = EntityBodyLayer3D.Resolve(man);
        Assert.False(person.Soldier);
        Assert.True(person.Hose);
        var figure = BlockFigure.Parts(StanceId.Standing, false, WeaponPostureKind.Ready, WeaponPostureKind.Ready, 1f);
        var held = BlockFigure.Held(figure, HeldLook.Hose, WeaponPostureKind.Ready);
        Assert.Equal(figure.Length + 1, held.Length);
        Assert.Equal(PartShape.Cylinder, held[^1].Shape);
    }
}
