using System;
using System.Collections.Generic;
using System.Linq;

// What every augment is and which weapons it fits. What they do is in WeaponUpgrades for
// those that are an Upgrade, and in ShipAugments for the others. The numbers of those are in
// AugmentRules.
public static class Augments
{
	private const int FirstUpgrade = 100;

	// Every augment has one style or more, and only goes on weapons with one of them. WorksOn is
	// for those that also need a certain type of weapon, see AugmentTexts.GetTarget.
	public readonly record struct Info(Augment Augment, Rarity Rarity, WeaponStyle Styles, Func<WeaponData, bool> WorksOn)
	{
		public bool Fits(WeaponData weapon) => (weapon.Style & Styles) != 0 && WorksOn(weapon);
	}

	// Helpers don't do any damage
	private static bool DoesDamage(WeaponData weapon) => weapon.FiringType != FiringType.Helper;

	// Lightning has the style of a beam too, but it is gone at once
	private static bool IsNotSteady(WeaponData weapon) => DoesDamage(weapon) && weapon.FiringType != FiringType.Beam;

	private static bool IsKineticOrMissile(WeaponData weapon) =>
		weapon.Style == WeaponStyle.Missile || weapon.Kind == DamageKind.Kinetic;

	private static Info For(Augment augment, Rarity rarity, WeaponStyle styles) =>
		new(augment, rarity, styles, DoesDamage);

	private static Info For(Augment augment, Rarity rarity, WeaponStyle styles, Func<WeaponData, bool> worksOn) =>
		new(augment, rarity, styles, worksOn);

	private static Info For(Augment augment, Rarity rarity, WeaponStyle styles, params FiringType[] types) =>
		new(augment, rarity, styles, weapon => types.Contains(weapon.FiringType));

	private static readonly Dictionary<Augment, Info> All = new[]
	{
		For(Augment.PlasmaFire, Rarity.Uncommon, WeaponStyle.Any),
		For(Augment.Electrified, Rarity.Uncommon, WeaponStyle.Any, IsNotSteady),
		For(Augment.HighVelocity, Rarity.Rare, WeaponStyle.Missile | WeaponStyle.Bullet | WeaponStyle.Artillery, IsKineticOrMissile),
		For(Augment.DeepFrost, Rarity.Uncommon, WeaponStyle.Beam | WeaponStyle.Bullet),
		For(Augment.Siphon, Rarity.Common, WeaponStyle.Beam | WeaponStyle.Bullet),
		For(Augment.Grudge, Rarity.Common, WeaponStyle.Beam | WeaponStyle.Bullet | WeaponStyle.Craft),
		For(Augment.PointBlank, Rarity.Common, WeaponStyle.Beam | WeaponStyle.Bullet),
		For(Augment.Ambush, Rarity.Common, WeaponStyle.Missile | WeaponStyle.Bullet | WeaponStyle.Artillery),
		For(Augment.Overkill, Rarity.Uncommon, WeaponStyle.Missile | WeaponStyle.Bullet),
		For(Augment.ChainReaction, Rarity.Rare, WeaponStyle.Missile | WeaponStyle.Artillery | WeaponStyle.Craft),
		For(Augment.Undertow, Rarity.Uncommon, WeaponStyle.Missile | WeaponStyle.Artillery),
		For(Augment.Recycler, Rarity.Common, WeaponStyle.Missile | WeaponStyle.Bullet | WeaponStyle.Artillery | WeaponStyle.Craft),
		For(Augment.Finisher, Rarity.Common, WeaponStyle.Any),
		For(Augment.BlindSide, Rarity.Common, WeaponStyle.Any),
		For(Augment.Rampage, Rarity.Rare, WeaponStyle.Any),
		For(Augment.Suppression, Rarity.Uncommon, WeaponStyle.Any),
		For(Augment.Bypass, Rarity.Rare, WeaponStyle.Any),
		For(Augment.BeamSustainer, Rarity.Uncommon, WeaponStyle.Beam, FiringType.Beam),
		For(Augment.HeavyProjectiles, Rarity.Uncommon, WeaponStyle.Beam | WeaponStyle.Missile | WeaponStyle.Bullet | WeaponStyle.Artillery, IsNotSteady),

		For(Augment.HeavyRounds, Rarity.Common, WeaponStyle.Bullet, FiringType.Gun),
		For(Augment.Piercing, Rarity.Uncommon, WeaponStyle.Bullet, FiringType.Gun),
		For(Augment.Ranging, Rarity.Common, WeaponStyle.Bullet, FiringType.Gun),
		For(Augment.StoppingPower, Rarity.Common, WeaponStyle.Bullet, FiringType.Gun),

		For(Augment.BigBlast, Rarity.Common, WeaponStyle.Artillery, FiringType.Blast),
		For(Augment.DirectHit, Rarity.Common, WeaponStyle.Artillery, FiringType.Blast),
		For(Augment.MoreShells, Rarity.Uncommon, WeaponStyle.Artillery, FiringType.Blast),
		For(Augment.Cloud, Rarity.Uncommon, WeaponStyle.Artillery, FiringType.Blast),

		For(Augment.BigWarheads, Rarity.Common, WeaponStyle.Missile, FiringType.Missile),
		For(Augment.Homing, Rarity.Uncommon, WeaponStyle.Missile, FiringType.Missile),
		For(Augment.FastLoading, Rarity.Uncommon, WeaponStyle.Missile, FiringType.Missile),
		For(Augment.FastStart, Rarity.Common, WeaponStyle.Missile, FiringType.Missile),

		For(Augment.QuickStart, Rarity.Common, WeaponStyle.Beam, FiringType.Beam),
		For(Augment.Focus, Rarity.Uncommon, WeaponStyle.Beam, FiringType.Beam),
		For(Augment.Sweep, Rarity.Uncommon, WeaponStyle.Beam, FiringType.Beam),
		For(Augment.Efficient, Rarity.Common, WeaponStyle.Beam, FiringType.Beam),

		For(Augment.HighVoltage, Rarity.Common, WeaponStyle.Beam, FiringType.Lightning),
		For(Augment.MoreBolts, Rarity.Uncommon, WeaponStyle.Beam, FiringType.Lightning),
		For(Augment.Discharge, Rarity.Common, WeaponStyle.Beam, FiringType.Lightning),
		For(Augment.Paralysis, Rarity.Uncommon, WeaponStyle.Beam, FiringType.Lightning),

		For(Augment.HotLoads, Rarity.Common, WeaponStyle.Missile | WeaponStyle.Bullet | WeaponStyle.Artillery, FiringType.Small),
		For(Augment.SharpEyes, Rarity.Common, WeaponStyle.Missile | WeaponStyle.Bullet | WeaponStyle.Artillery, FiringType.Small),
		For(Augment.Interceptor, Rarity.Common, WeaponStyle.Missile | WeaponStyle.Bullet | WeaponStyle.Artillery, FiringType.Small),
		For(Augment.RapidFire, Rarity.Uncommon, WeaponStyle.Missile | WeaponStyle.Bullet | WeaponStyle.Artillery, FiringType.Small),

		For(Augment.StrongBeam, Rarity.Common, WeaponStyle.Beam, FiringType.Helper),
		For(Augment.LongArm, Rarity.Common, WeaponStyle.Beam, FiringType.Helper),
		For(Augment.TwoAtOnce, Rarity.Uncommon, WeaponStyle.Beam, FiringType.Helper),
		For(Augment.Afterglow, Rarity.Common, WeaponStyle.Beam, FiringType.Helper),

		For(Augment.BiggerWing, Rarity.Uncommon, WeaponStyle.Craft, FiringType.Hangar),
		For(Augment.Dogfighters, Rarity.Common, WeaponStyle.Craft, FiringType.Hangar),
		For(Augment.FirstStrike, Rarity.Common, WeaponStyle.Craft, FiringType.Hangar),
		For(Augment.QuickDeck, Rarity.Uncommon, WeaponStyle.Craft, FiringType.Hangar)
	}.ToDictionary(info => info.Augment);

	public static IEnumerable<Info> Everything => All.Values;

	// Also false for None. An older save can have one that isn't in the game any more.
	public static bool IsKnown(Augment augment) => All.ContainsKey(augment);

	public static Info Get(Augment augment) => All[augment];

	// Without a weapon it never does
	public static bool Fits(Augment augment, WeaponData weapon) =>
		weapon != null && IsKnown(augment) && Get(augment).Fits(weapon);

	// How many of them a weapon can have. Bigger ones have more, because a ship has few of
	// those.
	public static int CountSlots(WeaponData weapon) => weapon.SlotType switch
	{
		SlotType.Small => AugmentRules.SmallSlots,
		SlotType.Large => AugmentRules.LargeSlots,
		_ => AugmentRules.MediumSlots
	};

	// How many a player gets at once. A ship has many small weapons, so one alone would hardly
	// matter.
	public static int CountCopies(Augment augment) =>
		augment is >= Augment.HotLoads and <= Augment.RapidFire ? AugmentRules.SmallCopies : 1;

	// The rarer it is, the later it comes, see Rarities.Shuffle. Everyone gets its place by
	// itself, so what a player already has never changes the order of the others.
	public static Augment[] Shuffle(Random random)
	{
		int seed = random.Next();

		return All.Values
			.OrderBy(info => -Math.Log(1.0 - DailyRun.MixToPart(seed, (int)info.Augment)) / Rarities.GetWeight(info.Rarity))
			.Select(info => info.Augment)
			.ToArray();
	}

	public static int GetPrice(Augment augment) => Get(augment).Rarity switch
	{
		Rarity.Common => AugmentRules.CommonPrice,
		Rarity.Uncommon => AugmentRules.UncommonPrice,
		_ => AugmentRules.RarePrice
	};

	// =========================
	// UPGRADES
	// =========================

	// None for those of ShipAugments
	public static Upgrade GetUpgrade(Augment augment) =>
		(int)augment >= FirstUpgrade ? (Upgrade)(1u << ((int)augment - FirstUpgrade)) : Upgrade.None;

	// What the guns know about: one bit for every place among the four of their type. They are
	// a part of the item ID, see GameData.GetUpgrades.
	public static int GetBits(WeaponData weapon, IEnumerable<Augment> augments)
	{
		int bits = 0;

		foreach (Augment augment in augments)
		{
			if (!Fits(augment, weapon) || GetUpgrade(augment) == Upgrade.None)
				continue;

			bits |= 1 << (((int)augment - FirstUpgrade) % WeaponUpgrades.PerType);
		}

		return bits;
	}

	// The other way round, for saves from before weapons had slots for them
	public static IEnumerable<Augment> FromBits(WeaponData weapon, int bits)
	{
		return Enumerable.Range(0, WeaponUpgrades.PerType)
			.Where(place => (bits & (1 << place)) != 0)
			.Select(place => FromPlace(weapon, place));
	}

	public static Augment FromPlace(WeaponData weapon, int place)
	{
		return (Augment)(FirstUpgrade + (int)weapon.FiringType * WeaponUpgrades.PerType + place);
	}
}
