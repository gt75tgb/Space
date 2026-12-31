// The numbers of the augments, except for those that are an Upgrade (WeaponUpgrades.Apply).
// What all of them are for is in concepts/augments/AUGMENTS.md.
public static class AugmentRules
{
	// How many one weapon can have
	public const int SmallSlots = 2;
	public const int MediumSlots = 3;
	public const int LargeSlots = 4;

	// Those that only fit small weapons come in pairs
	public const int SmallCopies = 2;

	// How many a player can put into their storage. What gets there by itself, because a weapon
	// or a ship is gone, can be more than that, so that none is ever lost.
	public const int StorageSize = 12;

	// =========================
	// WHERE THEY COME FROM
	// =========================

	// The last one of all these can be anything, also what fits on no weapon of the player.

	// After every fight, this many of the rewards are one
	public const int Rewards = 3;

	// After an elite, a Danger stop or a boss everybody also picks one of these, for free
	public const int Offers = 4;

	public const int AtStations = 4;
	public const int InMarkets = 2;
	public const int InEvents = 3;

	public const int CommonPrice = 200;
	public const int UncommonPrice = 300;
	public const int RarePrice = 450;

	// =========================
	// WHAT THEY DO
	// =========================

	// Seconds between two steps of everything that goes on for a while
	public const double StepTime = 0.5;
	public const int StepsPerFlame = 2;

	// Seconds until nothing is known any more about an enemy that isn't hit
	public const double ForgetTime = 6.0;

	// Plasma fire: how much of what gets past the shield burns, right on the hull
	public const float BurnPart = 0.3f;
	public const int BurnSteps = 8;

	// Electrified: how much of all damage jumps on, into each of those that are close
	public const double SparkTime = 1.5;
	public const float SparkPart = 0.25f;
	public const float SparkRange = 260f;
	public const int SparkTargets = 3;
	public const int MostSparks = 5;

	// High velocity: a shot lives twice as fast, so it still flies as far as before
	public const float VelocityPace = 2f;
	public const float VelocityDamage = 1.2f;

	// Deep frost: what is left of the speed, and how much of its hull and armor a cold enemy
	// does to the others when it bursts
	public const double ColdTime = 2.0;
	public const float ColdSpeed = 0.7f;
	public const float SplinterPart = 0.25f;
	public const float SplinterRadius = 170f;

	public const float SiphonFromShield = 0.15f;
	public const float SiphonFromRest = 0.04f;

	// Grudge: seconds without a hit until it is forgotten
	public const float GrudgePerSecond = 0.08f;
	public const float GrudgeMost = 0.4f;
	public const double GrudgeMemory = 2.0;

	// Point blank: from the edge of the enemy to the middle of the ship
	public const float PointBlankMost = 0.6f;
	public const float PointBlankNear = 180f;
	public const float PointBlankFar = 480f;

	public const float AmbushDamage = 0.6f;
	public const float AmbushLife = 0.9f;

	// Overkill: how much of what was too much goes on into the next one
	public const float OverkillPart = 0.6f;
	public const float OverkillRange = 400f;
	public const int OverkillJumps = 3;
	public const float LeastOverkill = 3f;

	public const float ChainPart = 0.25f;
	public const float ChainRadius = 140f;

	// For everything that bursts
	public const float LeastBlast = 8f;
	public const float MostBlast = 120f;

	public const double PullTime = 1.0;
	public const float PullRange = 300f;
	public const float LeastPull = 50f;
	public const float MostPull = 150f;
	public const int MostPulls = 3;

	// Recycler: for every missile or craft, and what every fifth one brings
	public const float RecyclerPower = 8f;
	public const int RecyclerKills = 5;
	public const float RecyclerAmmo = 0.05f;
	public const int MostReloads = 6;

	// Finisher: only the hull matters, not armor or shield
	public const float FinisherDamage = 1f;
	public const float FinisherHull = 0.3f;

	// Blind side: how far the ship has to be behind the enemy, 0 is right beside it and -1
	// right behind it. Below 0, or it would come and go with everybody who circles.
	public const float BlindSideDamage = 0.4f;
	public const float BlindSideBehind = -0.25f;

	// Rampage: every kill starts the time again
	public const float RampagePerKill = 0.1f;
	public const float RampageMost = 0.8f;
	public const double RampageTime = 8.0;

	// Suppression: what is left of the damage of its guns. Bosses only lose half as much.
	public const double WeakTime = 3.0;
	public const float WeakDamage = 0.8f;
	public const float WeakBossDamage = 0.9f;

	// Bypass: how much of the damage goes right to the hull
	public const float BypassPart = 0.25f;

	// Beam sustainer: what is left of both. Multiplied with everything else that changes them,
	// so with Efficient a beam takes 0.5 × 0.7 of its power.
	public const float SustainerPower = 0.5f;
	public const float SustainerDamage = 0.8f;

	// Heavy projectiles: how much longer loading takes. AugmentTexts says "twice as long".
	public const float HeavyLoading = 2f;
	public const float HeavyDamage = 2.5f;
}
