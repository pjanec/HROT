// CE-11089 - HROT's HitMarks placed on our skeleton (HrotMark::Place / LookOf): the torso and head by HROT's body-frame point, a limb along it and
// round it on the face entered; a prone man's chest mark faces the ground; the looks of Map 3D §6y HM-2.
// Run: UnrealEditor-Cmd <project> -ExecCmds="Automation RunTests Hrot.Dps.HitMarks; Quit" -nullrhi -unattended
#if WITH_DEV_AUTOMATION_TESTS
#include "Misc/AutomationTest.h"
#include "HrotDpsHitMarks.h"

namespace HrotHitMarksRail
{
	// a standing mannequin facing Unreal +X (its left is -Y), cm
	HrotMark::FJoints Standing()
	{
		HrotMark::FJoints J;
		J.Pelvis = { 0, 0, 95 }; J.Neck = { 0, 0, 150 }; J.Head = { 0, 0, 158 };
		J.ThighL = { 0, -11, 92 }; J.ThighR = { 0, 11, 92 }; J.CalfL = { 0, -11, 48 }; J.CalfR = { 0, 11, 48 }; J.FootL = { 0, -11, 8 }; J.FootR = { 0, 11, 8 };
		J.UpperArmL = { 0, -20, 143 }; J.UpperArmR = { 0, 20, 143 }; J.LowerArmL = { 0, -25, 113 }; J.LowerArmR = { 0, 25, 113 }; J.HandL = { 0, -28, 85 }; J.HandR = { 0, 28, 85 };
		return J;
	}
	// the same man lying face down, head toward +X: his up becomes +X, his front -Z
	HrotMark::FJoints Prone()
	{
		HrotMark::FJoints J = Standing();
		FVector* All[] = { &J.Pelvis, &J.Neck, &J.Head, &J.ThighL, &J.ThighR, &J.CalfL, &J.CalfR, &J.FootL, &J.FootR, &J.UpperArmL, &J.UpperArmR, &J.LowerArmL, &J.LowerArmR, &J.HandL, &J.HandR };
		for (FVector* P : All) *P = FVector(P->Z, P->Y, 20.0 - P->X);
		return J;
	}
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FHrotDpsHitMarksTest, "Hrot.Dps.HitMarks", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FHrotDpsHitMarksTest::RunTest(const FString&)
{
	using namespace HrotMark;
	using namespace HrotHitMarksRail;
	const FJoints S = Standing();
	auto NearTo = [this](const TCHAR* What, const FVector& Got, const FVector& Want, double Tol = 0.6)
	{
		TestTrue(FString::Printf(TEXT("%s: %s (want %s)"), What, *Got.ToString(), *Want.ToString()), Got.Equals(Want, Tol));
	};
	// the torso: HROT's body frame (x front, y left, z up), the box from the hips to the neck
	FPlace P = Place(EPart::Torso, FVector(0.5, 0, 0), 0, S);
	TestTrue(TEXT("torso placed"), P.bOk);
	NearTo(TEXT("chest centre, on the front"), P.Point, FVector(12, 0, 122.5));
	NearTo(TEXT("its normal is the front"), P.Normal, FVector(1, 0, 0), 0.01);
	P = Place(EPart::Torso, FVector(-0.5, 0.3, 0.25), 2, S);
	NearTo(TEXT("back, left of the spine, high"), P.Point, FVector(-12, -12, 136.25));
	NearTo(TEXT("its normal is the back"), P.Normal, FVector(-1, 0, 0), 0.01);
	// the head: centred 4 cm above the head bone, its box 21 x 20 x 24 cm
	P = Place(EPart::Head, FVector(0, 0, 0.5), 3, S);
	NearTo(TEXT("top of the head"), P.Point, FVector(0, 0, 174));
	NearTo(TEXT("its normal is up"), P.Normal, FVector(0, 0, 1), 0.01);
	// a limb: along it by x (hip -> knee), round it on the face entered
	P = Place(EPart::ThighL, FVector(0, 0.3, 0.5), 0, S);
	NearTo(TEXT("left thigh, halfway, the front"), P.Point, FVector(7, -11, 70));
	P = Place(EPart::ThighL, FVector(0.5, 0, 0), 2, S);
	NearTo(TEXT("left thigh at the knee end, the back"), P.Point, FVector(-7, -11, 48));
	P = Place(EPart::ShinR, FVector(-0.5, 0.5, 0), 1, S);
	NearTo(TEXT("right shin at the knee, the outer side"), P.Point, FVector(0, 17.5, 48));
	P = Place(EPart::UpperArmL, FVector(0, 0, 0), 1, S);
	TestTrue(TEXT("left upper arm, the outer side is his left"), P.Normal.Y < -0.9);
	// a face along the limb (a hit from above on a hanging arm): its outer side
	P = Place(EPart::ForearmR, FVector(0, 0, 0.5), 3, S);
	TestTrue(TEXT("right forearm hit from above: on its outer side"), P.bOk && P.Normal.Y > 0.9);
	// a prone man: the chest mark faces the ground, the head's top faces forward
	const FJoints Pr = Prone();
	P = Place(EPart::Torso, FVector(0.5, 0, 0), 0, Pr);
	NearTo(TEXT("prone: chest normal down"), P.Normal, FVector(0, 0, -1), 0.01);
	P = Place(EPart::Head, FVector(0, 0, 0.5), 3, Pr);
	NearTo(TEXT("prone: head top toward +X"), P.Normal, FVector(1, 0, 0), 0.01);
	// no part: nothing
	TestFalse(TEXT("unknown part"), Place(EPart::Unknown, FVector::ZeroVector, 0, S).bOk);
	// the looks (Map 3D §6y HM-2): sizes in cm; the newest three fresh, older darker; a burn char; arrows / bolts shafts
	TestEqual(TEXT("bullet 9 cm"), LookOf(EKind::Bullet, true).SizeCm, 9.0);
	TestEqual(TEXT("fragment 6 cm"), LookOf(EKind::Fragment, true).SizeCm, 6.0);
	TestEqual(TEXT("burn 16 cm"), LookOf(EKind::Burn, true).SizeCm, 16.0);
	TestTrue(TEXT("an older mark is darker"), LookOf(EKind::Bullet, false).Colour.R < LookOf(EKind::Bullet, true).Colour.R);
	TestTrue(TEXT("an arrow is a shaft"), LookOf(EKind::Arrow, true).bShaft && LookOf(EKind::Bolt, true).bShaft && !LookOf(EKind::Bullet, true).bShaft);
	return true;
}
#endif
