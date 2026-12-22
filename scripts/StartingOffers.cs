using System;
using System.Collections.Generic;
using System.Linq;

// What somebody can buy for an empty ship: before a run, and after losing the last one.
public static class StartingOffers
{
	private const int WeaponOffers = 3;
	private const int UtilityOffers = 1;

	// Weapons first, then a utility item, a shield and an engine. The same seed always
	// gives the same ones.
	public static List<ItemData> Pick(Random random, int shipId, bool hasTeammates, FactionLevels unlocks)
	{
		SlotType[] slots = GameData.GetMounts(shipId).Values.ToArray();

		WeaponData[] weapons = GameData.Weapons.Weapons
			.Where(weapon =>
				slots.Contains(weapon.SlotType) &&
				weapon.CanBeFound &&
				unlocks.Has(weapon) &&
				weapon.FirstRow == 0 &&
				weapon.Price <= RunState.StartingCredits &&
				(hasTeammates || !weapon.NeedsTeammate))
			.ToArray();
		var picked = new List<ItemData>(PickWeapons(weapons, random));

		picked.AddRange(Rarities.Shuffle(GetOthers<UtilityData>(hasTeammates, unlocks), random).Take(UtilityOffers));
		picked.AddRange(Rarities.Shuffle(GetOthers<ShieldData>(hasTeammates, unlocks), random).Take(1));
		picked.AddRange(Rarities.Shuffle(GetOthers<EngineData>(hasTeammates, unlocks), random).Take(1));
		return picked;
	}

	private static IEnumerable<T> GetOthers<T>(bool hasTeammates, FactionLevels unlocks) where T : ItemData
	{
		return GameData.Items
			.OfType<T>()
			.Where(item =>
				item.CanBeFound &&
				unlocks.Has(item) &&
				item.FirstRow == 0 &&
				(hasTeammates || !item.NeedsTeammate));
	}

	// A small weapon, and bigger ones that are good against different things. A ship with
	// a large mount always gets something for it. Whatever is missing is filled up with
	// others.
	private static List<WeaponData> PickWeapons(WeaponData[] weapons, Random random)
	{
		WeaponData[] shuffled = Rarities.Shuffle(weapons, random);

		List<WeaponData> picked = shuffled
			.Where(weapon => weapon.SlotType == SlotType.Small)
			.Take(1)
			.Concat(shuffled
				.Where(weapon => weapon.SlotType != SlotType.Small)
				.OrderByDescending(weapon => weapon.SlotType == SlotType.Large)
				.DistinctBy(weapon => weapon.IsHangar ? DamageKind.Normal : weapon.Kind))
			.Take(WeaponOffers)
			.ToList();

		picked.AddRange(shuffled.Except(picked).Take(WeaponOffers - picked.Count).ToArray());
		return picked;
	}
}
