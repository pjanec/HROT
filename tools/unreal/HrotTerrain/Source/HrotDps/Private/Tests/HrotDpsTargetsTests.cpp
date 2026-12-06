// CE-11089 - the target faces' pure parts: HROT's face from a type record (ScoringFaceDto / ArcheryTargetDto as TargetScoring.FaceOf reads them),
// the face -> paper mapping (x = the shooter's right, y = up), the paper size and the pop-up fold.
// Run: UnrealEditor-Cmd <project> -ExecCmds="Automation RunTests Hrot.Dps.Targets; Quit" -nullrhi -unattended
#if WITH_DEV_AUTOMATION_TESTS
#include "Misc/AutomationTest.h"
#include "Dom/JsonObject.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "HrotDpsTargets.h"

namespace HrotTargetsRail
{
	TArray<TSharedPtr<FJsonValue>> Descriptors(const FString& Json)
	{
		TSharedPtr<FJsonObject> Root;
		FJsonSerializer::Deserialize(TJsonReaderFactory<>::Create(Json), Root);
		return Root.IsValid() ? Root->GetArrayField(TEXT("descriptors")) : TArray<TSharedPtr<FJsonValue>>();
	}
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FHrotDpsTargetsTest, "Hrot.Dps.Targets", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FHrotDpsTargetsTest::RunTest(const FString&)
{
	using namespace HrotTarget;
	using namespace HrotTargetsRail;
	// a scoring face as HROT serialises a type record (PascalCase, an enum as its name or its number) + the body's length
	FFace F;
	TestTrue(TEXT("scoring face parsed"), ParseFace(Descriptors(TEXT(R"({"descriptors":[
		{"Type":"BodyGeometryDto","Data":{"Length":0.1}},
		{"Type":"ScoringFaceDto","Data":{"FaceCentreZ":1.2,"Width":0.5,"Height":0.9,"Depth":0.02,"NoShoot":false,"Zones":[
			{"Name":"head","Shape":"Ellipse","CentreX":0,"CentreY":0.3,"SizeX":0.1,"SizeY":0.12,"Score":5},
			{"Name":"body","Shape":3,"CentreX":0,"CentreY":-0.1,"Points":[-0.2,-0.3, 0.2,-0.3, 0.1,0.2, -0.1,0.2],"Score":3}]}}]})")), F));
	TestEqual(TEXT("centre"), F.CentreZ, 1.2, 1e-6); TestEqual(TEXT("width"), F.Width, 0.5, 1e-6); TestEqual(TEXT("height"), F.Height, 0.9, 1e-6);
	TestEqual(TEXT("plane = Length/2 - Depth (TargetScoring.FaceOf)"), F.PlaneX, 0.03, 1e-6);
	TestEqual(TEXT("zones"), F.Zones.Num(), 2);
	TestTrue(TEXT("shape by name"), F.Zones[0].Shape == EShape::Ellipse);
	TestTrue(TEXT("shape by number"), F.Zones[1].Shape == EShape::Polygon);
	const TArray<FVector2D> Body = Outline(F.Zones[1]);
	TestEqual(TEXT("polygon corners about the zone centre"), Body[0], FVector2D(-0.2, -0.4));
	// the archery shorthand: Rings circles of k x RingWidthM scoring Rings - k + 1, a square of the rim's diameter, the plane through the origin
	FFace A;
	TestTrue(TEXT("archery parsed"), ParseFace(Descriptors(TEXT(R"({"descriptors":[{"type":"BodyGeometryDto","data":{"length":0.4}},{"type":"ArcheryTargetDto","data":{"faceCentreZ":1.3,"ringWidthM":0.06,"rings":10}}]})")), A));
	TestEqual(TEXT("archery side"), A.Width, 1.2, 1e-6);
	TestEqual(TEXT("archery plane through the origin"), A.PlaneX, 0.0, 1e-9);
	TestEqual(TEXT("archery centre ring scores 10"), A.Zones[0].Score, 10);
	TestEqual(TEXT("archery rim radius"), A.Zones.Last().Size.X, 0.6, 1e-6);
	// a type with both: the face wins
	FFace Both;
	ParseFace(Descriptors(TEXT(R"({"descriptors":[{"type":"ArcheryTargetDto","data":{"rings":4}},{"type":"ScoringFaceDto","data":{"width":0.3,"height":0.3,"zones":[]}}]})")), Both);
	TestFalse(TEXT("face wins over archery"), Both.bArchery);
	FFace None;
	TestFalse(TEXT("no face"), ParseFace(Descriptors(TEXT(R"({"descriptors":[{"type":"BodyGeometryDto","data":{"length":1}}]})")), None));
	// the paper: u to the shooter's right, v down
	const FIntPoint Res = PaperSize(F);
	TestEqual(TEXT("paper 512 across"), Res.X, 512);
	TestEqual(TEXT("paper height by the aspect"), Res.Y, 922);
	TestEqual(TEXT("centre -> middle"), ToTexel(F, FVector2D(0, 0), Res), FVector2D(256, 461));
	TestEqual(TEXT("right top -> u max, v 0"), ToTexel(F, FVector2D(0.25, 0.45), Res), FVector2D(512, 0));
	// the fold: a joiner at once, a change eased over the time
	TestEqual(TEXT("joiner down at once"), Fold(0.f, false, -1.0), 1.f);
	TestEqual(TEXT("halfway"), Fold(0.f, false, 0.2, 0.4), 0.5f, 1e-5f);
	TestEqual(TEXT("done"), Fold(0.f, false, 1.0, 0.4), 1.f);
	TestEqual(TEXT("rising from down"), Fold(1.f, true, 1.0, 0.4), 0.f);
	return true;
}
#endif
