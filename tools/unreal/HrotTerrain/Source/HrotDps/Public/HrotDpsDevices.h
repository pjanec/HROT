// CE-11079 — HROT's simulated DEVICES on DPS (gateway DD-037 / T-088, the DPS client guide "Devices"): the soldier's devices (binoculars, laser
// rangefinder, laser target designator, remote weapon station ...), the view through the one he looks through, its HUD (HROT's own run of gizmo
// primitives on a 1280 x 720 canvas, plus the clickable hit zones) and the lasers that are on. The client runs NO device logic: it draws what it
// is sent, hit-tests the zones it is sent and answers with element PRESS COUNTERS (ControlFrame.DevicePresses) and the device it looks through
// (ControlFrame.ViewedDevice, 0 = the eye). HROT's own station is the reference: PossessionStation (B / Shift+B, DrawPanelHover),
// VirtualPanelAdapter (the cursor points; RMB held turns the look), PanelButtons.Contains (the half-open rectangle), ViewCanvas.Fit.
// FHrotDpsDevices holds the topics' state (owned by UHrotDpsStation, which subscribes them); HrotDpsDevice:: are the rules, tested without a world.
#pragma once

#include "CoreMinimal.h"
#include "InputCoreTypes.h"

namespace HrotDpsDevice
{
	/** the HUD canvas (HROT's ViewCanvas): x right, y DOWN from the top-left */
	constexpr float CanvasW = 1280.f, CanvasH = 720.f;

	/** ViewCanvas.Fit: the canvas fitted UNIFORMLY and CENTRED into the view */
	struct FFit
	{
		float Scale = 1.f;
		FVector2D Origin = FVector2D::ZeroVector;
		FVector2D ToView(const FVector2D& C) const { return Origin + C * Scale; }
		FVector2D ToCanvas(const FVector2D& V) const { return Scale > 0.f ? (V - Origin) / Scale : FVector2D::ZeroVector; }
	};
	HROTDPS_API FFit Fit(const FVector2D& View);

	/** the contract's enums (DpsTypes.idl), as the client reads them */
	enum ESensor : uint8 { Eye = 0, NightVision = 1, Thermal = 2 };
	enum EKind : uint8 { Button = 0, Switch = 1, Axis = 2 };
	enum EWheel : uint8 { WheelNone = 0, WheelUp = 1, WheelDown = 2 };
	enum EState : uint8 { Normal = 0, Lit = 1, Disabled = 2 };

	/** one hit zone of the bound device's HUD (HudButton): its canvas rectangle, top-left + size */
	struct FButton
	{
		uint8 Kind = 0, Element = 0, State = 0;
		float X = 0, Y = 0, W = 0, H = 0;
		uint16 Hotkey = 0;
		/** PanelButtons.Contains: x in [X, X + W), y in [Y, Y + H) */
		bool Contains(const FVector2D& C) const { return C.X >= X && C.X < X + W && C.Y >= Y && C.Y < Y + H; }
	};
	/** the TOPMOST zone under a canvas point (the LAST in the list containing it); INDEX_NONE when none */
	HROTDPS_API int32 HitTest(const TArray<FButton>& Buttons, const FVector2D& Canvas);
	/** HROT's hover frame (DrawPanelHover): the chip grown by 3 / 20 of its height on each side, in canvas px */
	HROTDPS_API FBox2D HoverFrame(const FButton& B);

	/** B / Shift+B: eye (0) -> each device in list order -> eye; Dir +1 / -1. A viewed id no longer listed counts as the eye */
	HROTDPS_API int32 Cycle(int32 Viewed, const TArray<int32>& Ids, int32 Dir);

	/** the per-element PRESS COUNTERS (DevicePress): a byte that wraps; the gateway presses the difference to the last count it applied, so a
	 *  counter is never reset while the session lasts — only at a world boundary or a leave (both sides start at 0 again) */
	struct FPress { int32 Device = 0; uint8 Kind = 0, Element = 0, Count = 0; uint32 Order = 0; };
	struct HROTDPS_API FPresses
	{
		TArray<FPress> All;
		uint32 Clock = 0;
		void Press(int32 Device, uint8 Kind, uint8 Element);
		void Reset() { All.Reset(); Clock = 0; }
		/** the counters to send: the Max most recently pressed (the wire holds 8) */
		void Latest(TArray<FPress>& Out, int32 Max = 8) const;
		uint8 CountOf(int32 Device, uint8 Kind, uint8 Element) const;
	};

	/** a laser's brightness for the viewer's sensor (the client holds no band table: HROT's per-sensor numbers) */
	inline float ForSensor(uint8 Sensor, float ForEye, float ForNight, float ForThermal) { return Sensor == NightVision ? ForNight : Sensor == ESensor::Thermal ? ForThermal : ForEye; }
	/** the fade along a beam: exp(-d / length), 1 when the length is 0 (no fade) */
	HROTDPS_API float Fade(float DistanceM, float FadeLengthM);

	/** a HROT EditorKey name (DeviceElement.Hotkey: "R", "D1", "Enter", "KpAdd", "Space" ...) as Unreal's key; EKeys::Invalid when unknown */
	HROTDPS_API FKey KeyOf(const FString& HrotKey);
	/** HudPanel.Badge: the chip's short text for a hotkey name */
	HROTDPS_API FString Badge(const FString& HrotKey);
}

/** the topics' state for this station's seat */
struct HROTDPS_API FHrotDpsDevices
{
	struct FDevice { int32 Id = 0; int64 Type = 0; FString Label, Short; FColor Colour = FColor::White; uint8 SensorMask = 0, Mode = 0; };
	struct FElement { FString Name, Hotkey; uint8 Kind = 0, Index = 0, Wheel = 0; uint16 Code = 0; };
	struct FView { bool bValid = false; int32 DeviceId = 0; FVector3d Position = FVector3d::ZeroVector; FQuat4d Orientation = FQuat4d::Identity; float FovDeg = 0; uint8 Sensor = 0; float Magnification = 1; };
	/** a HUD primitive in canvas px (GizmoPrimitive, Space ViewCanvas) */
	struct FHudPrim
	{
		uint8 Shape = 0, Align = 0, Style = 0;
		TArray<FVector2f> Points;
		FVector3f Extra = FVector3f::ZeroVector;   // a Box's second point: half extent x, half extent y, angle (deg)
		FColor Colour = FColor::White, Fill = FColor(0, 0, 0, 0);
		float Width = 0, Stroke = 0;
		FString Text;
	};
	struct FSpot { FVector3d At = FVector3d::ZeroVector; float RangeM = 0, Eye = 0, Night = 0, Thermal = 0; };
	struct FLaser { int32 Id = 0; FVector3d Origin = FVector3d::ZeroVector; FVector3f Direction = FVector3f(1, 0, 0); uint8 Band = 0; bool bPreview = false; float BeamEye = 0, BeamNight = 0, BeamThermal = 0, FadeLengthM = 0, MaxRangeM = 0; TArray<FSpot> Spots; };

	TArray<FDevice> Devices;
	TMap<int64, TArray<FElement>> Types;
	FView View;
	int32 HudDevice = 0;
	TArray<FHudPrim> Hud;
	TArray<HrotDpsDevice::FButton> Buttons;
	TMap<int32, FLaser> Lasers;
	/** what ControlFrame.ViewedDevice says (0 = the eye) */
	int32 Viewed = 0;
	HrotDpsDevice::FPresses Presses;
	uint32 HudRevision = 0;
	int32 HudBoundsLoggedFor = 0;
	int32 ViewLoggedFor = 0; FVector3d ViewLoggedAt = FVector3d::ZeroVector;   // live 2026-12-12: HROT's device view pose, logged on a bind or a 1 m move   // live 2026-12-12: the canvas extent of a newly bound HUD, logged once per device

	void OnList(const void* Sample, bool bValid);
	void OnView(const void* Sample, bool bValid, bool bAlive);
	void OnHud(const void* Sample, bool bValid);
	void OnLaser(const void* Sample, bool bValid, bool bAlive, int32 KeyEmitter);

	const FDevice* Find(int32 Id) const { for (const FDevice& D : Devices) if (D.Id == Id) return &D; return nullptr; }
	const TArray<FElement>* ElementsOf(int32 Id) const { const FDevice* D = Find(Id); return D ? Types.Find(D->Type) : nullptr; }
	/** B / Shift+B */
	void CycleView(int32 Dir);
	/** the device looked through when its view has arrived (else nullptr: draw the eye) */
	const FView* BoundView() const { return Viewed != 0 && View.bValid && View.DeviceId == Viewed ? &View : nullptr; }
	/** the bound device's HUD has arrived */
	bool HasHud() const { return Viewed != 0 && HudDevice == Viewed && Hud.Num() > 0; }
	/** the viewer's sensor now: the bound device's, else the eye */
	uint8 Sensor() const { const FView* V = BoundView(); return V ? V->Sensor : HrotDpsDevice::Eye; }
	/** a world boundary or a leave: the counters start at 0 again and the view goes back to the eye */
	void ResetSession() { Presses.Reset(); Viewed = 0; }
};
