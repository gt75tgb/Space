using System.Collections.Generic;
using System.Linq;
using Godot;

// A fight: the arena, and on the host also the waves and who has won. The
// scenes of all fights inherit CombatEncounter.tscn.
public partial class CombatEncounter : Node2D
{
	// Hitting the edge of the arena does no damage
	public const string EdgeGroup = "arena_edge";

	private static readonly Color EdgeColor = new(1f, 0.4f, 0.3f, 0.6f);

	[Export]
	public Vector2 ArenaSize = new(4300f, 3100f);

	// Around where the party starts, and how far it can be from there
	[Export]
	public Vector2 StartPlace = Vector2.Zero;

	[Export]
	public Vector2 StartSpread = new(850f, 500f);

	// How far zoomed out the fight starts, and how far the camera looks away
	// from the own ship. For something big that has to be seen.
	[Export]
	public float StartZoomOut = 1f;

	[Export]
	public Vector2 ViewShift = Vector2.Zero;

	// For a fight that always has the same kind of obstacles
	[Export]
	public PackedScene OwnLayout;

	// How far ships start from what is already there, and from rocks besides
	// the size of the rock
	private const float StartRoom = 600f;
	private const float RockRoom = 230f;

	// Both sides see into a cloud from this close. Enemies also see a ship in one
	// shortly after it has fired.
	public const float CloudSight = 350f;
	private const double ShotReveals = 2.0;

	public EncounterData Data { get; private set; }

	// A number that the host sends to everyone all the time. What it means
	// depends on the fight.
	public float Progress { get; set; }

	// For fights that count something: how many there are
	public float ProgressMax { get; set; }

	// Seconds until the fight is over, for fights that have such a limit. The
	// others have less than 0. The host sends this too.
	public float TimeLeft { get; set; } = -1f;

	// How much of the reward the party has earned, from 0 to 1
	public virtual float RewardShare => 1f;

	// Only a few credits, and nothing to pick from
	public virtual bool IsSmallReward => false;

	// Shown when the fight is over and somebody is left
	public virtual string ResultText => "Encounter complete!";

	// When the fight is won the enemies that are left jump away. Otherwise they
	// go down with their leader.
	public virtual bool LeftoversEscape => false;

	// Host only
	public EncounterDirector Director { get; private set; }

	// The last part of a boss, for the music
	public virtual bool IsNearlyOver =>
		Data.Type == NodeType.Boss &&
		Run.Enemies.Any(enemy => enemy.Stage > 0) &&
		!Run.Enemies.Any(enemy => enemy.IsAlive && enemy.Stage > 0 && !enemy.IsLeader);

	private int _lastStage;

	// Everybody hears when the next part of a boss begins
	public override void _Process(double delta)
	{
		if (Data?.Type != NodeType.Boss || Run.IsPaused)
			return;

		int stage = Run.Enemies
			.Where(enemy => enemy.IsAlive && enemy.Stage > 0)
			.Select(enemy => enemy.Stage)
			.DefaultIfEmpty(0)
			.Min();

		if (_lastStage > 0 && stage > _lastStage)
		{
			FightSounds.PlayWarning(FightSound.BossPhase);
			MusicPlayer.MakeTense();
		}

		_lastStage = stage;
	}

	// Null without one. The surprise is only known on the host.
	public FightCondition Condition { get; private set; }
	public FightGoal Goal { get; private set; }
	private Surprise _surprise;

	// Where the party has to go, for a yellow arrow. Null when there is nothing
	// like that.
	public virtual Vector2? GoalPlace => null;
	public PathFinder Paths { get; private set; }

	protected Run Run { get; private set; }

	// Null in empty space
	private ArenaLayout _layout;

	// One for every ship, the same on every machine
	private Vector2[] _startPoints;

	// How many enemies there can be at once, and how many more for every player
	// after the first. The others wait for their turn.
	private const int MaxAtOnce = 24;
	private const int MorePerPlayer = 5;

	// Seconds of peace before a wave that comes when everything is clear
	private const double Breather = 5.0;

	// Seconds that flashes warn of somebody who jumps in, and between them
	private const double JumpTime = 1.3;
	private const double JumpFlashInterval = 0.4;

	// This many small enemies flee when they are the last ones
	private const int MaxStragglers = 3;

	private class Jump
	{
		public Arrival Arrival;
		public double TimeLeft;
		public double FlashIn;
	}

	private List<PlannedWave> _waves;
	private ArrivalPlanner _arrivals;
	private readonly Queue<Arrival> _waiting = new();
	private readonly List<Jump> _jumping = new();
	private double _clearTime;

	private int _nextWave;
	private double _waveTime;
	private bool _leaderArrived;

	// Called before the encounter enters the tree
	public void Setup(Run run, EncounterData data, LayoutData layout, int layoutSeed)
	{
		Run = run;
		Data = data;
		Director = new EncounterDirector(run);
		Paths = new PathFinder(run, this);
		Goal = new FightGoal(run, this, run.Goal);
		GetNodeOrNull<Starfield>("Starfield")?.ShowSector(run.Depth, layoutSeed);
		Condition = FightCondition.Create(run.Condition);

		if (Condition != null)
		{
			Condition.Setup(run, this);
			AddChild(Condition);
		}

		PackedScene obstacles = OwnLayout ?? layout?.LayoutScene;
		_layout = obstacles?.Instantiate<ArenaLayout>();

		// Walls and rooms decide the size of the arena and where the party starts
		if (_layout is BuiltLayout built)
		{
			built.Build(run, layoutSeed, run.PlayerCount);
			ArenaSize = built.Size;
			_startPoints = built.GetStartPoints(run.PlayerCount);
			AddChild(built);
			return;
		}

		if (run.IsArena && data.Type != NodeType.Boss)
		{
			SetupSharedPlace(layoutSeed);
			return;
		}

		_startPoints = PlaceParty(layoutSeed);

		if (_layout == null)
			return;

		_layout.Setup(run, layoutSeed, data.Waves, ArenaSize, _startPoints);
		AddChild(_layout);
	}

	// All waves of a round in an arena are in the same place. The obstacles only depend on the
	// round, never on who is still there or which wave it is, or some would come and go.
	private void SetupSharedPlace(int seed)
	{
		WaveData[] waves = Run.FixedWaves.ToArray();
		Vector2[] formation = StartFormation.Create(
			seed,
			NetworkManager.MaxPlayers,
			StartPlace,
			StartSpread,
			ArenaSize,
			waves.SelectMany(wave => new[] { (wave.Position, StartRoom), (-wave.Position, StartRoom) }).ToArray()
		);

		// The ships go on from where they are
		_startPoints = Run.KeptPlaces ?? formation;

		if (_layout == null)
			return;

		_layout.Setup(Run, seed, waves, ArenaSize, formation, true);
		AddChild(_layout);
	}

	// Host only. A rock or a gas cloud that can be destroyed, and that the next wave keeps.
	public bool IsFromLayout(Enemy enemy) => _layout?.Spawns(enemy.SceneFilePath) == true;

	// Host only. Next to the party, for somebody who gets their ship back. Others are the
	// places that are taken as well.
	public Vector2 FindReturnPlace(IReadOnlyCollection<Vector2> others)
	{
		for (int i = 0; i < ReturnAttempts; i++)
		{
			if (_arrivals.FindSpot(ReturnSize, ClosestReturn, FurthestReturn) is Vector2 place &&
				others.All(other => other.DistanceTo(place) > ClosestReturn))
			{
				return place;
			}
		}

		return _arrivals.FindFree(_arrivals.PartyCenter, ReturnSize);
	}

	private const int ReturnAttempts = 10;
	private const float ReturnSize = 90f;
	private const float ClosestReturn = 350f;
	private const float FurthestReturn = 900f;

	// The same on every machine
	protected virtual Vector2[] PlaceParty(int seed)
	{
		return StartFormation.Create(
			seed,
			Run.PlayerCount,
			StartPlace,
			StartSpread,
			ArenaSize,
			GetTakenPlaces()
		);
	}

	// Null in open space
	public BuiltLayout Built => _layout as BuiltLayout;

	// What is already in the arena when the party arrives, and how much room it
	// needs
	private List<(Vector2 Position, float Room)> GetTakenPlaces()
	{
		var taken = new List<(Vector2 Position, float Room)>();

		// Not in the tree yet, so this is their place in the arena only because
		// nothing above them is moved
		foreach (Node node in FindChildren("*", "StaticBody2D", true, false))
		{
			if (node is Node2D rock)
				taken.Add((rock.Position, GameData.GetBodySize(rock) + RockRoom));
		}

		foreach (WaveData wave in Data.Waves.Where(wave => wave.IsFixed && wave.IsFor(Run.PlayerCount)))
		{
			Vector2 side =
				Vector2.Right.Rotated(Mathf.DegToRad(wave.FacingDegrees)) * wave.Spacing;

			for (int i = 0; i < wave.Count; i++)
				taken.Add((wave.Position + side * (i - (wave.Count - 1) / 2f), StartRoom));
		}

		return taken;
	}

	public override void _Ready()
	{
		AddWall(Vector2.Down, ArenaSize.Y / 2f);
		AddWall(Vector2.Up, ArenaSize.Y / 2f);
		AddWall(Vector2.Right, ArenaSize.X / 2f);
		AddWall(Vector2.Left, ArenaSize.X / 2f);
	}

	// Normal points toward the inside
	private void AddWall(Vector2 normal, float distance)
	{
		var wall = new StaticBody2D { CollisionLayer = Layers.Walls, CollisionMask = 0 };

		wall.AddChild(new CollisionShape2D
		{
			Shape = new WorldBoundaryShape2D { Normal = normal, Distance = -distance }
		});

		wall.AddToGroup(EdgeGroup);
		AddChild(wall);
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(-ArenaSize / 2f, ArenaSize), EdgeColor, false, 6f);
	}

	public Vector2 GetStartPoint(int index) => _startPoints[index];

	public virtual bool IsInside(Vector2 point)
	{
		return new Rect2(-ArenaSize / 2f, ArenaSize).HasPoint(point);
	}

	public virtual Vector2 KeepInside(Vector2 point)
	{
		return point.Clamp(-ArenaSize / 2f, ArenaSize / 2f);
	}

	// Where the next ship comes out, for fights with FromHangar
	public virtual Vector2 PickHangarPlace() => Vector2.Zero;

	// Ships leave a hangar one after the other
	protected virtual bool IsExitFree => true;

	public bool IsInCloud(Vector2 point)
	{
		return (_layout != null && _layout.IsInCloud(point)) || Run.IsInSmoke(point);
	}

	// Whether the party loses sight of an enemy there. The smoke of a Veil only
	// works this way round.
	public bool HidesEnemies(Vector2 point) => IsInCloud(point) || Run.IsVeiled(point);

	// Host only. Whether it may fire at that: nothing solid in between, and no
	// cloud or cloak that hides it.
	public bool CanSee(Enemy enemy, Node2D target)
	{
		// An invader may waste their shots on a rock
		if (enemy.Pilot != null)
			return true;

		if (!LooksPast(enemy, target))
			return false;

		if (target is not Ship ship ||
			enemy.GlobalPosition.DistanceTo(ship.GlobalPosition) < CloudSight)
		{
			return true;
		}

		return !ship.IsHidden &&
			(!IsInCloud(ship.GlobalPosition) || ship.SinceShot < ShotReveals);
	}

	// Seconds that the answer to a line of sight is kept, because enemies ask
	// every tick
	private const double SightTime = 0.25;

	private readonly record struct Sight(ulong Target, double Until, bool IsClear);

	private readonly Dictionary<ulong, Sight> _sights = new();

	private bool LooksPast(Enemy enemy, Node2D target)
	{
		ulong id = enemy.GetInstanceId();
		ulong targetId = target.GetInstanceId();

		if (_sights.TryGetValue(id, out Sight sight) && sight.Target == targetId && sight.Until > Run.Time)
			return sight.IsClear;

		// Old ones of enemies that are gone
		if (_sights.Count > 400)
			_sights.Clear();

		bool isClear = HasClearView(enemy, target.GlobalPosition);

		_sights[id] = new Sight(targetId, Run.Time + SightTime, isClear);
		return isClear;
	}

	// Nothing solid between them. Rocks that break and doors count, gas doesn't.
	public bool HasClearView(Node2D from, Vector2 to)
	{
		if (from is Enemy { Pilot: { } })
			return true;

		var ray = PhysicsRayQueryParameters2D.Create(from.GlobalPosition, to, Layers.Obstacles);

		if (from is CollisionObject2D body)
			ray.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };

		return from.GetWorld2D().DirectSpaceState.IntersectRay(ray).Count == 0;
	}

	// The same from a place where nobody is yet
	public bool HasClearView(Vector2 from, Vector2 to)
	{
		var ray = PhysicsRayQueryParameters2D.Create(from, to, Layers.Obstacles);
		return GetWorld2D().DirectSpaceState.IntersectRay(ray).Count == 0;
	}

	// Whether this fight is about that kind of enemy
	public bool IsTargetKind(string scenePath)
	{
		return scenePath == JumpGateCondition.GateScene || Data.Targets.Any(target => target.ResourcePath == scenePath);
	}

	// Whether the party should go for it now. Not while another target protects
	// it, because that one has to go first.
	public virtual bool IsTarget(Enemy enemy)
	{
		return IsTargetKind(enemy.SceneFilePath) &&
			!Run.Enemies.Any(other =>
				other != enemy &&
				other.IsAlive &&
				IsTargetKind(other.SceneFilePath) &&
				other.Protects(enemy));
	}

	// What is special about this arena, empty when there is nothing
	public string Hint => _layout?.Hint ?? "";

	// Everything solid that doesn't move or only drifts, with its size
	public IEnumerable<(Vector2 Position, float Size)> SolidObstacles =>
		FindChildren("*", "CollisionObject2D", true, false)
			.OfType<CollisionObject2D>()
			.Where(body => (body.CollisionLayer & Layers.Obstacles) != 0)
			.Select(body => (body.GlobalPosition, GameData.GetBodySize(body)));

	// Shown at the top of the screen
	public virtual string GetStatus()
	{
		return Words.T($"{Data.EncounterName}: {Data.Objective}");
	}

	// =========================
	// HOST: BEFORE THE FIGHT
	// =========================

	// Breakable rocks and gas
	public void SpawnObstacles()
	{
		// Those that are left from the wave before
		if (!Run.TrySpawnKept())
			_layout?.SpawnObstacles(Run);
	}

	// Those that are there from the start wait in a built arena until they see a ship
	private bool _isPlacingFirst;

	// How much of the normal threat there is for the enemies that the planner picks
	private float ThreatPart =>
		(1f - GetThreatShare(Run.Surprise) - GetThreatShare(Run.Condition)) * Run.EventThreat * StartThreat;

	// Host only, see FightPlanner
	public float SquadThreat => FightPlanner.GetSquadThreat(Data, Run.PlayerCount, Run.Depth, Run.Hardness, Run.Rules, ThreatPart);

	// What is left for the planner after the invaders have spent some of it
	private float GetPartLeft(IReadOnlyCollection<PlannedWave> bought)
	{
		int spent = bought.Sum(wave => wave.Cost);
		float whole = FightPlanner.GetWholeThreat(Data, Run.PlayerCount, Run.Depth, Run.Hardness, Run.Rules, ThreatPart);

		return whole <= 0f ? ThreatPart : ThreatPart * Mathf.Max(1f - spent / whole, 0f);
	}

	// Decides who comes, while the game is still paused. A few ticks after the
	// obstacles are there, because it looks for free places. Bought is what the invaders have
	// picked, one wave for each of them.
	public FightPreview Prepare(IReadOnlyCollection<PlannedWave> bought)
	{
		_arrivals = new ArrivalPlanner(Run, this);
		_waves = FightPlanner.Plan(
			Data,
			Run.PlayerCount,
			Run.Depth,
			Run.Hardness,
			Run.Rules,
			GetPartLeft(bought),
			ArenaSize,
			_arrivals.HasRocks,
			More is not { WaitsForQuiet: false } && !BringsEnemies(Run.Surprise) && !BringsEnemies(Run.Condition),
			MostAtOnce,
			Run.CreateRandom(SeedUse.Waves),
			Run.IsDaily
		);

		// After what belongs to the arena, and before the others
		_waves.InsertRange(_waves.TakeWhile(wave => wave.IsFixed && wave.IsThere).Count(), bought);
		_plannedCost = _waves
			.Where(wave => !wave.IsFixed)
			.SelectMany(wave => wave.Members)
			.Sum(member => member.Cost);

		_surprise = Surprise.Create(Run.Surprise);
		_surprise?.Setup(Run, this, _arrivals);

		// Nearly all of them are there from the start. What belongs to the arena comes
		// first, so that the others leave room for it.
		_isPlacingFirst = true;

		foreach (PlannedWave wave in _waves.TakeWhile(wave => wave.IsThere))
		{
			wave.Arrivals = _arrivals.Place(wave, true);
			Send(wave);
			_nextWave++;
		}

		_isPlacingFirst = false;

		Condition?.Prepare(_arrivals);
		PlaceThings();

		PlannedMember[] enemies = _waves
			.SelectMany(wave => wave.Members)
			.Where(member => !GameData.GetEnemy(member.Enemy).IsFriendly)
			.ToArray();

		// Prime ones have a line of their own, and those that somebody flies too
		var kinds = enemies
			.GroupBy(member => (member.Enemy.ResourcePath, IsPrime: member.Variant == EnemyVariant.Prime, member.Trick, member.FlownBy))
			.ToArray();

		return new FightPreview(
			kinds.Select(kind => kind.Key.ResourcePath).ToArray(),
			kinds.Select(kind => kind.Sum(member => member.Count)).ToArray(),
			kinds.Select(kind => kind.Key.IsPrime ? 1 + (int)kind.Key.Trick : 0).ToArray(),
			kinds.Select(kind => Run.GetInvaderName(kind.Key.FlownBy)).ToArray()
		);
	}

	private static bool BringsEnemies(TwistKind kind)
	{
		return kind != TwistKind.None && Twists.Get(kind).BringsEnemies;
	}

	private static float GetThreatShare(TwistKind kind)
	{
		return kind == TwistKind.None ? 0f : Twists.Get(kind).ThreatShare;
	}

	// Things that can be used, and only the host decides which
	private static readonly string[] Things =
	{
		"fuel_tank", "fuel_tank", "old_turret", "repair_buoy", "broken_satellite"
	};

	private const int MostThings = 2;
	private const float ThingSize = 60f;
	private const float ClosestThing = 450f;
	private const float FurthestThing = 1300f;

	// Whether enemies can come from this place at the edge
	public virtual bool MayArriveAt(Vector2 place) => true;

	// Where a squad appears that is already there when the fight starts, for a fight that
	// decides that by itself. Null for the ways that the planner has picked.
	public virtual (Vector2 Position, float Rotation)? PickSquadPlace(PlannedWave wave) => null;

	// Host only. For fights where not everybody goes for everything.
	public virtual bool MayTarget(Enemy enemy, Node2D target) => true;

	// For a fight where something has to get through
	protected virtual bool MayPlaceThing(Vector2 place) => true;

	private void PlaceThings()
	{
		if (Data.Type == NodeType.Boss)
			return;

		PlaceClue();

		int count = Data.Type == NodeType.Elite ? 1 : (int)(Run.Luck.Randi() % MostThings) + 1;
		string last = "";

		for (int i = 0; i < count; i++)
		{
			string thing = Things[Run.Luck.Randi() % (uint)Things.Length];

			if (thing == last || _arrivals.FindSpot(ThingSize, ClosestThing, FurthestThing, MayPlaceThing) is not Vector2 place)
				continue;

			last = thing;
			Run.SpawnEnemy(Effects.Load($"res://enemies/{thing}.tscn"), place, Run.Luck.Randf() * Mathf.Tau);
		}
	}

	private const float ClueSize = 110f;
	private const float ClosestClue = 750f;
	private const float FurthestClue = 1600f;

	private void PlaceClue()
	{
		if (Data.Type == NodeType.Combat &&
			Built == null &&
			Run.IsClueHere &&
			_arrivals.FindSpot(ClueSize, ClosestClue, FurthestClue, MayPlaceThing) is Vector2 place)
		{
			Run.SpawnEnemy(Effects.Load("res://enemies/clue_site.tscn"), place, Run.Luck.Randf() * Mathf.Tau);
		}
	}

	// Host only. One more of those, for somebody who needs it.
	public void PlaceThing(string thing)
	{
		if (_arrivals.FindSpot(ThingSize, ClosestThing, FurthestThing, MayPlaceThing) is not Vector2 place)
			return;

		Run.Flash(place, 90f, Run.JumpColor, BlastKind.Jump);
		Run.SpawnEnemy(Effects.Load($"res://enemies/{thing}.tscn"), place, Run.Luck.Randf() * Mathf.Tau);
	}

	// =========================
	// HOST: DURING THE FIGHT
	// =========================

	// Called every tick
	public virtual void Tick(double delta)
	{
		Director.Tick(delta);
		Goal.Tick(delta);
		Condition?.Tick(delta);
		_surprise?.Tick(delta);
		_waveTime += delta;
		_clearTime = IsClear ? _clearTime + delta : 0.0;

		SendSleepers(delta);
		TickJumps(delta);

		while (_waiting.Count > 0 && HasRoom && IsExitFree)
			Bring(_arrivals.SendLater(_waiting.Dequeue()));

		while (_nextWave < _waves.Count && IsTimeFor(_waves[_nextWave]))
		{
			PlannedWave wave = _waves[_nextWave];
			_nextWave++;

			// Somebody has left since this was planned
			if (wave.MinPlayers > Run.PlayerCount)
				continue;

			Send(wave);
			_waveTime = 0.0;
			_clearTime = 0.0;
		}

		TickMore(delta);
		LetStragglersFlee();
	}

	protected virtual bool IsTimeFor(PlannedWave wave)
	{
		return _waveTime >= wave.Delay ||
			(wave.ComesWhenClear && _clearTime >= Breather) ||
			(wave.IsReinforcement && _waveTime >= EarliestReinforcement &&
				(ShareThere <= ReinforceShare || (More?.WaitsForQuiet == true && IsQuiet)));
	}

	// Reinforcements come when only this much of what was there is left, earlier at the
	// end of a run, but never in the first seconds
	private const float ReinforceBelow = 0.4f;
	private const float LateReinforceBelow = 0.6f;
	private float ReinforceShare => Mathf.Lerp(ReinforceBelow, LateReinforceBelow, Sectors.GetAggression(Run.Hardness));
	private const double EarliestReinforcement = 15.0;

	// How much is left of those who have already come
	private float ShareThere
	{
		get
		{
			int came = _waves
				.Take(_nextWave)
				.Where(wave => !wave.IsFixed)
				.SelectMany(wave => wave.Members)
				.Sum(member => member.Cost);

			return came > 0 ? (float)(CountCost() + CountWaitingCost()) / came : 1f;
		}
	}

	protected bool IsClear =>
		_waiting.Count == 0 &&
		_jumping.Count == 0 &&
		!Run.Enemies.Any(enemy => enemy.Counts && enemy.IsAlive);

	private int MostAtOnce => MaxAtOnce + MorePerPlayer * (Run.PlayerCount - 1);

	public virtual bool HasRoom =>
		Run.Enemies.Count(enemy => enemy.Counts) + _jumping.Count < MostAtOnce;

	protected bool AllWavesCame =>
		_waves != null &&
		_nextWave >= _waves.Count &&
		_waiting.Count == 0 &&
		_jumping.Count == 0;

	// Host only: the targets that are there, and those that still come
	protected int CountTargets()
	{
		int there = Run.Enemies.Count(enemy =>
			enemy.IsAlive && IsTargetKind(enemy.SceneFilePath));
		int arriving = _waiting
			.Concat(_jumping.Select(jump => jump.Arrival))
			.Count(arrival => IsTargetKind(arrival.Enemy.ResourcePath));
		int planned = _waves
			.Skip(_nextWave)
			.Where(wave => wave.MinPlayers <= Run.PlayerCount)
			.SelectMany(wave => wave.Members)
			.Where(member =>
				member.MinPlayers <= Run.PlayerCount &&
				IsTargetKind(member.Enemy.ResourcePath))
			.Sum(member => member.Count);

		return there + arriving + planned;
	}

	// What the enemies cost that the budget has paid for
	private int _plannedCost;

	// How much of that is still there or on its way, from 0 to 1
	public float ShareLeft
	{
		get
		{
			if (_plannedCost <= 0)
				return 1f;

			int coming = _waves
				.Skip(_nextWave)
				.Where(wave => !wave.IsFixed)
				.SelectMany(wave => wave.Members)
				.Sum(member => member.Cost);

			return (float)(CountCost() + CountWaitingCost() + coming) / _plannedCost;
		}
	}

	// Of those in the arena, without leaders and parts of a boss
	private int CountCost()
	{
		return Run.Enemies
			.Where(enemy => enemy.Counts && enemy.IsAlive && enemy.Stage == 0 && !enemy.IsLeader)
			.Sum(enemy => enemy.Cost);
	}

	private int CountWaitingCost()
	{
		return _waiting
			.Concat(_jumping.Select(jump => jump.Arrival))
			.Sum(arrival => GameData.GetEnemy(arrival.Enemy).Cost);
	}

	// Host only. Won, and nothing is left that somebody still has to see. Fights
	// with another goal than destroying everything don't wait for that.
	public bool IsFinished => IsWon && !(WaitsForSurprise && _surprise?.KeepsFightOpen == true);

	private bool WaitsForSurprise => GetType() == typeof(CombatEncounter) || this is HuntEncounter;

	// Host only, right before the result is shown
	public void Finish()
	{
		Goal.Finish();
		_surprise?.Finish();

		foreach (RepairBuoy buoy in Run.Enemies.OfType<RepairBuoy>().ToArray())
			buoy.GiveToClosest();
	}

	// Enemies keep coming until the party has done what it is here for, and nobody flees at
	// the end. Those that come all the time also take the place of the reinforcements. Null
	// when it is enough to destroy those that were planned.
	protected virtual MoreEnemies More => null;

	// How much the pause changes every time
	private const double PauseChange = 0.88;

	// Quiet is when only this much is left of what was planned
	private const float QuietShare = 0.25f;

	private double? _moreIn;
	private double _morePause;

	private void TickMore(double delta)
	{
		if (More is not { } more || (more.WaitsForQuiet && !AllWavesCame))
			return;

		if (_moreIn == null)
		{
			_moreIn = more.First;
			_morePause = more.Longest;
		}

		_moreIn -= delta;

		// When the arena is full or not quiet yet it comes as soon as it can
		if (_moreIn > 0.0 || (more.WaitsForQuiet && !IsQuiet) || !SendMore(more.Threat))
			return;

		_moreIn = _morePause;
		_morePause = Mathf.Max(_morePause * PauseChange, more.Shortest);
	}

	// Not many are left to fight against. What the fight is about doesn't count, because most
	// of that only stands around.
	protected virtual bool IsQuiet =>
		_waiting.Count == 0 &&
		_jumping.Count == 0 &&
		Run.Enemies
			.Where(enemy => enemy.Counts && enemy.IsAlive && !enemy.IsFriendly && !IsTargetKind(enemy.SceneFilePath))
			.Sum(enemy => enemy.Cost) <= QuietShare * _plannedCost;

	// How much of the normal threat is planned before the fight
	protected virtual float StartThreat => 1f;

	// Host only. Another squad for this much of the normal threat. False when the arena is full.
	protected virtual bool SendMore(float share)
	{
		if (_waiting.Count > 0 || !HasRoom)
			return false;

		SendSquad(share);
		return true;
	}

	// Host only. For a prime enemy that has called for help. They wait when there is no room.
	public void CallHelp(float share) => SendSquad(share);

	private void SendSquad(float share)
	{
		PlannedWave wave = FightPlanner.PlanMore(
			Data,
			Run.PlayerCount,
			Run.Depth,
			Run.Hardness,
			Run.Rules,
			share * Run.EventThreat,
			ArenaSize,
			MostAtOnce,
			new System.Random((int)(Run.Luck.Randi() >> 1))
		);

		if (wave != null)
			Send(wave);
	}

	// Host only. Some of one kind from an edge, for what squads don't have
	protected void SendGroup(PackedScene enemy, int count)
	{
		var wave = new PlannedWave { Kind = ArrivalKind.Side, Time = 1f };

		wave.Members.Add(new PlannedMember { Enemy = enemy, Count = count });
		Send(wave);
	}

	private void Send(PlannedWave wave)
	{
		IReadOnlyCollection<Arrival> arrivals = wave.Arrivals ?? _arrivals.Place(wave, false);

		// The list before the fight already shows who is there from the start
		if (wave.Squad != null && !wave.IsThere)
			Run.Say(Radio.Describe(wave, arrivals, _arrivals.PartyCenter), false);

		foreach (Arrival arrival in arrivals)
		{
			if (arrival.IsFixed || wave.IsBought || (HasRoom && !Data.FromHangar))
				Bring(arrival);
			else
				_waiting.Enqueue(arrival);
		}
	}

	private void Bring(Arrival arrival)
	{
		if (arrival.Jumps)
			_jumping.Add(new Jump { Arrival = _arrivals.Update(arrival), TimeLeft = JumpTime });
		else
			SpawnOne(arrival);
	}

	// In a built arena those that wait don't do that forever. The closest group wakes up every
	// few seconds and comes, one after the other, so that it is never quiet for long.
	private const double SleeperPause = 12.0;
	private double _sleepersIn = SleeperPause;

	private void SendSleepers(double delta)
	{
		if (Built == null || Run.Ships.Count == 0)
			return;

		_sleepersIn -= delta;

		if (_sleepersIn > 0.0)
			return;

		_sleepersIn = SleeperPause;

		// The others around it wake up with it
		Run.Enemies
			.Where(enemy => enemy.IsAlive && !enemy.IsAwake)
			.MinBy(enemy => Run.Ships.Min(ship => ship.Position.DistanceSquaredTo(enemy.Position)))
			?.WakeUp();
	}

	private void TickJumps(double delta)
	{
		// A copy, because the ones that are done are taken out
		foreach (Jump jump in _jumping.ToArray())
		{
			Vector2 place = jump.Arrival.Position;

			jump.TimeLeft -= delta;
			jump.FlashIn -= delta;

			if (jump.TimeLeft <= 0.0)
			{
				_jumping.Remove(jump);
				Run.Flash(place, 130f, Run.JumpColor, BlastKind.Jump);
				SpawnOne(jump.Arrival);
			}
			else if (jump.FlashIn <= 0.0)
			{
				jump.FlashIn = JumpFlashInterval;
				Run.Flash(place, 60f, Run.JumpColor, BlastKind.JumpWarning);
			}
		}
	}

	private void SpawnOne(Arrival arrival)
	{
		Enemy enemy = Run.SpawnEnemy(
			arrival.Enemy,
			arrival.Position,
			arrival.Rotation,
			arrival.Variant,
			arrival.IsLeader,
			arrival.Toughness,
			chain: arrival.Chain,
			trick: arrival.Trick
		);

		_leaderArrived |= enemy.IsLeader;

		if (_isPlacingFirst && Built != null && !enemy.IsFriendly && !enemy.IsObstacle)
			enemy.FallAsleep();

		if (arrival.FlownBy != 0)
			Run.AssignPilot(arrival.FlownBy, enemy);

		if (Run.KnowsBoss && !_hasBrokenPart && Data.Type == NodeType.Boss && enemy.Stage == 1)
		{
			_hasBrokenPart = true;
			enemy.ComeDamaged(BrokenPart);
		}

		OnEnemyArrived(enemy);
	}

	// Nobody has to chase the last drones
	private void LetStragglersFlee()
	{
		if (!AllWavesCame || More != null)
			return;

		Enemy[] left = Run.Enemies
			.Where(enemy =>
				enemy.Counts &&
				enemy.IsAlive &&
				!enemy.IsFriendly &&
				!enemy.IsObstacle)
			.ToArray();

		if (left.Length > MaxStragglers || !left.All(enemy => enemy.IsSmall && enemy.Pilot == null))
			return;

		foreach (Enemy enemy in left.Where(enemy => !enemy.IsFleeing))
			enemy.Flee();
	}

	// What is left of the part of a boss that the party has read about
	private const float BrokenPart = 0.15f;
	private bool _hasBrokenPart;

	// What everyone gets in the middle of a long boss fight, because strong weapons only
	// have a few shots
	protected const float SupplyAmmo = 0.25f;
	protected const float SupplyHull = 25f;

	private static readonly Color SupplyColor = new(0.6f, 1.8f, 0.8f);

	// Host only
	protected void SupplyAll()
	{
		foreach (Ship ship in Run.Ships)
		{
			ship.Repair(SupplyHull);
			Run.Flash(ship.Position, 130f, SupplyColor, BlastKind.Collect);

			foreach (GunMountScript mount in ship.Mounts)
			{
				if (mount.Gun is not { MaxAmmo: > 0 } gun)
					continue;

				int more = Mathf.CeilToInt(gun.MaxAmmo * SupplyAmmo);
				gun.Ammo = Mathf.Min(gun.Ammo + more, gun.MaxAmmo);
			}
		}
	}

	// Only for enemies that come with a wave
	protected virtual void OnEnemyArrived(Enemy enemy)
	{
	}

	public virtual bool IsWon => _leaderArrived
		? !Run.Enemies.Any(enemy => enemy.IsLeader && enemy.IsAlive)
		: AllWavesCame && IsClear;

	// Not called for enemies that escape
	public virtual void OnEnemyDestroyed(Enemy enemy)
	{
	}
}
