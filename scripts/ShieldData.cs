using System.Collections.Generic;
using Godot;

[GlobalClass]
public partial class ShieldData : ItemData
{
	// How much damage it can stop before it is empty
	[Export]
	public float Capacity { get; set; } = 30f;

	// What it stops of every hit: first this much, and then a part of the
	// rest, from 0 to 1. The armor and the hull get what is left.
	[Export]
	public float FlatBlock { get; set; } = 4f;

	[Export]
	public float BlockShare { get; set; } = 0.5f;

	// How much it charges per second
	[Export]
	public float RechargeRate { get; set; } = 2f;

	// How much power every point takes that it charges. With 0 it charges all the
	// time, also when the ship has no power left, and can't be turned off.
	[Export]
	public float PowerPerPoint { get; set; } = 0.8f;

	public bool NeedsPower => PowerPerPoint > 0f;

	public override string GetStats(int itemId)
	{
		float power = GameData.GetPower(itemId);

		return Words.T($"{Capacity * power:0} shield  ·  stops {FlatBlock:0.#} + {BlockShare * 100f:0}% of a hit");
	}

	public override Color CategoryColor => UiStyle.Shield;

	public override string FullDescription => NeedsPower
		? Words.T($"{base.FullDescription}\nCharges {RechargeRate:0.#} per second, " +
			$"full after {Capacity / RechargeRate:0} s\n" +
			$"Takes {RechargeRate * PowerPerPoint:0.##} power per second")
		: Words.T($"{base.FullDescription}\nCharges {RechargeRate:0.#} per second, " +
			$"full after {Capacity / RechargeRate:0} s\n" +
			$"Takes no power");

	// A hit that the popup uses as an example
	private const float ExampleHit = 10f;

	public override IEnumerable<ItemStat> GetDetails(int itemId, ShipData ship)
	{
		float power = GameData.GetPower(itemId);
		float stopped = Mathf.Min(ExampleHit, FlatBlock);
		stopped += (ExampleHit - stopped) * BlockShare;

		yield return new ItemStat("Shield", $"{Capacity * power:0}", "what it can stop before it breaks");
		yield return new ItemStat("Stops", Words.T($"{FlatBlock:0.#} + {BlockShare * 100f:0}%"), "of every hit, the rest goes to armor and hull");
		yield return new ItemStat("For example", Words.T($"{stopped:0.#} of {ExampleHit:0}"), Words.T($"so {ExampleHit - stopped:0.#} damage gets through"));
		yield return new ItemStat("Charges", Words.T($"{RechargeRate * power:0.#} per second"), Words.T($"from empty to full in {Capacity / RechargeRate:0} s"));

		if (NeedsPower)
			yield return new ItemStat("Power", Words.T($"{RechargeRate * PowerPerPoint * power:0.##} per second"), Words.T($"of the {ship.PowerPerSecond:0.#} your ship makes, while charging"));
		else
			yield return new ItemStat("Power", "none", "charges without any, and can't be turned off");

		yield return new ItemStat("Broken", "back at 25%", "until then it stops nothing");
	}
}
