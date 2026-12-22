using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Builds a fight: the waves that belong to it, and squads that the threat
// budget pays for. The budget grows with the party, the map row and the
// difficulty. Rows are counted over all sectors. More players get more and other enemies instead of tougher ones.
public class FightPlanner
{
	private const float BudgetPerExtraPlayer = 0.85f;

	// Normal enemies are small and weak next to the ships of the party, so there
	// are many of them. Bosses have their own numbers.
	private const float MoreShips = 2.2f;

	// How much more there is with every stop. A new sector starts this many stops
	// easier than the last one has ended.
	private const float BudgetPerRow = 0.05f;
	private const int EasierStart = 3;

	// From here on fights that only happen late are picked more often
	public const int HardRow = 12;
	private const double VariantChance = 0.35;

	// From which stop on there can be prime enemies, and how often a fight has one.
	// With many players there is a chance for a second one.
	private const int PrimeRow = 5;
	private const double PrimeChance = 0.3;
	private const double ElitePrimeChance = 0.6;
	private const int PlayersForTwoPrimes = 3;

	// Squads come two times, or more often with this much threat
	private const float ThreatForThree = 14f;
	private const float ThreatForFour = 26f;

	private const int PlayersForTwoRare = 3;

	// What the cheapest squads cost
	private const float MinSquadCost = 3f;

	// How often threat that is left buys something better than a drone
	private const double StrongChance = 0.8;

	// How far outside of the arena enemies from a random side arrive
	private const float EdgeDistance = 70f;

	// How often there are reinforcements, and after how many seconds at the latest.
	// Normally they come when most of the others are gone, see CombatEncounter.
	private const double ReinforcementChance = 0.7;
	private const float ReinforcementTime = 60f;

	// How much of the threat they are about
	private const float ReinforcementShare = 0.3f;

	// How often a squad that comes later is an ambush close to the party. All
	// others come from the edge of the arena.
	private const double AmbushChance = 0.2;

	// How the last squad came, also in the fight before this one
	private static ArrivalKind _lastKind;

	private readonly EncounterData _data;
	private readonly int _players;
	private readonly int _row;
	private readonly Vector2 _arenaSize;
	private readonly bool _hasRocks;
	private readonly RunRules _rules;
	private readonly Random _random = new();
	private readonly List<PlannedWave> _waves = new();

	// How many squads there are at the least for one player
	private int _groups;

	// Whether the last of them comes later, and how many enemies there can be at the
	// start
	private readonly bool _hasReinforcements;
	private readonly int _mostAtStart;

	private SquadData _lastSquad;

	private FightPlanner(
		EncounterData data,
		int players,
		int row,
		RunRules rules,
		Vector2 arenaSize,
		bool hasRocks,
		bool canReinforce,
		int mostAtStart)
	{
		_hasReinforcements =
			canReinforce && !data.KeepsComing && _random.NextDouble() < ReinforcementChance;
		_mostAtStart = mostAtStart;
		_rules = rules;
		_data = data;
		_players = players;
		_row = row;
		_arenaSize = arenaSize;
		_hasRocks = hasRocks;
	}

	// The waves in the order in which they come. Has rocks is whether there is
	// something to hide behind. Part is how much of the threat is left for them,
	// because a twist can take some of it. Can reinforce is false when something else
	// already comes in the middle of the fight.
	public static List<PlannedWave> Plan(
		EncounterData data,
		int players,
		int row,
		RunRules rules,
		float part,
		Vector2 arenaSize,
		bool hasRocks,
		bool canReinforce,
		int mostAtStart)
	{
		var planner = new FightPlanner(
			data, players, row, rules, arenaSize, hasRocks, canReinforce, mostAtStart);

		planner.AddWaves();
		planner.SpendBudget(rules.Threat * part);
		planner.LimitDrones();
		planner.LimitStart();
		return planner.PutInOrder();
	}

	// =========================
	// THE WAVES OF THE FIGHT
	// =========================

	private void AddWaves()
	{
		float time = 0f;

		foreach (WaveData wave in _data.Waves)
		{
			if (!wave.IsFor(_players) || wave.FirstRow > _row)
				continue;

			time += wave.Delay;

			// What would come later is a part of the reinforcements, if there are any
			bool isLater = !_data.KeepsComing && time > 0f;
			int before = _waves.Count;

			AddWave(wave, isLater ? 0f : time);

			if (!isLater || !_hasReinforcements)
				continue;

			foreach (PlannedWave added in _waves.Skip(before))
				Postpone(added);
		}
	}

	private void AddWave(WaveData wave, float time)
	{
		int count = wave.Count + wave.PerExtraPlayer * (_players - 1);
		int opposite = wave.SplitsUp && _players > 1 ? count / 2 : 0;
		PlannedWave planned = CreateWave(wave, time, count - opposite);

		if (wave.RandomSide)
			MoveToRandomEdge(planned);

		_waves.Add(planned);

		if (opposite == 0)
			return;

		PlannedWave other = CreateWave(wave, time, opposite);

		other.Position = -planned.Position;
		other.FacingDegrees = planned.FacingDegrees + 180f;
		_waves.Add(other);
	}

	private static void Postpone(PlannedWave wave)
	{
		wave.Time = ReinforcementTime;
		wave.IsReinforcement = true;
		wave.ComesWhenClear = true;
	}

	private static PlannedWave CreateWave(WaveData wave, float time, int count)
	{
		return new PlannedWave
		{
			Members = { new PlannedMember { Enemy = wave.Enemy, Count = count } },
			Position = wave.Position,
			FacingDegrees = wave.FacingDegrees,
			Spacing = wave.Spacing,
			Time = time,
			ComesWhenClear = wave.ComesWhenClear,
			MinPlayers = wave.MinPlayers,
			IsFixed = wave.IsFixed,
			IsLeader = wave.IsLeader,
			Chain = wave.Chain,
			Toughness = wave.Toughness
		};
	}

	private void MoveToRandomEdge(PlannedWave wave)
	{
		Vector2 half = _arenaSize / 2f;
		float along = (_random.NextSingle() - 0.5f) * 0.7f;

		(wave.Position, wave.FacingDegrees) = _random.Next(4) switch
		{
			0 => (new Vector2(along * _arenaSize.X, -half.Y - EdgeDistance), 180f),
			1 => (new Vector2(half.X + EdgeDistance, along * _arenaSize.Y), 270f),
			2 => (new Vector2(along * _arenaSize.X, half.Y + EdgeDistance), 0f),
			_ => (new Vector2(-half.X - EdgeDistance, along * _arenaSize.Y), 90f)
		};
	}

	// =========================
	// THE BUDGET
	// =========================

	private static float GetRowFactor(int row)
	{
		return 1f + BudgetPerRow * (row - EasierStart * Sectors.Get(row));
	}

	private void SpendBudget(float difficulty)
	{
		// Fights that only happen later are already made for those rows
		float budget =
			_data.Threat * difficulty * GetRowFactor(_row) / GetRowFactor(_data.FirstRow);

		if (_data.Type != NodeType.Boss)
			budget *= MoreShips;

		float left = 0f;

		// One player after the other, so that the later waves can leave out
		// what was meant for somebody who is gone
		for (int player = 1; player <= _players; player++)
		{
			left += player == 1 ? budget : budget * BudgetPerExtraPlayer;
			left -= GetOwnWaves(player).Sum(wave => wave.Cost);

			if (left < 0f)
			{
				left = Trim(player, left);
				continue;
			}

			if (_groups == 0)
				_groups = CountGroups(left);

			left = AddSquads(player, left);

			// Before the variants, so that there is threat left for it
			if (player == 1 || player == PlayersForTwoPrimes)
				left = AddPrime(player, left);

			if (player == 1 && _row >= _rules.FirstVariantRow)
				left = AddVariants(left);

			left = SpendRest(player, left);
		}
	}

	// Those of the fight itself that the budget has to pay for
	private IEnumerable<PlannedWave> GetOwnWaves(int player)
	{
		return _waves.Where(wave =>
			!wave.IsFixed && wave.Squad == null && wave.MinPlayers == player);
	}

	// Takes enemies away until the budget is enough. Returns what is left.
	private float Trim(int player, float left)
	{
		// Half of the cheapest enemy over is close enough
		while (left < -0.5f)
		{
			PlannedMember biggest = GetOwnWaves(player)
				.SelectMany(wave => wave.Members)
				.Where(member => member.Count > 1)
				.MaxBy(member => member.Count);

			if (biggest != null)
			{
				biggest.Count--;
				left += GameData.GetEnemy(biggest.Enemy).Cost;
				continue;
			}

			// Waves for more players are extras, so they can stay away
			PlannedWave extra = player > 1 ? GetOwnWaves(player).LastOrDefault() : null;

			if (extra == null)
				break;

			_waves.Remove(extra);
			left += extra.Cost;
		}

		return Mathf.Max(left, 0f);
	}

	private int CountGroups(float left)
	{
		if (_data.Squads.Count == 0)
			return 0;

		int more = _data.Type == NodeType.Elite ? _rules.ExtraEliteSquads : 0;
		int wanted = _data.SquadCount > 0
			? _data.SquadCount + more
			: left >= ThreatForFour ? 4 : left >= ThreatForThree ? 3 : 2;

		// A fight without anything of its own always has one
		int least = _waves.Count == 0 ? 1 : 0;

		return Mathf.Clamp((int)(left / MinSquadCost), least, wanted);
	}

	// =========================
	// SQUADS
	// =========================

	private IEnumerable<PlannedWave> Squads => _waves.Where(wave => wave.Squad != null);

	// One squad for every time if there is enough threat
	private float AddSquads(int player, float left)
	{
		int[] groups = Enumerable.Range(0, _groups).ToArray();

		// What isn't enough for all of them shouldn't always go to the first
		if (player > 1)
			_random.Shuffle(groups);

		for (int i = 0; i < groups.Length; i++)
		{
			float reserved = player == 1 ? (groups.Length - 1 - i) * MinSquadCost : 0f;
			bool isFirst = player == 1 && i == 0;

			SquadData squad = isFirst && CanAdd(_data.Squads[0], left)
				? _data.Squads[0]
				: PickSquad(left - reserved);

			// Even the easiest fight needs somebody to fight against
			if (squad == null && _waves.Count == 0)
				squad = _data.Squads.Where(other => other.IsUnlocked(_row)).MinBy(GetCost);

			if (squad == null)
				continue;

			left = Mathf.Max(left - AddSquad(squad, groups[i], player), 0f);
		}

		return left;
	}

	private int GetCost(SquadData squad) => squad.GetCost(GetRow(squad));

	// Rare ones can come earlier than normal
	private int GetRow(SquadData squad) => squad.IsRare ? _row + _rules.RareRowsEarlier : _row;

	// Null when none is cheap enough. Not the same one twice in a row if there
	// is a choice.
	private SquadData PickSquad(float most)
	{
		SquadData[] options = _data.Squads.Where(squad => CanAdd(squad, most)).ToArray();

		if (options.Length > 1)
			options = options.Where(squad => squad != _lastSquad).ToArray();

		return options.Length > 0 ? options[_random.Next(options.Length)] : null;
	}

	private bool CanAdd(SquadData squad, float most)
	{
		return squad.IsUnlocked(GetRow(squad)) &&
			GetCost(squad) <= most &&
			(!squad.IsRare || HasRoomForRare) &&
			(HasRoomForDisruptor ||
			!squad.GetCore(GetRow(squad)).Any(member => IsDisruptor(member.Enemy)));
	}

	private bool HasRoomForRare =>
		Squads.Count(wave => wave.Squad.IsRare) < (_players >= PlayersForTwoRare ? 2 : 1);

	private static bool IsDisruptor(PackedScene enemy)
	{
		return GameData.GetEnemy(enemy).Role == EnemyRole.Disruptor;
	}

	// More of them would only be annoying
	private bool HasRoomForDisruptor =>
		_waves.SelectMany(wave => wave.Members)
			.Where(member => IsDisruptor(member.Enemy))
			.Sum(member => member.Count) < (_players + 1) / 2;

	// Group is which of the times it comes. Returns what it costs.
	private int AddSquad(SquadData squad, int group, int player)
	{
		var wave = new PlannedWave
		{
			Squad = squad,
			MinPlayers = player,
			Time = _data.KeepsComing ? _data.FirstSquadDelay + group * _data.SquadDelay : 0f,
			ComesWhenClear = _data.KeepsComing && group > 0 && _data.SquadsComeWhenClear
		};

		if (_hasReinforcements && group > 0 && group == _groups - 1)
			Postpone(wave);

		foreach (SquadMember member in squad.GetCore(GetRow(squad)))
		{
			wave.Members.Add(new PlannedMember
			{
				Enemy = member.Enemy,
				Count = member.Count,
				IsBehind = member.IsBehind,
				MinPlayers = player
			});
		}

		_lastSquad = squad;
		_waves.Add(wave);
		return wave.Cost;
	}

	private float AddVariants(float left)
	{
		foreach (PlannedMember member in Squads.SelectMany(wave => wave.Members))
		{
			if (member.Variant != EnemyVariant.None)
				continue;

			if (member.Count > left || _random.NextDouble() > VariantChance)
				continue;

			member.Variant = (EnemyVariant)_random.Next(1, 4);
			left -= member.Count;
		}

		return left;
	}

	// Sometimes one enemy of a squad is a prime one. It takes the threat of more
	// of its kind, so there are fewer of the others.
	private float AddPrime(int player, float left)
	{
		double chance = _data.Type == NodeType.Elite ? ElitePrimeChance : PrimeChance;

		if (_row < PrimeRow || _random.NextDouble() >= chance)
			return left;

		var options = Squads
			.Where(wave => wave.MinPlayers <= player)
			.SelectMany(wave => wave.Members, (wave, member) => (Wave: wave, Member: member))
			.Where(option => CanBePrime(option.Member, left))
			.ToArray();

		if (options.Length == 0)
			return left;

		var (wave, picked) = options[_random.Next(options.Length)];
		var prime = new PlannedMember
		{
			Enemy = picked.Enemy,
			Count = 1,
			Variant = EnemyVariant.Prime,
			IsBehind = picked.IsBehind,
			MinPlayers = picked.MinPlayers
		};

		// It takes the place of one of them, which has already been paid for
		int paid = GameData.GetEnemy(picked.Enemy).Cost;

		picked.Count--;
		wave.Members.Add(prime);

		if (picked.Count == 0)
			wave.Members.Remove(picked);

		return left - (prime.Cost - paid);
	}

	// Drones would be gone too soon to notice
	private static bool CanBePrime(PlannedMember member, float left)
	{
		GameData.EnemyInfo info = GameData.GetEnemy(member.Enemy);

		return member.Variant == EnemyVariant.None &&
			info.Counts &&
			!info.IsDrone &&
			!info.IsFriendly &&
			info.Cost * (Enemy.PrimeCostFactor - 1) <= left;
	}

	// Makes the squads bigger, and adds more of them when they are full
	private float SpendRest(int player, float left)
	{
		while (_groups > 0)
		{
			left = AddMembers(player, left);

			if (PickSquad(left) is not { } squad)
				break;

			// Most of them are there from the start
			int groups = _hasReinforcements && _groups > 1 ? _groups - 1 : _groups;

			left -= AddSquad(squad, _random.Next(groups), player);
		}

		return left;
	}

	private float AddMembers(int player, float left)
	{
		while (true)
		{
			var options = Squads
				.Where(wave => wave.MinPlayers <= player)
				.SelectMany(wave => wave.Squad.Members, (wave, member) => (Wave: wave, Member: member))
				.Where(option => CanGrow(option.Wave, option.Member, left))
				.ToArray();

			if (options.Length == 0)
				return left;

			var strong = options
				.Where(option => !GameData.GetEnemy(option.Member.Enemy).IsDrone)
				.ToArray();

			if (strong.Length > 0 && _random.NextDouble() < StrongChance)
				options = strong;

			// The reinforcements only get their share, and what the others have no room for
			bool isLater = Squads.Where(wave => wave.IsReinforcement).Sum(wave => wave.Cost) <
				ReinforcementShare * (Threat + left);
			var wanted = options.Where(option => option.Wave.IsReinforcement == isLater).ToArray();

			if (wanted.Length > 0)
				options = wanted;

			var picked = options[_random.Next(options.Length)];

			Grow(picked.Wave, picked.Member, player);
			left -= GameData.GetEnemy(picked.Member.Enemy).Cost;
		}
	}

	private bool CanGrow(PlannedWave wave, SquadMember member, float left)
	{
		GameData.EnemyInfo info = GameData.GetEnemy(member.Enemy);

		int count = wave.Members
			.Where(other => other.Enemy == member.Enemy)
			.Sum(other => other.Count);

		return count < member.Max &&
			info.Cost > 0 &&
			info.Cost <= left &&
			info.FirstRow <= GetRow(wave.Squad) &&
			(info.Role != EnemyRole.Disruptor || HasRoomForDisruptor) &&
			(!info.IsDrone || Drones + 1 <= _data.DroneShare * (Threat + left));
	}

	private static void Grow(PlannedWave wave, SquadMember member, int player)
	{
		PlannedMember same = wave.Members.Find(other =>
			other.Enemy == member.Enemy &&
			other.MinPlayers == player &&
			other.Variant == EnemyVariant.None);

		if (same != null)
		{
			same.Count++;
			return;
		}

		wave.Members.Add(new PlannedMember
		{
			Enemy = member.Enemy,
			Count = 1,
			IsBehind = member.IsBehind,
			MinPlayers = player
		});
	}

	// =========================
	// DRONES
	// =========================

	private IEnumerable<PlannedMember> Paid =>
		_waves.Where(wave => !wave.IsFixed).SelectMany(wave => wave.Members);

	private IEnumerable<PlannedMember> DroneGroups =>
		Paid.Where(member => GameData.GetEnemy(member.Enemy).IsDrone);

	private int Threat => Paid.Sum(member => member.Cost);

	private int Drones => DroneGroups.Sum(member => member.Count);

	// Some squads always have drones, which can be too many in a small fight.
	// Something else comes instead if it fits.
	private void LimitDrones()
	{
		float left = 0f;

		while (Drones > _data.DroneShare * Threat)
		{
			PlannedMember most = DroneGroups.MaxBy(member => member.Count);

			most.Count--;
			left += GameData.GetEnemy(most.Enemy).Cost;
		}

		foreach (PlannedWave wave in _waves)
			wave.Members.RemoveAll(member => member.Count == 0);

		_waves.RemoveAll(wave => wave.Members.Count == 0);
		AddMembers(1, left);
	}

	// =========================
	// THE START
	// =========================

	private static int CountEnemies(PlannedWave wave)
	{
		return wave.Members
			.Where(member => GameData.GetEnemy(member.Enemy).Counts)
			.Sum(member => member.Count);
	}

	// Whole squads come later when there would be too many at once
	private void LimitStart()
	{
		if (_data.KeepsComing)
			return;

		while (true)
		{
			PlannedWave[] there = Squads.Where(wave => !wave.IsReinforcement).ToArray();
			int tooMany = _waves.Where(wave => !wave.IsReinforcement).Sum(CountEnemies) - _mostAtStart;

			if (tooMany <= 0 || there.Length < 2)
				return;

			// The one that fits best
			Postpone(there.MinBy(wave => Mathf.Abs(CountEnemies(wave) - tooMany)));
		}
	}

	// =========================
	// THE ORDER
	// =========================

	private List<PlannedWave> PutInOrder()
	{
		// Keeps the order of waves that come at the same time
		List<PlannedWave> ordered = _waves
			.OrderBy(wave => wave.Time)
			.ThenBy(wave => wave.IsFixed ? 0 : 1)
			.ToList();

		float time = 0f;

		foreach (PlannedWave wave in ordered)
		{
			wave.Delay = wave.Time - time;
			time = wave.Time;
		}

		bool isFirst = true;

		foreach (PlannedWave wave in ordered.Where(wave => wave.Squad != null))
		{
			wave.Kind = PickKind(wave, isFirst);
			_lastKind = wave.Kind;
			isFirst = false;
		}

		return ordered;
	}

	// Not the same way twice in a row if there is a choice
	private ArrivalKind PickKind(PlannedWave wave, bool isFirst)
	{
		if (_data.FromHangar)
			return ArrivalKind.Hangar;

		if (isFirst && _hasRocks && _data.FirstArrival != ArrivalKind.AtPlace)
			return _data.FirstArrival;

		var options = new List<ArrivalKind>();
		int count = wave.Members.Sum(member => member.Count);
		bool splitsUp = !wave.Squad.KeepsTogether;

		if (!wave.IsThere && _random.NextDouble() < AmbushChance)
		{
			options.Add(ArrivalKind.Jump);

			if (_hasRocks)
				options.Add(ArrivalKind.Ambush);
		}
		else
		{
			options.Add(ArrivalKind.Side);

			if (splitsUp && count >= 2)
				options.Add(ArrivalKind.TwoSides);

			// They would have to jump in for these, so only from the start
			if (wave.IsThere && _hasRocks)
				options.Add(ArrivalKind.Ambush);

			if (wave.IsThere && splitsUp && count >= 3)
				options.Add(ArrivalKind.Around);
		}

		if (options.Count > 1)
			options.Remove(_lastKind);

		return options[_random.Next(options.Count)];
	}
}
