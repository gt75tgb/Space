using System.Collections.Generic;
using System.Linq;
using Godot;

// Everything that goes on a ship: weapons, shields and utility items.
[GlobalClass]
public partial class ItemData : Resource
{
	// Below 1000. Upgraded items use the rest, see GameData.AtLevel.
	[Export]
	public int ItemId { get; set; }

	[Export]
	public string ItemName { get; set; }

	[Export]
	public string Description { get; set; }

	// Made for helping others, so it isn't offered to somebody alone
	[Export]
	public bool NeedsTeammate { get; set; }

	// The most important numbers in one line, for one with that ID
	public virtual string GetStats(int itemId) => "";

	// What kind of item it is, for the small print on its card
	public virtual string Category => SlotType.ToString();

	public virtual Color CategoryColor => UiStyle.Quiet;

	// Everything about it, for tooltips
	public virtual string FullDescription =>
		string.Join("\n", new[] { ItemName, Rarity.ToString(), Description, GetStats(ItemId) }
			.Where(line => !string.IsNullOrEmpty(line))
			.Select(line => Words.T(line)));

	// Every number that matters, for the popup. Ship is the one it is for.
	public virtual IEnumerable<ItemStat> GetDetails(int itemId, ShipData ship)
	{
		yield break;
	}

	[Export]
	public int Price { get; set; }

	[Export]
	public Texture2D Icon { get; set; }

	[Export]
	public SlotType SlotType { get; set; }

	// Better items are rarer, in shops, rewards, salvage and events
	[Export]
	public Rarity Rarity { get; set; }

	// Shops and rewards only have it from this depth on, from 0 to 29. See
	// RunMap.GetDepth.
	[Export]
	public int FirstRow { get; set; }

	// False for what you only get at the start of a run
	[Export]
	public bool CanBeFound { get; set; } = true;

	// Shops and rewards only have it when the host has reached that level in that
	// faction, see FactionLevels
	[Export]
	public Faction UnlockedBy { get; set; }

	[Export]
	public int UnlockLevel { get; set; }

	// Shops and rewards only have it when the host has found that many clues, see Clues
	[Export]
	public int NeedsClues { get; set; }
}
