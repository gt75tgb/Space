using Godot;

// One answer to an event. The numbers count for every player.
[GlobalClass]
public partial class EventChoiceData : Resource
{
	[Export]
	public string Text { get; set; }

	// What happened, shown afterwards
	[Export(PropertyHint.MultilineText)]
	public string Result { get; set; }

	// Below 0 it is a price, and everyone has to be able to pay it
	[Export]
	public int Credits { get; set; }

	[Export]
	public int HullPercent { get; set; }

	[Export]
	public int MaxHull { get; set; }

	[Export]
	public int FireRatePercent { get; set; }

	// A random item for each player, already upgraded to this level
	[Export]
	public bool GivesItem { get; set; }

	[Export]
	public int ItemLevel { get; set; }

	// The party can jump over the next row of the map
	[Export]
	public bool SkipsRow { get; set; }

	// From 0 to 1. A fight comes instead of everything above, but when it is
	// certain, the credits are paid before it.
	[Export]
	public float FightChance { get; set; }

	// Which fight that is, -1 for any normal one
	[Export]
	public int FightId { get; set; } = -1;

	// How much of the normal threat comes in that fight, 1.2 is 20% more enemies
	[Export]
	public float FightThreat { get; set; } = 1f;

	// From 0 to 1. How often this goes wrong, and what happens then instead.
	// Players can see how likely that is.
	[Export]
	public float FailChance { get; set; }

	[Export]
	public EventChoiceData Fails { get; set; }

	// The next page of the event, 0 when it is over
	[Export]
	public int NextPage { get; set; }

	// Somebody in the party needs one of these on their ship
	[Export]
	public int[] NeedsItems { get; set; } = { };

	// What that is called, for example "a repair kit"
	[Export]
	public string NeedName { get; set; } = "";

	// Only counts for one player, who is picked together with the choice
	[Export]
	public bool ForOnePlayer { get; set; }

	// That player fights alone, see FightId
	[Export]
	public bool IsDuel { get; set; }

	// Below 0 it is taken away, in percent of what every weapon can hold
	[Export]
	public int AmmoPercent { get; set; }

	// Opens a market afterwards. Prices are this part of normal ones.
	[Export]
	public float MarketPrices { get; set; }

	[Export]
	public EventMemory Remembers { get; set; }

	// Shown before that fight
	[Export(PropertyHint.MultilineText)]
	public string FightResult { get; set; }
}
