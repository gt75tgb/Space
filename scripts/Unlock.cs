using System.Collections.Generic;
using System.Linq;
using Godot;

// One thing that a new level of a faction has opened, and how UnlockPopup shows it. It
// has either a picture or a number (Value). Without both the sign of the faction is there.
public sealed record Unlock(string Headline, string Name, string Text, string Hint)
{
	private const string ForHosts = "in every run that you host";

	public Texture2D Picture { get; init; }
	public string Value { get; init; }
	public Color Color { get; init; } = Colors.White;

	// The line below the name, such as how rare it is
	public string Kind { get; init; } = "";
	public Color KindColor { get; init; } = UiStyle.Quiet;

	// The new things first, and then the bonus
	public static List<Unlock> Find(Faction faction, int level)
	{
		List<Unlock> found = Factions.GetItems(faction, level).Select(ForItem)
			.Concat(Factions.GetShips(faction, level).Select(ForShip))
			.ToList();

		if (Factions.DescribeBonus(faction, level) != "")
			found.Add(ForBonus(faction, level));

		return found;
	}

	private static Unlock ForItem(ItemData item) => new(
		item is WeaponData ? "New weapon" : "New utility item",
		item.ItemName,
		FightInput.Adapt(item.Description),
		Words.T($"It can turn up in shops and rewards now, {ForHosts}")
	)
	{
		Picture = item.Icon,
		Color = Rarities.GetColor(item.Rarity),
		Kind = Words.T($"{item.Rarity}  ·  {item.Category}"),
		KindColor = item.CategoryColor
	};

	private static Unlock ForShip(ShipData ship) => new(
		"New ship",
		ship.ShipName,
		ship.Description,
		Words.T($"Markets can sell it now, {ForHosts}")
	)
	{
		Picture = ship.Icon,
		Kind = "Ship",
		KindColor = UiStyle.Good
	};

	private static Unlock ForBonus(Faction faction, int level)
	{
		var (value, color) = Factions.GetBonus(faction, level);

		return new Unlock("New bonus", Factions.DescribeBonus(faction, level), "", Words.T($"From now on, {ForHosts}"))
		{
			Value = value,
			Color = color
		};
	}
}
