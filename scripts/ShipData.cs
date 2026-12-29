using System.Collections.Generic;
using System.Linq;
using Godot;

[GlobalClass]
public partial class ShipData : Resource
{
	[Export]
	public int ShipId { get; set; }
	
	[Export]
	public string ShipName { get; set; }

	// Shown in the loadout
	[Export]
	public string Description { get; set; } = "";

	// Can be flown from the start, and is always for sale when the own ship is
	// gone. All others only come up in markets.
	[Export]
	public bool IsStarter { get; set; }

	// From where on markets and packages have it, on the same scale as items. See Sectors.Steps.
	[Export]
	public int FirstRow { get; set; }

	// Markets and packages only have it when the host has reached that level in that
	// faction, see FactionLevels
	[Export]
	public Faction UnlockedBy { get; set; }

	[Export]
	public int UnlockLevel { get; set; }

	// Markets and packages only have it when the host has found that many clues, see Clues
	[Export]
	public int NeedsClues { get; set; }

	[Export]
	public Texture2D Icon { get; set; }

	[Export]
	public PackedScene ShipScene { get; set; }
	
	[Export]
	public PackedScene ShipScenePreview { get; set; }

	[Export]
	public Godot.Collections.Array<Vector2> Mounts { get; set; } = new();

	[Export]
	public int MaxHull { get; set; } = 100;

	// How heavy it is next to all other things, see GameData.GetMass. Only for collisions,
	// it changes nothing about how the ship flies.
	[Export]
	public float Mass { get; set; } = 1f;

	// How it flies. The engine multiplies all of this.

	// Pixels per second
	[Export]
	public float MaxSpeed { get; set; } = 55f;

	// How fast it gets faster, the same forward and backward. Only an engine can
	// make a difference between the two.
	[Export]
	public float Acceleration { get; set; } = 5f;

	// How fast it stops when nothing is pressed. Higher than the acceleration.
	// Also helps when it thrusts against the way it flies.
	[Export]
	public float Braking { get; set; } = 7f;

	[Export]
	public float TurnForce { get; set; } = 0.15f;

	// How quickly it stops to slide sideways, as a part of that speed every second.
	// With 2 it is nearly gone after one and a half seconds.
	[Export]
	public float Grip { get; set; } = 2f;

	// Turning slows itself down by this part of its speed every second, so the
	// turning force decides how fast a ship can turn
	public const float TurnDrag = 0.7f;

	// Degrees per second, after it has turned for a while
	public float TurnSpeed => Mathf.RadToDeg(TurnForce / TurnDrag);

	// The engine that it comes with
	[Export]
	public int EngineId { get; set; }

	// Shared by energy weapons, the shield and utility items
	[Export]
	public float MaxPower { get; set; } = 100f;

	[Export]
	public float PowerPerSecond { get; set; } = 6f;

	// =========================
	// WHAT MAKES IT SPECIAL
	// =========================

	[Export]
	public int UtilitySlots { get; set; } = 4;

	// How long utility items need, as a part of the normal time
	[Export]
	public float CooldownFactor { get; set; } = 1f;

	// How much ammo every shot takes. Below 1 it lasts longer.
	[Export]
	public float AmmoUse { get; set; } = 1f;

	// What a new one has from the start
	[Export]
	public int StartingArmor { get; set; }

	// All bigger weapons that can point at the mouse fire together
	[Export]
	public bool FiresTogether { get; set; }

	// A directed shield that is always up. This is how much it can stop, as a
	// part of the main shield, and 0 for ships without one.
	[Export]
	public float ProjectorShare { get; set; }

	// Seconds from empty to full. A broken one stays down for that long.
	[Export]
	public float ProjectorSeconds { get; set; } = 7f;

	// With its own key all weapons are off, and enemies lose sight of it
	[Export]
	public bool CanHide { get; set; }

	// With its own key it goes back four seconds, see TimeTrail
	[Export]
	public bool TurnsBack { get; set; }

	// A wing of its own, from a hangar that is built in
	[Export]
	public int Fighters { get; set; }

	[Export]
	public PackedScene FighterScene { get; set; }

	// How many hangars can have their wing outside at once, see FlightDeck. The one that is
	// built in doesn't count.
	[Export]
	public int WingsOut { get; set; } = 2;

	// Items that a new one has on it, for ships that nothing of the old one may fit on
	[Export]
	public int[] ComesWith { get; set; } = System.Array.Empty<int>();

	// What its own key does, empty when it has none
	public string SpecialName => CanHide ? "silent running on/off" : TurnsBack ? "back to 4 seconds ago" : "";

	// What markets ask for it, minus the price of the own ship
	[Export]
	public int Price { get; set; }

	// For its popup, next to the ship that the player has now. With an opened large mount
	// both have theirs.
	public IEnumerable<ItemStat> GetDetails(ShipData now, bool hasLargeMount)
	{
		string Compare(string number) => Words.T($"Your {now.ShipName} has {number}");

		yield return new ItemStat("Hull", $"{MaxHull}", Compare($"{now.MaxHull}"));
		yield return new ItemStat(
			"Flying",
			Words.T($"{MaxSpeed:0} speed, {TurnSpeed:0}°/s"),
			Compare(Words.T($"{now.MaxSpeed:0} and {now.TurnSpeed:0}°/s"))
		);
		yield return new ItemStat("Weapons", DescribeGuns(hasLargeMount), Compare(now.DescribeGuns(hasLargeMount)));
		yield return new ItemStat("Utility slots", $"{UtilitySlots}", Compare($"{now.UtilitySlots}"));
		yield return new ItemStat(
			"Power",
			Words.T($"{MaxPower:0}, {PowerPerSecond:0.#} per second"),
			Compare(Words.T($"{now.MaxPower:0} and {now.PowerPerSecond:0.#}"))
		);

		string special = DescribeSpecial();

		if (special != "")
			yield return new ItemStat("Special", "", special);

		yield return new ItemStat("Your things", "", "Come along. What doesn't fit goes to your storage");
	}

	// For example "2 M, 6 S, 1 H"
	public string DescribeGuns(bool hasLargeMount)
	{
		return string.Join(", ", RunState.GetMounts(ShipId, hasLargeMount).Values
			.Where(type => type is SlotType.Small or SlotType.Medium or SlotType.Large or SlotType.Hangar)
			.GroupBy(type => type)
			.OrderBy(group => group.Key == SlotType.Hangar)
			.ThenByDescending(group => group.Key)
			.Select(group => Words.T($"{group.Count()} {UiStyle.GetShortName(group.Key)}")));
	}

	private string DescribeSpecial()
	{
		var parts = new List<string>();

		if (FiresTogether)
			parts.Add("Big weapons fire together, each to its own side");

		if (Fighters > 0)
			parts.Add(Words.T($"A wing of {Fighters} fighters that needs no mount and no spare craft"));

		int hangars = GameData.GetMounts(ShipId).Values.Count(type => type == SlotType.Hangar);

		if (hangars > WingsOut)
		{
			parts.Add(Words.T($"Only {WingsOut} of its {hangars} wings can be out at once"));
			parts.Add("An order for one that is inside calls it, and another lands");
		}

		foreach (var items in ComesWith.GroupBy(itemId => itemId))
			parts.Add(Words.T($"Comes with {items.Count()} × {GameData.GetItem(items.Key).ItemName}"));

		if (ProjectorShare > 0f)
		{
			parts.Add("A directed shield that is always up, also for who is behind it");
			parts.Add(Words.T($"It has {ProjectorShare:P0} of the main shield, and is back {ProjectorSeconds:0.#} s after it breaks"));
		}

		if (CanHide)
			parts.Add("Can switch everything off to hide. The first shot then hits twice as hard");

		if (TurnsBack)
		{
			parts.Add("Goes back to where it was 4 seconds ago, every 45 seconds");
			parts.Add("What it has lost since then is there again: hull, armor and shield");
		}

		if (StartingArmor > 0)
			parts.Add(Words.T($"Comes with {StartingArmor} armor"));

		if (CooldownFactor < 1f)
			parts.Add(Words.T($"Utility items are ready {1f - CooldownFactor:P0} sooner"));

		if (AmmoUse < 1f)
			parts.Add(Words.T($"Shots take {1f - AmmoUse:P0} less ammo"));
		else if (AmmoUse > 1f)
			parts.Add(Words.T($"Shots take {AmmoUse:0.#} times the ammo"));

		// The popup doesn't break lines by itself
		return string.Join(".\n", parts.Select(part => Words.T(part)));
	}
}
