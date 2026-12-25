using System.Collections.Generic;
using System.Linq;
using Godot;

// The two factions, and how far XP gets in them. The Skarn that join the party are the
// Unsung, because all others are the enemy. Which items and ships they unlock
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
		Faction.Skarn => "The Unsung",
		_ => ""
	};

	public static string GetText(Faction faction) => faction switch
	{
		Faction.Meridian => "Humans and lithoids. You are what is left of their fleet",
		Faction.Skarn => "Skarn who have lost the song. They still fight, but for pay",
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

	// Weapons and utility items. Empty for levels that give something else.
	public static ItemData[] GetItems(Faction faction, int level)
	{
		return GameData.Items
			.Where(item => item.UnlockedBy == faction && item.UnlockLevel == level)
			.ToArray();
	}

	public static ShipData[] GetShips(Faction faction, int level)
	{
		return GameData.Ships.Ships
			.Where(ship => ship.UnlockedBy == faction && ship.UnlockLevel == level)
			.ToArray();
	}

	// Everything that a level gives. A bonus can come together with an item.
	public static string Describe(Faction faction, int level)
	{
		string things = string.Join(Words.T(" and "), GetItems(faction, level).Select(item => Words.T(item.ItemName))
			.Concat(GetShips(faction, level).Select(ship => Words.T($"{ship.ShipName}, a ship that markets sell"))));

		return string.Join(". ", new[] { things, DescribeBonus(faction, level) }.Where(text => text != ""));
	}

	// Empty for levels without one
	public static string DescribeBonus(Faction faction, int level)
	{
		return (faction, level) switch
		{
			(Faction.Meridian, 2) => Words.T($"Shields recharge {FactionLevels.FasterShields * 100f:0}% faster"),
			(Faction.Meridian, 4) => Words.T($"Ships make {FactionLevels.MorePower * 100f:0}% more power"),
			(Faction.Skarn, 2) => Words.T($"{FactionLevels.FirstMarketCredits} credits for each player at the first market"),
			(Faction.Skarn, 4) => Words.T($"{FactionLevels.PlatedHulls} more maximum armor, and ships start with it"),
			(Faction.Meridian, 6) => Words.T($"Ships fly, speed up and turn {FactionLevels.FasterShips * 100f:0}% faster"),
			(Faction.Skarn, 6) => Words.T($"{FactionLevels.BiggerHulls} more hull for all ships"),
			_ => ""
		};
	}

	// The number of the bonus of a level, and the color of what it is about
	public static (string Value, Color Color) GetBonus(Faction faction, int level)
	{
		return (faction, level) switch
		{
			(Faction.Meridian, 2) => ($"+{FactionLevels.FasterShields * 100f:0}%", UiStyle.Shield),
			(Faction.Meridian, 4) => ($"+{FactionLevels.MorePower * 100f:0}%", UiStyle.Power),
			(Faction.Meridian, 6) => ($"+{FactionLevels.FasterShips * 100f:0}%", UiStyle.Engine),
			(Faction.Skarn, 2) => ($"+{FactionLevels.FirstMarketCredits}", UiStyle.Credits),
			(Faction.Skarn, 4) => ($"+{FactionLevels.PlatedHulls}", UiStyle.Armor),
			(Faction.Skarn, 6) => ($"+{FactionLevels.BiggerHulls}", UiStyle.Hull),
			_ => ("", Colors.White)
		};
	}

	// What opens between two levels
	public static IEnumerable<string> DescribeNew(Faction faction, int from, int to)
	{
		for (int level = from + 1; level <= to; level++)
			yield return Describe(faction, level);
	}
}
