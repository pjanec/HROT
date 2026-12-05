// CE-11064 / DD-022 D-B4 - which topics the render barrier counts toward ClockStep.Samples (the client guide, ClockStep): every topic the station
// writes in a step's gather, but not the clock's, the render topics, GizmoFrame, the topics clients write - and not Session ("it arrives at once,
// also during a job"; counting it was the "+1 on every frame" of rerun 2, measured 2026-12-05: 386 of 386 frames exact without it).
// Run: UnrealEditor-Cmd <project> -ExecCmds="Automation RunTests Hrot.Dps.RenderCount; Quit" -nullrhi -unattended
#if WITH_DEV_AUTOMATION_TESTS
#include "Misc/AutomationTest.h"
#include "HrotDpsClient.h"

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FHrotDpsRenderCountTest, "Hrot.Dps.RenderCount", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FHrotDpsRenderCountTest::RunTest(const FString&)
{
	for (const TCHAR* T : { TEXT("DPS_Session"), TEXT("DPS_SimClock"), TEXT("DPS_ClockStep"), TEXT("DPS_RenderJob"), TEXT("DPS_FrameRequest"), TEXT("DPS_GizmoFrame"),
	                        TEXT("DPS_FrameDone"), TEXT("DPS_StepAck"), TEXT("DPS_JoinRequest") })
		TestFalse(FString::Printf(TEXT("%s is not counted"), T), FHrotDpsClient::IsWorldTopic(T));
	for (const TCHAR* T : { TEXT("DPS_Entity"), TEXT("DPS_EntityState"), TEXT("DPS_View"), TEXT("DPS_Articulation"), TEXT("DPS_TkbType"), TEXT("DPS_Weather") })
		TestTrue(FString::Printf(TEXT("%s is counted"), T), FHrotDpsClient::IsWorldTopic(T));
	return true;
}
#endif
