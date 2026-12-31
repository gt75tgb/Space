using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Stays open for a whole run. The host simulates everything here and sends
// snapshots. Clients send their input and show what the host reports. What only one player sees
// or does is in FightView.
public partial class Run : Node2D
{
	// Counted in physics ticks, of which there are 60 per second
	private const int SnapshotInterval = 3;
	private const int InputInterval = 2;

	// Clients show the world slightly in the past, so that there are always
	// two snapshots to blend between.
	private const double InterpolationDelay = 0.1;

	// Leaders are this much tougher for every player after the first. Others
	// aren't, there are more of them instead.
	private const float LeaderHealthPerExtraPlayer = 0.6f;

	// What volatile enemies leave behind
	private const float VolatileRadius = 190f;
	private const float VolatileDamage = 21.6f;

	// Physics ticks before the host looks for places for the enemies. New rocks
	// are only found after a moment.
	private const int TicksBeforePlan = 4;

	// In a snapshot, added to the mode of a shield that is broken
	private const int BrokenShield = 8;

	// And when enemies can't see the ship
	private const int HiddenShip = 16;

	// How fast shields recharge in a nebula, as a part of the normal speed
	private const float CloudRecharge = 0.3f;

	// Of everything that comes out of hyperspace or leaves that way
	public static readonly Color JumpColor = new(1f, 1.9f, 2.8f);

	private static readonly Color ExplosionColor = new(2.2f, 1f, 0.3f);
	private static readonly Color EmpColor = new(0.5f, 1.1f, 2.4f);
	private static readonly Color TeleportColor = new(1.5f, 0.7f, 2.4f);
	private static readonly Color BumpColor = new(2f, 1.5f, 0.7f);
	private static readonly Color AnchorColor = new(0.9f, 1.5f, 2.2f);
	private static readonly Color SupplyColor = new(0.6f, 1.8f, 0.8f);
	private static readonly Color SavedColor = new(2.2f, 1.7f, 0.8f);

	// How far from its ship a sentry turret starts
	private const float SentryRoom = 70f;

	// Collisions slower than this do nothing. Above it the whole speed counts.
	private const float SafeBumpSpeed = 25f;

	// For every bit of speed, when a ship as heavy as the Hauler hits a wall
	private const float DamagePerBumpSpeed = 0.5f;

	// How much of that a ship takes from what gives way, see Enemy.GivesWay
	private const float GivesWayDamagePart = 0.1f;

	// When the place a teleport goes to is taken, it looks for a free one in
	// steps of this length: first behind it, then in front of it. These are
	// parts of the normal distance.
	private const float TeleportStep = 20f;
	private const float MaxTeleport = 1.35f;
	private const float MinTeleport = 0.27f;

	// Things that move further than this between two snapshots have jumped
	private const float JumpDistance = 100f;

	private readonly record struct BodyState(Vector2 Position, float Rotation, float[] Mounts);

	private readonly record struct Snapshot(double Time, Dictionary<long, BodyState> Bodies);

	private readonly record struct Shot(
		double Time,
		long ShooterId,
		int MountIndex,
		Vector2 Position,
		float Rotation,
		float Distance);

	private NetworkManager _network;
	private RunManager _runManager;

	private Node2D _shipsRoot;
	private Node2D _enemiesRoot;
	private Node2D _projectiles;
	private MultiplayerSpawner _shipSpawner;
	private MultiplayerSpawner _enemySpawner;
	private Node2D _content;
	private FightSounds _sounds;
	public FightSounds Audio => _sounds;
	private HullLeaks _leaks;
	// One for everybody at this PC. In split screen there is one more, which shows the pages
	// that are for all of them.
	private readonly List<FightView> _views = new();
	private FightView _sharedView;

	// Null without split screen
	private SplitScreen _split;

	public IReadOnlyList<FightView> Views => _views;

	// The current fight, null on the other screens
	public CombatEncounter Encounter { get; private set; }

	public IReadOnlyCollection<Ship> Ships => _ships.Values;
	public IReadOnlyCollection<Enemy> Enemies => _enemies.Values;
	public IEnumerable<Decoy> Decoys => _projectiles.GetChildren().OfType<Decoy>();
	public IEnumerable<Bullet> Shots => _projectiles.GetChildren().OfType<Bullet>();

	// Smoke of the party, which works like a nebula
	public bool IsInSmoke(Vector2 point)
	{
		return _projectiles.GetChildren().Any(node => node is SmokeCloud smoke && smoke.Covers(point));
	}

	// Smoke of the enemies, which hides them
	public bool IsVeiled(Vector2 point)
	{
		return _enemies.Values.Any(enemy => enemy is VeilCloud veil && veil.Covers(point));
	}

	// Null without one
	public Ship FindShip(long playerId) => _ships.GetValueOrDefault(playerId);

	// Somebody at this PC flies it
	public bool IsOwn(long playerId) => Seats.IsHere(playerId) && _ships.ContainsKey(playerId);

	// Everything that a camera here looks at
	public IEnumerable<Vector2> ViewCenters => _views.Select(view => view.ViewCenter);

	// How close the cameras are, for what always has the same size on the screen. With more
	// than one it only fits for all of them on average.
	public float Zoom => _views.Count == 0 ? 0f : _views.Average(view => view.Zoom);

	// What is left of the hull of a player, from 0 to 1
	public float GetHullShare(long playerId)
	{
		return _runManager.State?.Players.TryGetValue(playerId, out var player) == true
			? (float)GetLife(playerId).Hull / player.MaxHull
			: 1f;
	}

	// How far from the mouse an enemy can be to be meant by it
	private const float FocusReach = 260f;

	// The enemy that somebody means who points there, null without one
	public Enemy FindFocus(Vector2 aim)
	{
		return _enemies.Values
			.Where(enemy =>
				enemy.IsAlive &&
				!enemy.IsUnseen &&
				IsOpponent(enemy) &&
				enemy is not Mine &&
				enemy.GlobalPosition.DistanceTo(aim) - enemy.Size < FocusReach)
			.MinBy(enemy => enemy.GlobalPosition.DistanceTo(aim) - enemy.Size);
	}

	// What a player has marked for the others. Enemy is null for a place.
	public readonly record struct PingMark(long EnemyId, Vector2 Position, Color Color, double TimeLeft);

	private const double PingTime = 5.0;
	private const double PingPause = 1.0;

	private readonly Dictionary<long, PingMark> _pings = new();

	public IEnumerable<PingMark> Pings => _pings.Values;

	// Host only. Not too often.
	public bool MayPing(long playerId)
	{
		return !_pings.TryGetValue(playerId, out PingMark last) || last.TimeLeft < PingTime - PingPause;
	}

	// Where it is now, because enemies move. Null when the enemy is gone.
	public Vector2? GetPlace(PingMark ping)
	{
		if (ping.EnemyId == 0)
			return ping.Position;

		return _enemies.TryGetValue(ping.EnemyId, out Enemy enemy) && enemy.IsAlive && !enemy.IsUnseen
			? enemy.GlobalPosition
			: null;
	}

	public Enemy FindEnemy(long id) => _enemies.GetValueOrDefault(id);

	// =========================
	// WINGS
	// =========================

	public WingSet Wings { get; private set; }

	private static readonly Color InvaderColor = new(1f, 0.55f, 0.6f);

	public Color GetPlayerColor(long playerId)
	{
		return _runManager.IsInvader(playerId) ? InvaderColor : UiStyle.GetPlayerColor(_runManager.State.Players.Keys, playerId);
	}

	// Something to look at that does nothing
	public void AddEffect(Node2D effect) => _projectiles.AddChild(effect);

	// A ship or an enemy that is still there, null when it isn't
	public Node2D FindBody(long id)
	{
		Node2D body = id > 0 ? _ships.GetValueOrDefault(id) : _enemies.GetValueOrDefault(id);

		return body == null || body.IsQueuedForDeletion() || body is Enemy { IsAlive: false } ? null : body;
	}

	// Host only
	public void SendWingOrder(Wing wing, WingOrder order, long targetId)
	{
		_runManager.SendWingOrder(wing.Id, wing.OwnerId, wing.MountIndex, (int)order, targetId);
	}

	// Host only
	public void SendWingPlan(Wing wing, WingOrder plan, long targetId, double seconds)
	{
		_runManager.SendWingPlan(wing.Id, (int)plan, targetId, seconds);
	}

	// A small snapshot only for craft: 9 bytes for each of them. They have no turrets
	// and no shields, and there can be more than a hundred.
	private const int CraftBytes = 9;
	private const float PlaceSteps = 8f;

	private void SendCraft()
	{
		WingCraft[] all = _enemies.Values.OfType<WingCraft>().ToArray();

		if (all.Length == 0)
			return;

		var bytes = new byte[all.Length * CraftBytes];

		for (int i = 0; i < all.Length; i++)
		{
			WingCraft craft = all[i];
			Span<byte> part = bytes.AsSpan(i * CraftBytes, CraftBytes);

			BitConverter.TryWriteBytes(part, (ushort)-craft.Id);
			BitConverter.TryWriteBytes(part[2..], ToShort(craft.Position.X));
			BitConverter.TryWriteBytes(part[4..], ToShort(craft.Position.Y));
			part[6] = (byte)Mathf.PosMod(Mathf.RoundToInt(craft.Rotation / Mathf.Tau * 256f), 256);
			part[7] = (byte)(craft.IsFiring ? 1 : 0);
			part[8] = craft.Wing?.Id ?? 0;
		}

		_runManager.SendCraft(_time, bytes);
	}

	private static short ToShort(float value)
	{
		return (short)Mathf.Clamp(Mathf.RoundToInt(value * PlaceSteps), short.MinValue, short.MaxValue);
	}

	private readonly List<Snapshot> _craftSnapshots = new();

	// Clients only
	public void AddCraft(double time, byte[] bytes)
	{
		var bodies = new Dictionary<long, BodyState>();

		for (int start = 0; start + CraftBytes <= bytes.Length; start += CraftBytes)
		{
			long id = -BitConverter.ToUInt16(bytes, start);

			bodies[id] = new BodyState(
				new Vector2(BitConverter.ToInt16(bytes, start + 2), BitConverter.ToInt16(bytes, start + 4)) / PlaceSteps,
				bytes[start + 6] * Mathf.Tau / 256f,
				Array.Empty<float>()
			);

			if (!_enemies.TryGetValue(id, out Enemy enemy) || enemy is not WingCraft craft)
				continue;

			craft.IsFiring = bytes[start + 7] != 0;
			Wings.Assign(craft, bytes[start + 8]);
		}

		_craftSnapshots.Add(new Snapshot(time, bodies));
	}

	public void ShowPing(long playerId, long enemyId, Vector2 position)
	{
		_pings[playerId] = new PingMark(
			enemyId,
			position,
			GetPlayerColor(playerId),
			PingTime
		);
		Sounds.Play(Sound.Ping);
	}

	private void TickPings(double delta)
	{
		foreach (var pair in _pings.ToArray())
		{
			if (pair.Value.TimeLeft <= delta || GetPlace(pair.Value) == null)
				_pings.Remove(pair.Key);
			else
				_pings[pair.Key] = pair.Value with { TimeLeft = pair.Value.TimeLeft - delta };
		}
	}

	private readonly Dictionary<long, Ship> _ships = new();
	private readonly Dictionary<long, Enemy> _enemies = new();

	// Nothing moves before a fight has started
	public bool IsPaused { get; private set; }

	// Seconds until the pause is over, null while somebody is still loading
	private double? _pauseLeft;

	// The last one that could be heard
	private int _countedSecond;

	// Host only: ticks since the fight was opened
	private int _ticksOpen;

	// Clients only: player ID -> hull and armor, from the snapshots
	private readonly Dictionary<long, int> _hulls = new();
	private readonly Dictionary<long, int> _armors = new();

	// Once the result is shown, the objective doesn't replace it any more
	private bool _hasResult;
	public bool HasResult => _hasResult;

	// Host only, see SpawnNextTick
	private readonly List<(PackedScene Scene, Vector2 Position, float Rotation)> _toSpawn = new();

	// Host only. Players have positive IDs and enemies negative ones.
	private long _lastEnemyId;

	private int _tick;

	// On the host the current time, on clients the moment being shown
	private double _time;

	public double Time => _time;

	// Who started this fight. Counts those who were destroyed since, but nobody
	// who has left or who came without a ship.
	public int PlayerCount => _runManager.State.FighterCount;

	// How far the party is over all sectors, see RunMap
	public int Depth => _runManager.State.Depth;
	public float Hardness => _runManager.State.Hardness;

	// The same on every machine, and another one in every fight
	public int FightSeed => _runManager.State.LayoutSeed;

	// Host only. The same numbers for everybody in a daily run, and others in every fight.
	public Random CreateRandom(SeedUse use)
	{
		return IsDaily ? DailyRun.CreateRandom(FightSeed, (int)use) : new Random();
	}

	public bool IsDaily => _runManager.State.IsDaily;

	// Host only: rolls for everything that happens in a fight, except for how enemies fly
	public RandomNumberGenerator Luck { get; private set; } = new();

	// For the music: many enemies close by, a hull that is nearly gone, or the end
	// of a boss
	private const float TenseDistance = 900f;
	private const int TenseEnemies = 6;
	private const float TenseHull = 0.35f;

	public bool IsTense
	{
		get
		{
			if (Encounter == null || IsPaused)
				return false;

			if (Seats.All.Any(seat => GetHullShare(seat.Id) < TenseHull) || Encounter.IsNearlyOver)
				return true;

			return _enemies.Values.Count(enemy =>
				enemy.Counts &&
				enemy.IsAlive &&
				IsOpponent(enemy) &&
				ViewCenters.Any(center => enemy.Position.DistanceTo(center) < TenseDistance)) >= TenseEnemies;
		}
	}

	public RunRules Rules => _runManager.State.Rules;

	// Only right on the host, see RunState
	public float EventThreat => _runManager.State.EventThreat;
	public bool IsArena => _runManager.State.IsArena;

	// See RunMap and RunState. Only in an arena.
	public IEnumerable<WaveData> FixedWaves => _runManager.State.Map.FixedWaves;
	public Vector2[] KeptPlaces => _runManager.State.KeptPlaces;

	// Between two waves of an arena: the last one is still on the screen, but nothing moves
	private bool _isFrozen;
	public bool IsFrozen => _isFrozen;

	// Host only: the rocks and gas clouds that are left of a place, and the seed of that place
	private (int Seed, List<(PackedScene Scene, Vector2 Position, float Rotation)> Things)? _kept;

	// Host only, when a wave is over
	public void KeepObstacles()
	{
		_kept = (_runManager.State.LayoutSeed, _enemies.Values
			.Where(enemy => enemy.IsAlive && !enemy.IsQueuedForDeletion() && Encounter.IsFromLayout(enemy))
			.Select(enemy => (Effects.Load(enemy.SceneFilePath), enemy.Position, enemy.Rotation))
			.ToList());
	}

	// Host only. False in a new place, where all of them are still there.
	public bool TrySpawnKept()
	{
		if (!IsArena || _kept is not { } kept || kept.Seed != _runManager.State.LayoutSeed)
			return false;

		foreach (var (scene, position, rotation) in kept.Things)
			SpawnEnemy(scene, position, rotation);

		return true;
	}

	// Host only. Where everybody goes on in the next wave, also those who have lost their ship.
	public void SavePlaces(Dictionary<long, (Vector2 Position, float Rotation)> places)
	{
		places.Clear();

		foreach (var (id, ship) in _ships)
			places[id] = (ship.Position, ship.Rotation);

		foreach (long id in _runManager.State.Players.Keys.Where(id => !places.ContainsKey(id)))
			places[id] = (Encounter.FindReturnPlace(places.Values.Select(place => place.Position).ToArray()), 0f);
	}

	// What pays credits in a run repairs this much hull instead, because an arena has no shops
	private const int CreditsPerHull = 10;

	// In English, for a sentence that the host sends
	public string DescribePay(int credits) => IsArena ? $"{credits / CreditsPerHull} hull" : $"{credits} credits";
	public FactionLevels Unlocks => _runManager.State.Unlocks;
	public bool KnowsBoss => _runManager.State.KnowsBoss;

	// See ClueSite
	public bool IsClueHere => _runManager.State.IsClueHere;
	public bool HasFoundClue => _runManager.State.HasFoundClue;
	public void ReadClue() => _runManager.SendClue();

	// Whose text comes on the next screen, because nobody can read in a fight
	private Clue _foundClue;

	// Null for a player who has all of them already
	public void ShowClue(Clue clue)
	{
		_foundClue = clue;
		ShowLine(
			clue != null
				? Words.T($"{clue.Name}. Somebody was here before you")
				: "You know this one. Something here is still warm, and it closes a few holes in your hull",
			false
		);
		FightSounds.Play(FightSound.Found, ViewCenters.First());
	}

	public DamageKind NemesisKind => _runManager.State.NemesisKind;

	// Host only. It has fled, and comes back in another fight.
	public void RememberNemesis(DamageKind kind) => _runManager.State.RememberNemesis(kind);
	public TwistKind Surprise => _runManager.State.Surprise;
	public TwistKind Condition => _runManager.State.Condition;
	public BonusGoal Goal => _runManager.State.Goal;

	// =========================
	// TWISTS
	// =========================

	// Degrees to each side that small weapons miss while something disturbs them
	private const float InterferenceMiss = 13f;

	private double _interferenceLeft;

	// Host only
	public void Interfere(double seconds) => _interferenceLeft = seconds;

	// Host only. A line that everyone gets to read.
	public void Say(string text, bool isWarning) => _runManager.SendRadio(text, isWarning);

	public void ShowRadio(string text, bool isWarning)
	{
		ShowLine(Words.Read(text), isWarning);

		if (isWarning)
			MusicPlayer.MakeTense();
	}

	private void ShowLine(string text, bool isWarning)
	{
		foreach (FightView view in _views)
			view.AddRadio(text, isWarning);
	}

	// Host only
	public void SendTwist(TwistView view, Vector2 place, float size, float seconds)
	{
		_runManager.SendTwist((int)view, place, size, seconds);
	}

	public void ShowTwist(TwistView view, Vector2 place, float size, float seconds)
	{
		switch (view)
		{
			case TwistView.Wormhole:
				_projectiles.AddChild(new Wormhole { Position = place, EnemySize = size, Duration = seconds });
				break;

			case TwistView.Cloud:
				if (!Multiplayer.IsServer())
					_projectiles.AddChild(new BlastCloud(place, size, 0f, DamageKind.Plasma, default, false, CloudColor));

				break;

			case TwistView.Ink:
				_projectiles.AddChild(new SmokeCloud
				{
					Position = place,
					Radius = size,
					TimeLeft = seconds,
					Color = InkColor
				});
				break;

			case TwistView.Trick:
				ShowTrick(-(long)place.X, (int)place.Y);
				break;

			case TwistView.GoalLost:
				Encounter?.Goal.ShowLost();
				break;

			default:
				Encounter?.Condition?.Show(view, place, seconds);
				break;
		}
	}

	// Host only. Everybody gets the same, and reads why.
	public void GiveCredits(int credits, string text)
	{
		Say(text, false);

		if (!IsArena)
		{
			_runManager.GiveCredits(credits);
			return;
		}

		foreach (Ship ship in _ships.Values)
			ship.Repair(credits / CreditsPerHull);
	}

	// Host only. Part is in percent of what each gun can hold.
	public void ResupplyAll(float part)
	{
		foreach (Ship ship in _ships.Values)
			Resupply(ship, part);
	}

	// Clients only
	private readonly List<Snapshot> _snapshots = new();
	private readonly List<Shot> _shots = new();

	public override void _Ready()
	{
		_network = GetNode<NetworkManager>("/root/NetworkManager");
		_runManager = GetNode<RunManager>("/root/RunManager");

		_shipsRoot = GetNode<Node2D>("Ships");
		_enemiesRoot = GetNode<Node2D>("Enemies");
		_projectiles = GetNode<Node2D>("Projectiles");
		_shipSpawner = GetNode<MultiplayerSpawner>("ShipSpawner");
		_enemySpawner = GetNode<MultiplayerSpawner>("EnemySpawner");
		_sounds = GetNode<FightSounds>("FightSounds");
		_content = GetNode<Node2D>("Content");

		Wings = new WingSet(this);
		AddChild(new WingMarks(this));
		_leaks = new HullLeaks(this);
		AddChild(_leaks);

		_shipSpawner.SpawnFunction =
			Callable.From<Godot.Collections.Dictionary, Node>(BuildShip);
		_enemySpawner.SpawnFunction =
			Callable.From<Godot.Collections.Dictionary, Node>(BuildEnemy);

		CreateViews();
		_runManager.OnRunLoaded(this);
	}

	private void CreateViews()
	{
		if (!Seats.IsSplit)
		{
			_views.Add(FightView.Create(this, null));
			AddChild(_views[0]);
			return;
		}

		// The window itself only shows the pictures of the parts, and those have their own glow
		foreach (Node2D part in GetChildren().OfType<Node2D>())
			part.VisibilityLayer = SeatView.WorldLayer;

		GetNode("Glow").Free();

		_split = new SplitScreen(isFight: true);
		AddChild(_split);

		foreach (SeatView part in _split.Parts)
			AddView(part);

		_sharedView = FightView.Create(this, _split.Shared);
		_split.Shared.AddChild(_sharedView);
	}

	private void AddView(SeatView part)
	{
		FightView view = FightView.Create(this, part);

		_views.Add(view);
		part.AddChild(view);
	}

	// Somebody has stopped playing on this PC, or is back. Never during a fight for the second.
	public void RemoveSeat(Seat seat)
	{
		_views.RemoveAll(view => view.Seat == seat);
		_split.Remove(seat);
		_sounds.Forget(seat);
	}

	public void AddSeat(Seat seat) => AddView(_split.Add(seat));

	public override void _ExitTree() => _runManager.OnRunClosed();

	// Where a page goes: once and big for everybody, or into the part of each player. Without
	// split screen that is the same.
	private IReadOnlyList<FightView> ShowOn(PageKind kind)
	{
		_split?.Arrange(kind);
		return _split != null && kind == PageKind.Shared ? new[] { _sharedView } : _views;
	}

	// =========================
	// SCREENS
	// =========================

	// The sector of the map that was open last, -1 before the first one
	private int _shownSector = -1;

	// The first fight at the black hole gets a line on the radio
	private bool _hasSeenLoom;

	// Swaps what is open. The run scene itself stays, so the paths that Godot
	// uses to match messages never change.
	public void ShowPhase(RunManager.Phase phase)
	{
		// Somebody who has just come back has no wave on the screen
		if (phase == RunManager.Phase.Reward && IsArena && Encounter != null)
			Freeze();
		else
			ClearContent();

		Backdrop.Tint = Sectors.GetColor(_runManager.State.Sector);

		IReadOnlyList<FightView> views = ShowOn(GetKind(phase));

		// They only watch what the party does between two fights
		if (views[0].IsInvader && phase is not (RunManager.Phase.Encounter or RunManager.Phase.Complete))
		{
			views[0].OpenScreen(new InvaderPage());
			return;
		}

		switch (phase)
		{
			case RunManager.Phase.Map:
				views[0].OpenScreen("res://MapScreen.tscn");

				// Not when the run has just started, or goes on from a save
				if (_shownSector >= 0 && _runManager.State.Sector > _shownSector)
					views[0].Screens.AddChild(new SectorJump(_runManager.State));

				else if (!Progress.HasSeenOpening && _foundClue == null)
					views[0].ShowOpening();

				_shownSector = _runManager.State.Sector;
				break;

			case RunManager.Phase.Encounter:
				OpenFight();
				break;

			case RunManager.Phase.Market:
				OpenScreens("res://MarketScreen.tscn", views);
				break;

			case RunManager.Phase.Event:
				views[0].OpenScreen("res://EventScreen.tscn");
				break;

			case RunManager.Phase.Reward:
				if (!IsArena)
					OpenScreens("res://RewardScreen.tscn", views);
				else
				{
					foreach (FightView view in views)
						view.OpenScreen(new PackageScreen());
				}

				break;

			case RunManager.Phase.Complete:
				MusicPlayer.PlayEnding(true, _runManager.State.IsWon);
				views[0].ShowEnding();
				break;
		}

		// Once for everybody, so with several parts it waits for the next page that is for all
		if (_foundClue != null && views.Count == 1 && phase is not (RunManager.Phase.Encounter or RunManager.Phase.Complete))
		{
			Clues.Open(views[0].Screens, _foundClue);
			_foundClue = null;
		}
	}

	private static PageKind GetKind(RunManager.Phase phase) => phase switch
	{
		RunManager.Phase.Encounter => PageKind.Fight,
		RunManager.Phase.Market or RunManager.Phase.Reward => PageKind.Own,
		_ => PageKind.Shared
	};

	private static void OpenScreens(string path, IReadOnlyList<FightView> views)
	{
		foreach (FightView view in views)
			view.OpenScreen(path);
	}

	// The map stays the phase of the party while somebody is back at the last stop. Null is
	// the map again. In split screen the others watch, because only one can go at a time.
	public void ShowStop(RunManager.Phase? stop, Seat seat)
	{
		ClearContent();

		FightView view = ShowOn(PageKind.Shared)[0];

		_split?.Shared.Keep(stop != null ? seat : null);
		view.OpenScreen(stop switch
		{
			RunManager.Phase.Market => "res://MarketScreen.tscn",
			RunManager.Phase.Event => "res://EventScreen.tscn",
			RunManager.Phase.Reward => "res://RewardScreen.tscn",
			_ => "res://MapScreen.tscn"
		});
	}

	// Only the camera and what is in the fight. The screen above it still works.
	private void SetFrozen(bool isFrozen)
	{
		_isFrozen = isFrozen;

		foreach (Node2D part in GetChildren().OfType<Node2D>())
			part.ProcessMode = isFrozen ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;

		foreach (FightView view in _views)
			view.SetFrozen(isFrozen);
	}

	private void Freeze()
	{
		SetFrozen(true);
		_sounds.Stop();

		foreach (FightView view in _views)
			view.Freeze();
	}

	private void ClearContent()
	{
		SetFrozen(false);

		// Removed right away, because the next one may use the same name. Not
		// freed yet, because a button on it may still be handling its click.
		foreach (Node parent in new[] { _content, _projectiles })
		{
			foreach (Node child in parent.GetChildren())
			{
				parent.RemoveChild(child);
				child.QueueFree();
			}
		}

		Encounter = null;
		_hasResult = false;
		_sounds.Stop();
		EndPause();
		_hulls.Clear();
		_armors.Clear();
		_snapshots.Clear();
		_craftSnapshots.Clear();
		_shots.Clear();
		_toSpawn.Clear();
		Wings.Clear();
		_pings.Clear();
		ClearInvaders();
		_leaks.Clear();
		_interferenceLeft = 0.0;
		_bossPlace = null;
		_hasLostLeader = false;
		_hasBeatenBoss = false;

		foreach (FightView view in _views)
			view.Clear();

		_sharedView?.Clear();
	}

	// Host only. Seconds since the fight has started, without the pause before it.
	public double FightTime { get; private set; }

	private void OpenFight()
	{
		EncounterData data = GameData.GetEncounter(_runManager.State.EncounterId);

		Luck = new RandomNumberGenerator { Seed = (ulong)CreateRandom(SeedUse.Twists).Next() };
		Encounter = data.EncounterScene.Instantiate<CombatEncounter>();
		Encounter.Setup(
			this,
			data,
			GameData.GetLayout(_runManager.State.LayoutId),
			_runManager.State.LayoutSeed
		);
		_content.AddChild(Encounter);

		foreach (FightView view in _views)
			view.OpenFight();

		// Until the host says that everyone is here
		FightTime = 0.0;
		IsPaused = true;
		_pauseLeft = null;
		_ticksOpen = 0;
	}

	// Who is in this fight. Where they are has to be found out.
	public void ShowPreview(FightPreview preview)
	{
		foreach (FightView view in _views)
			view.ShowPreview(preview);
	}

	// Everyone is here, so the fight starts after this many seconds
	public void StartCountdown(double seconds)
	{
		_pauseLeft = seconds;
		_countedSecond = int.MaxValue;

		// Not again when a phone wakes up in the middle of the fight
		if (Encounter?.Data.Type != NodeType.Boss || FightTime > 0.0)
			return;

		foreach (FightView view in _views)
			view.ShowBoss();
	}

	private void EndPause()
	{
		IsPaused = false;
		_pauseLeft = null;

		foreach (FightView view in _views)
			view.EndPause();
	}

	// Seconds after a phone was asleep, before a fight that nobody else is in goes on
	private const double WakeTime = 3.0;

	public override void _Notification(int what)
	{
		if (_runManager?.State == null || Encounter == null || _hasResult || !IsInsideTree())
			return;

		if (what == NotificationApplicationPaused)
		{
			_views[0].LetGo();

			// The host keeps the last input that it got, and that must not be a held trigger
			if (!Multiplayer.IsServer())
			{
				_runManager.SendInput(_views[0].ReadInput());
				Multiplayer.Poll();
			}
		}
		else if (what == NotificationApplicationResumed &&
			!IsPaused && !_isFrozen && Multiplayer.IsServer() && _runManager.State.Players.Count == 1)
		{
			IsPaused = true;
			StartCountdown(WakeTime);
		}
	}

	private const int LoudSeconds = 3;

	private void TickPause(double delta)
	{
		// The host plans the fight now, because only it knows who comes
		if (Multiplayer.IsServer() && _ticksOpen <= TicksBeforePlan)
		{
			_ticksOpen++;

			if (_ticksOpen == 1)
				Encounter.SpawnObstacles();
			else if (_ticksOpen == TicksBeforePlan && !_runManager.StartChoice(Encounter))
				PlanFight(System.Array.Empty<PlannedWave>());
		}

		_runManager.TickChoice(delta);

		foreach (FightView view in _views)
			view.TickPause(_pauseLeft);

		if (_pauseLeft == null)
			return;

		if (_views.All(view => view.ShowsBoss))
		{
			_pauseLeft -= delta;
			return;
		}

		int second = Mathf.CeilToInt(_pauseLeft.Value);

		if (second < _countedSecond)
		{
			_countedSecond = second;

			// Whoever has clicked the boss away waits longer
			if (second <= LoudSeconds)
				Sounds.Play(Sound.Countdown);
		}

		_pauseLeft -= delta;

		if (_pauseLeft > 0.0)
			return;

		Sounds.Play(Sound.FightStart);
		EndPause();

		if (_hasSeenLoom || IsArena || !Sectors.IsAtBlackHole(Depth))
			return;

		_hasSeenLoom = true;
		ShowLine(Sectors.LoomLine, false);
	}

	public void ShowResult(string text, bool won)
	{
		MusicPlayer.PlayEnding(false, won);

		// An invader hasn't beaten it, and still doesn't know how a ship of the party flies
		if (!_views[0].IsInvader)
		{
			if (won && Encounter.Data.Type is (NodeType.Elite or NodeType.Boss))
				Progress.AddBeaten(Encounter.Data.EncounterId);

			Settings.KnowsControls = true;
		}

		_hasResult = true;

		foreach (FightView view in _views)
			view.ShowResult(text);

		_hasBeatenBoss = won && Encounter.Data.Type == NodeType.Boss;

		if (_hasBeatenBoss)
			AddChild(new SlowMotion());
	}

	private bool _hasBeatenBoss;
	public bool HasBeatenBoss => _hasBeatenBoss;

	// =========================
	// SHIPS
	// =========================

	// Host only
	public void SpawnParty(Dictionary<long, RunState.PlayerState> players)
	{
		int index = 0;

		foreach (var pair in players)
		{
			RunState.PlayerState player = pair.Value;

			if (!_runManager.State.IsFighter(pair.Key))
				continue;

			_shipSpawner.Spawn(new Godot.Collections.Dictionary
			{
				["owner"] = pair.Key,
				["name"] = player.Name,
				["ship"] = player.ShipId,
				["mounts"] = player.Equipped.Keys.ToArray(),
				["items"] = player.Equipped.Values.ToArray(),
				["fire_rate"] = 1f + player.FireRateBonus / 100f,
				["position"] = Encounter.GetStartPoint(index),
				["rotation"] = _runManager.State.GetKeptRotation(pair.Key)
			});

			index++;
		}
	}

	// Runs on every machine, with the data the host passed to Spawn
	private Node BuildShip(Godot.Collections.Dictionary data)
	{
		long ownerId = data["owner"].AsInt64();
		ShipData shipData = GameData.GetShip(data["ship"].AsInt32());

		Ship ship = shipData.ShipScene.Instantiate<Ship>();
		ship.Name = $"Ship_{ownerId}";
		ship.OwnerId = ownerId;
		ship.Run = this;
		ship.PlayerColor = UiStyle.GetPlayerColor(_runManager.State.Players.Keys, ownerId);
		ship.Position = data["position"].AsVector2();
		ship.Rotation = data["rotation"].AsSingle();
		ship.Setup(
			data["name"].AsString(),
			Multiplayer.IsServer(),
			data["mounts"].AsInt32Array(),
			data["items"].AsInt32Array(),
			data["fire_rate"].AsSingle(),
			shipData
		);

		if (_runManager.State.Players.TryGetValue(ownerId, out RunState.PlayerState player))
			ShipAugments.Prepare(ship, player);

		if (Multiplayer.IsServer())
		{
			if (player?.NeedsShipAugments == true)
				ship.Augments = new ShipAugments(this, _runManager, ship, player);

			ship.GunFired += (mountIndex) => FireGun(ownerId, ship.Mounts, mountIndex);
			ship.Damaged += (damage, kind) => _runManager.DamageShip(ownerId, damage, kind);
			ship.Crashed += (damage) => _runManager.DamageShip(ownerId, damage, DamageKind.Normal, true);
			ship.Repaired += (amount) => _runManager.State.RepairShip(ownerId, amount);
			ship.UtilityUsed += (slot) => OnUtilityUsed(ownerId, ship, slot);
			ship.TurnedBack += () => OnTurnedBack(ship);
			ship.Bumped += (body, point, speed) => OnBumped(ship, body, point, speed);
		}

		_ships[ownerId] = ship;
		ship.TreeExiting += () => _ships.Remove(ownerId);

		return ship;
	}

	// Host only
	private void OnBumped(Ship ship, Node2D body, Vector2 point, float speed)
	{
		// The plate in front of a Bulwark is a part of it
		if (body is BulwarkPlate plate)
			body = plate.Bulwark;

		// Missiles and mines explode by themselves, the edge of the arena is
		// only a line, and players can't hurt each other or a station by ramming
		if (speed <= SafeBumpSpeed ||
			body is Ship or Missile or Mine or Station ||
			body.IsInGroup(CombatEncounter.EdgeGroup))
		{
			return;
		}

		// Nothing is there
		if (body is Enemy { IsImage: true } image)
		{
			ship.FlyOn();
			RemoveImage(image);
			return;
		}

		// The same force acts on both, so both get the same damage. It goes
		// right to the hull, and shields and armor don't help.
		float damage = speed * GetBumpMass(ship, body) * DamagePerBumpSpeed;

		Flash(point, 30f + damage * 1.5f, BumpColor, BlastKind.Bump);

		var enemy = body as Enemy;

		if (enemy is { GivesWay: true })
		{
			ship.FlyOn();
			ship.TakeImpact(damage * GivesWayDamagePart, enemy.AsAttacker);
		}
		else
			ship.TakeImpact(damage, enemy?.AsAttacker ?? default);

		enemy?.TakeImpact(
			enemy.IsCrushed ? Mathf.Max(damage, enemy.Hull) : damage,
			new Attacker(ship.OwnerId, Attacker.Ramming)
		);
	}

	// How much mass is behind a collision. What can't move, such as a rock or a
	// part of a boss, stops a ship completely. Something light only gets pushed
	// away, so that hurts both of them less.
	private static float GetBumpMass(Ship ship, Node2D body)
	{
		float own = GameData.GetMass(ship);

		if (body is not Enemy { Speed: > 0f })
			return own;

		float other = GameData.GetMass(body);
		return own * other / (own + other);
	}

	// Host only. Does nothing when the item can't work right now.
	private void OnUtilityUsed(long ownerId, Ship ship, int slot)
	{
		UtilitySlot item = ship.Utilities[slot];
		UtilityData utility = item.Data;
		Vector2 target = ship.Aim;
		float power = 0f;

		if (utility.IsPassive || !ship.Power.Has(item.PowerCost))
			return;

		switch (utility.Kind)
		{
			// It only works once, so it can't be wasted on a whole hull
			case UtilityKind.RepairKit when GetHullShare(ownerId) >= 1f:
				return;

			// The missiles would only burn out
			case UtilityKind.Countermeasures when !HasCounterTarget(ship, item.Numbers.Radius):
				return;

			case UtilityKind.Teleport:
				if (FindTeleportTarget(ship, utility.Radius) is not Vector2 free)
					return;

				target = free;
				break;

			case UtilityKind.ShieldWave:
				if (ship.Shield is not { IsUp: true, Current: >= 1f })
					return;

				if (item.Option != UtilityOption.First)
				{
					power = ship.Shield.Drain();
					break;
				}

				// As strong as with all of it, or the upgrade would be a loss
				power = ship.Shield.Current;
				ship.Shield.Take(power * HeldBackPart);
				break;

			case UtilityKind.PowerWave:
				power = ship.Power.Drain();
				break;

			case UtilityKind.ShieldLink:
				Ship teammate = FindTeammate(ship, ship.Aim);

				if (teammate == null ||
					ship.Shield is not { IsUp: true, Current: >= 1f } ||
					teammate.Position.DistanceTo(ship.Position) > item.Numbers.Radius)
				{
					return;
				}

				target = teammate.Position;
				break;
		}

		// Everyone gets the place of the ship that it is for
		if (utility.Kind == UtilityKind.SupplyDrone)
			target = _ships.Values.MinBy(other => other.Position.DistanceSquaredTo(ship.Aim)).Position;

		ship.Power.Use(item.PowerCost);

		_runManager.SendUtility(ownerId, slot, ship.Position, target, power);
	}

	// The one closest to a point, null when there is nobody else.
	private Ship FindTeammate(Ship ship, Vector2 point)
	{
		return _ships.Values
			.Where(other => other != ship)
			.MinBy(other => other.Position.DistanceSquaredTo(point));
	}

	// Where the player wants, null when everything is blocked. Older builds only send the aim.
	private Vector2? FindTeleportTarget(Ship ship, float distance)
	{
		Vector2 direction = ship.JumpWay != Vector2.Zero ? ship.JumpWay : (ship.Aim - ship.Position).Normalized();

		for (float length = distance; length <= distance * MaxTeleport; length += TeleportStep)
		{
			if (HasRoom(ship, ship.Position + direction * length))
				return ship.Position + direction * length;
		}

		for (float length = distance; length >= distance * MinTeleport; length -= TeleportStep)
		{
			if (HasRoom(ship, ship.Position + direction * length))
				return ship.Position + direction * length;
		}

		return null;
	}

	// How far from its old place a ship may land when something is there now
	private const float LandingRoom = 260f;
	private const float LandingStep = 26f;
	private const int LandingWays = 12;

	public float GetHull(long playerId)
	{
		return _runManager.State.Players.GetValueOrDefault(playerId) is { } player ? player.Hull - player.HullWear : 0f;
	}

	public int GetArmor(long playerId) => _runManager.State.Players.GetValueOrDefault(playerId)?.Armor ?? 0;

	// Host only. Nothing happens when it can't work, so nothing is used up.
	private void OnTurnedBack(Ship ship)
	{
		if (ship.Trail.Oldest is not { } moment ||
			!ship.Power.Has(TimeTrail.PowerCost) ||
			FindLanding(ship, moment) is not Vector2 place)
		{
			return;
		}

		Vector2 from = ship.Position;

		ship.Power.Use(TimeTrail.PowerCost);
		ship.GoBack(moment, place);
		_runManager.State.TurnBack(ship.OwnerId, moment.Hull, moment.Armor);

		foreach (Enemy enemy in Enemies.ToArray())
			enemy.LoseShip(ship);

		_runManager.SendTurnBack(ship.OwnerId, from, place);
	}

	// The closest free place to where it was, null when there is none
	private Vector2? FindLanding(Ship ship, TimeTrail.Moment moment)
	{
		if (HasRoom(ship, moment.Position, moment.Rotation))
			return moment.Position;

		for (float distance = LandingStep; distance <= LandingRoom; distance += LandingStep)
		{
			for (int i = 0; i < LandingWays; i++)
			{
				Vector2 place = moment.Position + Vector2.FromAngle(Mathf.Tau * i / LandingWays) * distance;

				if (HasRoom(ship, place, moment.Rotation))
					return place;
			}
		}

		return null;
	}

	// Runs on every machine. Clients get everything else with the next snapshot.
	public void ShowTurnBack(long ownerId, Vector2 from, Vector2 to)
	{
		FightSounds.Play(FightSound.UseTeleport, to, FightSounds.GetVolume(ownerId));
		ShowJump(from, to);

		if (_ships.TryGetValue(ownerId, out Ship ship))
			ship.Trail?.Use();
	}

	// A few faint particles where a teleporting ship was, which fly to where it went.
	// Nothing at the new place. The scene points to the right.
	private void ShowJump(Vector2 from, Vector2 to)
	{
		var particles = Effects.Load("res://weapons/effects/teleport.tscn").Instantiate<CpuParticles2D>();

		particles.Position = from;
		particles.Rotation = from.AngleToPoint(to);
		particles.Finished += particles.QueueFree;
		_projectiles.AddChild(particles);
	}

	private bool HasRoom(Ship ship, Vector2 position) => HasRoom(ship, position, ship.Rotation);

	private bool HasRoom(Ship ship, Vector2 position, float rotation)
	{
		const uint solid = Layers.Players | Layers.Enemies | Layers.Obstacles | Layers.Walls;

		return Encounter.IsInside(position) &&
			Nearby.Find(
				ship,
				ship.BodyShape,
				new Transform2D(rotation, position),
				solid
			).All(body => body == ship || body is Missile or Mine);
	}

	// Runs on every machine when somebody uses their utility item
	public void UseUtility(long ownerId, int slot, Vector2 position, Vector2 target, float power)
	{
		if (!_ships.TryGetValue(ownerId, out Ship ship) || ship.Utilities[slot] == null)
			return;

		UtilitySlot item = ship.Utilities[slot];
		UtilityData utility = item.Data;
		UtilityNumbers numbers = item.Numbers;
		UtilityOption option = item.Option;

		item.StartCooldown();

		// Both lists use the same names
		if (Enum.TryParse($"Use{utility.Kind}", out FightSound sound))
			FightSounds.Play(sound, position, FightSounds.GetVolume(ownerId));

		switch (utility.Kind)
		{
			case UtilityKind.Afterburner:
				ship.Boost(numbers.Duration, numbers.Strength, option == UtilityOption.Second);

				if (Multiplayer.IsServer() && option == UtilityOption.Second)
				{
					foreach (Missile missile in _enemies.Values.OfType<Missile>())
						missile.Lose(ship);
				}

				break;

			case UtilityKind.EmpPulse:
				ShowExplosion(position, utility.Radius, EmpColor, BlastKind.Silent);
				StunEnemies(position, item);
				break;

			case UtilityKind.Decoy:
				_projectiles.AddChild(
					new Decoy
					{
						Position = option == UtilityOption.First ? Encounter.KeepInside(target) : position,
						TimeLeft = numbers.Duration
					}
				);
				break;

			case UtilityKind.RepairKit:
				ClingingEffect.AddTo(
					ship,
					Effects.Load("res://weapons/effects/repairing.tscn"),
					1.5
				);

				if (!Multiplayer.IsServer())
					break;

				bool isEmergency = option == UtilityOption.Second && GetHullShare(ownerId) < EmergencyHull;

				ship.Repair(numbers.Strength * (isEmergency ? 2f : 1f));

				if (option == UtilityOption.First)
					_runManager.State.AddArmor(ownerId, KitArmor);

				break;

			case UtilityKind.Teleport:
				ShowJump(position, target);

				// Clients get the new place with the next snapshot
				if (!Multiplayer.IsServer())
					break;

				ship.Position = target;

				if (option == UtilityOption.Second)
					LandHard(ship, target, utility.ItemId);

				break;

			case UtilityKind.DirectedShield:
				ship.Projector.ReflectorId = utility.ItemId;
				ship.Projector.Raise(numbers.Strength, numbers.Duration, option == UtilityOption.Second);
				break;

			case UtilityKind.ShieldLink:
				if (FindTeammate(ship, target) is { } teammate)
				{
					_projectiles.AddChild(
						new ShieldLink { From = ship, To = teammate, TimeLeft = numbers.Duration }
					);

					if (option == UtilityOption.Second)
					{
						_projectiles.AddChild(
							new ShieldLink { From = teammate, To = ship, TimeLeft = numbers.Duration }
						);
					}
				}

				break;

			case UtilityKind.SlowField:
				_projectiles.AddChild(new SlowField
				{
					Position = position,
					Radius = numbers.Radius,
					TimeLeft = numbers.Duration,
					Follows = option == UtilityOption.First ? ship : null,
					SlowsEnemiesOf = option == UtilityOption.Second ? this : null
				});
				break;

			case UtilityKind.Overcharge:
				ship.Overcharge(numbers.Duration, numbers.Strength, option);
				ClingingEffect.AddTo(
					ship,
					Effects.Load("res://weapons/effects/shocked.tscn"),
					numbers.Duration
				);
				break;

			case UtilityKind.FastCharger:
				ship.ChargeFast(numbers.Duration, numbers.Strength, option);
				ClingingEffect.AddTo(
					ship,
					Effects.Load("res://weapons/effects/charging.tscn"),
					numbers.Duration
				);
				break;

			case UtilityKind.FireAtWill:
				ship.FireAtWill(numbers.Duration, numbers.Strength, option);
				break;

			case UtilityKind.Countermeasures:
				FireCounterMissiles(ship, position, item);
				break;

			case UtilityKind.Anchor:
				ship.DropAnchor(numbers.Duration, numbers.Strength, option);
				ShowExplosion(position, 150f, AnchorColor, BlastKind.Silent);
				break;

			case UtilityKind.SmokeScreen:
				_projectiles.AddChild(new SmokeCloud
				{
					Position = position,
					Radius = numbers.Radius,
					TimeLeft = numbers.Duration,
					ChokesEnemiesOf = Multiplayer.IsServer() && option == UtilityOption.Second ? this : null
				});
				break;

			case UtilityKind.SentryTurret:
				if (Multiplayer.IsServer())
				{
					Vector2 way = (target - position).Normalized();
					FriendlyCraft sentry = LaunchCraft(
						ship,
						Effects.Load(option == UtilityOption.Second
							? "res://enemies/charger_sentry.tscn"
							: "res://enemies/sentry.tscn"),
						Encounter.KeepInside(position + way * (ship.Radius + SentryRoom)),
						0f,
						option == UtilityOption.First ? 2f : 1f,
						utility.ItemId
					);

					sentry.Lifetime = numbers.Duration;
				}

				break;

			case UtilityKind.SupplyDrone:
				ShowExplosion(target, 130f, SupplyColor, BlastKind.Silent);

				if (Multiplayer.IsServer())
				{
					Ship receiver = _ships.Values
						.MinBy(other => other.Position.DistanceSquaredTo(target));

					Resupply(receiver, numbers.Strength);

					if (option == UtilityOption.Second)
					{
						receiver.Power.Give(SupplyPower);
						float got = receiver.Shield?.Give(SupplyShield) ?? 0f;

						if (receiver != ship)
							CreditShield(ownerId, got);
					}
				}

				break;

			case UtilityKind.ShieldWave or UtilityKind.PowerWave:
				ShieldWave wave = utility.Kind == UtilityKind.PowerWave
					? new PowerWave()
					: new ShieldWave();

				wave.Run = this;
				wave.Position = position;
				wave.Rotation = position.AngleToPoint(target);
				wave.Damage = power * numbers.Strength;
				wave.Range = numbers.Radius;
				wave.IsRing = item.Has(UtilityKind.ShieldWave, UtilityOption.Second);
				wave.KeepsForce = item.Has(UtilityKind.PowerWave, UtilityOption.First);
				wave.QuietSeconds = item.Has(UtilityKind.PowerWave, UtilityOption.Second) ? WaveQuiet : 0.0;
				wave.OwnerId = ownerId;
				wave.ItemId = utility.ItemId;
				wave.DealsDamage = Multiplayer.IsServer();
				_projectiles.AddChild(wave);
				break;
		}
	}

	// Host only
	public ShipAugments FindAugments(long ownerId) => _ships.GetValueOrDefault(ownerId)?.Augments;

	// Runs on every machine when an augment works, see ShipAugments
	public void ShowAugment(long ownerId, Augment augment, float strength, Vector2 position, long[] targets)
	{
		if (_ships.TryGetValue(ownerId, out Ship ship))
			AugmentEffects.Show(this, ship, augment, strength, position, targets);
	}

	// Whether there is anything for the Countermeasures to do
	public bool HasCounterTarget(Ship ship, float range)
	{
		return _enemies.Values.Any(enemy =>
			enemy.Position.DistanceTo(ship.Position) < range && CounterMissile.CanHunt(enemy));
	}

	// In a circle around the ship. Every machine flies its own ones, so only the use of
	// the item is sent.
	private void FireCounterMissiles(Ship ship, Vector2 position, UtilitySlot item)
	{
		PackedScene scene = Effects.Load("res://weapons/counter_missile.tscn");
		var school = new List<CounterMissile>();
		int count = Mathf.RoundToInt(item.Numbers.Strength);

		for (int i = 0; i < count; i++)
		{
			var missile = scene.Instantiate<CounterMissile>();

			missile.Run = this;
			missile.Index = i;
			missile.School = school;
			missile.SeekRange = item.Numbers.Radius;
			missile.Stuns = item.Option == UtilityOption.Second;
			missile.OwnerId = ship.OwnerId;
			missile.ItemId = item.Data.ItemId;
			missile.DealsDamage = Multiplayer.IsServer();
			missile.CollisionMask = Layers.HitByPlayers & ~Layers.Gas;
			missile.Rotation = Mathf.Tau * i / count;
			missile.Position = position + Vector2.FromAngle(missile.Rotation) * ship.Radius * CounterStart;
			school.Add(missile);
		}

		foreach (CounterMissile missile in school)
			_projectiles.AddChild(missile);
	}

	// Runs on every machine, and only the host can stop it from moving
	public void StunByHit(Enemy enemy, double seconds)
	{
		ClingingEffect.AddTo(enemy, Effects.Load("res://weapons/effects/shocked.tscn"), seconds);
		enemy.Shock(seconds);

		if (Multiplayer.IsServer())
			enemy.Stun(seconds);
	}

	// Still above the hull, so that they don't start inside of a rock next to it
	private const float CounterStart = 0.6f;

	// What the options of utility items do, see UtilityUpgrades
	private const float HeldBackPart = 2f / 3f;
	private const float EmergencyHull = 0.3f;
	private const int KitArmor = 15;
	private const float LandingReach = 230f;
	private const float LandingDamage = 40f;
	private const float LandingPush = 190f;
	private const float SupplyPower = 50f;
	private const float SupplyShield = 20f;
	private const double WaveQuiet = 2.0;

	// Host only
	private void LandHard(Ship ship, Vector2 place, int itemId)
	{
		Flash(place, LandingReach, TeleportColor, BlastKind.Explosion);

		// A copy, because some of them are destroyed
		foreach (Enemy enemy in _enemies.Values.ToArray())
		{
			Vector2 way = enemy.Position - place;

			if (!IsOpponent(enemy) || way.Length() - enemy.Size > LandingReach)
				continue;

			enemy.Shove(way.Normalized() * LandingPush);
			enemy.TakeDamage(LandingDamage, DamageKind.Normal, new Attacker(ship.OwnerId, itemId));
		}
	}

	// Host only. Something small that fights for a ship.
	public FriendlyCraft LaunchCraft(
		Ship home,
		PackedScene scene,
		Vector2 position,
		float rotation,
		float power,
		int itemId)
	{
		var craft = (FriendlyCraft)SpawnEnemy(scene, position, rotation);

		craft.BelongTo(home, power, itemId);
		return craft;
	}

	// Part is in percent of everything that each gun can hold
	private static void Resupply(Ship ship, float part)
	{
		foreach (GunMountScript mount in ship.Mounts)
		{
			if (mount.Gun is { MaxAmmo: > 0 } gun)
				gun.Ammo = Mathf.Min(gun.Ammo + Mathf.CeilToInt(gun.MaxAmmo * part / 100f), gun.MaxAmmo);
		}
	}

	// On every machine. Emergency bulkheads have saved it, and are gone now.
	public void SaveShip(long ownerId, int slot, float seconds)
	{
		if (!_ships.TryGetValue(ownerId, out Ship ship))
			return;

		ship.UseBulkheads(slot, seconds);
		ShowExplosion(ship.Position, 260f, SavedColor, BlastKind.Jump);
	}

	// The host stuns them, the others only show it.
	private void StunEnemies(Vector2 position, UtilitySlot item)
	{
		float duration = item.Numbers.Duration;
		var effect = Effects.Load("res://weapons/effects/shocked.tscn");

		// A copy, because missiles and mines are destroyed
		foreach (Enemy enemy in _enemies.Values.ToArray())
		{
			// A bomb that hasn't come out of its hole yet is only a circle
			if (!IsOpponent(enemy) ||
				enemy is TrebuchetBomb { IsHere: false } ||
				enemy.Position.DistanceTo(position) > item.Numbers.Radius + enemy.Size)
			{
				continue;
			}

			ClingingEffect.AddTo(enemy, effect, duration);
			enemy.Shock(duration);

			if (!Multiplayer.IsServer())
				continue;

			if (enemy is Missile or Mine)
				DestroyEnemy(enemy);
			else
				enemy.Stun(duration);

			if (item.Option == UtilityOption.Second)
				enemy.BreakShield();
		}
	}

	// Removing a ship on the host removes it everywhere. Its owner can come back,
	// and then gets it with the ammo that is left now.
	public void RemoveShip(long ownerId)
	{
		if (!_ships.TryGetValue(ownerId, out Ship ship))
			return;

		// Between two waves everything is full again already
		if (!_isFrozen)
			SaveAmmo(ownerId, ship);

		ship.Free();
	}

	// Not freed right away, because this runs inside a bullet's collision
	public void DestroyShip(long ownerId)
	{
		if (!_ships.TryGetValue(ownerId, out Ship ship))
			return;

		SaveAmmo(ownerId, ship);
		ship.QueueFree();
	}

	// Host only. What is left in the guns goes back into the state of the run.
	public void SaveAmmo()
	{
		foreach (var pair in _ships)
			SaveAmmo(pair.Key, pair.Value);
	}

	private void SaveAmmo(long ownerId, Ship ship)
	{
		foreach (GunMountScript mount in ship.Mounts)
		{
			if (mount.Weapon != null)
				_runManager.State.SetAmmo(ownerId, mount.MountId, mount.Gun.Ammo);
		}
	}

	// Host only. After this nobody sees the fight any more.
	public void RemoveEverything()
	{
		foreach (Node ship in _shipsRoot.GetChildren())
			ship.Free();

		foreach (Node enemy in _enemiesRoot.GetChildren())
			enemy.Free();
	}

	// =========================
	// ENEMIES
	// =========================

	// Host only
	public Enemy SpawnEnemy(
		PackedScene scene,
		Vector2 position,
		float rotation,
		EnemyVariant variant = EnemyVariant.None,
		bool isLeader = false,
		float toughness = 1f,
		string title = "",
		long ownerId = 0,
		int chain = 0,
		PrimeTrick trick = PrimeTrick.None,
		bool isImage = false)
	{
		_lastEnemyId--;

		var enemy = (Enemy)_enemySpawner.Spawn(new Godot.Collections.Dictionary
		{
			["id"] = _lastEnemyId,
			["scene"] = scene.ResourcePath,
			["position"] = position,
			["rotation"] = rotation,
			["health"] = 1f + LeaderHealthPerExtraPlayer * (PlayerCount - 1),
			["variant"] = (int)variant,
			["leader"] = isLeader,
			["toughness"] = toughness,
			["title"] = title,
			["owner"] = ownerId,
			["chain"] = chain,
			["trick"] = (int)trick,
			["image"] = isImage
		});

		if (enemy.IsPrime && !isImage)
			_runManager.Log?.AddPrime(enemy, FightTime);

		if (IsInvasion && enemy.CanBeFlown)
			WatchEnemy(enemy);

		return enemy;
	}

	// Host only. It belongs to another group from now on, see Enemy.Chain.
	public void SendChain(Enemy enemy, int chain) => _runManager.SendChain(enemy.Id, chain);

	// Host only. What the trick of a prime enemy does has changed, see Trick.State.
	public void SendTrick(Enemy enemy, int state)
	{
		SendTwist(TwistView.Trick, new Vector2(-enemy.Id, state), 0f, 0f);
	}

	private void ShowTrick(long enemyId, int state)
	{
		if (_enemies.TryGetValue(enemyId, out Enemy enemy))
			enemy.Trick?.Show(state);
	}

	// Host only. Looks like that enemy, but can't do anything.
	public void SpawnImage(Enemy original, Vector2 place)
	{
		Enemy image = SpawnEnemy(
			Effects.Load(original.SceneFilePath),
			place,
			original.Rotation,
			original.Variant,
			trick: original.TrickKind,
			isImage: true
		);

		image.Original = original;
	}

	// Host only
	public void RemoveImage(Enemy image)
	{
		if (RemoveEnemy(image))
			Flash(image.Position, image.Size * 1.3f, Enemy.PrimeColor, BlastKind.Silent);
	}

	public void ShowChain(long enemyId, int chain)
	{
		if (_enemies.TryGetValue(enemyId, out Enemy enemy))
			enemy.Chain = chain;
	}

	// Host only. For when this can run inside a bullet's collision, where
	// nothing may be added.
	public void SpawnNextTick(PackedScene scene, Vector2 position, float rotation)
	{
		_toSpawn.Add((scene, position, rotation));
	}

	// Runs on every machine, with the data the host passed to Spawn
	private Node BuildEnemy(Godot.Collections.Dictionary data)
	{
		long id = data["id"].AsInt64();

		Enemy enemy = Effects.Load(data["scene"].AsString()).Instantiate<Enemy>();
		enemy.Name = $"Enemy_{-id}";
		enemy.Position = data["position"].AsVector2();
		enemy.Rotation = data["rotation"].AsSingle();
		enemy.Chain = data["chain"].AsInt32();

		if (enemy is WingCraft craft)
			craft.OwnerId = data["owner"].AsInt64();

		string title = data["title"].AsString();

		if (enemy is BadShip bad && _runManager.State.BadShip is { } copy)
		{
			bad.Build(copy);
			title = copy.Title;
		}

		// Older hosts don't send these two
		if (data.TryGetValue("trick", out Variant trick))
			enemy.TrickKind = (PrimeTrick)trick.AsInt32();

		if (data.TryGetValue("image", out Variant image))
			enemy.IsImage = image.AsBool();

		enemy.Setup(
			this,
			id,
			data["health"].AsSingle(),
			(EnemyVariant)data["variant"].AsInt32(),
			data["leader"].AsBool(),
			Multiplayer.IsServer(),
			data["toughness"].AsSingle() * GetStrength(enemy, data["leader"].AsBool()),
			title
		);

		RevealLauncher(enemy, data["scene"].AsString());

		_enemies[id] = enemy;
		enemy.TreeExiting += () => _enemies.Remove(id);

		if (Encounter?.Data.Type == NodeType.Boss)
			enemy.TreeExiting += () => RememberBoss(enemy);

		return enemy;
	}

	// How far a launched thing can be from its ship on a client, which shows
	// ships a bit late
	private const float LaunchReach = 100f;

	// A missile that comes out of a cloud shows who has fired it. Smoke doesn't.
	private void RevealLauncher(Enemy launched, string scenePath)
	{
		if (launched.IsObstacle)
			return;

		foreach (Enemy enemy in _enemies.Values)
		{
			if (enemy.Launches?.ResourcePath == scenePath &&
				enemy.Position.DistanceTo(launched.Position) < enemy.Size + LaunchReach)
			{
				enemy.RevealByShot();
			}
		}
	}

	// How much tougher the rules of this run make it. Leaders and what protects
	// them follow the rules for elites and bosses.
	private float GetStrength(Enemy enemy, bool isLeader)
	{
		if (enemy.IsObstacle || enemy.IsFriendly || Encounter == null)
			return 1f;

		bool isMain = isLeader || IsMain(enemy);

		return Encounter.Data.Type switch
		{
			NodeType.Elite when isMain => Rules.EliteStrength,
			NodeType.Boss when isMain => Rules.BossStrength,
			_ => Rules.EnemyStrength
		} * (IsSpecialFight ? Sectors.GetStrength(Depth) : Sectors.GetNormalStrength(Hardness));
	}

	private bool IsMain(Enemy enemy)
	{
		return enemy.IsLeader || enemy.Stage > 0 || Encounter.IsTargetKind(enemy.SceneFilePath);
	}

	// A boss or one of its parts, but not the enemies that come with it
	public bool IsBoss(Enemy enemy)
	{
		return Encounter?.Data.Type == NodeType.Boss &&
			IsOpponent(enemy) &&
			(IsMain(enemy) || enemy is CruiserPart or RingPart);
	}

	// Elites and bosses don't get harder with every stop, only with the sector
	private bool IsSpecialFight => Encounter?.Data.Type is NodeType.Elite or NodeType.Boss;

	// How much more than normal enemies hurt ships here
	public float EnemyDamage =>
		Rules.EnemyDamage * (IsSpecialFight ? Sectors.GetDamage(Depth) : Sectors.GetNormalDamage(Hardness));

	// Host only, when its hull is gone
	public void DestroyEnemy(Enemy enemy)
	{
		if (enemy.IsImage)
		{
			RemoveImage(enemy);
			return;
		}

		bool breaksApart = enemy.BreaksApart && _enemies.ContainsKey(enemy.Id);

		// Before it is gone, because everybody makes the wreck out of what they still see
		if (breaksApart)
		{
			_runManager.SendWreck(enemy.Id);
			ShowWreck(enemy.Id);
		}

		if (!RemoveEnemy(enemy))
			return;

		if (IsOpponent(enemy) && EnemyBook.Find(enemy.SceneFilePath) is { } known)
			_runManager.State.AddDestroyed(known);

		// What is left at the end of a fight comes here too
		if (enemy.IsPrime && !enemy.IsAlive)
			_runManager.Log?.EndPrime(enemy, FightTime);

		Encounter.OnEnemyDestroyed(enemy);
		enemy.OnDestroyed();
		TellTricks(enemy);

		if (enemy.Variant == EnemyVariant.Volatile)
		{
			Explode(
				enemy.Position,
				VolatileRadius,
				VolatileDamage,
				Layers.BothSides
			);
			return;
		}

		// A wreck explodes a bit later, by itself
		if (!breaksApart)
			Flash(enemy.Position, enemy.WreckRadius, ExplosionColor);
	}

	// Some prime enemies get stronger when others are lost
	private void TellTricks(Enemy lost)
	{
		if (!IsOpponent(lost) || !lost.Counts)
			return;

		foreach (Enemy enemy in _enemies.Values)
		{
			if (enemy.IsAlive)
				enemy.Trick?.OnLoss(lost);
		}
	}

	public void ShowWreck(long enemyId)
	{
		if (!_enemies.TryGetValue(enemyId, out Enemy enemy))
			return;

		_projectiles.AddChild(DyingShip.Create(enemy));
		enemy.Visible = false;
	}

	// Host only. Shows an explosion to everyone that doesn't hurt anything.
	public void Flash(
		Vector2 position,
		float radius,
		Color color,
		BlastKind kind = BlastKind.Explosion)
	{
		ShowExplosion(position, radius, color, kind);
		_runManager.SendExplosion(position, radius, color, kind);
	}

	// Host only. Hurts everything around it that is on those layers.
	public void DetonateEnemy(
		Enemy enemy,
		float radius,
		float damage,
		uint layers,
		bool ignoresShields = false,
		DamageKind kind = DamageKind.Kinetic,
		Attacker attacker = default,
		Upgrade upgrades = Upgrade.None)
	{
		if (!RemoveEnemy(enemy))
			return;

		Explode(enemy.Position, radius, damage, layers, ignoresShields, kind, attacker, upgrades);

		if (!upgrades.HasFlag(Upgrade.Cloud))
			return;

		// This one does the damage, and the others only see theirs
		_projectiles.CallDeferred(Node.MethodName.AddChild, new BlastCloud(enemy.Position, radius, damage, kind, attacker, true, CloudColor));
		SendTwist(TwistView.Cloud, enemy.Position, radius, 0f);
	}

	private static readonly Color CloudColor = new(0.5f, 2.2f, 0.9f);
	private static readonly Color InkColor = new(0.3f, 0.62f, 0.5f);

	// Host only. An explosion that comes from nothing that has to go away.
	public void ExplodeAt(Vector2 position, float radius, float damage, uint layers, Attacker attacker = default)
	{
		Explode(position, radius, damage, layers, attacker: attacker);
	}

	// Host only. It leaves through hyperspace, which doesn't count as destroyed.
	public void JumpAway(Enemy enemy)
	{
		if (RemoveEnemy(enemy))
			Flash(enemy.Position, enemy.Size * 1.5f + 60f, JumpColor, BlastKind.Jump);
	}

	// Host only
	private void Explode(
		Vector2 position,
		float radius,
		float damage,
		uint layers,
		bool ignoresShields = false,
		DamageKind kind = DamageKind.Kinetic,
		Attacker attacker = default,
		Upgrade upgrades = Upgrade.None)
	{
		Explosion explosion = Explosion.Create(position, radius, ExplosionColor);
		explosion.Damage = damage;
		explosion.Kind = kind;
		explosion.OwnerId = attacker.PlayerId;
		explosion.ItemId = attacker.ItemId;
		explosion.DealsDamage = true;
		explosion.CollisionMask = layers;
		explosion.IgnoresShields = ignoresShields;
		explosion.Upgrades = upgrades;
		_projectiles.AddChild(explosion);

		_runManager.SendExplosion(position, radius, ExplosionColor, BlastKind.Explosion);
	}

	// Host only, without an explosion. False when it was already removed. Not
	// freed right away, because this can run inside a bullet's collision.
	public bool RemoveEnemy(Enemy enemy)
	{
		enemy.QueueFree();
		_runManager.Log?.LoseEnemy(enemy, FightTime);
		return _enemies.Remove(enemy.Id);
	}

	// Host only
	public void SendWarning(Enemy enemy, double seconds)
	{
		_runManager.SendWarning(enemy.Id, seconds);
	}

	public void ShowWarning(long enemyId, double seconds)
	{
		if (!_enemies.TryGetValue(enemyId, out Enemy enemy))
			return;

		enemy.ShowWarning(seconds);
		FightSounds.PlayAttackWarning(enemy);
	}

	// Only for the eyes
	public void ShowExplosion(
		Vector2 position,
		float radius,
		Color color,
		BlastKind kind = BlastKind.Explosion)
	{
		Explosion explosion = Explosion.Create(position, radius, color);

		explosion.Blast = kind;
		_projectiles.AddChild(explosion);
	}

	// Host only, for the list at the end of the run and for its log
	public void CreditDamage(Attacker attacker, Enemy enemy, float damage)
	{
		if (!IsOpponent(enemy))
			return;

		_runManager.State.AddDamage(attacker.PlayerId, damage);
		_runManager.Log?.AddDamage(attacker, damage);
	}

	// Missiles and mines don't count, except in the log
	public void CreditKill(Attacker attacker, Enemy enemy, DamageKind kind = DamageKind.Normal)
	{
		if (!IsOpponent(enemy))
			return;

		if (enemy.Counts)
			_runManager.State.AddKill(attacker.PlayerId);
		else
			_runManager.State.AddShotDown(attacker.PlayerId);

		_runManager.Log?.AddKill(attacker, enemy.Counts);
		FindAugments(attacker.PlayerId)?.OnKill(attacker.ItemId, enemy, kind);
	}

	// Host only, for the list at the end of the run: what a shield has stopped that isn't
	// just that of the own ship, and the charge that a teammate got
	public void CreditBlocked(long playerId, float damage) => _runManager.State.AddBlocked(playerId, damage);
	public void CreditShield(long playerId, float amount) => _runManager.State.AddShieldGiven(playerId, amount);

	private static bool IsOpponent(Enemy enemy)
	{
		return !enemy.IsObstacle && !enemy.IsFriendly;
	}

	private void TickEncounter(double delta)
	{
		foreach (var spawn in _toSpawn)
			SpawnEnemy(spawn.Scene, spawn.Position, spawn.Rotation);

		_toSpawn.Clear();
		Encounter.Tick(delta);

		if (!Encounter.IsFinished)
			return;

		Encounter.Finish();

		foreach (Enemy enemy in _enemies.Values.Where(IsOpponent).ToArray())
		{
			if (Encounter.LeftoversEscape)
				JumpAway(enemy);
			else
				DestroyEnemy(enemy);
		}

		_runManager.FinishFight(true);
	}

	// =========================
	// EVERY TICK
	// =========================

	public override void _PhysicsProcess(double delta)
	{
		if (_isFrozen)
			return;

		_tick++;
		_interferenceLeft -= delta;

		if (IsPaused && !_hasResult)
			TickPause(delta);

		if (Encounter != null && !IsPaused)
			Wings.Tick(delta, Multiplayer.IsServer());

		foreach (Ship ship in _ships.Values)
			ship.IsJammed = _enemies.Values.Any(enemy => enemy is Jammer jammer && jammer.Reaches(ship));

		if (Multiplayer.IsServer())
		{
			_time += delta;

			foreach (FightView view in _views)
			{
				if (view.IsInvader)
					SetShipInput(view.PlayerId, view.ReadInput());
				else
					view.OwnShip?.SetInput(view.ReadInput());
			}

			foreach (Ship ship in _ships.Values)
			{
				bool isInCloud = Encounter != null && Encounter.IsInCloud(ship.Position);

				ship.IsPaused = IsPaused;
				ship.ChargeShield(
					delta,
					(isInCloud ? CloudRecharge : 1f) * (Encounter?.Condition?.ShieldSpeed ?? 1f)
				);
			}

			if (Encounter != null && !_hasResult && !IsPaused)
			{
				FightTime += delta;

				foreach (Ship ship in _ships.Values)
					ship.Augments?.Tick(delta);

				TickPilots(delta);
				TickEncounter(delta);
			}

			if (Encounter != null && _tick % SnapshotInterval == 0)
			{
				SendSnapshot();
				SendCraft();
			}
		}
		else if ((_ships.Count > 0 || _flown.Count > 0) && _tick % InputInterval == 0)
		{
			_runManager.SendInput(_views[0].ReadInput());
		}
	}

	public override void _Process(double delta)
	{
		foreach (FightView view in _views)
			view.ShowPointer();

		if (_isFrozen)
			return;

		if (!Multiplayer.IsServer())
		{
			_time += delta;
			ShowSnapshots();
			ShowShots();
		}

		if (Encounter == null)
			return;

		TickPings(delta);
		ShowLife();
		TakeOverIn = Mathf.Max(TakeOverIn - delta, 0.0);

		foreach (FightView view in _views)
		{
			using (Seats.As(view.Seat))
				view.Tick(delta);
		}
	}

	// Above every ship that somebody else flies, or in split screen in all views but its own
	private void ShowLife()
	{
		foreach (var (id, ship) in _ships)
		{
			if (!Seats.IsSplit && Seats.IsHere(id))
				continue;

			RunState.PlayerState player = _runManager.State.Players[id];
			var (hull, armor) = GetLife(id);

			ship.ShowLife((float)hull / player.MaxHull, (float)armor / RunState.GetMaxArmor(player));
		}
	}

	// Where the boss was when it was destroyed. The camera goes there when that has ended the
	// fight. A part of it only counts until its leader is gone.
	private Vector2? _bossPlace;
	public Vector2? BossPlace => _bossPlace;
	private bool _hasLostLeader;
	private void RememberBoss(Enemy enemy)
	{
		if (!enemy.IsBoss || (_hasLostLeader && !enemy.IsLeader))
			return;

		_bossPlace = enemy.Position;
		_hasLostLeader = enemy.IsLeader;
	}

	// Until the next state arrives, only the snapshots know
	public (int Hull, int Armor) GetLife(long playerId)
	{
		RunState.PlayerState player = _runManager.State.Players[playerId];

		return player.HasShip
			? (_hulls.GetValueOrDefault(playerId, player.Hull),
				_armors.GetValueOrDefault(playerId, player.Armor))
			: (0, 0);
	}

	// The mounts of a ship or an enemy, null when it is already gone
	private List<GunMountScript> FindMounts(long id)
	{
		return id > 0
			? _ships.GetValueOrDefault(id)?.Mounts
			: _enemies.GetValueOrDefault(id)?.Mounts;
	}

	// =========================
	// GUNS AND WINGS
	// =========================

	// =========================
	// HOST
	// =========================

	public void SetShipInput(long ownerId, ShipInput input)
	{
		if (_ships.TryGetValue(ownerId, out Ship ship))
			ship.SetInput(input);
		else if (_pilots.TryGetValue(ownerId, out EnemyPilot pilot))
			pilot.SetInput(input);
	}

	private void SendSnapshot()
	{
		// Only as big as they have to be, because all of it should fit into one packet
		var ids = new List<int>();
		var positions = new List<Vector2>();
		var rotations = new List<float>();
		var mountCounts = new List<byte>();
		var mountRotations = new List<float>();
		var hulls = new List<int>();
		var armors = new List<int>();
		var shields = new List<int>();

		// One for every ship, and one for every mount of every ship
		var projected = new List<int>();
		var shieldModes = new List<int>();
		var powers = new List<int>();
		var ammo = new List<int>();

		void Add(long id, Node2D body, List<GunMountScript> mounts, int hull, int armor, ShieldCharge shield)
		{
			ids.Add((int)id);
			positions.Add(body.Position);
			rotations.Add(body.Rotation);
			mountCounts.Add((byte)mounts.Count);
			hulls.Add(hull);
			armors.Add(armor);
			shields.Add(Mathf.CeilToInt(shield?.Current ?? 0f));

			foreach (GunMountScript mount in mounts)
				mountRotations.Add(mount.Rotation);
		}

		foreach (var pair in _ships)
		{
			if (_runManager.State.Players.TryGetValue(pair.Key, out var player))
			{
				Ship ship = pair.Value;
				Add(pair.Key, ship, ship.Mounts, player.Hull, player.Armor, ship.Shield);
				projected.Add(Mathf.CeilToInt(ship.Projector?.Charge ?? 0f));
				shieldModes.Add(
					(int)ship.ShieldMode +
					(ship.Shield?.IsBroken == true ? BrokenShield : 0) +
					(ship.IsHidden ? HiddenShip : 0)
				);
				powers.Add(Mathf.FloorToInt(ship.Power.Current));
				ammo.AddRange(ship.Mounts.Select(mount => mount.Gun?.State ?? 0));
			}
		}

		foreach (var pair in _enemies)
		{
			Enemy enemy = pair.Value;

			// Those have their own
			if (enemy is WingCraft)
				continue;

			Add(
				pair.Key,
				enemy,
				enemy.Mounts,
				Mathf.CeilToInt(enemy.Hull),
				Mathf.CeilToInt(enemy.Armor),
				enemy.Shield
			);
		}

		_runManager.SendSnapshot(
			_time,
			ids.ToArray(),
			positions.ToArray(),
			rotations.ToArray(),
			mountCounts.ToArray(),
			mountRotations.ToArray(),
			hulls.ToArray(),
			armors.ToArray(),
			shields.ToArray(),
			projected.ToArray(),
			shieldModes.ToArray(),
			powers.ToArray(),
			ammo.ToArray(),
			Encounter.Progress,
			Encounter.ProgressMax,
			Encounter.TimeLeft
		);
	}

	// Host only. The same for a gun of an enemy that hits a place, wherever it points right now.
	public void FireGun(long shooterId, List<GunMountScript> mounts, int mountIndex, Vector2 place)
	{
		Gun gun = mounts[mountIndex].Gun;
		Vector2 position = gun.MuzzlePosition;
		float rotation = position.AngleToPoint(place);

		// A beam only wants to know the side, all others how far it is
		float distance = gun.GetShotValue(gun.HitsPlace
			? position.DistanceTo(place)
			: _enemies.GetValueOrDefault(shooterId)?.ShotDistance ?? 0f);

		gun.SpawnBullet(_projectiles, position, rotation, true, distance);
		_enemies.GetValueOrDefault(shooterId)?.RevealByShot();
		_runManager.SendShot(_time, shooterId, mountIndex, position, rotation, distance);
	}

	public void FireGun(long shooterId, List<GunMountScript> mounts, int mountIndex)
	{
		Gun gun = mounts[mountIndex].Gun;
		Vector2 position = gun.MuzzlePosition;
		bool isPlayer = _ships.TryGetValue(shooterId, out Ship ship);
		float rotation = gun.PickRotation();

		// The big guns of the party have better electronics
		if (_interferenceLeft > 0.0 && (!isPlayer || mounts[mountIndex].Weapon is { IsAutomatic: true }))
			rotation += Mathf.DegToRad((float)GD.RandRange(-InterferenceMiss, InterferenceMiss));

		// Most enemies have nothing that needs it
		float distance = gun.GetShotValue(isPlayer
			? position.DistanceTo(ship.GetAim(mountIndex))
			: _enemies.GetValueOrDefault(shooterId)?.ShotDistance ?? 0f);

		// This bullet does the damage. Clients only draw theirs.
		gun.SpawnBullet(_projectiles, position, rotation, true, distance);
		_enemies.GetValueOrDefault(shooterId)?.RevealByShot();
		_runManager.SendShot(_time, shooterId, mountIndex, position, rotation, distance);
	}

	// =========================
	// CLIENTS
	// =========================

	public void AddSnapshot(
		double time,
		int[] ids,
		Vector2[] positions,
		float[] rotations,
		byte[] mountCounts,
		float[] mountRotations,
		int[] hulls,
		int[] armors,
		int[] shields,
		int[] projected,
		int[] shieldModes,
		int[] powers,
		int[] ammo,
		float progress,
		float progressMax,
		float timeLeft)
	{
		var bodies = new Dictionary<long, BodyState>();
		int mountStart = 0;
		int shipIndex = 0;
		int ammoStart = 0;

		for (int i = 0; i < ids.Length; i++)
		{
			int mountEnd = mountStart + mountCounts[i];

			bodies[ids[i]] = new BodyState(
				positions[i],
				rotations[i],
				mountRotations[mountStart..mountEnd]
			);

			mountStart = mountEnd;

			if (ids[i] > 0)
			{
				_hulls[ids[i]] = hulls[i];
				_armors[ids[i]] = armors[i];

				int power = powers[shipIndex];
				int projectorCharge = projected[shipIndex];
				int shieldMode = shieldModes[shipIndex];
				int ammoEnd = ammoStart + mountCounts[i];
				int[] shipAmmo = ammo[ammoStart..ammoEnd];

				shipIndex++;
				ammoStart = ammoEnd;

				if (!_ships.TryGetValue(ids[i], out Ship ship))
					continue;

				ship.Power.Current = power;
				ship.ShieldMode = (ShieldMode)(shieldMode % BrokenShield);
				ship.IsHidden = (shieldMode & HiddenShip) != 0;

				for (int mount = 0; mount < shipAmmo.Length; mount++)
				{
					if (ship.Mounts[mount].Gun is { } gun)
						gun.State = shipAmmo[mount];
				}

				if (ship.Shield != null)
				{
					ship.Shield.Current = shields[i];
					ship.Shield.IsBroken = (shieldMode & BrokenShield) != 0;
				}

				if (ship.Projector != null)
					ship.Projector.Charge = projectorCharge;
			}
			else if (_enemies.TryGetValue(ids[i], out Enemy enemy))
			{
				enemy.ShowState(hulls[i], armors[i], shields[i]);
			}
		}

		if (Encounter != null)
		{
			Encounter.Progress = progress;
			Encounter.ProgressMax = progressMax;
			Encounter.TimeLeft = timeLeft;
		}

		_snapshots.Add(new Snapshot(time, bodies));

		// Follow the host's clock. Small differences are smoothed out, big
		// ones (the first snapshot, a lag spike) are jumped over.
		double difference = time - InterpolationDelay - _time;
		_time += Mathf.Abs(difference) > 0.25 ? difference : difference * 0.1;
	}

	public void AddShot(
		double time,
		long shooterId,
		int mountIndex,
		Vector2 position,
		float rotation,
		float distance)
	{
		_shots.Add(new Shot(time, shooterId, mountIndex, position, rotation, distance));
	}

	private void ShowSnapshots()
	{
		ShowSnapshots(_snapshots);
		ShowSnapshots(_craftSnapshots);
	}

	private void ShowSnapshots(List<Snapshot> snapshots)
	{
		// Keep exactly one snapshot that is older than the moment being shown
		while (snapshots.Count > 2 && snapshots[1].Time <= _time)
			snapshots.RemoveAt(0);

		if (snapshots.Count < 2)
			return;

		Snapshot from = snapshots[0];
		Snapshot to = snapshots[1];

		float weight = (float)Mathf.Clamp(
			(_time - from.Time) / (to.Time - from.Time),
			0.0,
			1.0
		);

		foreach (var pair in from.Bodies)
		{
			if (!to.Bodies.TryGetValue(pair.Key, out BodyState next))
				continue;

			if (_ships.TryGetValue(pair.Key, out Ship ship))
				ShowBody(ship, ship.Mounts, pair.Value, next, weight);
			else if (_enemies.TryGetValue(pair.Key, out Enemy enemy))
				ShowBody(enemy, enemy.Mounts, pair.Value, next, weight);
		}
	}

	private static void ShowBody(
		Node2D body,
		List<GunMountScript> mounts,
		BodyState a,
		BodyState b,
		float weight)
	{
		// After a teleport it shouldn't slide there
		body.Position = a.Position.DistanceTo(b.Position) > JumpDistance
			? b.Position
			: a.Position.Lerp(b.Position, weight);
		body.Rotation = Mathf.LerpAngle(a.Rotation, b.Rotation, weight);

		for (int i = 0; i < mounts.Count; i++)
			mounts[i].Rotation = Mathf.LerpAngle(a.Mounts[i], b.Mounts[i], weight);
	}

	// A shot waits until the shown ships have reached the moment it was fired,
	// so that it leaves the barrel and not the space in front of it.
	private void ShowShots()
	{
		for (int i = _shots.Count - 1; i >= 0; i--)
		{
			Shot shot = _shots[i];

			if (shot.Time > _time)
				continue;

			_shots.RemoveAt(i);

			if (FindMounts(shot.ShooterId) is { } mounts)
			{
				mounts[shot.MountIndex].Gun.SpawnBullet(
					_projectiles,
					shot.Position,
					shot.Rotation,
					false,
					shot.Distance
				);
				_enemies.GetValueOrDefault(shot.ShooterId)?.RevealByShot();
			}
		}
	}
}
