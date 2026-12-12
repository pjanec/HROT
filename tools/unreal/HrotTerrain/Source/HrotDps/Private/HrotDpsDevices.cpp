// CE-11079 — see HrotDpsDevices.h
#include "HrotDpsDevices.h"
#include "HrotDpsNative.h"

namespace HrotDpsDevice
{
	FFit Fit(const FVector2D& View)
	{
		FFit F;
		F.Scale = float(FMath::Min(View.X / CanvasW, View.Y / CanvasH));
		F.Origin = FVector2D((View.X - CanvasW * F.Scale) * 0.5, (View.Y - CanvasH * F.Scale) * 0.5);
		return F;
	}

	int32 HitTest(const TArray<FButton>& Buttons, const FVector2D& Canvas)
	{
		for (int32 I = Buttons.Num() - 1; I >= 0; --I) if (Buttons[I].Contains(Canvas)) return I;
		return INDEX_NONE;
	}

	FBox2D HoverFrame(const FButton& B)
	{
		const float M = B.H * 0.15f;
		return FBox2D(FVector2D(B.X - M, B.Y - M), FVector2D(B.X + B.W + M, B.Y + B.H + M));
	}

	int32 Cycle(int32 Viewed, const TArray<int32>& Ids, int32 Dir)
	{
		if (Ids.Num() == 0) return 0;
		const int32 N = Ids.Num() + 1;   // slot 0 = the eye, then each device
		int32 At = Viewed == 0 ? 0 : Ids.IndexOfByKey(Viewed) + 1;   // not listed (INDEX_NONE + 1 = 0): the eye
		At = ((At + (Dir >= 0 ? 1 : -1)) % N + N) % N;
		return At == 0 ? 0 : Ids[At - 1];
	}

	void FPresses::Press(int32 Device, uint8 Kind, uint8 Element)
	{
		++Clock;
		for (FPress& P : All)
			if (P.Device == Device && P.Kind == Kind && P.Element == Element) { ++P.Count; P.Order = Clock; return; }   // the byte wraps
		All.Add({ Device, Kind, Element, 1, Clock });
	}

	void FPresses::Latest(TArray<FPress>& Out, int32 Max) const
	{
		Out = All;
		Out.Sort([](const FPress& A, const FPress& B) { return A.Order > B.Order; });
		if (Out.Num() > Max) Out.SetNum(Max);
	}

	uint8 FPresses::CountOf(int32 Device, uint8 Kind, uint8 Element) const
	{
		for (const FPress& P : All) if (P.Device == Device && P.Kind == Kind && P.Element == Element) return P.Count;
		return 0;
	}

	float Fade(float DistanceM, float FadeLengthM) { return FadeLengthM > 0.f ? FMath::Exp(-FMath::Max(0.f, DistanceM) / FadeLengthM) : 1.f; }

	FKey KeyOf(const FString& K)
	{
		if (K.IsEmpty()) return EKeys::Invalid;
		static const TMap<FString, FKey> Named = {
			{ TEXT("Enter"), EKeys::Enter }, { TEXT("Space"), EKeys::SpaceBar }, { TEXT("Equals"), EKeys::Equals }, { TEXT("Minus"), EKeys::Hyphen },
			{ TEXT("KpAdd"), EKeys::Add }, { TEXT("KpSubtract"), EKeys::Subtract }, { TEXT("KpMultiply"), EKeys::Multiply }, { TEXT("KpDivide"), EKeys::Divide },
			{ TEXT("KpEnter"), EKeys::Enter }, { TEXT("Tab"), EKeys::Tab }, { TEXT("Backspace"), EKeys::BackSpace }, { TEXT("Escape"), EKeys::Escape },
			{ TEXT("Delete"), EKeys::Delete }, { TEXT("Insert"), EKeys::Insert }, { TEXT("Home"), EKeys::Home }, { TEXT("End"), EKeys::End },
			{ TEXT("PageUp"), EKeys::PageUp }, { TEXT("PageDown"), EKeys::PageDown }, { TEXT("Up"), EKeys::Up }, { TEXT("Down"), EKeys::Down },
			{ TEXT("Left"), EKeys::Left }, { TEXT("Right"), EKeys::Right }, { TEXT("Comma"), EKeys::Comma }, { TEXT("Period"), EKeys::Period },
			{ TEXT("Slash"), EKeys::Slash }, { TEXT("Semicolon"), EKeys::Semicolon }, { TEXT("Apostrophe"), EKeys::Apostrophe },
			{ TEXT("LeftBracket"), EKeys::LeftBracket }, { TEXT("RightBracket"), EKeys::RightBracket }, { TEXT("Backslash"), EKeys::Backslash },
			{ TEXT("Grave"), EKeys::Tilde } };
		for (const TPair<FString, FKey>& P : Named) if (P.Key.Equals(K, ESearchCase::IgnoreCase)) return P.Value;
		static const FKey Digits[10] = { EKeys::Zero, EKeys::One, EKeys::Two, EKeys::Three, EKeys::Four, EKeys::Five, EKeys::Six, EKeys::Seven, EKeys::Eight, EKeys::Nine };
		static const FKey Pad[10] = { EKeys::NumPadZero, EKeys::NumPadOne, EKeys::NumPadTwo, EKeys::NumPadThree, EKeys::NumPadFour, EKeys::NumPadFive, EKeys::NumPadSix, EKeys::NumPadSeven, EKeys::NumPadEight, EKeys::NumPadNine };
		if (K.Len() == 2 && (K[0] == 'D' || K[0] == 'd') && FChar::IsDigit(K[1])) return Digits[K[1] - '0'];   // EditorKey D0..D9
		if (K.Len() == 3 && K.StartsWith(TEXT("Kp"), ESearchCase::IgnoreCase) && FChar::IsDigit(K[2])) return Pad[K[2] - '0'];
		if (K.Len() == 1 && FChar::IsAlpha(K[0])) return FKey(FName(*K.ToUpper()));
		if (K.Len() >= 2 && (K[0] == 'F' || K[0] == 'f') && K.Mid(1).IsNumeric()) return FKey(FName(*(TEXT("F") + K.Mid(1))));
		const FKey Same{ FName(*K) };
		return Same.IsValid() ? Same : EKeys::Invalid;
	}

	FString Badge(const FString& K)
	{
		if (K.IsEmpty()) return FString();
		if (K == TEXT("Enter")) return TEXT("ENT");
		if (K == TEXT("Equals")) return TEXT("=");
		if (K == TEXT("Minus") || K == TEXT("KpSubtract")) return TEXT("-");
		if (K == TEXT("KpAdd")) return TEXT("+");
		if (K == TEXT("Space")) return TEXT("SPC");
		if (K.Len() == 1) return K.ToUpper();
		if (K.Len() == 2 && K[0] == 'D' && FChar::IsDigit(K[1])) return K.Mid(1);
		return K.Left(3).ToUpper();
	}
}

namespace
{
	FColor Rgba(uint32 C) { return FColor(uint8(C >> 24), uint8(C >> 16), uint8(C >> 8), uint8(C)); }
}

void FHrotDpsDevices::OnList(const void* Sample, bool bValid)
{
	if (!bValid) return;
	const auto& L = *static_cast<const SimNetGateway_Protocol_DdsPlayer_DeviceList*>(Sample);
	Devices.Reset();
	for (uint32 I = 0; I < L.Devices._length; ++I)
	{
		const auto& E = L.Devices._buffer[I];
		FDevice& D = Devices.AddDefaulted_GetRef();
		D.Id = E.DeviceId; D.Type = E.TypeId; D.Label = UTF8_TO_TCHAR(E.Label); D.Short = UTF8_TO_TCHAR(E.Short);
		D.Colour = Rgba(E.ColourRgba); D.SensorMask = E.SensorMask; D.Mode = uint8(E.Mode);
	}
	for (uint32 I = 0; I < L.Types._length; ++I)   // the element table, once per type
	{
		const auto& T = L.Types._buffer[I];
		TArray<FElement>& Out = Types.FindOrAdd(T.TypeId);
		Out.Reset();
		for (uint32 K = 0; K < T.Elements._length; ++K)
		{
			const auto& E = T.Elements._buffer[K];
			Out.Add({ UTF8_TO_TCHAR(E.Name), UTF8_TO_TCHAR(E.Hotkey), uint8(E.Kind), E.Index, uint8(E.Wheel), E.HotkeyCode });
		}
	}
	// the guide: a device that leaves the list drops the view to the eye, and it is not bound again until ViewedDevice changes
	if (Viewed != 0 && !Find(Viewed)) Viewed = 0;
}

void FHrotDpsDevices::OnView(const void* Sample, bool bValid, bool bAlive)
{
	if (!bValid) { if (!bAlive) View.bValid = false; return; }   // disposed while the seat looks with the eye
	const auto& V = *static_cast<const SimNetGateway_Protocol_DdsPlayer_DeviceView*>(Sample);
	View.bValid = V.DeviceId != 0;
	View.DeviceId = V.DeviceId;
	View.Position = FVector3d(V.Position.X, V.Position.Y, V.Position.Z);
	View.Orientation = FQuat4d(V.Orientation.X, V.Orientation.Y, V.Orientation.Z, V.Orientation.W).GetNormalized();
	View.FovDeg = V.FovDeg; View.Sensor = uint8(V.Sensor); View.Magnification = V.Magnification;
	// live 2026-12-12 (the RWS console looked from the ground under the HMMWV): HROT's pose as sent, to tell its data from our placing
	if (View.bValid && (View.DeviceId != ViewLoggedFor || FVector3d::Dist(View.Position, ViewLoggedAt) > 1.0))
	{
		ViewLoggedFor = View.DeviceId; ViewLoggedAt = View.Position;
		const FVector3d Fw = View.Orientation.RotateVector(FVector3d(1, 0, 0));
		UE_LOG(LogTemp, Display, TEXT("HROT device %d view: ENU (%.2f, %.2f, %.2f) m, forward (%.2f, %.2f, %.2f), fov %.1f, sensor %d"),
			View.DeviceId, View.Position.X, View.Position.Y, View.Position.Z, Fw.X, Fw.Y, Fw.Z, View.FovDeg, int32(View.Sensor));
	}
}

void FHrotDpsDevices::OnHud(const void* Sample, bool bValid)
{
	if (!bValid) { HudDevice = 0; Hud.Reset(); Buttons.Reset(); ++HudRevision; return; }
	const auto& H = *static_cast<const SimNetGateway_Protocol_DdsPlayer_DeviceHud*>(Sample);
	HudDevice = H.DeviceId;
	Hud.Reset(H.Primitives._length);
	for (uint32 I = 0; I < H.Primitives._length; ++I)
	{
		const auto& P = H.Primitives._buffer[I];
		if (P.Space != SimNetGateway_Protocol_DdsPlayer_GizmoSpaceViewCanvas) continue;
		FHudPrim& O = Hud.AddDefaulted_GetRef();
		O.Shape = uint8(P.Shape); O.Align = uint8(P.TextAlign); O.Style = uint8(P.TextStyle);
		O.Colour = Rgba(P.ColourRgba); O.Fill = Rgba(P.FillRgba); O.Width = P.Width; O.Stroke = P.StrokeWidth;
		if (P.Text[0]) O.Text = UTF8_TO_TCHAR(P.Text);
		const bool bBox = P.Shape == SimNetGateway_Protocol_DdsPlayer_GizmoShapeBox;
		for (uint32 K = 0; K < P.Points._length; ++K)
		{
			const auto& V = P.Points._buffer[K];
			if (bBox && K == 1) { O.Extra = FVector3f(float(V.X), float(V.Y), float(V.Z)); continue; }
			O.Points.Add(FVector2f(float(V.X), float(V.Y)));
		}
	}
	Buttons.Reset(H.Buttons._length);
	for (uint32 I = 0; I < H.Buttons._length; ++I)
	{
		const auto& B = H.Buttons._buffer[I];
		HrotDpsDevice::FButton& O = Buttons.AddDefaulted_GetRef();
		O.Kind = uint8(B.Kind); O.Element = B.Element; O.State = uint8(B.State); O.X = B.X; O.Y = B.Y; O.W = B.W; O.H = B.H; O.Hotkey = B.Hotkey;
	}
	if (HudDevice != HudBoundsLoggedFor && Hud.Num())
	{
		// the HUD's extent on HROT's 1280 x 720 canvas (live 2026-12-12: the RWS console drew past the screen's right and bottom edges)
		HudBoundsLoggedFor = HudDevice;
		FBox2f Pts(ForceInit), Zones(ForceInit);
		for (const FHudPrim& P : Hud) for (const FVector2f& V : P.Points) Pts += V;
		for (const HrotDpsDevice::FButton& B : Buttons) { Zones += FVector2f(B.X, B.Y); Zones += FVector2f(B.X + B.W, B.Y + B.H); }
		UE_LOG(LogTemp, Display, TEXT("HROT device %d HUD: %d primitives within (%.0f, %.0f) - (%.0f, %.0f), %d zones within (%.0f, %.0f) - (%.0f, %.0f) on the 1280 x 720 canvas"),
			HudDevice, Hud.Num(), Pts.Min.X, Pts.Min.Y, Pts.Max.X, Pts.Max.Y, Buttons.Num(), Zones.Min.X, Zones.Min.Y, Zones.Max.X, Zones.Max.Y);
	}
	++HudRevision;
}

void FHrotDpsDevices::OnLaser(const void* Sample, bool bValid, bool bAlive, int32 KeyEmitter)
{
	if (!bValid) { if (!bAlive) Lasers.Remove(KeyEmitter); return; }   // disposed: the laser went off
	const auto& L = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Laser*>(Sample);
	FLaser& O = Lasers.FindOrAdd(L.EmitterId);
	O.Id = L.EmitterId; O.Origin = FVector3d(L.Origin.X, L.Origin.Y, L.Origin.Z); O.Direction = FVector3f(L.Direction.X, L.Direction.Y, L.Direction.Z);
	O.Band = L.Band; O.bPreview = L.Preview; O.BeamEye = L.BeamEye; O.BeamNight = L.BeamNight; O.BeamThermal = L.BeamThermal;
	O.FadeLengthM = L.FadeLengthM; O.MaxRangeM = L.MaxRangeM;
	O.Spots.Reset();
	for (uint32 I = 0; I < L.Points._length; ++I)
	{
		const auto& P = L.Points._buffer[I];
		O.Spots.Add({ FVector3d(P.At.X, P.At.Y, P.At.Z), P.RangeM, P.SpotEye, P.SpotNight, P.SpotThermal });
	}
}

void FHrotDpsDevices::CycleView(int32 Dir)
{
	TArray<int32> Ids; for (const FDevice& D : Devices) Ids.Add(D.Id);
	Viewed = HrotDpsDevice::Cycle(Viewed, Ids, Dir);
}
