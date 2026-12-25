using System.Collections.Generic;
using Godot;

// Multiplies the power of a ship, see ShipData. Every ship has a basic one, which changes
// nothing.
[GlobalClass]
public partial class ReactorData : ItemData
{
	// How much the ship can hold
	[Export]
	public float Capacity { get; set; } = 1f;

	// How fast it comes back
	[Export]
	public float Recharge { get; set; } = 1f;

	public override string Category => "Reactor";

	public override Color CategoryColor => UiStyle.Power;

	public override string GetStats(int itemId)
	{
		var changes = new List<string>();

		if (Capacity != 1f)
			changes.Add(Words.T($"{Capacity - 1f:+0%;-0%} max power"));

		if (Recharge != 1f)
			changes.Add(Words.T($"{Recharge - 1f:+0%;-0%} recharge"));

		return changes.Count == 0 ? "Changes nothing" : string.Join(", ", changes);
	}

	public override IEnumerable<ItemStat> GetDetails(int itemId, ShipData ship)
	{
		yield return new ItemStat("Most power", Compare(ship.MaxPower, Capacity), "what your ship can hold");
		yield return new ItemStat("Recharge", Compare(ship.PowerPerSecond, Recharge), "per second, before the engine changes it");
	}

	private static string Compare(float ship, float factor)
	{
		return factor == 1f ? $"{ship:0.#}" : Words.T($"{ship:0.#} → {ship * factor:0.#}  ({factor - 1f:+0%;-0%})");
	}
}
