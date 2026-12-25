using System.Collections.Generic;
using System.Linq;
using Godot;

// Multiplies how a ship flies, see ShipData. 1 changes nothing. Fits every ship.
[GlobalClass]
public partial class EngineData : ItemData
{
	// How much of an upgrade an engine gets. More would be too much.
	private const float UpgradePart = 0.4f;

	[Export]
	public float Speed { get; set; } = 1f;

	[Export]
	public float Acceleration { get; set; } = 1f;

	// Of the same acceleration as forward
	[Export]
	public float Reverse { get; set; } = 1f;

	[Export]
	public float Braking { get; set; } = 1f;

	[Export]
	public float Turning { get; set; } = 1f;

	// The power that the ship makes
	[Export]
	public float Power { get; set; } = 1f;

	// Every ship comes with one that can't be found, sold or stored
	public bool ComesWithShip => !CanBeFound;

	// How much better it flies because of its level. Power is 1 for an engine
	// that isn't upgraded, see GameData.GetPower.
	public static float GetFactor(float power) => 1f + (power - 1f) * UpgradePart;

	public override string GetStats(int itemId)
	{
		float power = GameData.GetPower(itemId);

		float factor = GetFactor(power);
		string changes = List(
			("speed", Speed * factor),
			("accel", Acceleration * factor),
			("turn", Turning * factor)
		);

		return changes == "" ? "Changes nothing" : changes;
	}

	public override string Category => "Engine";

	public override Color CategoryColor => UiStyle.Engine;

	public override string FullDescription
	{
		get
		{
			string more = List(("reverse", Reverse), ("brakes", Braking), ("power", Power));
			return more == "" ? base.FullDescription : Words.T($"{base.FullDescription}\n{more}");
		}
	}

	// For example "+30% speed, -10% accel", without what stays the same
	private static string List(params (string Name, float Factor)[] parts)
	{
		return string.Join(", ", parts
			.Select(part => (part.Name, Percent: Mathf.RoundToInt((part.Factor - 1f) * 100f)))
			.Where(part => part.Percent != 0)
			.Select(part => Words.T($"{part.Percent:+0;-0}% {part.Name}")));
	}

	public override IEnumerable<ItemStat> GetDetails(int itemId, ShipData ship)
	{
		float factor = GetFactor(GameData.GetPower(itemId));

		yield return Compare("Top speed", ship.MaxSpeed, Speed * factor, "how fast it can fly");
		yield return Compare("Acceleration", ship.Acceleration, Acceleration * factor, "how quickly it gets there");
		yield return Compare("Reverse", ship.Acceleration, Reverse * factor, "the same, but backward");
		yield return Compare("Braking", ship.Braking, Braking * factor, "how quickly it stops without a key");
		yield return Compare("Turning", ship.TurnSpeed, Turning * factor, "degrees per second");
		yield return Compare("Power", ship.PowerPerSecond, Power, "per second, for weapons and the shield");
	}

	// What the ship has by itself, and with this engine
	private static ItemStat Compare(string name, float ship, float factor, string text)
	{
		int percent = Mathf.RoundToInt((factor - 1f) * 100f);

		return percent == 0
			? new ItemStat(name, $"{ship:0.#}", text)
			: new ItemStat(name, Words.T($"{ship:0.#} → {ship * factor:0.#}  ({percent:+0;-0}%)"), text);
	}
}
