using System.Reflection;
using System.Text.Json;
using Fdp.Core.Serialization;
using Fdp.Toolkit.Tkb.Attributes;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tkb.Tests.Domain
{
    public class TkbDtosTests
    {
        // ---- TkbMasterDto deserialization ----

        [Fact]
        public void TkbMasterDto_DeserializesFromJson()
        {
            const string json = """{ "CustomName": "M1 Abrams", "DisType": "1.1.225.1.1.1.0" }""";

            var dto = JsonSerializer.Deserialize<TkbMasterDto>(json, FdpJsonOptionsRegistry.DefaultRelaxed);

            Assert.NotNull(dto);
            Assert.Equal("M1 Abrams", dto!.CustomName);
            Assert.Equal("1.1.225.1.1.1.0", dto.DisType);
        }

        // ---- VehicleParametersDto deserialization ----

        [Fact]
        public void VehicleParametersDto_DeserializesFromJson()
        {
            const string json = """
                {
                    "Mass": 61000.0, "Length": 7.93, "Width": 3.66,
                    "MaxSpeedFwd": 20.0, "MaxSpeedRev": 12.0, "MaxAccel": 2.5
                }
                """;

            var dto = JsonSerializer.Deserialize<VehicleParametersDto>(json, FdpJsonOptionsRegistry.DefaultRelaxed);

            Assert.NotNull(dto);
            Assert.Equal(61000.0f, dto!.Mass);
            Assert.Equal(7.93f, dto.Length);
            Assert.Equal(3.66f, dto.Width);
            Assert.Equal(20.0f, dto.MaxSpeedFwd);
            Assert.Equal(12.0f, dto.MaxSpeedRev);
            Assert.Equal(2.5f, dto.MaxAccel);
        }

        // ---- WeaponCapabilitiesDto deserialization ----

        [Fact]
        public void WeaponCapabilitiesDto_DeserializesFromJson()
        {
            const string json = """{ "EffectiveRange": 3000.0, "RateOfFire": 6.0, "MagazineCapacity": 40 }""";

            var dto = JsonSerializer.Deserialize<WeaponCapabilitiesDto>(json, FdpJsonOptionsRegistry.DefaultRelaxed);

            Assert.NotNull(dto);
            Assert.Equal(3000.0f, dto!.EffectiveRange);
            Assert.Equal(6.0f, dto.RateOfFire);
            Assert.Equal(40, dto.MagazineCapacity);
        }

        // ---- AmmoWeaponBallisticsDto deserialization ----

        [Fact]
        public void AmmoWeaponBallisticsDto_DeserializesFromJson()
        {
            const string json = """{ "WeaponGuid": 2001, "MuzzleSpeed": 1500.0, "Damage": 600.0 }""";

            var dto = JsonSerializer.Deserialize<AmmoWeaponBallisticsDto>(json, FdpJsonOptionsRegistry.DefaultRelaxed);

            Assert.NotNull(dto);
            Assert.Equal(2001L, dto!.WeaponGuid);
            Assert.Equal(1500.0f, dto.MuzzleSpeed);
            Assert.Equal(600.0f, dto.Damage);
        }

        // ---- Attribute presence checks via reflection ----

        [Fact]
        public void TkbMasterDto_CarriesTkbDescriptorAttribute()
        {
            var attr = typeof(TkbMasterDto).GetCustomAttribute<TkbDescriptorAttribute>();
            Assert.NotNull(attr);
            Assert.Equal("TkbMaster", attr!.HierarchicalName);
        }

        [Fact]
        public void VehicleParametersDto_CarriesTkbDescriptorAttribute()
        {
            var attr = typeof(VehicleParametersDto).GetCustomAttribute<TkbDescriptorAttribute>();
            Assert.NotNull(attr);
            Assert.Equal("Gen.VehicleParameters", attr!.HierarchicalName);
        }

        [Fact]
        public void WeaponCapabilitiesDto_CarriesTkbDescriptorAttribute()
        {
            var attr = typeof(WeaponCapabilitiesDto).GetCustomAttribute<TkbDescriptorAttribute>();
            Assert.NotNull(attr);
            Assert.Equal("Gen.WeaponCapabilities", attr!.HierarchicalName);
        }

        [Fact]
        public void AmmoWeaponBallisticsDto_CarriesTkbDescriptorAttribute()
        {
            var attr = typeof(AmmoWeaponBallisticsDto).GetCustomAttribute<TkbDescriptorAttribute>();
            Assert.NotNull(attr);
            Assert.Equal("Gen.AmmoWeaponBallistics", attr!.HierarchicalName);
        }

        [Fact]
        public void AmmoWeaponBallisticsDto_WeaponGuidProperty_CarriesWeaponRefAttribute()
        {
            var prop = typeof(AmmoWeaponBallisticsDto).GetProperty(nameof(AmmoWeaponBallisticsDto.WeaponGuid))!;
            var attr = prop.GetCustomAttribute<WeaponRefAttribute>();
            Assert.NotNull(attr);
        }

        /// <summary>⭐ M1/M2/M3 (DESIGN_Armour_Hit_Model §2) — the five new platform fields and the warhead's Tandem: present, default
        /// 0 / false ("absent" — the reader falls back to the kinetic / rear value), and they round-trip through JSON.</summary>
        [Fact]
        public void M2_ThePlatformArmourColumns_AndTheTandemFlag_DefaultAbsent_AndRoundTrip()
        {
            var empty = new CombatPlatformDefDto();
            Assert.Equal(0f, empty.ArmorTop);
            Assert.Equal(0f, empty.ArmorFrontCe + empty.ArmorSideCe + empty.ArmorRearCe + empty.ArmorTopCe);
            Assert.False(new WarheadDto().Tandem);

            var p = new CombatPlatformDefDto { ArmorTop = 40, ArmorFrontCe = 800, ArmorSideCe = 400, ArmorRearCe = 200, ArmorTopCe = 60 };
            var o = FdpJsonOptionsRegistry.DefaultRelaxed;
            var back = JsonSerializer.Deserialize<CombatPlatformDefDto>(JsonSerializer.Serialize(p, o), o);
            Assert.Equal(p, back);
            var w = new WarheadDto { Kind = WarheadKind.ShapedCharge, Tandem = true };
            Assert.Equal(w, JsonSerializer.Deserialize<WarheadDto>(JsonSerializer.Serialize(w, o), o));
        }

        /// <summary>⭐ <c>CE-3926</c> — a flamethrower warhead keeps its jet REACH through JSON (a stray <c>[JsonIgnore]</c> dropped it), and the derived
        /// <c>HasAreaEffect</c> is never written. 🔴 Red-proof: the attribute back on <c>FlameRangeM</c> ⇒ the reach reads 0.</summary>
        [Fact]
        public void CE3926_AFlameWarhead_KeepsItsJetReach_ThroughJson()
        {
            var o = FdpJsonOptionsRegistry.DefaultRelaxed;
            var w = new WarheadDto { Kind = WarheadKind.Incendiary, FlameRangeM = 40f, FlameHalfAngleDeg = 8f, BlastInjuryRadiusM = 2f };
            string json = JsonSerializer.Serialize(w, o);
            Assert.Equal(40f, JsonSerializer.Deserialize<WarheadDto>(json, o)!.FlameRangeM);
            Assert.DoesNotContain("HasAreaEffect", json, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>⭐ Weapon systems WS-1 (R-2016, DESIGN_Weapon_Systems §5) — <c>Gen.WeaponSystem</c> and the station seat's fields (with
        /// W-I's <c>StartWith</c>) round-trip through JSON; a plain seat keeps its old meaning (no station fields, operated by the host).</summary>
        [Fact]
        public void WS1_TheWeaponSystemDescriptor_AndTheStationSeatFields_RoundTrip()
        {
            Assert.Equal("Gen.WeaponSystem", typeof(WeaponSystemDto).GetCustomAttribute<TkbDescriptorAttribute>()!.HierarchicalName);
            var o = FdpJsonOptionsRegistry.DefaultRelaxed;
            var ws = new WeaponSystemDto
            {
                NeedsOperator = false, Portable = WeaponPortability.TwoMan, CarrySpeedFactor = 0.5f, FireWhileCarried = true,
                DeploySeconds = 12f, PackSeconds = 8f, MountKinds = MountKinds.Ground | MountKinds.Pintle,
            };
            Assert.Equal(ws, JsonSerializer.Deserialize<WeaponSystemDto>(JsonSerializer.Serialize(ws, o), o));

            var station = new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Pintle, OperatedBy = 1, NeedsGunner = true,
                TraverseMinDeg = -120f, TraverseMaxDeg = 120f, ElevationMinDeg = -10f, ElevationMaxDeg = 60f, StartWith = 3001L,
                X = -1.5f, Z = 1.2f, FacingDegrees = 180f,
            };
            Assert.Equal(station, JsonSerializer.Deserialize<SeatDto>(JsonSerializer.Serialize(station, o), o));

            var plain = new SeatDto();
            Assert.Equal((MountKinds.None, -1, false, (float?)null, 0L), (plain.Accepts, plain.OperatedBy, plain.NeedsGunner, plain.TraverseMinDeg, plain.StartWith));
        }

        // ---- Negative: no ECS base class or MessagePackObject ----

        [Fact]
        public void NoDtoType_InheritsFromEcsOrUsesMessagePackObject()
        {
            var dtoTypes = new[]
            {
                typeof(TkbMasterDto),
                typeof(VehicleParametersDto),
                typeof(WeaponCapabilitiesDto),
                typeof(AmmoWeaponBallisticsDto),
            };

            foreach (var t in dtoTypes)
            {
                // Must not inherit from anything other than object/record base
                Assert.True(
                    t.BaseType == typeof(object) || (t.BaseType != null && t.BaseType.Name == "TkbMasterDto"),
                    $"{t.Name} must not inherit from an ECS base class.");

                // Must not have MessagePackObjectAttribute
                var allAttrs = t.GetCustomAttributes(inherit: false);
                foreach (var a in allAttrs)
                    Assert.False(
                        a.GetType().Name == "MessagePackObjectAttribute",
                        $"{t.Name} must not carry [MessagePackObject].");
            }
        }
    }
}
