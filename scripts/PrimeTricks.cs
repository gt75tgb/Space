using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The list of all tricks of prime enemies: what players read about them, from when on they
// come, and which enemies can have them.
public static class PrimeTricks
{
	// Tough ones make the enemy last longer by themselves, so it gets less hull for them.
	// Loud ones let more shots fly, so its own guns get less.
	private readonly record struct Entry(
		PrimeTrick Trick,
		string Name,
		string Text,
		int FirstRow,
		bool IsTough = false,
		bool IsLoud = false);

	// Two lines in the list before a fight would be too much, so keep the texts short
	private static readonly Entry[] All =
	{
		new(PrimeTrick.BattleOrders, "Battle orders", "others near it fire faster", 0, IsLoud: true),
		new(PrimeTrick.HotGuns, "Hot guns", "weak while its guns cool", 0, IsTough: true),
		new(PrimeTrick.SelfRepair, "Self-repair", "repairs itself when left alone", 0, IsTough: true),
		new(PrimeTrick.LastStand, "Last stand", "closes its plates near the end", 0, IsTough: true, IsLoud: true),
		new(PrimeTrick.Avenger, "Avenger", "stronger with every loss near it", Sectors.Steps, IsTough: true),
		new(PrimeTrick.BloodBond, "Blood bond", "shares its damage with another", Sectors.Steps, IsTough: true),
		new(PrimeTrick.AdaptivePlating, "Adaptive plating", "gets used to one kind of damage", Sectors.Steps, IsTough: true),
		new(PrimeTrick.Decoys, "Decoys", "makes two images of itself", Sectors.Steps),
		new(PrimeTrick.StaticField, "Static field", "ships near it charge half as fast", Sectors.Steps),
		new(PrimeTrick.DistressCall, "Distress call", "calls for help when it is hurt", Sectors.Steps),
		new(PrimeTrick.Vendetta, "Vendetta", "hunts whoever hurts it the most", Sectors.Steps)
	};

	// More hull, armor and shield than a normal one
	private const float Health = 1.8f;
	private const float ToughHealth = 1.5f;

	// More damage from its guns
	private const float Damage = 1.25f;
	private const float LoudDamage = 1.1f;

	// These need somebody around them
	private const int LeastOthers = 2;

	private static Entry Find(PrimeTrick trick) => All.FirstOrDefault(entry => entry.Trick == trick);

	public static string GetName(PrimeTrick trick) => Words.T(Find(trick).Name);

	// For example "Battle orders: others near it fire faster"
	public static string Describe(PrimeTrick trick)
	{
		Entry entry = Find(trick);
		return Words.T($"{entry.Name}: {entry.Text}");
	}

	public static float GetHealth(PrimeTrick trick) => Find(trick).IsTough ? ToughHealth : Health;
	public static float GetDamage(PrimeTrick trick) => Find(trick).IsLoud ? LoudDamage : Damage;

	// What the planner knows about a fight. Taken are the tricks that are already in it.
	public readonly record struct Fight(int Row, int Players, int Others, bool CanCallHelp, IReadOnlyCollection<PrimeTrick> Taken);

	// Always takes one number from the dice, whatever fits
	public static PrimeTrick Pick(GameData.EnemyInfo enemy, Fight fight, Random random)
	{
		PrimeTrick[] options = All
			.Where(entry => entry.FirstRow <= fight.Row && Fits(entry.Trick, enemy, fight))
			.Select(entry => entry.Trick)
			.ToArray();
		double roll = random.NextDouble();

		if (TestPrimes.Trick is { } forced && Fits(forced, enemy, fight))
			return forced;

		// Self-repair fits everybody, so it is only empty when another one has that already
		return options.Length > 0 ? options[(int)(roll * options.Length)] : PrimeTrick.SelfRepair;
	}

	private static bool Fits(PrimeTrick trick, GameData.EnemyInfo enemy, Fight fight)
	{
		if (fight.Taken.Contains(trick))
			return false;

		return trick switch
		{
			// Both at once would say two different things about who has to go first
			PrimeTrick.BattleOrders => fight.Others >= LeastOthers && !fight.Taken.Contains(PrimeTrick.Avenger),
			PrimeTrick.Avenger => fight.Others >= LeastOthers && !fight.Taken.Contains(PrimeTrick.BattleOrders),
			PrimeTrick.BloodBond => fight.Others >= LeastOthers,

			// Lasers have pauses of their own
			PrimeTrick.HotGuns => enemy.HasGuns && !enemy.HasLasers,
			PrimeTrick.LastStand => !enemy.EndsWithBang,
			PrimeTrick.Decoys => enemy.CanHaveImages,

			// The others stay away from ships
			PrimeTrick.StaticField => enemy.Role is EnemyRole.Fighter or EnemyRole.Tank,

			// The pair would call twice
			PrimeTrick.DistressCall => fight.CanCallHelp && !enemy.IsPair,
			PrimeTrick.Vendetta => fight.Players > 1 && enemy.HasGuns && enemy.Role is not EnemyRole.Support,
			_ => true
		};
	}

	public static Trick Create(PrimeTrick trick) => trick switch
	{
		PrimeTrick.BattleOrders => new BattleOrdersTrick(),
		PrimeTrick.Avenger => new AvengerTrick(),
		PrimeTrick.BloodBond => new BloodBondTrick(),
		PrimeTrick.HotGuns => new HotGunsTrick(),
		PrimeTrick.SelfRepair => new SelfRepairTrick(),
		PrimeTrick.LastStand => new LastStandTrick(),
		PrimeTrick.AdaptivePlating => new AdaptivePlatingTrick(),
		PrimeTrick.Decoys => new DecoysTrick(),
		PrimeTrick.StaticField => new StaticFieldTrick(),
		PrimeTrick.DistressCall => new DistressCallTrick(),
		PrimeTrick.Vendetta => new VendettaTrick(),
		_ => null
	};
}
