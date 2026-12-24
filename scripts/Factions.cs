using System.Collections.Generic;
using System.Linq;
using Godot;

// The two factions, and how far XP gets in them. Which weapons and ships they unlock
// is in the data of those (UnlockedBy), and what their other levels do is in
// FactionLevels.
public static class Factions
{
	public const int MaxLevel = 7;
	public const int XpPerStop = 10;

	// Every level costs this much more than the one before it
	private const int LevelStep = 500;

	public static readonly Faction[] All = { Faction.Meridian, Faction.Skarn };

	public static string GetName(Faction faction) => faction switch
	{
		Faction.Meridian => "Meridian Accord",
		Faction.Skarn => "The Skarn",
		_ => ""
	};

	public static string GetText(Faction faction) => faction switch
	{
		Faction.Meridian => "Scientists and engineers who keep the jump gates running",
		Faction.Skarn => "Clans that live off wrecks and take what they want",
		_ => ""
	};

	// Only for menus. In fights these colors mean other things.
	public static Color GetColor(Faction faction) => faction switch
	{
		Faction.Meridian => new Color(0.35f, 0.85f, 0.9f),
		Faction.Skarn => new Color(0.88f, 0.4f, 0.2f),
		_ => UiStyle.Quiet
	};

	// From nothing to that level
	public static int GetTotalXp(int level) => LevelStep * level * (level + 1) / 2;

	public static int GetLevel(int xp)
	{
		int level = 0;

		while (level < MaxLevel && xp >= GetTotalXp(level + 1))
			level++;

		return level;
	}

	// What there is of the next level, and what it costs. Both are the same at the top.
	public static (int Xp, int Cost) GetProgress(int xp)
	{
		int level = GetLevel(xp);

		if (level == MaxLevel)
			return (1, 1);

		int before = GetTotalXp(level);
		return (xp - before, GetTotalXp(level + 1) - before);
	}

	// Empty for levels that give something else
	public static WeaponData[] GetWeapons(Faction faction, int level)
	{
		return GameData.Weapons.Weapons
			.Where(weapon => weapon.UnlockedBy == faction && weapon.UnlockLevel == level)
			.ToArray();
	}

	public static ShipData[] GetShips(Faction faction, int level)
	{
		return GameData.Ships.Ships
			.Where(ship => ship.UnlockedBy == faction && ship.UnlockLevel == level)
			.ToArray();
	}

	public static string Describe(Faction faction, int level)
	{
		return (faction, level) switch
		{
			(Faction.Meridian, 2) => $"Shields recharge {FactionLevels.FasterShields * 100f:0}% faster",
			(Faction.Meridian, 4) => $"Ships make {FactionLevels.MorePower * 100f:0}% more power",
			(Faction.Skarn, 2) => $"{FactionLevels.FirstMarketCredits} credits for each player at the first market",
			(Faction.Skarn, 4) => $"{FactionLevels.PlatedHulls} more maximum armor, and ships start with it",
			(Faction.Meridian, 6) => $"Ships fly, speed up and turn {FactionLevels.FasterShips * 100f:0}% faster",
			(Faction.Skarn, 6) => $"{FactionLevels.BiggerHulls} more hull for all ships",
			_ => string.Join(" and ", GetWeapons(faction, level).Select(weapon => weapon.ItemName)
				.Concat(GetShips(faction, level).Select(ship => $"{ship.ShipName}, a ship that markets sell")))
		};
	}

	// What opens between two levels
	public static IEnumerable<string> DescribeNew(Faction faction, int from, int to)
	{
		for (int level = from + 1; level <= to; level++)
			yield return Describe(faction, level);
	}
}
