using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// What invaders can buy before a fight. They pay with a part of the threat that the fight has
// anyway, so it gets no harder because of them: the planner has that much less for its squads.
public static class InvasionOffer
{
	// How much of the threat all invaders get together, and the most of it when they are many
	private const float Share = 0.4f;
	private const float MostShare = 0.6f;

	// Enough for a Gunship, whatever the fight is
	private const int LeastThreat = 3;

	private const int MostKinds = 8;

	// The own ship and those that the game flies
	public const int MostShips = 5;

	private const string Folder = "res://enemies/";
	private const string Usual = "gunship";

	// Every enemy that is fun to fly, and what it is like to do that. Not the pairs, those that
	// only cling to ships or shield others, and everything that is a fight of its own.
	private static readonly Dictionary<string, string> Texts = new()
	{
		[Usual] = "Quick guns. Circle around them",
		["missile_frigate"] = "Slow, with homing missiles",
		["lancer"] = "A long shot after a warning",
		["bulwark"] = "Its plate stops shots from ahead",
		["torpedo_bomber"] = "Torpedoes that ignore shields",
		["splitter"] = "Breaks into more ships",
		["bandit"] = "Fast, with a small laser",
		["screener"] = "Shoots down their missiles",
		["minelayer"] = "Leaves mines behind",
		["escort_carrier"] = "Fighters that you give orders",
		["veil"] = "Clouds that hide your side",
		["carrier"] = "Fighters and bombers to order",
		["flint"] = "Kinetic guns, close to them",
		["basalt"] = "Slow and very tough",
		["obelisk"] = "Slugs along a line you show",
		["monolith"] = "Heavy missiles from far away",
		["corsair"] = "Flies with a weapon of theirs",
		["phantom"] = "Cloaked until it attacks",
		["assault_gunship"] = "A big gunship, more of all",
		["pendulum"] = "A beam that swings twice",
		["monitor"] = "Shells from very far away",
		["swarm_frigate"] = "Swarms of small missiles",
		["sickle"] = "Fast, with burning lasers",
		["pincer"] = "Lasers from both sides",
		["spindle"] = "A long laser that turns slowly",
		["husk"] = "A huge hull full of lasers",
		["sundial"] = "Shadows that burst, twice"
	};

	private static string GetPath(string kind) => Folder + kind + ".tscn";

	private static GameData.EnemyInfo Get(string path) => GameData.GetEnemy(Effects.Load(path));

	public static string GetText(string path) => Texts.GetValueOrDefault(path.GetFile().GetBaseName(), "");

	public static int GetCost(string path) => Get(path).Cost;

	// For each invader. Threat is what the fight buys its squads with.
	public static int GetBudget(float threat, int invaders)
	{
		float part = Mathf.Min(threat * Share, threat * MostShare / invaders);

		return Mathf.Max(Mathf.RoundToInt(part), LeastThreat);
	}

	// The scenes of what fits to this fight and is cheap enough: first what comes in it anyway,
	// then the newest of all others
	public static string[] Find(EncounterData data, int row, int budget)
	{
		HashSet<string> own = data.Squads
			.Where(squad => squad.IsUnlocked(row) && squad.StillComes(row))
			.SelectMany(squad => squad.Members)
			.Select(member => member.Enemy.ResourcePath)
			.ToHashSet();

		return Texts.Keys
			.Select(GetPath)
			.Where(path =>
			{
				GameData.EnemyInfo info = Get(path);

				if (info.Cost > budget || info.FirstRow > row || info.LastRow < row)
					return false;

				// Others may not fit into the corridors
				return own.Contains(path) || !data.IsBuilt || path == GetPath(Usual);
			})
			.OrderByDescending(path => path == GetPath(Usual))
			.ThenByDescending(own.Contains)
			.ThenByDescending(path => Get(path).FirstRow)
			.Take(MostKinds)
			.OrderBy(path => Get(path).Cost)
			.ThenBy(path => Get(path).FirstRow)
			.ToArray();
	}

	public static bool CanBuy(IReadOnlyCollection<string> picked, IReadOnlyCollection<string> offered, int budget)
	{
		return picked.Count <= MostShips && picked.All(offered.Contains) && picked.Sum(GetCost) <= budget;
	}

	// The first one is the own ship. Whoever has picked nothing in time flies a Gunship.
	public static PlannedWave CreateWave(long invaderId, IReadOnlyCollection<string> picked)
	{
		if (picked == null || picked.Count == 0)
			picked = new[] { GetPath(Usual) };

		var wave = new PlannedWave { IsBought = true, Kind = ArrivalKind.Side };

		wave.Members.Add(new PlannedMember { Enemy = Effects.Load(picked.First()), Count = 1, FlownBy = invaderId });

		foreach (var kind in picked.Skip(1).GroupBy(path => path))
			wave.Members.Add(new PlannedMember { Enemy = Effects.Load(kind.Key), Count = kind.Count() });

		return wave;
	}
}
