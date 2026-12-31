using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Builds a fight: the waves that belong to it, and squads that the threat
// budget pays for. The budget grows with the party, the depth and the
// difficulty. Rows are steps of the depth, see Sectors. More players get more and other enemies instead of tougher ones.
public class FightPlanner
{
	private const float BudgetPerExtraPlayer = 0.85f;

	// Normal enemies are small and weak next to the ships of the party, so there
	// are many of them. Bosses have their own numbers.
	private const float MoreShips = 2.2f;

	// How much more there is with every step of the depth. A new sector starts this many
	// steps easier than the last one has ended.
	private const float BudgetPerRow = 0.065f;
	private const int EasierStart = 1;

	// The first stop of a run has only this much of the normal threat. It gets closer to all
	// of it with every stop, until the first boss.
	private const float FirstStopThreat = 0.8f;
	private const int FullThreatRow = Sectors.Steps - 1;

	// All rows below are steps of the depth. From here on fights that only happen late are picked more often
	public const int HardRow = 12;
	private const double VariantChance = 0.35;

	// What the chances below grow to at the end of a run, see Sectors.GetAggression. The
	// threat pays for all of it, so there are fewer enemies then, but stronger ones.
	private const double LateVariantChance = 0.5;
	private const double LatePrimeChance = 0.75;
	private const double LateElitePrimeChance = 0.9;
	private const double LateStrongChance = 0.95;

	// How much more often an enemy is picked for what it costs. With 1, one that costs
	// twice as much also comes twice as often.
	private const float LateTasteForStrong = 1.7f;

	// From here on there can be a second prime enemy with any number of players,
	// and one more rare squad
	private const int LateRow = 2 * Sectors.Steps;

	// From where on there can be prime enemies, and how often a fight has one.
	// With many players there is a chance for a second one.
	private const int PrimeRow = 5;
	private const double PrimeChance = 0.3;
	private const double ElitePrimeChance = 0.6;
	private const int PlayersForTwoPrimes = 3;

	// Squads come two times, or more often with this much threat
	private const float ThreatForThree = 14f;
	private const float ThreatForFour = 26f;

	private const int PlayersForTwoRare = 3;

	// Enemies that cost this much are rare
	private const int RareCost = 7;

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
	private readonly float _hardness;
	private readonly Vector2 _arenaSize;
	private readonly bool _hasRocks;
	private readonly RunRules _rules;
	private readonly float _aggression;
	private readonly Random _random;
	private readonly List<PlannedWave> _waves = new();

	// How many squads there are at the least for one player
	private int _groups;

	// Whether the last of them comes later, and how many enemies there can be at the
	// start
	private readonly bool _hasReinforcements;

	// Whether a prime enemy may call for more
	private readonly bool _canCallHelp;

	// See GetBudget, with everything that takes a part of it
	private float _difficulty;
	private readonly int _mostAtStart;

	private SquadData _lastSquad;

	private FightPlanner(
		EncounterData data,
		int players,
		int row,
		float hardness,
		RunRules rules,
		Vector2 arenaSize,
		bool hasRocks,
		bool canReinforce,
		int mostAtStart,
		Random random)
	{
		_random = random;
		_hasReinforcements =
			canReinforce && !data.KeepsComing && _random.NextDouble() < ReinforcementChance;
		_canCallHelp = canReinforce && !data.KeepsComing && !data.FromHangar && data.Squads.Count > 0;
		_mostAtStart = mostAtStart;
		_rules = rules;
		_data = data;
		_players = players;
		_row = row;
		_hardness = hardness;
		_aggression = Sectors.GetAggression(hardness);
		_arenaSize = arenaSize;
		_hasRocks = hasRocks;
	}

	// The waves in the order in which they come. Has rocks is whether there is
	// something to hide behind. Part is how much of the threat is left for them,
	// because a twist can take some of it. Hardness is the row without steps. Can reinforce is false when something else
	// already comes in the middle of the fight.
	public static List<PlannedWave> Plan(
		EncounterData data,
		int players,
		int row,
		float hardness,
		RunRules rules,
		float part,
		Vector2 arenaSize,
		bool hasRocks,
		bool canReinforce,
		int mostAtStart,
		Random random,
		bool isDaily)
	{
		// There it can't depend on the fight before
		if (isDaily)
			_lastKind = ArrivalKind.AtPlace;

		var planner = new FightPlanner(
			data, players, row, hardness, rules, arenaSize, hasRocks, canReinforce, mostAtStart, random);

		planner.AddWaves();
		planner.SpendBudget(rules.Threat * part);
		planner.LimitDrones();
		planner.UseHeavies();
		planner.LimitStart();
		return planner.PutInOrder();
	}

	// The threat that squads are bought with, for the whole party. Invaders spend a part of it,
	// see InvasionOffer. What the fight brings by itself is already gone.
	public static float GetSquadThreat(
		EncounterData data,
		int players,
		int row,
		float hardness,
		RunRules rules,
		float part)
	{
		var planner = new FightPlanner(
			data, players, row, hardness, rules, Vector2.One, false, false, 0, new Random(0));

		planner.AddWaves();

		float own = planner._waves.Where(wave => !wave.IsFixed).Sum(wave => wave.Cost);
		return Mathf.Max(planner.GetWholeBudget(rules.Threat * part) - own, 0f);
	}

	// The same with what the fight brings by itself
	public static float GetWholeThreat(EncounterData data, int players, int row, float hardness, RunRules rules, float part)
	{
		return new FightPlanner(data, players, row, hardness, rules, Vector2.One, false, false, 0, new Random(0))
			.GetWholeBudget(rules.Threat * part);
	}

	private float GetWholeBudget(float difficulty) => GetBudget(difficulty) * (1f + BudgetPerExtraPlayer * (_players - 1));

	// One more squad in the middle of a fight that never runs out of enemies. Share is how
	// much of the normal threat of the whole fight it gets. Null when nothing fits.
	public static PlannedWave PlanMore(
		EncounterData data,
		int players,
		int row,
		float hardness,
		RunRules rules,
		float share,
		Vector2 arenaSize,
		int mostAtOnce,
		Random random)
	{
		var planner = new FightPlanner(
			data, players, row, hardness, rules, arenaSize, false, false, mostAtOnce, random);

		return planner.PlanOne(planner.GetWholeBudget(rules.Threat * share));
	}

	private PlannedWave PlanOne(float budget)
	{
		// Rare ones and disruptors would add up, because this doesn't know who came before
		SquadData[] usual = _data.Squads
			.Where(squad =>
				!squad.IsRare &&
				squad.IsUnlocked(_row) &&
				squad.StillComes(_row) &&
				!squad.GetCore(_row).Any(member => IsDisruptor(member.Enemy)))
			.ToArray();

		if (usual.Length == 0)
			return null;

		SquadData[] options = usual.Where(squad => GetCost(squad) <= budget).ToArray();
		SquadData picked = options.Length > 0 ? PickStrong(options, GetCost) : usual.MinBy(GetCost);

		AddMembers(1, budget - AddSquad(picked, 0, 1));
		LimitDrones();

		PlannedWave wave = _waves.FirstOrDefault();

		if (wave == null)
			return null;

		// Not one of those that are there from the start
		wave.Time = 1f;
		wave.Kind = PickKind(wave, false);
		_lastKind = wave.Kind;
		return wave;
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

	// Later rounds of an arena have tougher enemies instead of more, see Sectors
	private static float GetRowFactor(float hardness)
	{
		hardness = Mathf.Min(hardness, Sectors.Depth - 1);
		return 1f + BudgetPerRow * (hardness - EasierStart * Sectors.Get((int)hardness));
	}

	// Not in an arena, where every wave is meant to be hard
	private float GetStartFactor()
	{
		return _rules.Mode == RunMode.Arena
			? 1f
			: Mathf.Lerp(FirstStopThreat, 1f, Mathf.Min(_hardness / FullThreatRow, 1f));
	}

	// For one player
	private float GetBudget(float difficulty)
	{
		// Fights that only happen later are already made for those rows
		float budget =
			_data.Threat * difficulty * GetStartFactor() *
			GetRowFactor(_hardness) / GetRowFactor(_data.FirstRow);

		if (_data.Type != NodeType.Boss)
			budget *= MoreShips;

		return budget;
	}

	private void SpendBudget(float difficulty)
	{
		_difficulty = difficulty;

		float budget = GetBudget(difficulty);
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

			if (player == 1 && _row >= LateRow)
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
				squad = _data.Squads.Where(other => other.IsUnlocked(_row) && other.StillComes(_row)).MinBy(GetCost);

			if (squad == null)
				continue;

			left = Mathf.Max(left - AddSquad(squad, groups[i], player), 0f);
		}

		return left;
	}

	private int GetCost(SquadData squad) => squad.GetCost(GetRow(squad));

	// Rare ones can come earlier than normal
	private int GetRow(SquadData squad)
	{
		return squad.IsRare && !squad.NeverEarly ? _row + _rules.RareRowsEarlier : _row;
	}

	// Null when none is cheap enough. Not the same one twice in a row if there
	// is a choice.
	private SquadData PickSquad(float most)
	{
		SquadData[] options = _data.Squads.Where(squad => CanAdd(squad, most)).ToArray();

		if (options.Length > 1)
			options = options.Where(squad => squad != _lastSquad).ToArray();

		return options.Length > 0 ? PickStrong(options, GetCost) : null;
	}

	// Any of them at the start of a run, and later more and more often a strong one
	private T PickStrong<T>(T[] options, Func<T, int> getCost)
	{
		float taste = LateTasteForStrong * _aggression;
		float[] weights = options.Select(option => Mathf.Pow(Mathf.Max(getCost(option), 1), taste)).ToArray();
		float left = _random.NextSingle() * weights.Sum();

		for (int i = 0; i < options.Length; i++)
		{
			left -= weights[i];

			if (left < 0f)
				return options[i];
		}

		return options[^1];
	}

	private double Late(double early, double late) => Mathf.Lerp(early, late, _aggression);

	private bool CanAdd(SquadData squad, float most)
	{
		return squad.IsUnlocked(GetRow(squad)) &&
			squad.StillComes(_row) &&
			GetCost(squad) <= most &&
			(!squad.IsRare || HasRoomForRare) &&
			(HasRoomForDisruptor ||
			!squad.GetCore(GetRow(squad)).Any(member => IsDisruptor(member.Enemy)));
	}

	private bool HasRoomForRare =>
		Squads.Count(wave => wave.Squad.IsRare) < (_players >= PlayersForTwoRare ? 2 : 1) + (_row >= LateRow ? 1 : 0);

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

			if (member.Count > left || _random.NextDouble() > Late(VariantChance, LateVariantChance))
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
		double chance = _data.Type == NodeType.Elite
			? Late(ElitePrimeChance, LateElitePrimeChance)
			: Late(PrimeChance, LatePrimeChance);

		if (!_rules.AlwaysHasPrime && TestPrimes.Trick == null && (_row < PrimeRow || _random.NextDouble() >= chance))
			return left;

		var options = Squads
			.Where(wave => wave.MinPlayers <= player)
			.SelectMany(wave => wave.Members, (wave, member) => (Wave: wave, Member: member))
			.Where(option => CanBePrime(option.Member, left))
			.ToArray();

		if (options.Length == 0)
			return left;

		var (wave, picked) = options[_random.Next(options.Length)];

		// It takes the place of one of them, which has already been paid for
		int paid = GameData.GetEnemy(picked.Enemy).Cost;
		float after = left - paid * (Enemy.PrimeCostFactor - 1);
		float help = GetBudget(_difficulty * DistressCallTrick.Help) * (1f + BudgetPerExtraPlayer * (_players - 1));
		PrimeTrick trick = PickTrick(picked, after >= help);

		if (trick == PrimeTrick.DistressCall)
			after -= help;

		var prime = new PlannedMember
		{
			Enemy = picked.Enemy,
			Count = 1,
			Variant = EnemyVariant.Prime,
			Trick = trick,
			IsBehind = picked.IsBehind,
			MinPlayers = picked.MinPlayers
		};

		picked.Count--;
		wave.Members.Add(prime);

		if (picked.Count == 0)
			wave.Members.Remove(picked);

		return after;
	}

	private PrimeTrick PickTrick(PlannedMember member, bool canPayHelp)
	{
		var fight = new PrimeTricks.Fight(
			_row,
			_players,
			_waves.Sum(CountEnemies) - 1,
			_canCallHelp && canPayHelp,
			_waves.SelectMany(wave => wave.Members)
				.Where(other => other.Variant == EnemyVariant.Prime)
				.Select(other => other.Trick)
				.ToArray()
		);

		return PrimeTricks.Pick(GameData.GetEnemy(member.Enemy), fight, _random);
	}

	// Drones and the like would be gone too soon to notice
	private const float LeastPrimeHull = 20f;

	private static bool CanBePrime(PlannedMember member, float left)
	{
		GameData.EnemyInfo info = GameData.GetEnemy(member.Enemy);

		return member.Variant == EnemyVariant.None &&
			info.Counts &&
			!info.IsDrone &&
			!info.IsFriendly &&
			info.MaxHull >= LeastPrimeHull &&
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

			if (strong.Length > 0 && _random.NextDouble() < Late(StrongChance, LateStrongChance))
				options = strong;

			// The reinforcements only get their share, and what the others have no room for
			bool isLater = Squads.Where(wave => wave.IsReinforcement).Sum(wave => wave.Cost) <
				ReinforcementShare * (Threat + left);
			var wanted = options.Where(option => option.Wave.IsReinforcement == isLater).ToArray();

			if (wanted.Length > 0)
				options = wanted;

			var picked = PickStrong(options, option => GameData.GetEnemy(option.Member.Enemy).Cost);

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
	// STRONGER INSTEAD OF MORE
	// =========================

	// Threat that the last trade has left over
	private int _change;

	// Everything before the last wave has to fit into the arena, even if nobody
	// destroys anything. See EncounterData.Heavies.
	private void UseHeavies()
	{
		if (_data.Heavies.Count == 0 || _groups < 2)
			return;

		int most = _mostAtStart * _groups / (_groups - 1);

		while (Squads.Sum(CountEnemies) > most && TradeForHeavy())
		{
		}

		foreach (PlannedWave wave in Squads)
			wave.IsHeavy = wave.Members.Where(IsHeavy).Sum(member => member.Cost) * 2 > wave.Cost;
	}

	private bool IsHeavy(PlannedMember member) => _data.Heavies.Contains(member.Enemy);

	private static bool IsRare(PackedScene enemy) => GameData.GetEnemy(enemy).Cost >= RareCost;

	// False when nothing is left to trade
	private bool TradeForHeavy()
	{
		// Only what was paid for by the same player, because it goes away with them
		var groups = Squads
			.SelectMany(wave => wave.Members, (wave, member) => (Wave: wave, Member: member))
			.Where(pair => pair.Member.Variant == EnemyVariant.None && !IsHeavy(pair.Member))
			.GroupBy(pair => (pair.Wave, pair.Member.MinPlayers), pair => pair.Member)
			.OrderByDescending(group => group.Sum(member => member.Count));

		foreach (var group in groups)
		{
			PackedScene[] heavies = _data.Heavies
				.Where(enemy =>
					GameData.GetEnemy(enemy).FirstRow <= _row &&
					(!IsRare(enemy) || HasRoomForRareHeavy))
				.ToArray();

			_random.Shuffle(heavies);

			foreach (PackedScene heavy in heavies)
			{
				if (Trade(group.Key.Wave, group.OrderBy(GetSingleCost).ToArray(), heavy, group.Key.MinPlayers))
					return true;
			}
		}

		return false;
	}

	private bool HasRoomForRareHeavy =>
		Squads.SelectMany(wave => wave.Members)
			.Where(member => IsRare(member.Enemy))
			.Sum(member => member.Count) < (_players >= PlayersForTwoRare ? 2 : 1);

	private static int GetSingleCost(PlannedMember member) => GameData.GetEnemy(member.Enemy).Cost;

	// Takes away the cheapest ones until they have paid for it. Only when there are
	// fewer enemies afterwards.
	private bool Trade(PlannedWave wave, PlannedMember[] small, PackedScene heavy, int player)
	{
		int cost = GameData.GetEnemy(heavy).Cost;
		int paid = _change;
		var taken = new List<PlannedMember>();

		foreach (PlannedMember member in small.SelectMany(member => Enumerable.Repeat(member, member.Count)))
		{
			if (paid >= cost)
				break;

			taken.Add(member);
			paid += GetSingleCost(member);
		}

		if (paid < cost || taken.Count < 2)
			return false;

		foreach (PlannedMember member in taken)
			member.Count--;

		wave.Members.RemoveAll(member => member.Count == 0);
		_change = paid - cost;

		PlannedMember same = wave.Members.Find(member =>
			member.Enemy == heavy && member.MinPlayers == player && member.Variant == EnemyVariant.None);

		if (same != null)
			same.Count++;
		else
			wave.Members.Add(new PlannedMember { Enemy = heavy, Count = 1, MinPlayers = player });

		return true;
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
