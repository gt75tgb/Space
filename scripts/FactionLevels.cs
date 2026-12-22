// The levels in both factions, and everything that they change in a run. In a run
// they are those of the host, and everything else only asks this.
public readonly record struct FactionLevels(int Meridian, int Skarn)
{
	// How much the levels between the weapons give
	public const float FasterShields = 0.1f;
	public const float MorePower = 0.1f;
	public const int FirstMarketCredits = 200;
	public const int PlatedHulls = 10;

	public int Get(Faction faction) => faction switch
	{
		Faction.Meridian => Meridian,
		Faction.Skarn => Skarn,
		_ => 0
	};

	// Whether shops and rewards can have it
	public bool Has(ItemData item) =>
		item.UnlockedBy == Faction.None || Get(item.UnlockedBy) >= item.UnlockLevel;

	public float ShieldRecharge => Meridian >= 2 ? 1f + FasterShields : 1f;
	public float Power => Meridian >= 4 ? 1f + MorePower : 1f;

	// For each player, at their first market
	public int MarketCredits => Skarn >= 2 ? FirstMarketCredits : 0;

	// On top of the maximum, and ships start with it
	public int ExtraArmor => Skarn >= 4 ? PlatedHulls : 0;
}
