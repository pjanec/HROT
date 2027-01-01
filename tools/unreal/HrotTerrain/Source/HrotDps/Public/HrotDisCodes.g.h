// GENERATED from FDP/Engine/Fdp.Core/DisCodes.cs by Hrot.Core.Tests DisCodesUnrealHeaderTests (HROT_GOLDEN_UPDATE=1) — DO NOT EDIT.
// R-1067 (CE-6557): the ONE file of HROT DIS codes; the IG keys its kits / families on these names, never on a number.
#pragma once

#include "CoreMinimal.h"

namespace HrotDisCodes
{
	namespace Kind
	{
		constexpr uint8 Other = 0;
		constexpr uint8 Platform = 1;
		constexpr uint8 Munition = 2;
		constexpr uint8 LifeForm = 3;
		constexpr uint8 Environmental = 4;
		constexpr uint8 CulturalFeature = 5;
		constexpr uint8 Supply = 6;
		constexpr uint8 Radio = 7;
		constexpr uint8 Expendable = 8;
		constexpr uint8 SensorEmitter = 9;
		constexpr uint8 Unit = 11;
	}
	namespace Domain
	{
		constexpr uint8 Other = 0;
		constexpr uint8 Land = 1;
		constexpr uint8 Air = 2;
		constexpr uint8 Surface = 3;
		constexpr uint8 Subsurface = 4;
		constexpr uint8 Space = 5;
	}
	namespace MunitionDomain
	{
		constexpr uint8 AntiAir = 1;
		constexpr uint8 AntiArmor = 2;
		constexpr uint8 AntiGuidedWeapon = 3;
		constexpr uint8 AntiRadar = 4;
		constexpr uint8 AntiSatellite = 5;
		constexpr uint8 AntiShip = 6;
		constexpr uint8 AntiSubmarine = 7;
		constexpr uint8 AntiPersonnel = 8;
		constexpr uint8 BattlefieldSupport = 9;
	}
	namespace Country
	{
		constexpr uint16 Other = 0;
		constexpr uint16 Afghanistan = 1;
		constexpr uint16 Iraq = 102;
		constexpr uint16 Israel = 105;
		constexpr uint16 Sweden = 205;
		constexpr uint16 Russia = 222;
		constexpr uint16 UnitedStates = 225;
	}
	namespace LifeFormCategory
	{
		constexpr uint8 ConventionalArmedForces = 10;
		constexpr uint8 Army = 11;
		constexpr uint8 AirForce = 13;
		constexpr uint8 SpecialForces = 30;
		constexpr uint8 LawEnforcement = 50;
		constexpr uint8 NonMilitaryGovernment = 70;
		constexpr uint8 IrregularForces = 100;
		constexpr uint8 TerroristCombatant = 101;
		constexpr uint8 Insurgent = 102;
		constexpr uint8 Paramilitary = 110;
		constexpr uint8 Humanitarian = 120;
		constexpr uint8 Civilian = 130;
		constexpr uint8 Mammal = 200;
		constexpr uint8 CombatantFirst = 10;
		constexpr uint8 CombatantLast = 49;
		constexpr uint8 IrregularFirst = 90;
		constexpr uint8 IrregularLast = 119;
		constexpr uint8 LawFirst = 50;
		constexpr uint8 LawLast = 89;
		constexpr uint8 CivilianFirst = 120;
		constexpr uint8 CivilianLast = 139;
		constexpr uint8 AnimalFirst = 200;
		constexpr uint8 AnimalLast = 209;
	}
	namespace Equipment
	{
		constexpr uint8 None = 0;
		constexpr uint8 WeaponNonSpecific = 1;
		constexpr uint8 AssaultRifle = 5;
		constexpr uint8 SniperRifle = 15;
		constexpr uint8 Shotgun = 25;
		constexpr uint8 GrenadeLauncher = 30;
		constexpr uint8 MachineGun = 35;
		constexpr uint8 AntiTankRocket = 45;
		constexpr uint8 AntiTankMissile = 50;
		constexpr uint8 FlameThrower = 65;
		constexpr uint8 Mortar = 75;
		constexpr uint8 Handgun = 80;
		constexpr uint8 Manpads = 85;
		constexpr uint8 DroneGun = 95;
		constexpr uint8 EquipmentNonSpecific = 150;
		constexpr uint8 Sensors = 151;
	}
	namespace HrotWeapon
	{
		constexpr uint8 Bow = 200;
		constexpr uint8 Crossbow = 201;
		constexpr uint8 Warrior = 202;
	}
	namespace Extra
	{
		constexpr uint8 Child = 30;
		constexpr uint8 AdultMale = 70;
		constexpr uint8 ElderlyMale = 90;
		constexpr uint8 Girl = 130;
		constexpr uint8 AdultFemale = 170;
		constexpr uint8 ElderlyFemale = 190;
		constexpr uint8 IrregularFlock = 4;
		constexpr uint8 HrotVariant = 200;
		constexpr uint8 HrotVariant2 = 201;
	}
	namespace LandCategory
	{
		constexpr uint8 Tank = 1;
		constexpr uint8 ArmoredFightingVehicle = 2;
		constexpr uint8 ArmoredUtilityVehicle = 3;
		constexpr uint8 SelfPropelledArtillery = 4;
		constexpr uint8 TowedArtillery = 5;
		constexpr uint8 SmallWheeledUtility = 6;
		constexpr uint8 LargeWheeledUtility = 7;
		constexpr uint8 SmallTrackedUtility = 8;
		constexpr uint8 LargeTrackedUtility = 9;
		constexpr uint8 Mortar = 10;
		constexpr uint8 AirDefence = 28;
		constexpr uint8 FixedGun = 42;
		constexpr uint8 FixedLauncher = 43;
		constexpr uint8 Unmanned = 50;
		constexpr uint8 Motorcycle = 80;
		constexpr uint8 Car = 81;
		constexpr uint8 Bus = 82;
		constexpr uint8 CargoTruck = 83;
	}
	namespace WeaponSystem
	{
		constexpr uint8 GunHmg = 1;
		constexpr uint8 GunMinigun = 2;
		constexpr uint8 GunRwsMg = 3;
		constexpr uint8 GunSentry = 4;
		constexpr uint8 GunAa = 5;
		constexpr uint8 GunPickUpRifle = 6;
		constexpr uint8 GunPickUpPistol = 7;
		constexpr uint8 LauncherAtgm = 1;
		constexpr uint8 LauncherAtRocket = 2;
		constexpr uint8 LauncherManpads = 3;
		constexpr uint8 LauncherCharge = 4;
	}
	namespace Engineer
	{
		constexpr uint8 BulldozerSub = 22;
		constexpr uint8 MineClearerSub = 31;
		constexpr uint8 BridgeLayerSub = 4;
		constexpr uint8 FloatingBridgeSub = 200;
	}
	namespace Hrot
	{
		constexpr uint8 PickupSub = 4;
		constexpr uint8 RadarSamSub = 200;
		constexpr uint8 FpvDroneSub = 200;
		constexpr uint8 ReconDroneSub = 201;
		constexpr uint8 BomberDroneSub = 202;
		constexpr uint8 DragonSub = 199;
		constexpr uint8 CatSub = 220;
		constexpr uint8 RabbitSub = 221;
		constexpr uint8 WreckSub = 200;
		constexpr uint8 TargetArchery = 200;
		constexpr uint8 TargetTenRing = 201;
		constexpr uint8 TargetFullSilhouette = 202;
		constexpr uint8 TargetHalfSilhouette = 203;
		constexpr uint8 TargetHead = 204;
		constexpr uint8 TargetNoShoot = 205;
		constexpr uint8 MunitionFirst = 200;
	}
	namespace Mammal
	{
		constexpr uint8 SmallDog = 1;
		constexpr uint8 MediumDog = 10;
		constexpr uint8 LargeDog = 20;
		constexpr uint8 VeryLargeDogLast = 39;
		constexpr uint8 Sheep = 40;
		constexpr uint8 Goat = 41;
		constexpr uint8 Pig = 50;
		constexpr uint8 Cow = 60;
		constexpr uint8 Ox = 61;
		constexpr uint8 Horse = 80;
		constexpr uint8 Donkey = 81;
		constexpr uint8 Mule = 82;
		constexpr uint8 HorseWithRider = 90;
		constexpr uint8 HorseWithCargo = 91;
		constexpr uint8 Cat = 220;
		constexpr uint8 Rabbit = 221;
	}
	namespace AirLifeForm
	{
		constexpr uint8 Bird = 200;
		constexpr uint8 Insect = 201;
		constexpr uint8 AirMammal = 202;
		constexpr uint8 BirdOther = 0;
		constexpr uint8 Duck = 13;
		constexpr uint8 Chicken = 22;
	}
	namespace Cultural
	{
		constexpr uint8 Bridge = 1;
		constexpr uint8 Obstacle = 5;
		constexpr uint8 TemporaryBuilding = 30;
		constexpr uint8 BridgeAvlb = 11;
		constexpr uint8 BridgeRibbon = 12;
		constexpr uint8 MinefieldHasty = 10;
		constexpr uint8 MinefieldPrepared = 11;
		constexpr uint8 MinefieldScatterable = 12;
		constexpr uint8 Barrier = 15;
		constexpr uint8 Boxes = 21;
		constexpr uint8 Target = 25;
		constexpr uint8 Sandbags = 47;
		constexpr uint8 MetalBarrels = 54;
		constexpr uint8 HrotScenarioMacro = 90;
	}
	namespace ExpendableCategory
	{
		constexpr uint8 Chaff = 1;
		constexpr uint8 Flare = 2;
	}
	namespace AirCategory
	{
		constexpr uint8 Fighter = 1;
		constexpr uint8 Attack = 2;
		constexpr uint8 CargoTanker = 4;
		constexpr uint8 AttackHelicopter = 20;
		constexpr uint8 UtilityHelicopter = 21;
		constexpr uint8 Unmanned = 50;
		constexpr uint8 MiG29Sub = 2;
	}
	namespace UnitEchelon
	{
		constexpr uint8 First = 1;
		constexpr uint8 Last = 9;
	}
	namespace UnitCategory
	{
		constexpr uint8 CivilFirst = 50;
		constexpr uint8 Police = 50;
		constexpr uint8 FireService = 70;
		constexpr uint8 Medical = 120;
		constexpr uint8 CivilOrganisation = 130;
	}
}
