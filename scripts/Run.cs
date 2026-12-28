using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Stays open for a whole run. The host simulates everything here and sends
// snapshots. Clients send their input and show what the host reports.
public partial class Run : Node2D, ILooks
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

	// From here on the countdown of a fight is red
	private const float LastSeconds = 5f;

	// In a snapshot, added to the mode of a shield that is broken
	private const int BrokenShield = 8;

	// And when enemies can't see the ship
	private const int HiddenShip = 16;

	// How fast shields recharge in a nebula, as a part of the normal speed
	private const float CloudRecharge = 0.3f;

	// How much further away than normal players can look from, and how much one
	// step of the wheel changes it
	private const float MaxZoomOut = 2f;

	// For the moment that shows a whole boss before the fight
	private const float EntranceZoomOut = 3.4f;
	private const float ZoomStep = 1.15f;

	// How fast the camera follows the wheel
	private const float ZoomSpeed = 10f;

	// How far the camera looks past the edge of the arena
	private const int CameraMargin = 250;
	private const int NoCameraLimit = 10_000_000;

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
	private Camera2D _camera;
	private Node2D _content;
	private CanvasLayer _screens;
	private Label _statusLabel;
	private Label _countdownLabel;
	private FightIntro _intro;
	private FightSounds _sounds;
	private Label _helpLabel;
	private PauseMenu _menu;
	private CanvasLayer _backdrop;
	private Control _helpPanel;
	private Control _topGroup;
	private Control _bottomGroup;
	private ItemBar _itemBar;
	private OwnStatus _ownStatus;
	private BossBars _bossBars;
	private HurtOverlay _hurtOverlay;
	private HoverInfo _hoverInfo;
	private EnemyArrows _arrows;
	private PartyHulls _partyHulls;
	private Label _creditsLabel;

	// The pages of the story are dark in every look
	private bool _isTellingStory;
	private HullLeaks _leaks;
	private FirstFightGuide _guide;
	private RadioLine _radio;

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

	// Of this player, null without one
	public Ship OwnShip => _ships.GetValueOrDefault(Multiplayer.GetUniqueId());

	// Index of the mount that fires, on the own ship
	public int ActiveMount => _activeMount;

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

	public Color GetPlayerColor(long playerId)
	{
		return UiStyle.GetPlayerColor(_runManager.State.Players.Keys, playerId);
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

	// How far next to somebody a click still means them
	private static readonly float OrderReach = FightInput.IsTouch ? 120f : 80f;

	// To whatever is below the mouse. Nothing there means that they come home. Mount
	// is -1 for all wings.
	private void GiveOrder(int mountIndex, Vector2 place)
	{
		if (Encounter == null || IsPaused || _hasResult || OwnShip is not { } own)
			return;

		var options = _ships.Values
			.Where(ship => !ship.IsQueuedForDeletion())
			.Select(ship => (Id: ship.OwnerId, Distance: ship.GlobalPosition.DistanceTo(place) - ship.Radius))
			.Concat(_enemies.Values
				.Where(enemy =>
					enemy.IsAlive &&
					!enemy.IsUnseen &&
					!enemy.IsObstacle &&
					enemy is not (Missile or Mine or OwnMine or WingCraft))
				.Select(enemy => (Id: enemy.Id, Distance: enemy.GlobalPosition.DistanceTo(place) - enemy.Size)))
			.Where(option => option.Distance < OrderReach)
			.OrderBy(option => option.Distance)
			.ToArray();

		_runManager.OrderWings(mountIndex, options.Length > 0 ? options[0].Id : own.OwnerId);
		Sounds.Play(Sound.Ping);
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
			UiStyle.GetPlayerColor(_runManager.State.Players.Keys, playerId),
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

	// Where the own ship is, or was the last time
	public Vector2 ViewCenter { get; private set; }

	// Seconds until the pause is over, null while somebody is still loading
	private double? _pauseLeft;

	// The last one that could be heard
	private int _countedSecond;

	// Host only: ticks since the fight was opened
	private int _ticksOpen;

	// Clients only: player ID -> hull and armor, from the snapshots
	private readonly Dictionary<long, int> _hulls = new();
	private readonly Dictionary<long, int> _armors = new();

	// The list of keys, until somebody has finished a fight
	private bool _isHelpShown = !Settings.KnowsControls;

	// Once the result is shown, the objective doesn't replace it any more
	private bool _hasResult;

	// Host only, see SpawnNextTick
	private readonly List<(PackedScene Scene, Vector2 Position, float Rotation)> _toSpawn = new();

	// Host only. Players have positive IDs and enemies negative ones.
	private long _lastEnemyId;

	// The zoom in the scene is the closest one. Zoom out is 1 there, and stays
	// what it is for the next fights.
	private float _closestZoom;
	private float _zoomOut = 1f;

	// How far the camera may look from the middle of the arena
	private Vector2 _viewDistance;

	// Index of the mount of the own ship that fires
	private int _activeMount;

	// One bit for every gun that fires together with others, 0 when it is only the active one
	private int _linked;

	// The mount of the hangar that the next order is for, -1 for all that are out
	public int PickedHangar { get; private set; } = -1;

	// Whether the own shield takes power to charge
	private bool _chargesShield = true;

	// What only some ships have, see ShipData.SpecialName
	private bool _special;

	private readonly Cruise _cruise = new();

	// Only on a touch screen, see TouchControls
	private TouchControls _touch;

	// Only on a PC, for a controller
	private PadAim _padAim;

	public Cruise Cruise => _cruise;
	public ItemBar ItemBar => _itemBar;
	public bool UsesSpecial => _special;

	// Nothing else is in front of the fight
	public bool CanControl => Encounter != null && !_isFrozen && !_hasResult && !_menu.IsOpen;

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

			if (GetHullShare(Multiplayer.GetUniqueId()) < TenseHull || Encounter.IsNearlyOver)
				return true;

			return _enemies.Values.Count(enemy =>
				enemy.Counts &&
				enemy.IsAlive &&
				IsOpponent(enemy) &&
				enemy.Position.DistanceTo(ViewCenter) < TenseDistance) >= TenseEnemies;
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

	// See LostWreck
	public bool IsLostShipHere => _runManager.State.IsLostShipHere;
	public bool HasFoundLostShip => _runManager.State.HasFoundLostShip;
	public void ReadLostShip() => _runManager.SendLostShip();

	// Whose story comes on the next screen, because nobody can read in a fight
	private LostShip _foundShip;

	public void ShowLostShip(LostShip ship)
	{
		_foundShip = ship;
		_radio.Add(Words.T($"The {ship.Name}. One of the forty-one"), false);
		FightSounds.Play(FightSound.Found, ViewCenter);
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
		_radio.Add(Words.Read(text), isWarning);

		if (isWarning)
			MusicPlayer.MakeTense();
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
		_camera = GetNode<Camera2D>("Camera");
		_closestZoom = _camera.Zoom.X;
		_menu = GetNode<PauseMenu>("/root/PauseMenu");
		_backdrop = GetNode<CanvasLayer>("Backdrop");
		_topGroup = GetNode<Control>("HUD/Top");
		_bottomGroup = GetNode<Control>("HUD/Bottom");
		_statusLabel = GetNode<Label>("HUD/Top/StatusLabel");
		_countdownLabel = GetNode<Label>("HUD/Top/CountdownLabel");
		_intro = GetNode<FightIntro>("HUD/FightIntro");
		_sounds = GetNode<FightSounds>("FightSounds");
		_helpLabel = GetNode<Label>("HUD/HelpPanel/HelpLabel");
		_content = GetNode<Node2D>("Content");
		_screens = GetNode<CanvasLayer>("Screens");
		_helpPanel = GetNode<Control>("HUD/HelpPanel");
		_itemBar = GetNode<ItemBar>("HUD/Bottom/ItemBar");
		_ownStatus = GetNode<OwnStatus>("HUD/Bottom/ItemBar/OwnStatus");
		_bossBars = GetNode<BossBars>("HUD/Top/BossBars");
		_hurtOverlay = GetNode<HurtOverlay>("HUD/HurtOverlay");
		_arrows = GetNode<EnemyArrows>("HUD/EnemyArrows");
		_hoverInfo = new HoverInfo(this);
		GetNode("HUD").AddChild(_hoverInfo);
		_partyHulls = GetNode<PartyHulls>("HUD/PartyHulls");
		_creditsLabel = GetNode<Label>("HUD/CreditsLabel");

		GetNode("HUD").AddChild(new ShipButton(this, _runManager));

		if (FightInput.IsTouch)
			PrepareTouch();
		else
			GetNode("HUD").AddChild(_padAim = new PadAim(this));

		Wings = new WingSet(this);
		AddChild(new WingMarks(this));
		_leaks = new HullLeaks(this);
		AddChild(_leaks);
		AddChild(new AimLines(this));

		_guide = new FirstFightGuide();
		GetNode("HUD").AddChild(_guide);

		_radio = new RadioLine();
		GetNode("HUD/Top").AddChild(_radio);
		GetNode("HUD/Top").MoveChild(_radio, 1);

		_shipSpawner.SpawnFunction =
			Callable.From<Godot.Collections.Dictionary, Node>(BuildShip);
		_enemySpawner.SpawnFunction =
			Callable.From<Godot.Collections.Dictionary, Node>(BuildEnemy);

		_statusLabel.Text = "Waiting for the other players...";
		SetFightHud(false);
		_runManager.RunChanged += OnRunChanged;
		KeyBindings.Changed += ShowHelp;

		_runManager.OnRunLoaded(this);
	}

	private void PrepareTouch()
	{
		_touch = new TouchControls(this);
		GetNode("HUD").AddChild(_touch);
		_ownStatus.TakePowerBar();

		// Below the list of enemies and everything else that is only there for a moment
		GetNode("HUD").MoveChild(_touch, _arrows.GetIndex() + 1);

		// Keys are nothing to read about here
		_isHelpShown = false;

		// The one of the fight is a round button. This one is for all other screens.
		var menu = GetNode<Button>("HUD/MenuButton");

		menu.AddThemeFontSizeOverride("font_size", 20);
		menu.OffsetLeft = -140f;
		menu.OffsetBottom = 74f;
		_creditsLabel.OffsetLeft = -330f;
		_creditsLabel.OffsetRight = -156f;
		_creditsLabel.OffsetBottom = 74f;
		_creditsLabel.AddThemeFontSizeOverride("font_size", 20);
	}

	public override void _ExitTree()
	{
		_runManager.RunChanged -= OnRunChanged;
		KeyBindings.Changed -= ShowHelp;
		Pointer.IsAiming = false;
		FightInput.IsFighting = false;
		_runManager.OnRunClosed();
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

		switch (phase)
		{
			case RunManager.Phase.Map:
				OpenScreen("res://MapScreen.tscn");

				// Not when the run has just started, or goes on from a save
				if (_shownSector >= 0 && _runManager.State.Sector > _shownSector)
					_screens.AddChild(new SectorJump(_runManager.State));

				else if (!Progress.HasSeenOpening && _foundShip == null)
					ShowOpening();

				_shownSector = _runManager.State.Sector;
				break;

			case RunManager.Phase.Encounter:
				OpenFight();
				break;

			case RunManager.Phase.Market:
				OpenScreen("res://MarketScreen.tscn");
				break;

			case RunManager.Phase.Event:
				OpenScreen("res://EventScreen.tscn");
				break;

			case RunManager.Phase.Reward:
				if (IsArena)
					_screens.AddChild(SheetView.Wrap(new PackageScreen()));
				else
					OpenScreen("res://RewardScreen.tscn");

				break;

			case RunManager.Phase.Complete:
				MusicPlayer.PlayEnding(true, _runManager.State.IsWon);
				ShowEnding();
				break;
		}

		if (_foundShip != null && phase is not (RunManager.Phase.Encounter or RunManager.Phase.Complete))
		{
			LostShips.Open(_screens, _foundShip);
			_foundShip = null;
		}
	}

	// The map stays the phase of the party while somebody is back at the last stop. Null is
	// the map again.
	public void ShowStop(RunManager.Phase? stop)
	{
		ClearContent();
		OpenScreen(stop switch
		{
			RunManager.Phase.Market => "res://MarketScreen.tscn",
			RunManager.Phase.Event => "res://EventScreen.tscn",
			RunManager.Phase.Reward => "res://RewardScreen.tscn",
			_ => "res://MapScreen.tscn"
		});
	}

	// Only once for every player. The party waits for them, because it can't leave the map
	// without their vote.
	private void ShowOpening()
	{
		Progress.HasSeenOpening = true;
		SetStory(true);
		_screens.AddChild(Opening.Create(() => SetStory(false)));
	}

	// Not in a fight, but while one is frozen in an arena, and not in the short scenes
	public bool CanOpenShip =>
		_runManager.CurrentPhase is RunManager.Phase.Map or RunManager.Phase.Market or RunManager.Phase.Event or RunManager.Phase.Reward &&
		_runManager.State?.Players.ContainsKey(Multiplayer.GetUniqueId()) == true &&
		(Encounter == null || _isFrozen) &&
		!_isTellingStory &&
		!_screens.GetChildren().Any(child => child is SectorJump);

	private void SetStory(bool isTold)
	{
		_isTellingStory = isTold;
		RefreshLook();
	}

	// The story comes before the numbers, so that nobody misses what is counted there
	private void ShowEnding()
	{
		const string Result = "res://RunCompleteScreen.tscn";

		if (Endings.Find(_runManager.State) is not { } ending)
		{
			OpenScreen(Result);
			return;
		}

		RunState state = _runManager.State;
		int called = state.HasFoundLostShip ? state.LostShip : -1;

		if (ending == Ending.Count)
			Progress.CalledShip = called;

		Progress.SetSeen(ending);
		SetStory(true);
		_screens.AddChild(new EndingPages(
			Endings.GetTitle(ending),
			Endings.GetPages(ending, LostShips.GetName(called)),
			() =>
			{
				SetStory(false);
				OpenScreen(Result);
			}
		));
	}

	// Only the camera and what is in the fight. The screen above it still works.
	private void SetFrozen(bool isFrozen)
	{
		_isFrozen = isFrozen;

		foreach (Node2D part in GetChildren().OfType<Node2D>())
			part.ProcessMode = isFrozen ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
	}

	private void Freeze()
	{
		SetFrozen(true);
		SetFightHud(false);
		_backdrop.Visible = false;
		RefreshLook();
		_statusLabel.Text = "";
		_radio.Clear();
		_sounds.Stop();

		var dim = new ColorRect { Color = FrozenColor };

		dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_screens.AddChild(dim);
	}

	private static readonly Color FrozenColor = new(0.01f, 0.02f, 0.05f, 0.82f);

	private void ClearContent()
	{
		SetFrozen(false);

		// Removed right away, because the next one may use the same name. Not
		// freed yet, because a button on it may still be handling its click.
		foreach (Node parent in new Node[] { _content, _screens, _projectiles })
		{
			foreach (Node child in parent.GetChildren())
			{
				parent.RemoveChild(child);
				child.QueueFree();
			}
		}

		Encounter = null;
		_hasResult = false;
		_chargesShield = true;
		_special = false;
		PickedHangar = -1;
		_cruise.Stop();
		_touch?.Reset();
		_padAim?.Reset();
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
		_leaks.Clear();
		_radio.Clear();
		_interferenceLeft = 0.0;
		ViewCenter = Vector2.Zero;
		_camera.Position = Vector2.Zero;
		_camera.Offset = Vector2.Zero;
		CameraShake.Stop();
		_bossPlace = null;
		_hasLostLeader = false;
		_hasBeatenBoss = false;
		SetCameraLimits(Vector2.One * NoCameraLimit);
		_statusLabel.Text = "";
		SetFightHud(false);
	}

	private void SetFightHud(bool visible)
	{
		_backdrop.Visible = !visible;
		_helpPanel.Visible = visible && _isHelpShown;
		_bottomGroup.Visible = visible;
		_bossBars.Visible = visible;
		_arrows.Visible = visible;
		_partyHulls.Visible = visible;
		_guide.Visible = visible;
		_hoverInfo.Visible = visible;

		if (_touch != null)
			GetNode<Control>("HUD/MenuButton").Visible = !visible;

		_creditsLabel.Visible = _runManager.State?.IsArena != true;
		_countdownLabel.Visible = false;

		RefreshLook();

		// Don't start the next fight with red edges
		_hurtOverlay.Show(-1f, 0f, 1f);
	}

	// These two are over space in a fight, and over a menu everywhere else
	public void RefreshLook()
	{
		bool isOverMenu = _backdrop.Visible && !_isTellingStory;

		_statusLabel.AddThemeColorOverride("font_color", isOverMenu ? UiStyle.Ink(UiLook.SpaceText) : UiLook.SpaceText);
		_statusLabel.AddThemeColorOverride(
			"font_outline_color",
			isOverMenu && !UiLook.IsPlain ? Colors.Transparent : new Color(0f, 0f, 0f, 0.8f)
		);
		_creditsLabel.AddThemeColorOverride("font_color", isOverMenu ? UiStyle.Ink(UiStyle.Credits) : UiStyle.Credits);
	}

	// Every part grows from the edge of the screen that it belongs to
	private void ScaleHud()
	{
		if (_touch != null)
			KeepInSafeRoom();

		foreach (var (part, corner) in new[]
		{
			(_partyHulls, new Vector2(0f, 0f)),
			(_topGroup, new Vector2(0.5f, 0f)),
			(_helpPanel, new Vector2(0f, 1f)),
			(_bottomGroup, new Vector2(0.5f, 1f)),
			(_intro, new Vector2(0.5f, 0.5f)),
			(_guide, new Vector2(0.5f, 0f))
		})
		{
			part.PivotOffset = part.Size * corner;
			part.Scale = Vector2.One * (_touch == null ? Settings.HudScale : FitOnPhone(part));
		}
	}

	// The lines of the guide have to fit beside the buttons
	private float FitOnPhone(Control part)
	{
		return part == _guide ? Mathf.Min(Settings.HudScale, 1.2f) : Settings.HudScale;
	}

	// The weapons and items are as big as they fit between what the thumbs use, which always
	// stays in the same place
	private void FitItemBar()
	{
		Vector2 between = _touch.GetRoomBetween();

		_itemBar.Fit((between.Y - between.X) / Settings.HudScale);

		float middle = (between.X + between.Y - GetViewportRect().Size.X) / 2f;
		float half = (between.Y - between.X) / Settings.HudScale / 2f;

		_bottomGroup.OffsetLeft = middle - half;
		_bottomGroup.OffsetRight = middle + half;
	}

	// Not below the camera of the phone or in its round corners
	private void KeepInSafeRoom()
	{
		Rect2 room = SafeRoom.Get(_partyHulls);
		Vector2 size = GetViewportRect().Size;

		_partyHulls.Position = room.Position + new Vector2(20f, 14f);
		_bottomGroup.OffsetBottom = room.End.Y - size.Y - 8f;
		_topGroup.OffsetTop = room.Position.Y + 10f;
		FitItemBar();
	}

	private void SetCameraLimits(Vector2 distance)
	{
		_camera.LimitLeft = -(int)distance.X;
		_camera.LimitRight = (int)distance.X;
		_camera.LimitTop = -(int)distance.Y;
		_camera.LimitBottom = (int)distance.Y;
	}

	private void OpenScreen(string path)
	{
		_screens.AddChild(SheetView.Wrap(GD.Load<PackedScene>(path).Instantiate<Control>()));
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

		_viewDistance = Encounter.ArenaSize / 2f + Vector2.One * CameraMargin;
		_zoomOut = Mathf.Max(_zoomOut, Encounter.StartZoomOut);
		SetFightHud(true);

		// The ship can be another one than in the last fight
		ShowHelp();

		bool canHide = _runManager.State.Players.GetValueOrDefault(Multiplayer.GetUniqueId()) is { } own &&
			GameData.GetShip(own.ShipId).CanHide;

		if (!Settings.KnowsControls)
			_guide.Begin();
		else if (canHide && !Settings.KnowsCloak)
			_guide.BeginCloak();
		else if (!Settings.KnowsLinks && OwnShip is { } flown && GetLinkable(flown).Count > 1)
			_guide.BeginLinks();
		else
			_guide.Stop();

		// Until the host says that everyone is here
		FightTime = 0.0;
		IsPaused = true;
		_pauseLeft = null;
		_ticksOpen = 0;
	}

	// Who is in this fight. Where they are has to be found out.
	public void ShowPreview(FightPreview preview)
	{
		_intro.ShowEnemies(preview.Enemies, preview.Counts, preview.Primes, Encounter.IsTargetKind, _runManager.State.BadShip);
		_intro.ShowRules(Condition, Goal);
		_intro.ShowWave(IsArena ? _runManager.State.Wave : 0);
		_intro.Visible = true;

		// There is only room for one of them
		_helpPanel.Visible = false;
	}

	// Everyone is here, so the fight starts after this many seconds
	public void StartCountdown(double seconds)
	{
		_pauseLeft = seconds;
		_countedSecond = int.MaxValue;

		// Not again when a phone wakes up in the middle of the fight
		if (Encounter?.Data.Type != NodeType.Boss || FightTime > 0.0)
			return;

		_entrance = BossEntrance.Create(Encounter.Data, _enemies.Values);

		if (_entrance == null)
			return;

		// The list of enemies comes after it
		GetNode("HUD").AddChild(_entrance);
		ShowEntranceHud(false);
	}

	// The boss while it is shown before the fight, null at all other times
	private BossEntrance _entrance;
	public bool ShowsBoss => _entrance != null;

	private void ShowEntranceHud(bool visible)
	{
		_intro.Visible = visible;
		_topGroup.Visible = visible;
		_bottomGroup.Visible = visible;
		_bossBars.Visible = visible;
		_arrows.Visible = visible;
		_partyHulls.Visible = visible;
	}

	private void EndEntrance()
	{
		if (_entrance == null)
			return;

		_entrance.QueueFree();
		_entrance = null;
		ShowEntranceHud(true);
	}

	private void EndPause()
	{
		EndEntrance();
		IsPaused = false;
		_pauseLeft = null;
		_intro.Visible = false;
		_helpPanel.Visible = _isHelpShown && Encounter != null;
	}

	// Seconds after a phone was asleep, before a fight that nobody else is in goes on
	private const double WakeTime = 3.0;

	public override void _Notification(int what)
	{
		if (_runManager?.State == null || Encounter == null || _hasResult || !IsInsideTree())
			return;

		if (what == NotificationApplicationPaused)
		{
			_touch?.LetGo();
			_cruise.Stop();

			// The host keeps the last input that it got, and that must not be a held trigger
			if (!Multiplayer.IsServer())
			{
				_runManager.SendInput(ReadLocalInput());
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
			else if (_ticksOpen == TicksBeforePlan)
				_runManager.StartWhenReady(Encounter.Prepare());
		}

		_intro.ShowTime(_pauseLeft);

		if (_pauseLeft == null)
			return;

		if (_entrance != null)
		{
			_pauseLeft -= delta;

			if (_entrance.IsOver || _pauseLeft <= 0.0)
				EndEntrance();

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
		_radio.Add(Sectors.LoomLine, false);
	}

	public void ShowResult(string text, bool won)
	{
		MusicPlayer.PlayEnding(false, won);

		if (won && Encounter.Data.Type is (NodeType.Elite or NodeType.Boss))
			Progress.AddBeaten(Encounter.Data.EncounterId);

		_hasResult = true;
		_intro.Visible = false;
		_isHelpShown = false;
		Settings.KnowsControls = true;
		_guide.Stop();
		_statusLabel.Text = Words.Read(text);

		_hasBeatenBoss = won && Encounter.Data.Type == NodeType.Boss;

		if (_hasBeatenBoss)
			AddChild(new SlowMotion());
	}

	private bool _hasBeatenBoss;

	private void OnRunChanged()
	{
		// Not in there yet when this player is just coming back
		if (_runManager.State.Players.TryGetValue(Multiplayer.GetUniqueId(), out var player))
			_creditsLabel.Text = Words.T($"{player.Credits} credits");
	}

	private void OnMenuButtonPressed()
	{
		_menu.Open();
	}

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

		// The same force acts on both, so both get the same damage. It goes
		// right to the hull, and shields and armor don't help.
		float damage = speed * GetBumpMass(ship, body) * DamagePerBumpSpeed;

		Flash(point, 30f + damage * 1.5f, BumpColor, BlastKind.Bump);

		var enemy = body as Enemy;

		if (enemy is { GivesWay: true })
		{
			ship.FlyOn();
			ship.TakeImpact(damage * GivesWayDamagePart);
		}
		else
			ship.TakeImpact(damage);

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

	// Toward the mouse, null when everything is blocked.
	private Vector2? FindTeleportTarget(Ship ship, float distance)
	{
		Vector2 direction = (ship.Aim - ship.Position).Normalized();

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

	private bool HasRoom(Ship ship, Vector2 position)
	{
		const uint solid = Layers.Players | Layers.Enemies | Layers.Obstacles | Layers.Walls;

		return Encounter.IsInside(position) &&
			Nearby.Find(
				ship,
				ship.BodyShape,
				new Transform2D(ship.Rotation, position),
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
		int chain = 0)
	{
		_lastEnemyId--;

		return (Enemy)_enemySpawner.Spawn(new Godot.Collections.Dictionary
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
			["chain"] = chain
		});
	}

	// Host only. It belongs to another group from now on, see Enemy.Chain.
	public void SendChain(Enemy enemy, int chain) => _runManager.SendChain(enemy.Id, chain);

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

		Encounter.OnEnemyDestroyed(enemy);
		enemy.OnDestroyed();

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
	public void ExplodeAt(Vector2 position, float radius, float damage, uint layers)
	{
		Explode(position, radius, damage, layers);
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

			if (_ships.TryGetValue(1, out Ship ownShip))
				ownShip.SetInput(ReadLocalInput());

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

				TickEncounter(delta);
			}

			if (Encounter != null && _tick % SnapshotInterval == 0)
			{
				SendSnapshot();
				SendCraft();
			}
		}
		else if (_ships.Count > 0 && _tick % InputInterval == 0)
		{
			_runManager.SendInput(ReadLocalInput());
		}
	}

	public override void _Process(double delta)
	{
		ShowPointer();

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

		// Without a ship of your own you watch somebody else
		Ship ship = _ships.GetValueOrDefault(Multiplayer.GetUniqueId()) ??
			_ships.Values.FirstOrDefault();

		TickPings(delta);
		_guide.Show(this, OwnShip, IsPaused || _hasResult, delta);
		MoveCamera(ship, delta);
		ScaleHud();
		ShowFightStatus();
		ListenToFight(delta);
	}

	// Of linked guns the largest one decides, and one with a ring is enough
	private void ShowPointer()
	{
		// Whoever watches has nothing to aim
		Ship ship = CanControl ? OwnShip : null;

		Pointer.IsAiming = ship != null;

		// A controller only skips the entrance of a boss
		FightInput.IsFighting = CanControl && !ShowsBoss;

		if (ship == null)
			return;

		bool isLarge = false;
		bool hasRing = false;

		for (int i = 0; i < ship.Mounts.Count; i++)
		{
			GunMountScript mount = ship.Mounts[i];

			if (!IsChosen(i) || !IsFired(mount))
				continue;

			isLarge |= mount.SlotType == SlotType.Large;
			hasRing |= mount.Weapon.FiringType == FiringType.Missile || mount.Gun.FansOut;
		}

		Pointer.SetDot(isLarge, hasRing);
	}

	private void ListenToFight(double delta)
	{
		long ownId = Multiplayer.GetUniqueId();
		Ship ownShip = _ships.GetValueOrDefault(ownId);
		var (hull, armor) = GetLife(ownId);
		bool isPlaying = !_menu.IsOpen && !_hasResult;

		_sounds.Watch(
			this,
			ownShip,
			hull,
			_runManager.State.Players[ownId].MaxHull,
			armor,
			FindSoundingGun(ownShip),
			isPlaying && FightInput.IsPressed("fire"),
			_hasResult ? 0f : _cruise.GetThrust(!_menu.IsOpen),
			delta
		);
	}

	// The gun whose empty click is heard. Of linked ones only when all of them are empty.
	private Gun FindSoundingGun(Ship ship)
	{
		if (ship == null)
			return null;

		Gun active = ship.Mounts[Mathf.Min(_activeMount, ship.Mounts.Count - 1)].Gun;

		if (_linked != 0)
		{
			active = ship.Mounts
				.Where((mount, index) => IsChosen(index))
				.Select(mount => mount.Gun)
				.FirstOrDefault(gun => gun.HasAmmo && ship.Power.Has(gun.NeededPower)) ?? active;
		}

		return active is Hangar ? null : active;
	}

	// Where the boss was when it was destroyed. The camera goes there when that has ended the
	// fight. A part of it only counts until its leader is gone.
	private Vector2? _bossPlace;
	private bool _hasLostLeader;
	private const float WreckGlide = 2.2f;

	private void RememberBoss(Enemy enemy)
	{
		if (!enemy.IsBoss || (_hasLostLeader && !enemy.IsLeader))
			return;

		_bossPlace = enemy.Position;
		_hasLostLeader = enemy.IsLeader;
	}

	// While the key is held the camera moves toward the mouse, up to this part of the way
	// from the middle of the screen to its edge, so that the own ship can always be seen
	private const float LookShare = 0.75f;
	private const float LookSpeed = 7f;
	private Vector2 _look;

	// Where the mouse is on the screen decides it and not where it is in the arena, or the
	// camera would run after itself
	private Vector2 GetLook()
	{
		if (FightInput.IsTouch || !CanControl || ShowsBoss || _hasBeatenBoss || !FightInput.IsPressed("look_ahead"))
			return Vector2.Zero;

		return FightInput.GetLook(this) * GetViewportRect().Size / 2f * LookShare / _camera.Zoom.X;
	}

	private void MoveCamera(Ship ship, double delta)
	{
		// Not slow like everything else then
		double realDelta = delta / Engine.TimeScale;

		if (_hasBeatenBoss && _bossPlace is { } place)
			ViewCenter = ViewCenter.Lerp(place, 1f - Mathf.Exp(-WreckGlide * (float)realDelta));
		else if (ship != null)
			ViewCenter = ship.Position;

		Vector2 view = ViewCenter + (Encounter?.ViewShift ?? Vector2.Zero);
		float zoomOut = _zoomOut;

		if (_entrance != null)
		{
			view = _entrance.GetView(view);
			zoomOut = _entrance.GetZoomOut(_zoomOut, _closestZoom, EntranceZoomOut);
		}

		_look = _look.Lerp(GetLook(), 1f - Mathf.Exp(-LookSpeed * (float)realDelta));
		_camera.Position = view + _look;

		float zoom = Mathf.Lerp(
			_camera.Zoom.X,
			_closestZoom / zoomOut,
			1f - Mathf.Exp(-ZoomSpeed * (float)delta)
		);

		_camera.Zoom = Vector2.One * zoom;
		_camera.Offset = CameraShake.Next(ViewCenter, delta) / zoom;

		// From far away more than the whole arena can be on the screen. Then it
		// is in the middle.
		SetCameraLimits(_viewDistance.Max(GetViewportRect().Size / 2f / zoom));
	}

	private void ShowFightStatus()
	{
		long ownId = Multiplayer.GetUniqueId();
		var party = new List<PartyHulls.Row>();

		foreach (var pair in _runManager.State.Players)
		{
			if (pair.Key == ownId)
				continue;

			RunState.PlayerState player = pair.Value;
			Ship ship = _ships.GetValueOrDefault(pair.Key);
			ShieldCharge shield = ship?.Shield;
			var (hull, armor) = GetLife(pair.Key);

			ship?.ShowLife(
				(float)hull / player.MaxHull,
				(float)armor / RunState.GetMaxArmor(player)
			);

			party.Add(new PartyHulls.Row(
				player.Name,
				UiStyle.GetPlayerColor(_runManager.State.Players.Keys, pair.Key),
				hull,
				player.MaxHull,
				armor,
				Mathf.CeilToInt(shield?.Current ?? 0f)
			));
		}

		_partyHulls.Update(party);
		_bossBars.Show(_enemies.Values);

		RunState.PlayerState own = _runManager.State.Players[ownId];
		Ship ownShip = _ships.GetValueOrDefault(ownId);
		var (ownHull, ownArmor) = GetLife(ownId);

		_itemBar.Show(ownShip);
		_ownStatus.Visible = _ownStatus.PowerBar.Visible = ownShip != null;

		if (ownShip != null)
		{
			_ownStatus.Show(ownShip, ownHull, own.MaxHull, ownArmor, RunState.GetMaxArmor(own), _cruise.Way);
			_hurtOverlay.Show(ownHull + ownArmor, ownHull, own.MaxHull);
		}
		else
		{
			_hurtOverlay.Show(-1f, 0f, 1f);
		}

		float timeLeft = Encounter.TimeLeft;

		_countdownLabel.Visible = timeLeft >= 0f;
		_countdownLabel.Text = Mathf.CeilToInt(timeLeft).ToString();
		_countdownLabel.Modulate = timeLeft <= LastSeconds ? UiStyle.Bad : Colors.White;

		if (_hasResult)
			return;

		_statusLabel.Text = (IsArena ? Words.T($"Wave {_runManager.State.Wave}  ·  ") : "") + Encounter.GetStatus();

		if (Encounter.Data.Type != NodeType.Boss && _arrows.CountEnemies() is { All: > 0 } enemies)
			_statusLabel.Text += Words.T($"\nEnemies: {enemies.All} ({enemies.Lost} not found)");

		if (Encounter.Hint != "")
			_statusLabel.Text += $"\n{Words.T(Encounter.Hint)}";

		if (Condition != TwistKind.None)
			_statusLabel.Text += $"\n{Words.T(Twists.Get(Condition).Name)}";

		if (Goal != BonusGoal.None)
		{
			string state = Encounter.Goal.IsLost ? "lost" : Words.T($"{FightGoal.GetCredits(Goal)} credits");
			_statusLabel.Text += Words.T($"\nBonus: {FightGoal.Describe(Goal)} ({state})");
		}

		if (!_runManager.State.Players[Multiplayer.GetUniqueId()].HasShip)
		{
			_statusLabel.Text +=
				Words.T(IsArena
					? "\nYour ship was destroyed. If the others win, it comes back with half of its hull."
					: "\nYour ship was destroyed. If the others win, you can buy a new one right after.");
		}
	}

	// Until the next state arrives, only the snapshots know
	private (int Hull, int Armor) GetLife(long playerId)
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

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_isFrozen)
			return;

		if (@event.IsActionPressed("thrust_forward") && !_menu.IsOpen)
			_cruise.Press(1);
		else if (@event.IsActionPressed("thrust_reverse") && !_menu.IsOpen)
			_cruise.Press(-1);
		else if (@event.IsActionPressed(PadBindings.KeepFlying))
			_cruise.Lock(_cruise.Way != 0 ? 0 : FightInput.Thrust < 0f ? -1 : 1);
		else if (@event.IsActionPressed("next_weapon"))
			ChangeWeapon(1);
		else if (@event.IsActionPressed("previous_weapon"))
			ChangeWeapon(-1);
		else if (@event.IsActionPressed("toggle_shield") && !FightInput.IsTouch)
			ToggleShield();
		else if (@event.IsActionPressed("ship_special"))
			ToggleSpecial();
		else if (@event.IsActionPressed("wing_order"))
			OrderWings(FightInput.GetAim(this));
		else if (@event.IsActionPressed("link_weapons"))
			SwitchLinks();
		else if (@event.IsActionPressed("next_wing"))
			PickNextHangar();
		else if (@event.IsActionPressed("ping"))
			SendPing(FightInput.GetAim(this));
		else if (@event.IsActionPressed("help"))
			ToggleHelp();
		else if (@event.IsActionPressed("zoom_in"))
			ChangeZoom(1f / ZoomStep);
		else if (@event.IsActionPressed("zoom_out"))
			ChangeZoom(ZoomStep);
	}

	// Not on phones, the user doesn't want it there, and not for a shield that
	// takes no power
	private void ToggleShield()
	{
		if (OwnShip?.ShieldItem is not { NeedsPower: false })
			_chargesShield = !_chargesShield;
	}

	public void ToggleSpecial() => _special = !_special;
	public void OpenMenu() => _menu.Open();

	// =========================
	// GUNS AND WINGS
	// =========================

	// Only this one, and one that the player fires
	public void ChooseWeapon(int mountIndex)
	{
		if (OwnShip is not { } ship || mountIndex >= ship.Mounts.Count || !IsFired(ship.Mounts[mountIndex]))
			return;

		_activeMount = mountIndex;
		_linked = 0;
	}

	// Hangars only get orders
	private static bool IsFired(GunMountScript mount)
	{
		return mount.Weapon is { IsAutomatic: false } && mount.Gun is not (null or Hangar);
	}

	// Whether the fire button is for this mount
	public bool IsChosen(int mountIndex)
	{
		return _linked == 0 ? mountIndex == _activeMount : (_linked & (1 << mountIndex)) != 0;
	}

	public bool HasLinkedGuns => _linked != 0;

	// Ships that fire everything together have nothing to link
	private static List<int> GetLinkable(Ship ship)
	{
		return Enumerable.Range(0, ship.Data.FiresTogether ? 0 : ship.Mounts.Count)
			.Where(index => IsFired(ship.Mounts[index]) && ship.Mounts[index].Gun.CanBeLinked)
			.ToList();
	}

	// All that can be linked, or back to only one
	private void SwitchLinks()
	{
		if (OwnShip is not { } ship)
			return;

		SetLinks(ship, _linked != 0 ? 0 : GetLinkable(ship).Aggregate(0, (bits, index) => bits | (1 << index)));
		Sounds.Play(Sound.Click);
	}

	// Adds this gun to those that fire, or takes it away again
	public void ToggleLink(int mountIndex)
	{
		if (OwnShip is not { } ship)
			return;

		if (!GetLinkable(ship).Contains(mountIndex))
		{
			ChooseWeapon(mountIndex);
			return;
		}

		int linked = _linked != 0 ? _linked : 1 << _activeMount;

		SetLinks(ship, IsChosen(mountIndex) && _linked != 0 ? linked & ~(1 << mountIndex) : linked | (1 << mountIndex));
	}

	// Only what is there and can be linked, and never only one
	private void SetLinks(Ship ship, int links)
	{
		List<int> chosen = GetLinkable(ship).Where(index => (links & (1 << index)) != 0).ToList();

		_linked = chosen.Count > 1 ? chosen.Aggregate(0, (bits, index) => bits | (1 << index)) : 0;

		if (chosen.Count > 0 && !chosen.Contains(_activeMount))
			_activeMount = chosen[0];

		if (_linked != 0 && !Settings.KnowsLinks)
			Settings.KnowsLinks = true;
	}

	// The next order is for this one, or for all of them with -1
	public void PickHangar(int mountIndex) => PickedHangar = mountIndex;

	// One after the other, and then all of them again
	private void PickNextHangar()
	{
		if (OwnShip is not { } ship)
			return;

		int[] hangars = Enumerable.Range(0, ship.Mounts.Count).Where(index => ship.Mounts[index].Gun is Hangar).ToArray();

		if (hangars.Length < 2)
			return;

		int next = Array.IndexOf(hangars, PickedHangar) + 1;

		PickedHangar = next < hangars.Length ? hangars[next] : -1;
		Sounds.Play(Sound.Click);
	}

	public void OrderWings(Vector2 place)
	{
		GiveOrder(PickedHangar, place);
		PickedHangar = -1;
	}

	// 1 is the closest
	public float ZoomOut
	{
		get => _zoomOut;
		set => _zoomOut = Mathf.Clamp(value, 1f, MaxZoomOut);
	}


	// Marks the enemy below the mouse, or that place
	public void SendPing(Vector2 place)
	{
		if (Encounter == null || _hasResult)
			return;

		Enemy enemy = _enemies.Values
			.Where(other =>
				other.IsAlive &&
				!other.IsObstacle &&
				other.GlobalPosition.DistanceTo(place) < other.Size + PingReach)
			.MinBy(other => other.GlobalPosition.DistanceTo(place));

		_runManager.SendPing(enemy?.Id ?? 0, place);
	}

	// How far next to an enemy a click still means it
	private const float PingReach = 60f;

	// With the keys that this player has chosen
	private void ShowHelp()
	{
		static string Key(string action) => KeyBindings.GetName(action, true);

		// Nothing to explain before the run is known
		if (_runManager.State?.Players.GetValueOrDefault(Multiplayer.GetUniqueId()) is not { } player)
			return;

		ShipData ship = GameData.GetShip(player.ShipId);
		string special = ship.SpecialName == ""
			? ""
			: Words.T($"{Key("ship_special")}  {ship.SpecialName}\n");

		if (FightInput.Device == InputDevice.Pad)
		{
			_helpLabel.Text = DescribePad(Key, ship, special);
			return;
		}

		_helpLabel.Text =
			Words.T($"{Key("thrust_forward")}/{Key("thrust_reverse")}  thrust{(Settings.HasCruise ? ", twice: keep going" : "")}\n" +
			$"{Key("rotate_left")}/{Key("rotate_right")}  turn\n" +
			$"{Key("fire")}  fire at the cursor\n" +
			$"{Key("previous_weapon")}/{Key("next_weapon")}  change weapon, {Key("link_weapons")} links them\n" +
			$"Small weapons fire alone\n" +
			$"{Key("focus")}  hold: all of them at the cursor\n" +
			$"{Key("ping")}  mark for the others\n" +
			$"{Key("wing_order")}  orders for your wings, {Key("next_wing")} picks one\n" +
			$"{string.Join(" ", Enumerable.Range(1, ship.UtilitySlots).Select(i => Key($"utility_{i}")))}  utility items\n" +
			$"{Key("toggle_shield")}  shield charging on/off\n") +
			special +
			Words.T($"{Key("look_ahead")}  hold: look toward the cursor\n") +
			Words.T($"{Key("zoom_in")}/{Key("zoom_out")}  zoom\n" +
			$"Esc  menu\n" +
			$"{Key("help")}  hide this");
	}

	private static string DescribePad(System.Func<string, string> key, ShipData ship, string special)
	{
		return (Settings.HasPadSwapped
				? Words.T("Right stick  fly and turn\nLeft stick  aim\n")
				: Words.T("Left stick  fly and turn\nRight stick  aim\n")) +
			Words.T($"{key(PadBindings.KeepFlying)}  keep flying, or stop that\n" +
			$"{key("fire")}  fire\n" +
			$"{key("previous_weapon")}/{key("next_weapon")}  change weapon\n" +
			$"{key("link_weapons")}  link the big guns\n" +
			$"Small weapons fire alone\n" +
			$"{key("focus")}  hold: all of them at your aim\n" +
			$"{key("ping")}  mark for the others\n" +
			$"{key("wing_order")}  orders for your wings\n" +
			$"{key("next_wing")}  pick a wing\n" +
			$"{string.Join(" ", Enumerable.Range(1, ship.UtilitySlots).Select(i => key($"utility_{i}")))}  utility items\n" +
			$"{key("toggle_shield")}  shield charging on/off\n") +
			special +
			Words.T($"{key("look_ahead")}  hold: look toward your aim\n" +
			$"{key("zoom_in")}  zoom in\n" +
			$"{key("zoom_out")}  zoom out\n" +
			$"{Words.T(PadSigns.GetName(JoyButton.Start))}  menu\n" +
			$"{key("help")}  hide this");
	}

	private void ToggleHelp()
	{
		_isHelpShown = !_isHelpShown;
		_helpPanel.Visible = _isHelpShown && Encounter != null;
	}

	private void ChangeZoom(float factor)
	{
		_zoomOut = Mathf.Clamp(_zoomOut * factor, 1f, MaxZoomOut);
	}

	// Goes to the next mount with a gun that the player fires, 0 only leaves one
	// without
	private void ChangeWeapon(int step)
	{
		if (!_ships.TryGetValue(Multiplayer.GetUniqueId(), out Ship ship))
			return;

		int count = ship.Mounts.Count;
		int before = _activeMount;

		SetLinks(ship, step == 0 ? _linked : 0);

		for (int i = 0; i < count; i++)
		{
			_activeMount = Mathf.PosMod(_activeMount + step, count);

			if (IsFired(ship.Mounts[_activeMount]))
				return;

			step = step == 0 ? 1 : step;
		}

		// Nothing to fire, and going around would change it in every tick
		_activeMount = Mathf.Min(before, count - 1);
	}

	private ShipInput ReadLocalInput()
	{
		// The ship may have other guns than in the last fight
		ChangeWeapon(0);

		// Clicks and keys are for the menu now
		if (_menu.IsOpen)
		{
			return new ShipInput(
				_cruise.GetThrust(false),
				0f,
				FightInput.GetAim(this),
				false,
				_activeMount,
				0,
				_chargesShield,
				_special,
				Linked: _linked
			);
		}

		int utilities = 0;

		for (int i = 0; i < GameData.UtilitySlots; i++)
		{
			if (FightInput.IsPressed($"utility_{i + 1}"))
				utilities |= 1 << i;
		}

		return new ShipInput(
			_cruise.GetThrust(true),
			FightInput.Turn,
			FightInput.GetAim(this),
			FightInput.IsPressed("fire"),
			_activeMount,
			utilities,
			_chargesShield,
			_special,
			FightInput.IsPressed("focus"),
			_linked
		);
	}

	// =========================
	// HOST
	// =========================

	public void SetShipInput(long ownerId, ShipInput input)
	{
		if (_ships.TryGetValue(ownerId, out Ship ship))
			ship.SetInput(input);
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
