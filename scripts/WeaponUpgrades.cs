using Godot;

// What the augments that change a gun or its shots do, see Augment. A gun knows them as an
// Upgrade: four for every firing type, one bit for each, in the place of the level in its item
// ID (GameData.GetUpgrades).
public static class WeaponUpgrades
{
	public const int PerType = 4;

	// From the bits of one weapon to what they mean
	public static Upgrade Read(FiringType type, int bits) => (Upgrade)((uint)bits << ((int)type * PerType));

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
