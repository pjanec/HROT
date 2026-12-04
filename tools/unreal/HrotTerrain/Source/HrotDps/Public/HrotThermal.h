// CE-11084 — HROT's thermal model "hrot-thermal/1" run on the client (gateway DD-038 / T-089, the DPS client guide "Thermal"). The wire carries the
// model's NUMBERS (ThermalModel, once), the sun's forcing per UTC day (ThermalForcing), each type's heat parameters (ThermalType) and each unit's
// heat DRIVERS on change (HeatDrivers) - never a temperature (R-161). This file is a port of the gateway's reference port
// (tests/SimNetGateway.HrotHost.Tests/ThermalReferencePort.cs), proven against thermal-vectors-v1.json (HROT's own numbers, within 0.1 K) by the
// Hrot.Dps.Thermal rail. Floats where HROT uses floats. A model version this client does not know shows NO thermal (never a wrong one).
#pragma once

#include "CoreMinimal.h"

namespace HrotThermal
{
	inline const TCHAR* ModelVersionId = TEXT("hrot-thermal/1");
	constexpr int32 ClassCount = 14, PaintedMetal = 13, Snow = 12;
	constexpr int64 TicksPerSecond = 10000000, TicksPerDay = 864000000000LL;

	/** every named constant of ThermalModel (the same names in the IDL, the JSON vectors and here): X(name) */
#define HROT_THERMAL_CONSTANTS(X) \
	X(SunGainKPerWm2) X(NightCoolK) X(NightPinShare) X(WindDamping) X(RainFactor) X(AirAmplitudeMinK) X(AirAmplitudeClearExtraK) X(AirPeakHour) \
	X(NightBase) X(NightPerSinElevation) X(CoolBase) X(CoolLagShare) X(SnowMaxC) X(MaxOctas) X(CloudCutDepth) X(CloudCutExponent) X(SkyClearDropK) \
	X(SkyOvercastDropK) X(ClothingC) X(BodyRiseK) X(EngineRiseK) X(BarrelRiseK) X(FireC) X(CoreC) X(CorpseCoolPerSecond) X(FallbackReferenceSpeed) \
	X(FallbackWarmRate) X(FallbackCoolRate) X(MoveOffSpeed) X(GroundWarmUpSeconds) X(MarkRateNumerator) X(MarkWindRateShare) X(MarkPrecipRateFactor) \
	X(ColdAfterCarSeconds) X(ColdAfterTruckSeconds) X(ColdAfterDefaultSeconds) X(StandMarkK) X(BurnedMarkK) X(ImprintMarkK) X(StandCoolShare) \
	X(CloudRiseK) X(DecalRiseK) X(SmokeRiseK) X(DustRiseK) X(FlareTrailRiseK) X(SootRiseK) X(UnownedBodyRiseK) \
	X(GearRiseK) X(ExposedSkinC)

	struct FClass { int32 Id = 0; FString Name; float Absorption = 0, InertiaHours = 0, Emissivity = 1, Pin = 0; };
	struct FModel
	{
		bool bValid = false;   // the version is ours
		FString ModelVersion;
#define HROT_THERMAL_FIELD(N) double N = 0;
		HROT_THERMAL_CONSTANTS(HROT_THERMAL_FIELD)
#undef HROT_THERMAL_FIELD
		uint32 Extensions = 0;   // gateway T-090: the parts v1 carries beyond body / hot end / barrel - draw a part only when its bit is set
		TArray<FClass> Classes;
		TMap<FString, int32> Materials, Surfaces;   // material / terrain surface -> class id
		int32 ClassOfMaterial(const FString& M) const { const int32* C = Materials.Find(M); return C ? *C : 1; }   // unknown = concrete
		int32 ClassOfSurface(const FString& S) const { const int32* C = Surfaces.Find(S); return C ? *C : 6; }
	};

	/** the Weather fields the model reads (one area) */
	struct FWeather
	{
		float AirTemperatureC = 15, SunElevationDeg = 0, CloudOctasTotal = 0, CloudOctasAbove = 0, DiurnalPhase = 0, ThermalWindSpeedMps = 0, WindSpeedMps = 0, PrecipitationMmPerHour = 0;
		uint8 Precipitation = 0;   // PrecipitationKind: 0 None
		FVector3f SunDirectionEnu() const;   // from SunElevationDeg and SunAzimuthDeg (set SunAzimuthDeg)
		float SunAzimuthDeg = 0;
	};
	struct FForcing { int32 DayNumber = 0; float MeanWm2 = 0, AmpWm2 = 0, PeakSolarHour = 12, SolarOffsetHours = 0, DniWm2 = 0; };
	enum ESource : uint8 { SrcNone = 0, SrcOff = 1, SrcIdle = 2, SrcRunning = 3, SrcDead = 4, SrcStanding = 5, SrcMoving = 6 };
	struct FType { bool bHasPowerPlant = false; float IdleHeat = 0, RunningHeat = 0, WarmRatePerSecond = 0, CoolRatePerSecond = 0, ReferenceSpeed = 0; uint8 HotEnd = 0, PowerClass = 0; };
	struct FMount { float HeatAtLastShot = 0; double LastShotAt = -INFINITY; float CoolPerSecond = 0; };
	struct FDrivers { uint8 SourceState = 0; double Since = 0, MotionSince = -INFINITY, DiedAt = NAN; FMount Mount[4]; };
	struct FFireSpot { double Since = 0; float Seconds = 0, Intensity = 0; };
	enum EMarkKind : uint8 { MarkUnknown = 0, VehicleStand = 1, BurnedArea = 2, BodyImprint = 3 };
	enum EPowerClass : uint8 { PowerUnknown = 0, Car = 1, Truck = 2, Tank = 3, Aircraft = 4 };
	struct FMark { uint8 Kind = 0, PowerClass = 0; double LeftAt = 0; float EngineOnSeconds = 0; };

	/** one weather area at one time: per class the flat (horizontal) surface temperature, the sun's gain per unit of facing, the emissivity and the
	 *  apparent (what a camera reads) temperature; the sky; the air */
	struct FThermalScene
	{
		float FlatC[ClassCount] = {}, SunGainC[ClassCount] = {}, Emissivity[ClassCount] = {}, ApparentC[ClassCount] = {};
		float SkyC = 0, AirC = 0, SinEl = 0;
		float HullC() const { return ApparentC[PaintedMetal]; }
		/** a surface of class C with the unit normal N (ENU) under the sun direction S: what a camera reads */
		float Apparent(int32 C, const FVector3f& N, const FVector3f& S) const;
	};

	/** the UTC time of day in hours of a simulation time (the session's scenario start, ticks) */
	HROTDPS_API double UtcHourOfDay(int64 ScenarioStartUtcTicks, double SimTime);
	/** the UTC day number (DateTime.Date.Ticks / TicksPerDay) - the forcing held must be this day's */
	HROTDPS_API int32 UtcDayNumber(int64 ScenarioStartUtcTicks, double SimTime);
	HROTDPS_API FThermalScene Classes(const FModel& M, const FWeather& W, const FForcing& F, int64 ScenarioStartUtcTicks, double SimTime);

	HROTDPS_API float LoadSpeed(const FModel& M, const FType& T, const FDrivers& D, float Speed);
	HROTDPS_API float SourceHeat(const FModel& M, const FType& T, const FDrivers& D, float Speed, double Now);
	HROTDPS_API float BarrelAt(const FMount& B, double Now);
	HROTDPS_API float Fire(const TArray<FFireSpot>& Spots, double Now);
	/** ThermalModel.Extensions bits (gateway T-090, HROT CE-11086/11087): 1 = running gear (wheels / tracks at Gear), 2 = exposed skin (head / hands at Skin) */
	constexpr uint32 ExtRunningGear = 1u, ExtExposedSkin = 2u;
	/** an engine's running gear 0..1: driving warms it by the load since it started moving, stopped it cools since it stopped; never moved = cold; a body = 0 */
	HROTDPS_API float GearHeat(const FModel& M, const FType& T, const FDrivers& D, float Speed, double Now);
	struct FUnitC { float Body = 0, HotEnd = 0, Barrel = 0, Gear = 0, Skin = 0; };
	/** a unit's body, hot end, barrel, running gear and exposed skin (deg C); Speed = the HORIZONTAL length of EntityState.LinearVelocity */
	HROTDPS_API FUnitC Unit(const FModel& M, const FType& T, const FDrivers& D, float Speed, double Now, const TArray<FFireSpot>& Fire, const FThermalScene& S);

	/** a ground mark's warmth 0..1 and its rise (K) over the ground; W = the GLOBAL weather */
	HROTDPS_API float MarkWarmth(const FModel& M, const FMark& K, double Now, const FWeather& W);
	HROTDPS_API float MarkRiseK(const FModel& M, const FMark& K, double Now, const FWeather& W);
}
