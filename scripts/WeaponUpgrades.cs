using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Godot;

// The upgrades that weapons choose from when they level up: four for every firing
// type. A weapon has three levels, and every one of them is a choice between two
// that it doesn't have yet. What a weapon has is one bit for each of its four, and
// that is the level in its item ID, see GameData.GetUpgrades.
public static class WeaponUpgrades
{
	public const int PerType = 4;
	public const int MaxLevel = 3;

	// Short enough for a card
	public readonly record struct Info(Upgrade Upgrade, string Name, string Text);

	private static readonly Info[] All =
	{
		new(Upgrade.HeavyRounds, "Heavy rounds", "50% more damage"),
		new(Upgrade.Piercing, "Piercing", "Shots fly on through the first enemy"),
		new(Upgrade.Ranging, "Ranging", "Every hit in a row adds 10%, up to 60%"),
		new(Upgrade.StoppingPower, "Stopping power", "Hits push small enemies back and slow them"),

		new(Upgrade.BigBlast, "Big blast", "The blast reaches 50% further"),
		new(Upgrade.DirectHit, "Direct hit", "Double damage in the middle of the blast"),
		new(Upgrade.MoreShells, "More shells", "Two more shells at the sides, but each is a bit weaker"),
		new(Upgrade.Cloud, "Cloud", "Leaves a cloud that hurts, and destroys missiles and craft"),

		new(Upgrade.BigWarheads, "Big warheads", "50% more damage"),
		new(Upgrade.Homing, "Homing", "Turns toward enemies in front of it"),
		new(Upgrade.FastLoading, "Fast loading", "Loads 30% faster, and half of the shots are free"),
		new(Upgrade.FastStart, "Fast start", "At full speed right away, and can't be shot down"),

		new(Upgrade.QuickStart, "Quick start", "The beam grows twice as fast"),
		new(Upgrade.Focus, "Focus", "Up to 80% stronger the longer it stays on one enemy"),
		new(Upgrade.Sweep, "Sweep", "Goes through everything in its line"),
		new(Upgrade.Efficient, "Efficient", "30% less power"),

		new(Upgrade.HighVoltage, "High voltage", "50% more damage"),
		new(Upgrade.MoreBolts, "More bolts", "Hits two more enemies"),
		new(Upgrade.Discharge, "Discharge", "Bolts without a target hit the closest enemy"),
		new(Upgrade.Paralysis, "Paralysis", "Small enemies can't fire for a second"),

		new(Upgrade.SmallHeavyRounds, "Heavy rounds", "50% more damage"),
		new(Upgrade.SharpEyes, "Sharp eyes", "Aims exactly, and reaches 25% further"),
		new(Upgrade.Interceptor, "Interceptor", "Double damage to missiles and craft"),
		new(Upgrade.RapidFire, "Rapid fire", "Fires 50% faster"),

		new(Upgrade.StrongBeam, "Strong beam", "Works 50% better"),
		new(Upgrade.LongArm, "Long arm", "Reaches 50% further"),
		new(Upgrade.TwoAtOnce, "Two at once", "Also works on whoever is closest to the first one"),
		new(Upgrade.Afterglow, "Afterglow", "Goes on for 4 seconds after the beam is gone"),

		new(Upgrade.BiggerWing, "Bigger wing", "40% more craft"),
		new(Upgrade.Dogfighters, "Dogfighters", "Double damage to craft and missiles"),
		new(Upgrade.FirstStrike, "First strike", "The first run on every new target does double damage"),
		new(Upgrade.QuickDeck, "Quick deck", "Builds craft twice as fast, and half of them cost no spare")
	};

	// The place is the one among the four of its type, from 0 to 3
	public static Info Get(FiringType type, int place) => All[(int)type * PerType + place];

	public static IEnumerable<Info> GetAll(FiringType type) => All.Skip((int)type * PerType).Take(PerType);

	// From the bits of one weapon to what they mean
	public static Upgrade Read(FiringType type, int bits) => (Upgrade)((uint)bits << ((int)type * PerType));

	public static int CountLevels(int bits) => BitOperations.PopCount((uint)bits);

	// For example "Ranging, Piercing"
	public static string Describe(Upgrade upgrades)
	{
		return string.Join(", ", All.Where(info => upgrades.HasFlag(info.Upgrade)).Select(info => Words.T(info.Name)));
	}

	// =========================
	// WHAT THEY CHANGE
	// =========================

	private const float More = 1.5f;

	// Everything about the gun itself. Called once, when it has its normal numbers.
	public static void Apply(Gun gun)
	{
		Upgrade upgrades = gun.Upgrades;

		if ((upgrades & (Upgrade.HeavyRounds | Upgrade.BigWarheads | Upgrade.HighVoltage |
			Upgrade.SmallHeavyRounds | Upgrade.StrongBeam)) != 0)
		{
			gun.DamageFactor *= More;
		}

		if (upgrades.HasFlag(Upgrade.MoreShells))
			gun.DamageFactor *= gun.BulletsPerShot == 1 ? ThreeShells : FiveShells;

		if (upgrades.HasFlag(Upgrade.FastLoading))
		{
			gun.FireRate *= 1.3f;
			gun.FreeShots = 0.5f;
		}

		if (upgrades.HasFlag(Upgrade.Efficient))
			gun.PowerCost *= 0.7f;

		if (upgrades.HasFlag(Upgrade.SharpEyes))
		{
			gun.Inaccuracy = 0f;
			gun.NormalReach = 1.25f;
		}

		if (upgrades.HasFlag(Upgrade.LongArm))
			gun.NormalReach = More;

		if (upgrades.HasFlag(Upgrade.RapidFire))
			gun.FireRate *= More;

		if (upgrades.HasFlag(Upgrade.BiggerWing) && gun is Hangar hangar)
			hangar.WingSize = Mathf.RoundToInt(hangar.WingSize * 1.4f);

		if (upgrades.HasFlag(Upgrade.QuickDeck))
		{
			gun.FireRate *= 2f;
			gun.FreeShots = 0.5f;
		}

		gun.ReachFactor = gun.NormalReach;
	}

	// And about what it fires, before that enters the tree
	public static void ApplyToShot(Node shot, Upgrade upgrades)
	{
		float blast = upgrades.HasFlag(Upgrade.BigBlast) ? More : 1f;
		int bolts = upgrades.HasFlag(Upgrade.MoreBolts) ? 2 : 0;

		switch (shot)
		{
			case Bullet bullet:
				bullet.ExplosionRadius *= blast;

				if (bullet is SunOrb orb)
					orb.BurnRadius *= blast;

				if (bullet is RiftMissile rift && upgrades.HasFlag(Upgrade.FastStart))
					rift.StartFast();

				break;

			case MortarShell shell:
				shell.ExplosionRadius *= blast;
				break;

			case OwnMine mine:
				mine.ExplosionRadius *= blast;
				break;

			case ArcBolt arc:
				arc.Jumps += bolts;
				break;

			case StormBurst storm:
				storm.Targets += bolts;
				break;
		}
	}

	// How many bullets leave the barrel with every shot. One is always in the middle, so
	// that something hits where the player aims.
	public static int CountShells(Gun gun)
	{
		return gun.BulletsPerShot + (gun.Upgrades.HasFlag(Upgrade.MoreShells) ? 2 : 0);
	}

	// What more shells leave of the damage of each. Two more matter less to a gun that
	// has several already.
	private const float ThreeShells = 0.7f;
	private const float FiveShells = 0.9f;

	// How much more than normal something does to that body
	public static float GetFactor(Upgrade upgrades, Node2D body)
	{
		return upgrades.HasFlag(Upgrade.Interceptor) && body is Missile or WingCraft ? 2f : 1f;
	}
}
