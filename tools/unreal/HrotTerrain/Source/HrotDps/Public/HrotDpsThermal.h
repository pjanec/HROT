// CE-11084 — the THERMAL PICTURE from HROT's model (gateway DD-038, the DPS client guide "Thermal"; the model itself is HrotThermal.h, proven on
// HROT's vectors). Holds the wire's model, types, forcing, heat drivers, weather and the session's UTC anchor; while the view is thermal (the bound
// device's DeviceView.Sensor, or hrot.thermal 1) it computes per frame the scene (14 classes) and each unit's temperature and hands them to ONE
// post-process material (/Game/Hrot/Fx/Thermal/M_HrotThermal, made by scripts/unreal/hrot_thermal_material.py):
//   custom stencil 0        = the landscape (untagged: the surface class "open")      | 1 + class id = a building / tree / water mesh (tagged once)
//   custom stencil 32..255  = a UNIT at TempBase + (s - 32) x TempStep deg C          | the sky = depth beyond the far plane
// The shader reads the normal for HROT's sun term and paints white-hot with OUR gain (R-146: gain, palette and noise are the client's).
// Custom depth / stencil is enabled ONLY while thermal is on (the measured cost question, user 2026-12-01). An unknown model version, no model, no
// forcing or no UTC anchor = NO thermal (the guide: never a wrong one) - the normal picture, logged once.
#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "HrotThermal.h"
#include "HrotDpsThermal.generated.h"

class UMaterialInstanceDynamic;

UCLASS()
class HROTDPS_API UHrotDpsThermal : public UTickableWorldSubsystem
{
	GENERATED_BODY()
public:
	static UHrotDpsThermal* Get(const UObject* WorldContext);
	void Connect();
	void Reconnect() { Subs.Reset(); Connect(); }

	/** the camera asks for the thermal picture (true) or gives it up; returns the material to blend, or nullptr when HROT's model cannot be run */
	UMaterialInstanceDynamic* Want(bool bOn);
	/** hrot.thermal 1: thermal whatever the device says (a check without a device) */
	static bool Forced();
	/** why there is no thermal picture now (empty when there is one) */
	FString Missing() const;
	/** the encoding the shader shares */
	static uint8 StencilOfTemp(float C);

	// for scripts and the log
	UFUNCTION(BlueprintCallable, Category = "HROT|Thermal") bool IsOn() const { return bOn; }
	UFUNCTION(BlueprintCallable, Category = "HROT|Thermal") FString Describe() const;

	virtual void Tick(float DeltaTime) override;
	virtual TStatId GetStatId() const override { RETURN_QUICK_DECLARE_CYCLE_STAT(UHrotDpsThermal, STATGROUP_Tickables); }
	virtual bool DoesSupportWorldType(const EWorldType::Type T) const override { return T == EWorldType::Game || T == EWorldType::PIE; }
	virtual void Deinitialize() override;

	/** the last computed scene and per-unit numbers (the log, the rails) */
	HrotThermal::FThermalScene Scene;
	TMap<int32, HrotThermal::FUnitC> UnitC;

private:
	TArray<TPair<FString, int32>> Subs;
	HrotThermal::FModel Model;
	TMap<int64, HrotThermal::FType> Types;
	TMap<int32, HrotThermal::FForcing> Forcing;          // by weather id
	struct FArea { HrotThermal::FWeather W; bool bGlobal = false; };
	TMap<int32, FArea> Areas;                            // by weather id
	TMap<int32, HrotThermal::FDrivers> Drivers;          // by entity id
	TMap<int32, TArray<HrotThermal::FFireSpot>> Fires;   // by holder entity id
	int64 StartTicks = 0;
	bool bOn = false, bTagged = false, bLoggedMissing = false, bLoggedFigure = false;
	int32 SavedCustomDepth = -1;
	UPROPERTY() TObjectPtr<UMaterialInstanceDynamic> Mid;
	TMap<TWeakObjectPtr<class UPrimitiveComponent>, uint8> Tagged;   // what we turned on (turned off again when thermal ends)
	double LastLog = -100;
	/** HROT's hot end: per engine unit an oriented box over the hull's front / rear third (Unreal world) at its hot-end deg C; the nearest 16 go to the shader */
	struct FHotBox { FVector Centre = FVector::ZeroVector; FVector Axis[3]; double Half[3] = { 1, 1, 1 }; float C = 0; uint8 Stencil = 0; double Dist = 0; };
	TArray<FHotBox> HotBoxes;
	int32 BarrelParts = 0, GearParts = 0, SkinParts = 0;
	/** a merged figure's face box relative to its "head" bone (cm, the figure's yaw frame): centre offset forward / up, half extents fwd / side / up */
	FVector FaceBox = FVector(8, 0, 5), FaceHalf = FVector(7, 8, 9);
public:
	/** a vehicle's running gear (wheels / tracks / tyres) by its part's mesh or material names; a figure's bare skin = its face component */
	static bool IsGearName(const FString& Name);
	static bool IsGearPart(const class UPrimitiveComponent* P);
	static bool IsSkinPart(const class UPrimitiveComponent* P);
private:
	void TagStatic();
	void Untag();
	void TagUnits();
	void Update();
};
