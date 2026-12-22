using System.Linq;
using Godot;

// The last boss. A ship as wide as the arena, with parts that have to be
// destroyed in order (Enemy.Stage). Small ships come out of its hangar, which
// can't be destroyed, and the Warden after half of the parts are gone.
public partial class CapitalShipEncounter : CombatEncounter
{
	// What Progress means here, so that everyone knows about the Warden
	private const float WardenComes = 1f;
	private const float WardenIsOut = 2f;

	// What to do in every phase, which is the stage of the parts
	private static readonly string[] Phases =
	{
		"Destroy the turrets",
		"Hit the generators while they are open",
		"Destroy the siege guns",
		"Destroy the core"
	};

	private const int GeneratorStage = 2;

	// With this many players, the generators have to fall shortly after each
	// other. Otherwise the lost one comes back.
	private const int PlayersForReturn = 4;
	private const double ReturnTime = 15.0;

	// The middle of the hangar, and how far to each side ships start
	private static readonly Vector2 Hangar = new(0f, -1100f);
	private const float HangarSide = 110f;

	// Enemies stay below this, so that they don't hide above the hull
	private const float Front = -690f;

	// Seconds between two ships out of the hangar, and after the Warden
	private const double ExitPause = 1.4;
	private const double WardenPause = 25.0;

	// How long the lamps warn before the Warden, and between two flashes
	private const double WardenWarning = 4.5;
	private const double WardenFlashes = 0.9;

	// How many small ships there can be at once
	private const int SmallShips = 5;
	private const int MorePerPlayer = 3;

	// After the last squad wings keep coming, fighters and bombers in turns
	private const double WingPause = 12.0;
	private const int WingSize = 5;
	private const int MostCraft = 8;

	// What everyone gets between two phases, because strong weapons only have a
	// few shots and the fight is long
	private const float SupplyAmmo = 0.25f;
	private const float SupplyHull = 25f;
	private const ulong SupplyTextTime = 6000;

	// Above 1, so that they glow
	private static readonly Color ReturnColor = new(0.5f, 1.2f, 2.2f);
	private static readonly Color SupplyColor = new(0.6f, 1.8f, 0.8f);
	private static readonly Color BlastColor = new(2.4f, 1f, 0.3f);
	private static readonly Color WardenColor = new(2.6f, 0.5f, 0.35f);

	[Export]
	public PackedScene Warden;

	private CapitalHull _hull;

	// Host only. All parts that there are, and how many are gone.
	private int _parts;
	private int _destroyed;
	private int _phase;
	private bool _coreDestroyed;
	private double _exitIn;
	private double _wingIn = WingPause;
	private HangarBay _bay;
	private bool _hasBombers;
	private double? _wardenIn;
	private double _flashIn;

	private PackedScene _generator;
	private Vector2 _lostAt;
	private double _returnIn;

	// For the text at the top
	private int _shownPhase;
	private ulong _suppliesUntil;

	// Also when the Warden and others are left
	public override bool IsWon => _coreDestroyed;

	// The parts don't count
	public override bool HasRoom =>
		Run.Enemies.Count(enemy => enemy.Counts && enemy.Stage == 0) <
		SmallShips + MorePerPlayer * (Run.PlayerCount - 1);

	protected override bool IsExitFree => _exitIn <= 0.0 && _wardenIn == null;

	public override void _Ready()
	{
		base._Ready();
		_hull = GetNode<CapitalHull>("CapitalHull");
		_hull.Setup(Run);
	}

	public override void _Process(double delta)
	{
		_hull.IsAlarm = Progress == WardenComes;
	}

	public override bool IsInside(Vector2 point)
	{
		return base.IsInside(point) && point.Y > Front;
	}

	public override Vector2 KeepInside(Vector2 point)
	{
		point = base.KeepInside(point);
		return new Vector2(point.X, Mathf.Max(point.Y, Front));
	}

	public override Vector2 PickHangarPlace()
	{
		return Hangar + Vector2.Right * (float)GD.RandRange(-HangarSide, HangarSide);
	}

	// The lowest stage that is left, 0 without any parts
	private int GetPhase()
	{
		return Run.Enemies
			.Where(enemy => enemy.Stage > 0 && enemy.IsAlive)
			.Select(enemy => enemy.Stage)
			.DefaultIfEmpty(0)
			.Min();
	}

	public override string GetStatus()
	{
		int phase = GetPhase();

		if (phase == 0)
			return base.GetStatus();

		if (phase > _shownPhase)
		{
			if (_shownPhase > 0)
				_suppliesUntil = Time.GetTicksMsec() + SupplyTextTime;

			_shownPhase = phase;
		}

		int left = Run.Enemies.Count(enemy => enemy.Stage == phase && enemy.IsAlive);
		string text = $"{Data.EncounterName}, phase {phase} of {Phases.Length}: {Phases[phase - 1]}";

		if (phase < Phases.Length)
			text += $" ({left} left)";

		if (Progress == WardenComes)
			text += "\nThe hangar opens: the Warden is coming!";
		else if (Time.GetTicksMsec() < _suppliesUntil)
			text += $"\nSupplies: +{SupplyAmmo * 100f:0}% ammo and +{SupplyHull:0} hull";

		return text;
	}

	// =========================
	// HOST
	// =========================

	protected override void OnEnemyArrived(Enemy enemy)
	{
		if (enemy.Stage > 0)
			return;

		_exitIn = ExitPause;
		FlyOut(enemy);
	}

	// Straight out from under the roof
	private static void FlyOut(Enemy enemy)
	{
		enemy.LeavesTo = new Vector2(enemy.Position.X, Front + enemy.Size);
	}

	public override void OnEnemyDestroyed(Enemy enemy)
	{
		if (enemy.Stage == 0)
			return;

		_destroyed++;
		_coreDestroyed |= enemy is CapitalCore;

		if (enemy.Stage != GeneratorStage || Run.PlayerCount < PlayersForReturn)
			return;

		_generator = GD.Load<PackedScene>(enemy.SceneFilePath);
		_lostAt = enemy.Position;
		_returnIn = ReturnTime;
	}

	public override void Tick(double delta)
	{
		if (_parts == 0)
			_parts = Run.Enemies.Count(enemy => enemy.Stage > 0);

		_exitIn -= delta;
		base.Tick(delta);

		TickPhase();
		TickReturn(delta);
		TickWarden(delta);
		TickWing(delta);
	}

	private void TickPhase()
	{
		int phase = GetPhase();

		if (phase <= _phase)
			return;

		bool isFirst = _phase == 0;

		_phase = phase;

		if (isFirst)
			return;

		// Something inside of it explodes
		for (int i = 0; i < 5; i++)
		{
			var place = new Vector2(
				(float)GD.RandRange(-1700.0, 1700.0),
				(float)GD.RandRange(-1500.0, -1000.0)
			);
			Run.Flash(place, (float)GD.RandRange(150.0, 320.0), BlastColor);
		}

		foreach (Ship ship in Run.Ships)
			Supply(ship);
	}

	private void Supply(Ship ship)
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

	private void TickReturn(double delta)
	{
		if (_generator == null)
			return;

		// The other one is gone too, so there is nothing to bring it back
		if (!Run.Enemies.Any(enemy => enemy.Stage == GeneratorStage && enemy.IsAlive))
		{
			_generator = null;
			return;
		}

		_returnIn -= delta;

		if (_returnIn > 0.0)
			return;

		Run.Flash(_lostAt, 150f, ReturnColor, BlastKind.Jump);
		Run.SpawnEnemy(_generator, _lostAt, Mathf.Pi);
		_generator = null;
		_destroyed--;
	}

	private void TickWarden(double delta)
	{
		// Only once, also when a generator comes back after that
		if (Progress == 0f && _destroyed * 2 >= _parts)
		{
			Progress = WardenComes;
			_wardenIn = WardenWarning;
			_flashIn = 0.0;
		}

		if (_wardenIn == null)
			return;

		_wardenIn -= delta;
		_flashIn -= delta;

		if (_wardenIn <= 0.0)
		{
			_wardenIn = null;
			_exitIn = WardenPause;
			Progress = WardenIsOut;
			FlyOut(Run.SpawnEnemy(Warden, Hangar, Mathf.Pi));
			return;
		}

		if (_flashIn > 0.0)
			return;

		_flashIn = WardenFlashes;
		Run.Flash(Hangar + Vector2.Down * 290f, 150f, WardenColor, BlastKind.JumpWarning);
	}

	private void TickWing(double delta)
	{
		if (_bay != null)
		{
			_bay.Tick(delta);

			// The next one only comes when all of them are gone
			if (_bay.IsSpent)
				_bay = null;

			return;
		}

		if (!AllWavesCame || !IsExitFree)
			return;

		_wingIn -= delta;

		if (_wingIn > 0.0)
			return;

		_wingIn = WingPause;
		_hasBombers = !_hasBombers;
		_bay = new HangarBay(
			Run,
			this,
			0,
			0,
			Effects.Load(_hasBombers ? "res://enemies/enemy_bomber.tscn" : "res://enemies/enemy_fighter.tscn"),
			Mathf.Min(WingSize + Run.PlayerCount - 1, MostCraft),
			1.0)
		{
			Exit = Hangar,
			FliesTo = craft => new Vector2(craft.Position.X, Front + craft.Size),
			TakeSpare = () => false
		};
	}
}
