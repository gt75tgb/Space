using System.Collections.Generic;
using System.Linq;
using Godot;

public enum UtilityKind
{
	Afterburner,
	EmpPulse,
	Decoy,
	RepairKit,
	Teleport,
	DirectedShield,
	ShieldWave,
	ArmorPlating,
	ShieldLink,
	SlowField,
	Overcharge,
	ReserveBattery,
	PowerWave,
	FireAtWill,
	Anchor,
	SmokeScreen,
	SentryTurret,
	SupplyDrone,
	EmergencyBulkheads,
	FastCharger,
	Countermeasures,
	ExtradimensionalMagazine
}

[GlobalClass]
public partial class UtilityData : ItemData
{
	[Export]
	public UtilityKind Kind { get; set; }

	// Works all the time, without a key
	public bool IsPassive => Kind is
		UtilityKind.ArmorPlating or
		UtilityKind.ReserveBattery or
		UtilityKind.EmergencyBulkheads or
		UtilityKind.ExtradimensionalMagazine;

	// Used up for the rest of the fight, so it has no cooldown
	public bool IsOncePerFight => Kind == UtilityKind.RepairKit;

	// Takes all of the power that the ship has
	public bool UsesAllPower => Kind == UtilityKind.PowerWave;

	// What using it takes from the power of the ship. For items that take all of
	// it, this is how much there has to be.
	[Export]
	public float PowerCost { get; set; }

	public override string GetStats(int itemId)
	{
		if (Kind == UtilityKind.EmergencyBulkheads)
			return "Works once, then it is gone";

		if (Kind == UtilityKind.ReserveBattery)
			return Words.T($"+{UtilityUpgrades.GetNumbers(this, GameData.GetUtilityOption(itemId)).Strength:0} power, always on");

		if (Kind == UtilityKind.ExtradimensionalMagazine)
			return Words.T($"×{UtilityUpgrades.GetNumbers(this, GameData.GetUtilityOption(itemId)).Strength:0.#} ammo, always on");

		if (IsPassive)
			return "Always on";

		if (Kind == UtilityKind.FastCharger)
		{
			UtilityNumbers charge = UtilityUpgrades.GetNumbers(this, GameData.GetUtilityOption(itemId));
			return Words.T($"+{charge.Strength * charge.Duration:0} power in {charge.Duration:0} s  ·  every {Cooldown:0} s");
		}

		string cost = UsesAllPower
			? "all your power"
			: PowerCost > 0f ? Words.T($"{PowerCost:0} power") : "no power";

		float cooldown = UtilityUpgrades.GetNumbers(this, GameData.GetUtilityOption(itemId)).Cooldown;

		return IsOncePerFight ? Words.T($"Once a fight  ·  {cost}") : Words.T($"Every {cooldown:0} s  ·  {cost}");
	}

	public override Color CategoryColor => UiStyle.Power;

	// Seconds until it can be used again
	[Export]
	public float Cooldown { get; set; } = 15f;

	// Seconds that it works
	[Export]
	public float Duration { get; set; }

	// How far it reaches
	[Export]
	public float Radius { get; set; }

	// Top speed with an afterburner, the hull that a repair kit fixes, how much
	// a directed shield stops, the damage of a wave for each point of shield or
	// power, how much faster guns fire, the power of a battery, how many missiles the
	// countermeasures fire, or how many times the ammo a magazine holds, in halves
	[Export]
	public float Strength { get; set; }

	// Its numbers, and then its two options
	public override IEnumerable<ItemStat> GetDetails(int itemId, ShipData ship)
	{
		UtilityOption has = GameData.GetUtilityOption(itemId);

		foreach (ItemStat stat in GetNumbers(itemId, ship))
			yield return stat;

		foreach (UtilityOption option in new[] { UtilityOption.First, UtilityOption.Second })
		{
			// The other one can't be had any more
			if (has != UtilityOption.None && has != option)
				continue;

			UtilityUpgrades.Info info = UtilityUpgrades.Get(Kind, option);
			string change = UtilityUpgrades.DescribeChange(this, option).Replace("\n", ", ");
			string text = change == "" ? info.Text : Words.T($"{info.Text}: {change}");

			yield return new ItemStat(has == option ? "Upgrade" : "Can get", info.Name, text, has != option, has == option);
		}
	}

	private IEnumerable<ItemStat> GetNumbers(int itemId, ShipData ship)
	{
		UtilityOption option = GameData.GetUtilityOption(itemId);
		UtilityNumbers numbers = UtilityUpgrades.GetNumbers(this, option);

		if (numbers.Strength > 0f)
			yield return DescribeStrength(numbers.Strength);

		if (Kind == UtilityKind.Countermeasures)
		{
			yield return new ItemStat("Missiles, craft", "destroyed", "with a single hit. Missiles come first, then craft");
			yield return new ItemStat("Small enemies", Words.T($"{CounterMissile.SmallDamage:0} damage"), "for each hit, about 3 destroy a drone. They come last");
		}

		if (Kind == UtilityKind.ArmorPlating)
		{
			float part = option == UtilityOption.First ? RunState.ThickPlatingPart : RunState.PlatingPart;
			yield return new ItemStat("Armor", $"+{(int)(ship.MaxHull * part)}", "to the most that your ship can have");
		}

		if (numbers.Duration > 0f)
			yield return new ItemStat("Lasts", Words.T($"{numbers.Duration:0.#} s"), "after you use it");

		if (numbers.Radius > 0f)
			yield return new ItemStat(Kind == UtilityKind.Teleport ? "Distance" : "Range", Words.T($"{numbers.Radius:0} px"), "how far it reaches");

		if (IsPassive)
		{
			yield return Kind == UtilityKind.EmergencyBulkheads
				? new ItemStat("Works", "once", "and then it is used up and gone")
				: new ItemStat("Works", "all the time", "there is no key to press");
			yield break;
		}

		yield return IsOncePerFight
			? new ItemStat("Works", "once a fight", "only when your hull is damaged")
			: new ItemStat("Cooldown", Words.T($"{numbers.Cooldown:0.#} s"), "until you can use it again");
		yield return new ItemStat(
			"Power",
			UsesAllPower ? "all of it" : PowerCost > 0f ? $"{PowerCost:0}" : "none",
			UsesAllPower
				? Words.T($"you need at least {PowerCost:0}")
				: Words.T($"each time. Your ship holds {ship.MaxPower:0} without a better reactor")
		);
		yield return new ItemStat(
			"Key",
			FightInput.Device == InputDevice.Pad
				? string.Join(", ", Enumerable.Range(1, Mathf.Max(ship.UtilitySlots, 1)).Select(i => PadBindings.GetName($"utility_{i}")))
				: Words.T($"{KeyBindings.GetName("utility_1", true)} to {KeyBindings.GetName($"utility_{Mathf.Max(ship.UtilitySlots, 1)}", true)}"),
			"depends on the slot it is in"
		);
	}

	// What Strength means is different for every kind
	private ItemStat DescribeStrength(float strength) => Kind switch
	{
		UtilityKind.Afterburner => new ItemStat("Top speed", $"{strength:0}", "while it burns"),
		UtilityKind.RepairKit => new ItemStat("Repairs", Words.T($"{strength:0} hull"), "at once"),
		UtilityKind.DirectedShield => new ItemStat("Stops", Words.T($"{strength:0} damage"), FightInput.Device != InputDevice.Keys ? "from where you aim" : "from where your mouse points"),
		UtilityKind.ShieldWave => new ItemStat("Damage", Words.T($"{strength:0.#} × your shield"), "which is empty after that"),
		UtilityKind.PowerWave => new ItemStat("Damage", Words.T($"{strength:0.#} × your power"), "weaker the further it flies"),
		UtilityKind.Overcharge => new ItemStat("Fire rate", $"×{strength:0.#}", "but your shield is empty after that"),
		UtilityKind.FireAtWill => new ItemStat("Small weapons", $"×{strength:0.#}", "as fast, and they reach 30% further"),
		UtilityKind.SupplyDrone => new ItemStat("Ammo", $"+{strength:0}%", FightInput.Adapt("for the ship closest to your mouse")),
		UtilityKind.Anchor => new ItemStat("Turning", $"×{strength:0.#}", "and the ship stops at once"),
		UtilityKind.EmergencyBulkheads => new ItemStat("Saves you", "with 50% hull", Words.T($"and nothing can hurt you for {strength:0.#} s")),
		UtilityKind.ExtradimensionalMagazine => new ItemStat("Ammo", $"×{strength:0.#}", "in all of your weapons and hangars that need any"),
		UtilityKind.ReserveBattery => new ItemStat("Power", $"+{strength:0}", "to what your ship can hold"),
		UtilityKind.FastCharger => new ItemStat("Charges", Words.T($"+{strength:0} per second"), "on top of what your reactor makes"),
		UtilityKind.Countermeasures => new ItemStat("Fires", Words.T($"{strength:0} missiles"), "in all directions, and each finds a target by itself"),
		_ => new ItemStat("Strength", $"{strength:0.#}", "")
	};
}
