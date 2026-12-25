using System.Collections.Generic;

// Which of its two options a utility item has. The numbers are the bits in its item ID,
// like those of weapons.
public enum UtilityOption
{
	None = 0,
	First = 1,
	Second = 2
}

// What a utility item does with its option. Everything that isn't here is only in its
// UtilityData.
public readonly record struct UtilityNumbers(
	float Strength,
	float Duration,
	float Radius,
	float Cooldown);

// The two options of every utility item. It can be upgraded once, and then it has one of
// them for good. Numbers that change are here, and everything else an option does is where
// the item does its work, see UtilitySlot.Has.
public static class UtilityUpgrades
{
	public const int MaxLevel = 1;
	public const int PerItem = 2;

	// Numbers that are 0 stay the same
	public readonly record struct Info(
		string Name,
		string Text,
		float Strength = 0f,
		float Duration = 0f,
		float Radius = 0f,
		float Cooldown = 0f);

	private static readonly Dictionary<UtilityKind, (Info First, Info Second)> All = new()
	{
		[UtilityKind.Afterburner] = (
			new("Long burn", "Burns twice as long", Duration: 5f),
			new("Slip away", "Missiles that follow you lose you")),
		[UtilityKind.EmpPulse] = (
			new("Long stun", "Stuns longer", Duration: 5f),
			new("Shield breaker", "Takes the shields of all enemies it hits")),
		[UtilityKind.Decoy] = (
			new("Remote", "Appears where your cursor is"),
			new("Long life", "Stays longer", Duration: 8f)),
		[UtilityKind.RepairKit] = (
			new("Plates", "Also adds 15 armor"),
			new("Emergency", "Repairs twice as much below 30% hull")),
		[UtilityKind.Teleport] = (
			new("Double jump", "A second jump within 3 seconds is free"),
			new("Hard landing", "40 damage around where you land, and pushes small enemies away")),
		[UtilityKind.DirectedShield] = (
			new("Thick", "Stops more", Strength: 45f),
			new("Reflector", "Shots that hit it fly back with half of their damage")),
		[UtilityKind.ShieldWave] = (
			new("Held back", "You keep a third of your shield"),
			new("Ring", "Goes in all directions, but not as far", Radius: 450f)),
		[UtilityKind.ArmorPlating] = (
			new("Thicker", "Even more maximum armor"),
			new("Spare plates", "15 armor comes back after every fight")),
		[UtilityKind.ShieldLink] = (
			new("Long link", "Lasts longer", Duration: 9f),
			new("Both ways", "Their shield also covers you")),
		[UtilityKind.SlowField] = (
			new("Follows you", "Moves along with your ship"),
			new("Thick air", "Also slows the enemies in it")),
		[UtilityKind.Overcharge] = (
			new("Safety fuse", "Your shield only falls to half"),
			new("Free fire", "Shots cost no ammo and no power while it lasts")),
		[UtilityKind.ReserveBattery] = (
			new("Bigger", "Holds more", Strength: 110f),
			new("Generator", "Also makes 1.5 more power per second")),
		[UtilityKind.PowerWave] = (
			new("Full force", "Doesn't get weaker on its way"),
			new("Short circuit", "Small enemies that it hits can't fire for 2 seconds")),
		[UtilityKind.FireAtWill] = (
			new("Longer", "Lasts longer", Duration: 8f),
			new("Iron wall", "Small weapons don't miss, and do double damage to missiles and craft")),
		[UtilityKind.Anchor] = (
			new("Dig in", "40% less damage from shots while it holds"),
			new("Steady aim", "Your big weapon loads twice as fast while it holds")),
		[UtilityKind.SmokeScreen] = (
			new("More smoke", "Bigger and longer", Duration: 10f, Radius: 450f),
			new("Choking", "Small enemies in it can't fire")),
		[UtilityKind.SentryTurret] = (
			new("Second barrel", "Twice the damage"),
			new("Shield relay", "Also charges the shields of your party close to it, 2 per second")),
		[UtilityKind.SupplyDrone] = (
			new("Full load", "Brings more ammo", Strength: 35f),
			new("Batteries", "Also brings 50 power and 20 shield")),
		[UtilityKind.FastCharger] = (
			new("Longer", "Charges longer", Duration: 8f),
			new("Kick start", "Also gives 40 power at once")),
		[UtilityKind.Countermeasures] = (
			new("Full racks", "Fires 4 more missiles", Strength: 16f),
			new("Shock heads", "Stuns small enemies for 2 s, and ready sooner", Cooldown: 24f)),
		[UtilityKind.ExtradimensionalMagazine] = (
			new("One more dimension", "Holds even more", Strength: 2.5f),
			new("Echo", "A quarter of all shots cost no ammo")),
		[UtilityKind.EmergencyBulkheads] = (
			new("Full shield", "Your shield is also full when they save you"),
			new("Last stand", "All your weapons fire twice as fast for 6 seconds after it"))
	};

	public static Info Get(UtilityKind kind, UtilityOption option)
	{
		return option == UtilityOption.Second ? All[kind].Second : All[kind].First;
	}

	public static UtilityNumbers GetNumbers(UtilityData data, UtilityOption option)
	{
		Info info = option == UtilityOption.None ? default : Get(data.Kind, option);

		return new UtilityNumbers(
			info.Strength > 0f ? info.Strength : data.Strength,
			info.Duration > 0f ? info.Duration : data.Duration,
			info.Radius > 0f ? info.Radius : data.Radius,
			info.Cooldown > 0f ? info.Cooldown : data.Cooldown
		);
	}

	// For example "5 s → 8 s", empty when no number changes
	public static string DescribeChange(UtilityData data, UtilityOption option)
	{
		UtilityNumbers now = GetNumbers(data, UtilityOption.None);
		UtilityNumbers then = GetNumbers(data, option);
		var changes = new List<string>();

		if (data.Kind == UtilityKind.ArmorPlating && option == UtilityOption.First)
			changes.Add(Words.T($"+{RunState.PlatingPart * 100f:0}% → +{RunState.ThickPlatingPart * 100f:0}% of your hull"));

		if (then.Strength != now.Strength)
			changes.Add(Words.T($"{now.Strength:0.#} → {then.Strength:0.#}{GetUnit(data.Kind)}"));

		if (then.Duration != now.Duration)
			changes.Add(Words.T($"{now.Duration:0.#} s → {then.Duration:0.#} s"));

		if (then.Radius != now.Radius)
			changes.Add(Words.T($"{now.Radius:0} px → {then.Radius:0} px"));

		if (then.Cooldown != now.Cooldown)
			changes.Add(Words.T($"{now.Cooldown:0.#} s → {then.Cooldown:0.#} s cooldown"));

		return string.Join("\n", changes);
	}

	// Behind its strength
	private static string GetUnit(UtilityKind kind) => kind switch
	{
		UtilityKind.SupplyDrone => "% ammo",
		UtilityKind.Countermeasures => " missiles",
		UtilityKind.ExtradimensionalMagazine => " times the ammo",
		_ => ""
	};
}
