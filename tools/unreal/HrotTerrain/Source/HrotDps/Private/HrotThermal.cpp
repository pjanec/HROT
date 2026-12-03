// CE-11084 — see HrotThermal.h (a line-for-line port of the gateway's ThermalReferencePort.cs; the formulas are the DPS client guide's "Thermal")
#include "HrotThermal.h"

namespace HrotThermal
{
	FVector3f FWeather::SunDirectionEnu() const
	{
		// azimuth clockwise from north, elevation up -> ENU (x east, y north, z up)
		const float El = FMath::DegreesToRadians(SunElevationDeg), Az = FMath::DegreesToRadians(SunAzimuthDeg);
		return FVector3f(FMath::Cos(El) * FMath::Sin(Az), FMath::Cos(El) * FMath::Cos(Az), FMath::Sin(El));
	}

	float FThermalScene::Apparent(int32 C, const FVector3f& N, const FVector3f& S) const
	{
		if (C < 0 || C >= ClassCount) C = 1;
		const float T = FlatC[C] + SunGainC[C] * (FMath::Max(0.f, FVector3f::DotProduct(N, S)) - SinEl);
		return Emissivity[C] * T + (1.f - Emissivity[C]) * SkyC;
	}

	static int64 UtcTicks(int64 Start, double SimTime) { return Start + int64(FMath::RoundToDouble(SimTime * double(TicksPerSecond))); }

	double UtcHourOfDay(int64 Start, double SimTime)
	{
		int64 InDay = UtcTicks(Start, SimTime) % TicksPerDay;
		if (InDay < 0) InDay += TicksPerDay;
		return double(InDay) / (double(TicksPerSecond) * 3600.0);
	}

	int32 UtcDayNumber(int64 Start, double SimTime) { return int32(UtcTicks(Start, SimTime) / TicksPerDay); }

	FThermalScene Classes(const FModel& M, const FWeather& W, const FForcing& F, int64 Start, double SimTime)
	{
		FThermalScene S;
		const float MaxOctas = float(M.MaxOctas);
		const float Octas = FMath::Clamp(W.CloudOctasTotal, 0.f, MaxOctas);
		const float Cover = Octas / MaxOctas;
		const float Cut = 1.f - float(M.CloudCutDepth) * FMath::Pow(FMath::Clamp(W.CloudOctasAbove / MaxOctas, 0.f, 1.f), float(M.CloudCutExponent));
		const float Amp = float(M.AirAmplitudeMinK) + float(M.AirAmplitudeClearExtraK) * (1.f - Cover);
		const float Mean = W.AirTemperatureC - Amp * W.DiurnalPhase;
		double Hd = FMath::Fmod(UtcHourOfDay(Start, SimTime) + double(F.SolarOffsetHours), 24.0);
		if (Hd < 0) Hd += 24.0;
		const float H = float(Hd);
		const float AirNow = W.AirTemperatureC;
		const float Omega = 2.f * PI / 24.f;
		const float SinEl = FMath::Sin(float(double(W.SunElevationDeg) * UE_DOUBLE_PI / 180.0));
		const float Night = FMath::Clamp(float(M.NightBase) - SinEl * float(M.NightPerSinElevation), 0.f, 1.f);
		const float WindK = 1.f / (1.f + float(M.WindDamping) * W.ThermalWindSpeedMps);
		const float RainK = W.Precipitation != 0 ? float(M.RainFactor) : 1.f;
		const float MeanW = F.MeanWm2 * Cut, AmpW = F.AmpWm2 * Cut, DniW = F.DniWm2 * Cut;
		const float Dni = SinEl > 0.f ? DniW * (Cut > 0.f ? 1.f : 0.f) : 0.f;
		S.SkyC = AirNow - float(M.SkyClearDropK) * (1.f - Cover) - float(M.SkyOvercastDropK) * Cover;
		S.AirC = AirNow; S.SinEl = SinEl;
		for (const FClass& C : M.Classes)
		{
			const int32 I = C.Id;
			if (I < 0 || I >= ClassCount) continue;
			const float Wt = Omega * C.InertiaHours;
			const float A = 1.f / FMath::Sqrt(1.f + Wt * Wt), Phi = FMath::Atan(Wt);
			const float AirLag = Mean + A * Amp * FMath::Cos(Omega * (H - float(M.AirPeakHour)) - Phi);
			float Sun = MeanW + A * AmpW * FMath::Cos(Omega * (H - F.PeakSolarHour) - Phi);
			Sun = FMath::Max(Sun, MeanW * (1.f - A));
			const float Warm = AirLag + C.Absorption * float(M.SunGainKPerWm2) * Sun - AirNow;
			const float Cool = float(M.NightCoolK) * (1.f - Cover) * C.Emissivity * (float(M.CoolBase) + float(M.CoolLagShare) * A) * Night;
			const float Departure = (Warm * (1.f - C.Pin) - Cool * (1.f - float(M.NightPinShare) * C.Pin)) * WindK * RainK;
			float T = AirNow + Departure;
			if (I == Snow) T = FMath::Min(T, float(M.SnowMaxC));
			S.FlatC[I] = T;
			S.SunGainC[I] = C.Absorption * float(M.SunGainKPerWm2) * Dni * A * WindK * RainK * (1.f - C.Pin);
			S.Emissivity[I] = C.Emissivity;
			S.ApparentC[I] = C.Emissivity * T + (1.f - C.Emissivity) * S.SkyC;
		}
		return S;
	}

	// ---- units ----

	static float WarmF(double T, double Rate) { return T <= 0.0 || FMath::IsNaN(T) ? 0.f : float(1.0 - FMath::Exp(-T * Rate)); }
	static float CoolF(double T, double Rate) { return FMath::IsNaN(T) ? 0.f : T <= 0.0 ? 1.f : float(FMath::Exp(-T * Rate)); }
	static bool IsEngine(uint8 S) { return S == SrcOff || S == SrcIdle || S == SrcRunning || S == SrcDead; }

	float LoadSpeed(const FModel& M, const FType& T, const FDrivers& D, float Speed)
	{
		if (Speed < float(M.MoveOffSpeed) && (D.SourceState == SrcRunning || D.SourceState == SrcMoving))
			return T.ReferenceSpeed > 0.f ? T.ReferenceSpeed : float(M.FallbackReferenceSpeed);
		return Speed;
	}

	float SourceHeat(const FModel& M, const FType& T, const FDrivers& D, float Speed, double Now)
	{
		const float IdleH = T.IdleHeat, RunH = T.RunningHeat;
		const float Ref = T.ReferenceSpeed > 0.f ? T.ReferenceSpeed : float(M.FallbackReferenceSpeed);
		const float Load = FMath::Clamp(Speed / Ref, 0.f, 1.f);
		const double WarmRate = T.WarmRatePerSecond > 0.f ? double(T.WarmRatePerSecond) : M.FallbackWarmRate;
		const double CoolRate = T.CoolRatePerSecond > 0.f ? double(T.CoolRatePerSecond) : M.FallbackCoolRate;
		const double Since = Now - D.Since, Motion = Now - D.MotionSince;
		float Heat = 0.f;
		switch (D.SourceState)
		{
		case SrcOff: case SrcDead: Heat = IdleH * CoolF(Since, CoolRate); break;
		case SrcIdle: Heat = FMath::Max(IdleH * WarmF(Since, WarmRate), RunH * CoolF(Motion, CoolRate)); break;
		case SrcRunning: Heat = (IdleH + (RunH - IdleH) * Load) * WarmF(Since, WarmRate); break;
		case SrcStanding: Heat = FMath::Max(IdleH, RunH * CoolF(Motion, CoolRate)); break;
		case SrcMoving: Heat = IdleH + (RunH - IdleH) * Load * WarmF(Motion, WarmRate); break;
		default: Heat = 0.f; break;
		}
		if (!IsEngine(D.SourceState) && !FMath::IsNaN(D.DiedAt)) Heat *= CoolF(Now - D.DiedAt, M.CorpseCoolPerSecond);
		return FMath::Clamp(Heat, 0.f, 1.f);
	}

	float GearHeat(const FModel& M, const FType& T, const FDrivers& D, float Speed, double Now)
	{
		if (!IsEngine(D.SourceState)) return 0.f;
		const float Ref = T.ReferenceSpeed > 0.f ? T.ReferenceSpeed : float(M.FallbackReferenceSpeed);
		const float Load = FMath::Clamp(Speed / Ref, 0.f, 1.f);
		const double WarmRate = T.WarmRatePerSecond > 0.f ? double(T.WarmRatePerSecond) : M.FallbackWarmRate;
		const double CoolRate = T.CoolRatePerSecond > 0.f ? double(T.CoolRatePerSecond) : M.FallbackCoolRate;
		const double Motion = Now - D.MotionSince;
		const float G = D.SourceState == SrcRunning ? Load * WarmF(Motion, WarmRate) : CoolF(Motion, CoolRate);
		return FMath::Clamp(G, 0.f, 1.f);
	}

	float BarrelAt(const FMount& B, double Now)
	{
		const double Dt = Now - B.LastShotAt;
		if (B.HeatAtLastShot <= 0.f || FMath::IsNaN(Dt) || Dt < 0.0 || Dt == INFINITY) return 0.f;
		return FMath::Clamp(B.HeatAtLastShot - float(double(B.CoolPerSecond) * Dt), 0.f, 1.f);
	}

	float Fire(const TArray<FFireSpot>& Spots, double Now)
	{
		float Best = 0.f;
		for (const FFireSpot& S : Spots)
			if (S.Seconds > 0.f && Now >= S.Since && Now < S.Since + S.Seconds && S.Intensity > Best) Best = S.Intensity;
		return Best;
	}

	FUnitC Unit(const FModel& M, const FType& T, const FDrivers& D, float Speed, double Now, const TArray<FFireSpot>& FireSpots, const FThermalScene& S)
	{
		const float SurfaceC = T.bHasPowerPlant ? S.HullC() : S.AirC;
		const float Heat = SourceHeat(M, T, D, LoadSpeed(M, T, D, Speed), Now);
		FUnitC U;
		if (T.bHasPowerPlant)
		{
			U.Body = SurfaceC; U.HotEnd = SurfaceC + Heat * float(M.EngineRiseK);
			U.Gear = SurfaceC + GearHeat(M, T, D, LoadSpeed(M, T, D, Speed), Now) * float(M.GearRiseK); U.Skin = U.Body;
		}
		else if (!FMath::IsNaN(D.DiedAt))
		{
			const float K = float(FMath::Exp(-(Now - D.DiedAt) * M.CorpseCoolPerSecond));
			U.Body = SurfaceC + (float(M.CoreC) - SurfaceC) * K; U.HotEnd = U.Gear = U.Skin = U.Body;
		}
		else { U.Body = float(M.ClothingC) + Heat * float(M.BodyRiseK); U.HotEnd = U.Gear = U.Body; U.Skin = float(M.ExposedSkinC) + Heat * float(M.BodyRiseK); }
		float B = 0.f; for (const FMount& Mt : D.Mount) B = FMath::Max(B, BarrelAt(Mt, Now));
		U.Barrel = U.Body + FMath::Clamp(B, 0.f, 1.f) * float(M.BarrelRiseK);
		const float F01 = Fire(FireSpots, Now);
		if (F01 > 0.f)
		{
			const float Fc = float(M.FireC) * FMath::Min(F01, 1.f);
			U.Body = FMath::Max(U.Body, Fc); U.HotEnd = FMath::Max(U.HotEnd, Fc); U.Barrel = FMath::Max(U.Barrel, Fc);
			U.Gear = FMath::Max(U.Gear, Fc); U.Skin = FMath::Max(U.Skin, Fc);
		}
		return U;
	}

	// ---- ground marks ----

	static double ColdAfter(const FModel& M, uint8 C) { return C == Car ? M.ColdAfterCarSeconds : C == Truck ? M.ColdAfterTruckSeconds : M.ColdAfterDefaultSeconds; }

	float MarkWarmth(const FModel& M, const FMark& K, double Now, const FWeather& W)
	{
		if (K.Kind == MarkUnknown || K.EngineOnSeconds <= 0.f) return 0.f;
		const double Since = Now - K.LeftAt;
		if (Since < 0.0 || Since >= ColdAfter(M, K.PowerClass)) return 0.f;
		const double Warmed = 1.0 - FMath::Exp(-double(K.EngineOnSeconds) / M.GroundWarmUpSeconds);
		double Rate = M.MarkRateNumerator / ColdAfter(M, K.PowerClass);
		Rate *= 1.0 + M.MarkWindRateShare * FMath::Max(0.f, W.WindSpeedMps);
		if (W.Precipitation != 0 && W.PrecipitationMmPerHour > 0.f) Rate *= M.MarkPrecipRateFactor;
		return float(Warmed * FMath::Exp(-Rate * Since));
	}

	float MarkRiseK(const FModel& M, const FMark& K, double Now, const FWeather& W)
	{
		const double Full = K.Kind == VehicleStand ? M.StandMarkK : K.Kind == BurnedArea ? M.BurnedMarkK : K.Kind == BodyImprint ? M.ImprintMarkK : 0.0;
		return float(Full) * MarkWarmth(M, K, Now, W);
	}
}
