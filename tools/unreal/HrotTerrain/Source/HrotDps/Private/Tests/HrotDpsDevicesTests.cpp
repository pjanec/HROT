// CE-11079 — rails for the device rules (HrotDpsDevices.h): the canvas fit, the topmost hit, the hover frame, B's cycle, the press counters, the
// laser fade and sensor choice, the hotkey names. No world, no DDS.
// Run: UnrealEditor-Cmd <project> -ExecCmds="Automation RunTests Hrot.Dps.Devices; Quit" -nullrhi -unattended
#include "Misc/AutomationTest.h"
#include "HrotDpsDevices.h"

#if WITH_DEV_AUTOMATION_TESTS

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FHrotDpsDevicesTest, "Hrot.Dps.Devices", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FHrotDpsDevicesTest::RunTest(const FString&)
{
	using namespace HrotDpsDevice;
	// the fit (the guide: scale = min(w / 1280, h / 720), centred)
	{
		const FFit A = Fit(FVector2D(1920, 1080));
		TestEqual(TEXT("16:9 scale"), A.Scale, 1.5f);
		TestTrue(TEXT("16:9 no bands"), A.Origin.Equals(FVector2D::ZeroVector));
		const FFit B = Fit(FVector2D(1920, 1200));   // 16:10: bands top and bottom
		TestEqual(TEXT("16:10 scale"), B.Scale, 1.5f);
		TestTrue(TEXT("16:10 bands of 60 px"), B.Origin.Equals(FVector2D(0, 60)));
		TestTrue(TEXT("a canvas point round-trips"), B.ToCanvas(B.ToView(FVector2D(640, 360))).Equals(FVector2D(640, 360), 1e-3));
		TestTrue(TEXT("the canvas centre is the view centre"), B.ToView(FVector2D(640, 360)).Equals(FVector2D(960, 600), 1e-3));
	}
	// the hit test: the LAST zone containing the point wins; the rectangle is half-open (PanelButtons.Contains)
	{
		TArray<FButton> Bs;
		FButton Big; Big.Element = 1; Big.X = 100; Big.Y = 100; Big.W = 200; Big.H = 50; Bs.Add(Big);
		FButton Top; Top.Element = 2; Top.X = 150; Top.Y = 110; Top.W = 20; Top.H = 20; Bs.Add(Top);
		TestEqual(TEXT("inside both: the topmost (last)"), HitTest(Bs, FVector2D(160, 120)), 1);
		TestEqual(TEXT("inside the big one only"), HitTest(Bs, FVector2D(110, 140)), 0);
		TestEqual(TEXT("the left edge is in"), HitTest(Bs, FVector2D(100, 100)), 0);
		TestEqual(TEXT("the right edge is out"), HitTest(Bs, FVector2D(300, 120)), INDEX_NONE);
		const FBox2D H = HoverFrame(Top);
		TestTrue(TEXT("the hover frame grows by 3/20 of the height"), H.Min.Equals(FVector2D(147, 107)) && H.Max.Equals(FVector2D(173, 133)));
	}
	// B / Shift+B: eye -> 11 -> 12 -> eye; backwards; a device that left counts as the eye
	{
		const TArray<int32> Ids = { 11, 12 };
		TestEqual(TEXT("eye -> first"), Cycle(0, Ids, 1), 11);
		TestEqual(TEXT("first -> second"), Cycle(11, Ids, 1), 12);
		TestEqual(TEXT("last -> eye"), Cycle(12, Ids, 1), 0);
		TestEqual(TEXT("Shift+B: eye -> last"), Cycle(0, Ids, -1), 12);
		TestEqual(TEXT("Shift+B: first -> eye"), Cycle(11, Ids, -1), 0);
		TestEqual(TEXT("a viewed id not listed: as the eye"), Cycle(99, Ids, 1), 11);
		TestEqual(TEXT("no devices: the eye"), Cycle(0, TArray<int32>(), 1), 0);
	}
	// the counters: per (device, kind, element), a byte that wraps; the 8 most recent are sent, the newest first
	{
		FPresses P;
		P.Press(11, Button, 3); P.Press(11, Button, 3);
		TestEqual(TEXT("two presses count 2"), int32(P.CountOf(11, Button, 3)), 2);
		TestEqual(TEXT("another kind is another counter"), int32(P.CountOf(11, Switch, 3)), 0);
		for (int32 I = 0; I < 256; ++I) P.Press(12, Switch, 0);
		TestEqual(TEXT("the byte wraps at 256"), int32(P.CountOf(12, Switch, 0)), 0);
		for (uint8 E = 0; E < 9; ++E) P.Press(13, Button, E);
		TArray<FPress> L; P.Latest(L, 8);
		TestEqual(TEXT("at most 8 sent"), L.Num(), 8);
		TestEqual(TEXT("the newest first"), int32(L[0].Element), 8);
		TestFalse(TEXT("the oldest left out"), L.ContainsByPredicate([](const FPress& X) { return X.Device == 11; }));
		P.Reset();
		TestEqual(TEXT("a world boundary: all start at 0"), int32(P.CountOf(13, Button, 8)), 0);
	}
	// lasers: the viewer's sensor picks HROT's number; the fade
	{
		TestEqual(TEXT("a designator to the eye: nothing"), ForSensor(Eye, 0.f, 0.25f, 0.f), 0.f);
		TestEqual(TEXT("in night vision: HROT's faint number"), ForSensor(NightVision, 0.f, 0.25f, 0.f), 0.25f);
		TestEqual(TEXT("thermal"), ForSensor(Thermal, 0.f, 0.25f, 0.1f), 0.1f);
		TestEqual(TEXT("no fade length: no fade"), Fade(5000.f, 0.f), 1.f);
		TestTrue(TEXT("one fade length: 1/e"), FMath::IsNearlyEqual(Fade(300.f, 300.f), FMath::Exp(-1.f), 1e-5f));
	}
	// HROT's EditorKey names
	{
		TestTrue(TEXT("a letter"), KeyOf(TEXT("R")) == EKeys::R);
		TestTrue(TEXT("a lower-case letter"), KeyOf(TEXT("r")) == EKeys::R);
		TestTrue(TEXT("D1 is the 1 key"), KeyOf(TEXT("D1")) == EKeys::One);
		TestTrue(TEXT("Space"), KeyOf(TEXT("Space")) == EKeys::SpaceBar);
		TestTrue(TEXT("KpAdd"), KeyOf(TEXT("KpAdd")) == EKeys::Add);
		TestTrue(TEXT("Minus"), KeyOf(TEXT("Minus")) == EKeys::Hyphen);
		TestTrue(TEXT("F5"), KeyOf(TEXT("F5")) == EKeys::F5);
		TestFalse(TEXT("none"), KeyOf(TEXT("")).IsValid());
		TestEqual(TEXT("the badge of D3"), Badge(TEXT("D3")), FString(TEXT("3")));
		TestEqual(TEXT("the badge of Enter"), Badge(TEXT("Enter")), FString(TEXT("ENT")));
	}
	return true;
}

#endif
