using System;
using System.Collections.Generic;
using System.Linq;

public enum NodeType
{
	Combat,
	Event,
	Elite,
	Repair,
	Shop,
	Salvage,
	Boss
}

public class MapNode
{
	public int Row;
	public int Column;
	public NodeType Type;

	// The normal fight that waits there, -1 for anything else
	public int EncounterId = -1;

	// What makes it a danger stop, which pays double. None for all others.
	public TwistKind Condition = TwistKind.None;

	// In a daily run: the elite fight or the event that waits there, which the map doesn't
	// show. -1 for anything else, because then it is picked when the party gets there.
	public int Hidden = -1;

	public bool IsDanger => Condition != TwistKind.None;

	// Indexes of the nodes you can travel to from here
	public List<int> Next = new();

	public bool IsFight =>
		Type is NodeType.Combat or NodeType.Elite or NodeType.Boss;
}

// The branching map of one sector. Rows are counted from 0 here, so the first stop is
// on row 0 and the boss on row 11.
public class RunMap
{
	public const int Rows = 12;
	public const int Columns = 5;

	// More of them make a wide map, and few a narrow one
	private const int FewestPaths = 4;
	private const int MostPaths = 6;

	private const int SalvageRow = 5;
	private const int RepairRow = 10;
	private const int BossRow = 11;
	// In the first sector and in all others
	private const int FirstEliteRow = 3;
	private const int LaterEliteRow = 1;

	// Every route has come past a market by then
	private const int LastMarketRow = 6;

	// How often each type shows up on the rows that aren't fixed
	private static readonly (NodeType Type, int Weight)[] Weights =
	{
		(NodeType.Combat, 45),
		(NodeType.Event, 22),
		(NodeType.Elite, 12),
		(NodeType.Repair, 11),
		(NodeType.Shop, 14)
	};

	// Sorted by index, so by row and then by column
	public SortedDictionary<int, MapNode> Nodes { get; } = new();

	// For where the stops are drawn, see MapScreen. The same on every machine.
	public int Seed { get; private set; }

	// Of the run, counted from 0
	public int Sector { get; private set; }

	// How much harder a run gets with every stop, in percent of a step of the depth. That
	// is below 100, so a sector has more stops than steps. See Sectors.
	private const int DepthPerStop = 85;

	// Counted from 0 over the whole run. Only for what players read and for XP, everything
	// that gets harder goes by the depth. Null is before the first stop of this sector.
	public int GetStop(MapNode node)
	{
		return IsArena ? GetDepth(node) : Sector * Rows + (node?.Row ?? 0);
	}

	// Which enemies, fights and items there are by now. Two stops can have the same.
	public int GetDepth(MapNode node)
	{
		if (!IsArena || node == null)
			return Sector * Sectors.Steps + GetStep(node?.Row ?? 0);

		// Two stops for every wave, so that everything that grows over a run fits, and the
		// bosses come where they belong
		int wave = GetWave(node);
		return wave == 1 ? 0 : wave * StopsPerWave - 1;
	}

	// The same scale without steps, so that every stop is a bit harder than the last one
	public float GetHardness(MapNode node)
	{
		return IsArena ? GetDepth(node) : GetStop(node) * DepthPerStop / 100f;
	}

	// Rounded, and the last row is still in its own sector
	private static int GetStep(int row) => Math.Min((row * DepthPerStop + 50) / 100, Sectors.Steps - 1);

	// The first stop of a run with this depth, counted from 0
	public static int GetFirstStop(int depth)
	{
		int row = 0;

		while (row < Rows - 1 && GetStep(row) < depth % Sectors.Steps)
			row++;

		return depth / Sectors.Steps * Rows + row;
	}

	public static int IndexOf(int row, int column) => row * Columns + column;

	// =========================
	// GENERATING
	// =========================

	public static RunMap Generate(Random random, int sector)
	{
		var map = new RunMap { Seed = random.Next(), Sector = sector };
		int paths = random.Next(FewestPaths, MostPaths + 1);

		// Walk a few paths from the first row to the last one before the
		// boss. Nodes only exist where a path goes, so there are no dead ends.
		int firstStart = random.Next(Columns);

		for (int path = 0; path < paths; path++)
		{
			int column = random.Next(Columns);

			if (path == 0)
				column = firstStart;

			// Always offer a choice at the start
			if (path == 1 && column == firstStart)
				column = (column + 1) % Columns;

			map.WalkPath(column, random);
		}

		map.PickTypes(random);
		map.PickFights(random);
		return map;
	}

	// The map of a sector on that day. Also decides what waits at the elites and events,
	// because everybody has to find the same there, whatever they have seen before.
	public static RunMap GenerateDaily(int date, int sector)
	{
		RunMap map = Generate(DailyRun.CreateRandom(date, sector, (int)SeedUse.Map), sector);

		// The maps before this one are the same for everybody, too
		HashSet<int> earlier = Enumerable.Range(0, sector)
			.SelectMany(other => GenerateDaily(date, other).Nodes.Values)
			.Where(node => node.Type == NodeType.Elite)
			.Select(node => node.Hidden)
			.ToHashSet();

		int[] events = GameData.Events.Events.Select(data => data.EventId).ToArray();
		DailyRun.CreateRandom(date, (int)SeedUse.EventOrder).Shuffle(events);

		foreach (int index in map.Nodes.Keys.ToArray())
		{
			MapNode node = map.Nodes[index];
			var random = DailyRun.CreateRandom(date, sector, index, (int)SeedUse.Map);

			if (node.Type == NodeType.Elite)
			{
				int depth = map.GetDepth(node);

				node.Hidden = map.PickHidden(
					index,
					random,
					GetFights(NodeType.Elite, depth, random).Select(data => data.EncounterId).Except(earlier),
					GetPossible(NodeType.Elite, depth, false).Select(data => data.EncounterId).Except(earlier),
					GetPossible(NodeType.Elite, depth, false).Select(data => data.EncounterId)
				);
			}
			else if (node.Type == NodeType.Event)
			{
				// Every sector has its own events, so none can come twice in a run
				node.Hidden = map.PickHidden(
					index,
					random,
					events.Where((_, place) => place % Sectors.Count == sector),
					events
				);
			}
		}

		return map;
	}

	// The first group that has something the party can't have met on the way to that stop.
	// What is on the map less often comes first.
	private int PickHidden(int index, Random random, params IEnumerable<int>[] groups)
	{
		NodeType type = Nodes[index].Type;
		HashSet<int> met = FindBefore(index)
			.Select(other => Nodes[other])
			.Where(other => other.Type == type)
			.Select(other => other.Hidden)
			.ToHashSet();

		int[] options = groups
			.Select(group => group.Where(id => !met.Contains(id)).ToArray())
			.FirstOrDefault(group => group.Length > 0) ?? groups[^1].ToArray();

		random.Shuffle(options);
		return options.MinBy(id => Nodes.Values.Count(node => node.Type == type && node.Hidden == id));
	}

	// Every stop that has a way to this one
	private HashSet<int> FindBefore(int index)
	{
		var before = new HashSet<int>();
		var open = new Queue<int>(new[] { index });

		while (open.TryDequeue(out int next))
		{
			foreach (var pair in Nodes.Where(pair => pair.Value.Next.Contains(next)))
			{
				if (before.Add(pair.Key))
					open.Enqueue(pair.Key);
			}
		}

		return before;
	}

	private void WalkPath(int column, Random random)
	{
		MapNode node = GetOrAdd(0, column);

		for (int row = 1; row < BossRow; row++)
		{
			int nextColumn = PickNextColumn(node, random);
			MapNode next = GetOrAdd(row, nextColumn);

			Connect(node, next);
			node = next;
		}

		Connect(node, GetOrAdd(BossRow, Columns / 2));
	}

	private int PickNextColumn(MapNode node, Random random)
	{
		var options = new List<int> { node.Column };

		foreach (int side in new[] { -1, 1 })
		{
			int column = node.Column + side;

			if (column < 0 || column >= Columns)
				continue;

			// Paths move at most one column at a time, so the only way to
			// cross is a neighbour coming the opposite way.
			bool crosses =
				Nodes.TryGetValue(IndexOf(node.Row, column), out MapNode neighbour) &&
				neighbour.Next.Contains(IndexOf(node.Row + 1, node.Column));

			if (!crosses)
				options.Add(column);
		}

		return options[random.Next(options.Count)];
	}

	private MapNode GetOrAdd(int row, int column)
	{
		int index = IndexOf(row, column);

		if (!Nodes.TryGetValue(index, out MapNode node))
		{
			node = new MapNode { Row = row, Column = column };
			Nodes[index] = node;
		}

		return node;
	}

	private static void Connect(MapNode from, MapNode to)
	{
		int index = IndexOf(to.Row, to.Column);

		if (!from.Next.Contains(index))
			from.Next.Add(index);
	}

	private void PickTypes(Random random)
	{
		// Goes row by row, so the previous stops already have their type
		foreach (var pair in Nodes)
			pair.Value.Type = PickType(pair.Key, pair.Value.Row, random);

		AddMissingMarkets();
	}

	private void AddMissingMarkets()
	{
		// Nodes that can be reached without seeing a market
		var without = new HashSet<int>();

		foreach (var pair in Nodes)
		{
			MapNode node = pair.Value;
			bool isWithout = node.Row == 0 || Nodes.Any(previous =>
				without.Contains(previous.Key) && previous.Value.Next.Contains(pair.Key));

			if (!isWithout || node.Type == NodeType.Shop)
				continue;

			if (node.Row == LastMarketRow)
				node.Type = NodeType.Shop;
			else if (node.Row < LastMarketRow)
				without.Add(pair.Key);
		}
	}

	private NodeType PickType(int index, int row, Random random)
	{
		switch (row)
		{
			case 0: return NodeType.Combat;
			case SalvageRow: return NodeType.Salvage;
			case RepairRow: return NodeType.Repair;
			case BossRow: return NodeType.Boss;
		}

		var options = new List<(NodeType Type, int Weight)>();
		int total = 0;

		foreach (var option in Weights)
		{
			if (!IsAllowed(option.Type, index, row))
				continue;

			options.Add(option);
			total += option.Weight;
		}

		int roll = random.Next(total);

		foreach (var option in options)
		{
			roll -= option.Weight;

			if (roll < 0)
				return option.Type;
		}

		throw new InvalidOperationException("The weights don't add up");
	}

	private bool IsAllowed(NodeType type, int index, int row)
	{
		if (type == NodeType.Elite)
			return row >= (Sector == 0 ? FirstEliteRow : LaterEliteRow);

		if (type != NodeType.Shop && type != NodeType.Repair)
			return true;

		// The next row is all repair stations
		if (type == NodeType.Repair && row == RepairRow - 1)
			return false;

		// Never the same one twice in a row on any path
		foreach (MapNode previous in Nodes.Values)
		{
			if (previous.Row == row - 1 &&
				previous.Type == type &&
				previous.Next.Contains(index))
			{
				return false;
			}
		}

		return true;
	}

	// =========================
	// THE ARENA
	// =========================

	public const int WavesPerRound = 5;

	// What a wave counts for, so that everything that grows over a run fits
	public const int StopsPerWave = 2;

	// One round. There is nothing to choose, so every row has one stop.
	private static readonly NodeType[] RoundWaves =
	{
		NodeType.Combat,
		NodeType.Combat,
		NodeType.Elite,
		NodeType.Combat,
		NodeType.Boss
	};

	// A map of an arena is one round, and its sector is the number of the round, counted
	// from 0
	public bool IsArena { get; private set; }

	// All waves of a round except for the boss are in the same place
	public int LayoutId { get; private set; } = -1;
	public int LayoutSeed { get; private set; }

	// Counted from 1 over the whole arena. Null is right after the last boss.
	public int GetWave(MapNode node) => Sector * WavesPerRound + (node == null ? 0 : node.Row + 1);

	// What the fights of this round have in a fixed place. The obstacles leave room for
	// all of it, so that they are the same in every wave.
	public IEnumerable<WaveData> FixedWaves => Nodes.Values
		.Where(node => node.Type != NodeType.Boss)
		.SelectMany(node => GameData.GetEncounter(node.EncounterId).Waves)
		.Where(wave => wave.IsFixed);

	// Last layout is the one of the round before, and seen are the fights that the party
	// has met already
	public static RunMap GenerateArena(Random random, int round, int bossId, int lastLayout, IReadOnlySet<int> seen)
	{
		int[] layouts = GameData.Encounters.Layouts
			.Select(layout => layout.LayoutId)
			.Where(id => id != lastLayout)
			.ToArray();
		var map = new RunMap
		{
			IsArena = true,
			Seed = random.Next(),
			Sector = round,
			LayoutId = layouts[random.Next(layouts.Length)],
			LayoutSeed = random.Next()
		};
		var used = new HashSet<int>();
		MapNode last = null;

		for (int row = 0; row < RoundWaves.Length; row++)
		{
			MapNode node = map.GetOrAdd(row, 0);

			node.Type = RoundWaves[row];

			if (node.Type == NodeType.Boss)
				node.EncounterId = bossId;
			else
				map.PickArenaFight(node, used, seen, random);

			if (last != null)
				Connect(last, node);

			last = node;
		}

		return map;
	}

	// Never the same one twice in a round, and if possible a new one
	private void PickArenaFight(MapNode node, HashSet<int> used, IReadOnlySet<int> seen, Random random)
	{
		int depth = GetDepth(node);
		EncounterData[] likely = GetFights(node.Type, depth, random, true);
		EncounterData[] all = GetPossible(node.Type, depth, true);

		EncounterData[] options = new[]
			{
				likely.Where(data => !used.Contains(data.EncounterId) && !seen.Contains(data.EncounterId)),
				likely.Where(data => !used.Contains(data.EncounterId)),
				all.Where(data => !used.Contains(data.EncounterId)),
				all
			}
			.Select(group => group.ToArray())
			.First(group => group.Length > 0);

		node.EncounterId = options[random.Next(options.Length)].EncounterId;
		used.Add(node.EncounterId);
	}

	// =========================
	// FIGHTS
	// =========================

	// How many stops pay double, and between which rows they are
	private const int DangerStops = 2;
	private const int FirstDangerRow = 2;
	private const int LastDangerRow = 9;

	// How many rows back a fight can't have been
	private const int FightMemory = 2;

	// Decides which normal fight waits where, so that the map can show it
	private void PickFights(Random random)
	{
		foreach (var row in Nodes.Values.GroupBy(node => node.Row).OrderBy(group => group.Key))
		{
			foreach (MapNode node in row.Where(node => node.Type == NodeType.Combat))
			{
				EncounterData[] options = GetFights(NodeType.Combat, GetDepth(node), random);
				HashSet<int> recent = Nodes.Values
					.Where(other => other.Row >= node.Row - FightMemory && other.Row <= node.Row)
					.Select(other => other.EncounterId)
					.ToHashSet();
				EncounterData[] fresh = options
					.Where(data => !recent.Contains(data.EncounterId))
					.ToArray();

				if (fresh.Length > 0)
					options = fresh;

				node.EncounterId = options[random.Next(options.Length)].EncounterId;
			}
		}

		PickDangers(random);
	}

	// In an arena only those that work in any place
	private static EncounterData[] GetPossible(NodeType type, int depth, bool isArena)
	{
		return GameData.Encounters.Encounters
			.Where(data => data.Type == type && data.FirstRow <= depth && depth <= data.LastRow)
			.Where(data => !isArena || (data.UsesLayouts && data.IsPlain))
			.ToArray();
	}

	// Late in the run mostly those that only happen there
	public static EncounterData[] GetFights(NodeType type, int depth, Random random, bool isArena = false)
	{
		EncounterData[] options = GetPossible(type, depth, isArena);
		EncounterData[] hard = options
			.Where(data => data.FirstRow >= FightPlanner.HardRow)
			.ToArray();

		// With only one or two of them the same fight would come again and again
		int percent = Math.Min(HardFightPercent, PercentPerHardFight * hard.Length);

		return random.Next(100) < percent ? hard : options;
	}

	private const int HardFightPercent = 60;
	private const int PercentPerHardFight = 10;

	// Never the only way to go on
	private void PickDangers(Random random)
	{
		MapNode[] options = Nodes
			.Where(pair =>
				pair.Value.Type == NodeType.Combat &&
				pair.Value.Row is >= FirstDangerRow and <= LastDangerRow &&
				Nodes.Values
					.Where(previous => previous.Next.Contains(pair.Key))
					.All(previous => previous.Next.Count > 1))
			.Select(pair => pair.Value)
			.ToArray();

		random.Shuffle(options);

		foreach (MapNode node in options.Take(DangerStops))
			PickCondition(node, random);
	}

	private void PickCondition(MapNode node, Random random)
	{
		EncounterData fight = GameData.GetEncounter(node.EncounterId);
		TwistKind[] kinds = Twists.Conditions
			.Where(twist => twist.Fits(fight, GetDepth(node)) && FitsPlace(twist.Kind))
			.Select(twist => twist.Kind)
			.ToArray();

		if (kinds.Length > 0)
			node.Condition = kinds[random.Next(kinds.Length)];
	}

	// Those with enough big things to hide behind
	public static readonly int[] RockyLayouts = { 0, 1, 4 };

	// In a run the place is picked after the condition, so there everything fits
	public bool FitsPlace(TwistKind condition)
	{
		return !IsArena || condition != TwistKind.SolarFlare || RockyLayouts.Contains(LayoutId);
	}

	// =========================
	// SENDING
	// =========================

	public Godot.Collections.Dictionary ToDictionary()
	{
		var nodes = new List<int>();
		var types = new List<int>();
		var fights = new List<int>();
		var conditions = new List<int>();
		var hidden = new List<int>();
		var from = new List<int>();
		var to = new List<int>();

		foreach (var pair in Nodes)
		{
			nodes.Add(pair.Key);
			types.Add((int)pair.Value.Type);
			fights.Add(pair.Value.EncounterId);
			conditions.Add((int)pair.Value.Condition);
			hidden.Add(pair.Value.Hidden);

			foreach (int next in pair.Value.Next)
			{
				from.Add(pair.Key);
				to.Add(next);
			}
		}

		return new Godot.Collections.Dictionary
		{
			["seed"] = Seed,
			["sector"] = Sector,
			["arena"] = IsArena,
			["layout"] = LayoutId,
			["layout_seed"] = LayoutSeed,
			["nodes"] = nodes.ToArray(),
			["types"] = types.ToArray(),
			["fights"] = fights.ToArray(),
			["conditions"] = conditions.ToArray(),
			["hidden"] = hidden.ToArray(),
			["from"] = from.ToArray(),
			["to"] = to.ToArray()
		};
	}

	public static RunMap FromDictionary(Godot.Collections.Dictionary data)
	{
		var map = new RunMap
		{
			Seed = data["seed"].AsInt32(),
			Sector = data["sector"].AsInt32()
		};

		// Older saves are always runs
		if (data.TryGetValue("arena", out var isArena))
		{
			map.IsArena = isArena.AsBool();
			map.LayoutId = data["layout"].AsInt32();
			map.LayoutSeed = data["layout_seed"].AsInt32();
		}

		int[] nodes = data["nodes"].AsInt32Array();
		int[] types = data["types"].AsInt32Array();
		int[] fights = data["fights"].AsInt32Array();
		int[] conditions = data["conditions"].AsInt32Array();

		// Older saves don't have it
		int[] hidden = data.TryGetValue("hidden", out var all) ? all.AsInt32Array() : null;
		int[] from = data["from"].AsInt32Array();
		int[] to = data["to"].AsInt32Array();

		for (int i = 0; i < nodes.Length; i++)
		{
			MapNode node = map.GetOrAdd(nodes[i] / Columns, nodes[i] % Columns);
			node.Type = (NodeType)types[i];
			node.EncounterId = fights[i];
			node.Condition = (TwistKind)conditions[i];
			node.Hidden = hidden?[i] ?? -1;
		}

		for (int i = 0; i < from.Length; i++)
			map.Nodes[from[i]].Next.Add(to[i]);

		return map;
	}
}
