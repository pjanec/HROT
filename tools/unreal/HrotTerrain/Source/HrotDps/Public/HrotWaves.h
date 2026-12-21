// U-40 (CE-12029) — HROT's sea surface, ported: WaterSurface.WaveAt, model "hrot-waves/1" (gateway DD-045 / DPS client guide "The sea").
// The water height at a point = the body's still level + Wave(...). Proved against HROT's own numbers: wave-vectors-v1.json (Hrot.Dps.Waves).
// The look level's water material runs the same three trains on the GPU; Trains() gives their per-frame terms (the phase folded in double here,
// so the shader never sees a large time or a large coordinate).
#pragma once

#include "CoreMinimal.h"

namespace HrotWaves
{
	inline constexpr const TCHAR* ModelVersion = TEXT("hrot-waves/1");
	inline constexpr double ShoalMetres = 3.0;
	inline constexpr double G = 9.80665;

	struct FSea { double HeightM = 0, PeriodS = 0, FromDeg = 0; };

	/** the period HROT uses: the authored one, else 3.86 * sqrt(height) */
	inline double ResolvedPeriod(const FSea& S) { return S.HeightM <= 0 ? 0 : (S.PeriodS > 0 ? S.PeriodS : 3.86 * FMath::Sqrt(S.HeightM)); }

	struct FTrain { double Dx = 0, Dy = 0, K = 0, Omega = 0, Amp = 0, Phase = 0; };   // the direction it travels (sim frame: x east, y north)

	/** the three trains of a sea state (none when flat) */
	inline int32 TrainsOf(const FSea& S, FTrain Out[3])
	{
		if (S.HeightM <= 0) return 0;
		static constexpr double Turn[3] = { 0, 25, -25 }, PeriodK[3] = { 1, 0.75, 1.3 }, Share[3] = { 0.6, 0.25, 0.15 }, Phase[3] = { 0, 2.1, 4.4 };
		const double Period = ResolvedPeriod(S), Half = S.HeightM / 2;
		for (int32 I = 0; I < 3; ++I)
		{
			const double Toward = FMath::DegreesToRadians(S.FromDeg + 180 + Turn[I]);
			FTrain& T = Out[I];
			T.Dx = FMath::Sin(Toward); T.Dy = FMath::Cos(Toward);
			T.Omega = 2 * UE_DOUBLE_PI / (Period * PeriodK[I]);
			T.K = T.Omega * T.Omega / G;
			T.Amp = Share[I] * Half; T.Phase = Phase[I];
		}
		return 3;
	}

	/** the wave term (metres about the still level) at sim (x, y), depth below the still level, sim time t — HROT's WaveAt */
	inline double Wave(const FSea& S, double DepthM, double X, double Y, double T)
	{
		FTrain Tr[3];
		const int32 N = TrainsOf(S, Tr);
		if (N == 0) return 0;
		double Sum = 0;
		for (int32 I = 0; I < N; ++I) Sum += Tr[I].Amp * FMath::Sin(Tr[I].K * (Tr[I].Dx * X + Tr[I].Dy * Y) - Tr[I].Omega * T + Tr[I].Phase);
		return Sum * FMath::Clamp(DepthM / ShoalMetres, 0.0, 1.0);
	}

	/** for the GPU: per train, in UNREAL world cm (x, -y of the sim frame, + OriginCm): arg = KCm * (DirU . P) + PhaseNow, wave cm = AmpCm * sin(arg).
	 *  PhaseNow = -omega t + phase - KCm * (DirU . OriginCm), wrapped to [0, 2 pi) in double. */
	struct FGpuTrain { FVector2f DirU = FVector2f::ZeroVector; float KCm = 0, AmpCm = 0, PhaseNow = 0; };
	inline int32 GpuTrains(const FSea& S, double SimTime, const FVector& OriginCm, FGpuTrain Out[3])
	{
		FTrain Tr[3];
		const int32 N = TrainsOf(S, Tr);
		for (int32 I = 0; I < N; ++I)
		{
			const double KCm = Tr[I].K / 100.0;
			const double DuX = Tr[I].Dx, DuY = -Tr[I].Dy;   // the sim's north (+y) is Unreal's -y
			double P = -Tr[I].Omega * SimTime + Tr[I].Phase - KCm * (DuX * OriginCm.X + DuY * OriginCm.Y);
			P = FMath::Fmod(P, 2 * UE_DOUBLE_PI); if (P < 0) P += 2 * UE_DOUBLE_PI;
			Out[I] = { FVector2f(float(DuX), float(DuY)), float(KCm), float(Tr[I].Amp * 100.0), float(P) };
		}
		for (int32 I = N; I < 3; ++I) Out[I] = FGpuTrain();
		return N;
	}
}
