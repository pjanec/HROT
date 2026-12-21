// U-41 (CE-12030) — ONE ladder shape for every ladder HROT sends (DD-045): a building's ladder (DPS_BuildingPanels.Ladders), a placed ladder
// (Obstacle.LadderLinked / LadderFoot / LadderTop), an unlinked one leaning at its reach. Two rails and rungs every RungStep, as boxes, from a
// bottom point to a top point; the caller turns each box face into its mesh (sim frame in, the caller's Quad out).
#pragma once

#include "CoreMinimal.h"

namespace HrotLadder
{
	inline constexpr double Width = 0.5;       // rail centre to rail centre (the guide: "rails ~0.5 m apart")
	inline constexpr double WallGap = 0.1;     // the rails stand this far off the wall, on the climber's side
	inline constexpr double RungStep = 0.3;
	inline constexpr double Rail = 0.05;       // rail section (square)
	inline constexpr double Rung = 0.03;
	inline constexpr double OverTop = 0.9;     // a building's fixed ladder: the rails run on above the floor it reaches (a hand-hold)

	/** a box from A to B (its axis), Half the half-size across, Side a unit vector across it: six faces as quads (outward winding) */
	template <typename FQuadFn>
	void Box(const FVector3d& A, const FVector3d& B, double Half, const FVector3d& SideIn, FQuadFn&& Quad)
	{
		const FVector3d Ax = (B - A).GetSafeNormal();
		const FVector3d S = (SideIn - Ax * FVector3d::DotProduct(SideIn, Ax)).GetSafeNormal() * Half;
		const FVector3d U = FVector3d::CrossProduct(Ax, S).GetSafeNormal() * Half;
		const FVector3d C[4] = { S + U, -S + U, -S - U, S - U };
		for (int32 I = 0; I < 4; ++I)
		{
			const FVector3d& P = C[I]; const FVector3d& Q = C[(I + 1) % 4];
			Quad(A + P, B + P, B + Q, A + Q);
		}
		Quad(A + C[0], A + C[1], A + C[2], A + C[3]);
		Quad(B + C[3], B + C[2], B + C[1], B + C[0]);
	}

	/** a ladder from Bottom to Top (its centre line), Across = a horizontal unit vector along the rungs */
	template <typename FQuadFn>
	void Build(const FVector3d& Bottom, const FVector3d& Top, const FVector3d& Across, FQuadFn&& Quad)
	{
		const FVector3d H = Across.GetSafeNormal() * (Width / 2);
		const FVector3d Up = (Top - Bottom).GetSafeNormal();
		Box(Bottom - H, Top - H, Rail / 2, FVector3d::CrossProduct(Up, Across).GetSafeNormal(), Quad);
		Box(Bottom + H, Top + H, Rail / 2, FVector3d::CrossProduct(Up, Across).GetSafeNormal(), Quad);
		const double Len = (Top - Bottom).Size();
		for (double D = RungStep; D < Len - 0.05; D += RungStep)
		{
			const FVector3d M = Bottom + Up * D;
			Box(M - H, M + H, Rung / 2, Up, Quad);
		}
	}

	/** a building's fixed ladder (BuildingPanels.Ladders): Foot on the wall LINE (its centre; z its floor), TopZ, Facing (the climber's, toward
	 *  the wall); WallHalf = half the wall's thickness - the rails stand WallGap off its FACE (measured live: off the line they sat inside a 0.3 m wall) */
	template <typename FQuadFn>
	void Fixed(const FVector3d& Foot, double TopZ, double FacingX, double FacingY, double WallHalf, FQuadFn&& Quad)
	{
		const FVector3d F = FVector3d(FacingX, FacingY, 0).GetSafeNormal();
		const FVector3d B = Foot - F * (WallHalf + WallGap);
		Build(B, FVector3d(B.X, B.Y, TopZ + OverTop), FVector3d(-F.Y, F.X, 0), Quad);
	}

	/** a placed ladder: linked = on the wall line at the entity's position (its foot on the wall line), from the height of HROT's LadderFoot to the
	 *  height of its LadderTop (the roof found - never re-derived, R-157) + a hand-hold; its base BaseOut off the wall face, its top on the face.
	 *  ⚠ measured live (lt-placed-ladder): LadderFoot / LadderTop are the climber's STAND points (0.6 m out on the ground, 0.6 m in on the roof) -
	 *  a ladder drawn between them ran through the wall and its upper half was hidden in the house.
	 *  Unlinked = leaning onto the wall at its reach (75 degrees) from the entity's position, facing its heading */
	inline constexpr double BaseOut = 0.5;
	template <typename FQuadFn>
	void Placed(bool bLinked, const FVector3d& Foot, const FVector3d& TopPt, const FVector3d& At, double HeadingFacingX, double HeadingFacingY, double Reach,
	            FQuadFn&& Quad, double WallHalf = 0.15)
	{
		const FVector3d F = FVector3d(HeadingFacingX, HeadingFacingY, 0).GetSafeNormal();
		const FVector3d Across(-F.Y, F.X, 0);
		if (bLinked)
		{
			const FVector3d Face(At.X - F.X * (WallHalf + WallGap), At.Y - F.Y * (WallHalf + WallGap), 0);
			Build(FVector3d(Face.X - F.X * BaseOut, Face.Y - F.Y * BaseOut, Foot.Z), FVector3d(Face.X, Face.Y, TopPt.Z + OverTop), Across, Quad);
			return;
		}
		const double Lean = FMath::DegreesToRadians(75.0);
		const FVector3d Top = At - F * WallGap + FVector3d(0, 0, Reach * FMath::Sin(Lean));
		Build(Top - F * (Reach * FMath::Cos(Lean)) - FVector3d(0, 0, Reach * FMath::Sin(Lean)), Top, Across, Quad);
	}
}
