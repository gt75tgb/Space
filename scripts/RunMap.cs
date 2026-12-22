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

	public bool IsDanger => Condition != TwistKind.None;

	// Indexes of the nodes you can travel to from here
	public List<int> Next = new();

	public bool IsFight =>
		Type is NodeType.Combat or NodeType.Elite or NodeType.Boss;
}

// The branching map of one sector. Rows are counted from 0 here, so the first stop is
// on row 0 and the boss on row 9.
public class RunMap
{
	public const int Rows = 10;
	public const int Columns = 5;

	// More of them make a wide map, and few a narrow one
	private const int FewestPaths = 4;
	private const int MostPaths = 6;

	private const int SalvageRow = 4;
	private const int RepairRow = 8;
	private const int BossRow = 9;
	// In the first sector and in all others
	private const int FirstEliteRow = 3;
	private const int LaterEliteRow = 1;

	// Every route has come past a market by then
	private const int LastMarketRow = 5;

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

	public int GetDepth(MapNode node) => Sector * Rows + node.Row;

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
	// FIGHTS
	// =========================

	// How many stops pay double, and between which rows they are
	private const int DangerStops = 2;
	private const int FirstDangerRow = 2;
	private const int LastDangerRow = 7;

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

	// Late in the run mostly those that only happen there
	public static EncounterData[] GetFights(NodeType type, int depth, Random random)
	{
		EncounterData[] options = GameData.Encounters.Encounters
			.Where(data => data.Type == type && data.FirstRow <= depth)
			.ToArray();
		EncounterData[] hard = options
			.Where(data => data.FirstRow >= FightPlanner.HardRow)
			.ToArray();

		return hard.Length > 0 && random.Next(100) < HardFightPercent ? hard : options;
	}

	private const int HardFightPercent = 60;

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
		{
			EncounterData fight = GameData.GetEncounter(node.EncounterId);
			TwistKind[] kinds = Twists.Conditions
				.Where(twist => twist.Fits(fight, GetDepth(node)))
				.Select(twist => twist.Kind)
				.ToArray();

			if (kinds.Length > 0)
				node.Condition = kinds[random.Next(kinds.Length)];
		}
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
		var from = new List<int>();
		var to = new List<int>();

		foreach (var pair in Nodes)
		{
			nodes.Add(pair.Key);
			types.Add((int)pair.Value.Type);
			fights.Add(pair.Value.EncounterId);
			conditions.Add((int)pair.Value.Condition);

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
			["nodes"] = nodes.ToArray(),
			["types"] = types.ToArray(),
			["fights"] = fights.ToArray(),
			["conditions"] = conditions.ToArray(),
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
		int[] nodes = data["nodes"].AsInt32Array();
		int[] types = data["types"].AsInt32Array();
		int[] fights = data["fights"].AsInt32Array();
		int[] conditions = data["conditions"].AsInt32Array();
		int[] from = data["from"].AsInt32Array();
		int[] to = data["to"].AsInt32Array();

		for (int i = 0; i < nodes.Length; i++)
		{
			MapNode node = map.GetOrAdd(nodes[i] / Columns, nodes[i] % Columns);
			node.Type = (NodeType)types[i];
			node.EncounterId = fights[i];
			node.Condition = (TwistKind)conditions[i];
		}

		for (int i = 0; i < from.Length; i++)
			map.Nodes[from[i]].Next.Add(to[i]);

		return map;
	}
}
