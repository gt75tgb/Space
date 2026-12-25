using System.Linq;
using Godot;

// The other boss of the third sector. A station around the whole arena, with the party
// inside. Its sections (see RingPart) have to be destroyed until the Eye in the middle can
// be hurt. Pieces of lost sections stop the beam of the Eye.
public partial class RingEncounter : CombatEncounter
{
	// The inner edge of the ring, how far ships of the enemy stay inside of it, and how
	// far the pictures of the sections and the hatches between them are from the middle
	public const float Inside = 1860f;
	private const float KeepsInside = 1790f;
	public const float SectionPlace = 1964f;
	private const float HatchPlace = 1950f;
	private const float ExitPlace = 1660f;

	public const int Sections = 8;

	// How many of them have weapons for one to four players, the same as in the database
	private static readonly int[] ArmedSections = { 4, 5, 6, 8 };

	private const int WallCorners = 96;

	// Around the Eye, as far away as it is from the ring
	private const float StartPlaceRadius = 1030f;
	private const float StartGap = 0.6f;

	private const double ExitPause = 1.2;
	private const int SmallShips = 5;
	private const int MorePerPlayer = 3;

	private const int WrecksPerSection = 2;
	private const ulong SupplyTextTime = 6000;

	private static readonly Color BlastColor = new(2.4f, 1f, 0.3f);

	[Export]
	public PackedScene Wreck;

	private double _exitIn;
	private bool _isHalf;
	private ulong _suppliesUntil;
	private bool _wasExposed;

	public static float GetAngle(float section) => (section + 0.5f) * Mathf.Tau / Sections;

	private static int CountArmed(Run run) => ArmedSections[Mathf.Clamp(run.PlayerCount, 1, ArmedSections.Length) - 1];

	public static int CountSections(Run run)
	{
		return run.Enemies.OfType<RingPart>().Where(part => part.IsAlive).Select(part => part.Chain).Distinct().Count();
	}

	// Whether the Eye can be hurt. Every machine works it out by itself.
	public static bool IsExposed(Run run) => CountSections(run) * 2 <= CountArmed(run);

	// First the generator of a section, then its turrets, and only the Eye at the end
	public override bool IsTarget(Enemy enemy) => enemy switch
	{
		RingPart part => part.IsNext && !IsExposed(Run),
		RingEye => IsExposed(Run),
		_ => base.IsTarget(enemy)
	};

	public override bool HasRoom =>
		Run.Enemies.Count(enemy => enemy.Counts && enemy.Stage == 0) <
		SmallShips + MorePerPlayer * (Run.PlayerCount - 1);

	protected override bool IsExitFree => _exitIn <= 0.0;

	public override void _Ready()
	{
		base._Ready();
		GetNode<RingHull>("RingHull").Setup(Run);
		AddRing();
	}

	// Stops ships like the edge of any other arena, and no shots
	private void AddRing()
	{
		var wall = new StaticBody2D { CollisionLayer = Layers.Walls, CollisionMask = 0 };
		var lines = new Vector2[WallCorners * 2];

		for (int i = 0; i < WallCorners; i++)
		{
			lines[i * 2] = Vector2.FromAngle(i * Mathf.Tau / WallCorners) * Inside;
			lines[i * 2 + 1] = Vector2.FromAngle((i + 1) * Mathf.Tau / WallCorners) * Inside;
		}

		wall.AddChild(new CollisionShape2D { Shape = new ConcavePolygonShape2D { Segments = lines } });
		wall.AddToGroup(EdgeGroup);
		AddChild(wall);
	}

	// The ring is the edge
	public override void _Draw()
	{
	}

	public override bool IsInside(Vector2 point) => point.Length() < KeepsInside;

	public override Vector2 KeepInside(Vector2 point) => point.LimitLength(KeepsInside);

	protected override Vector2[] PlaceParty(int seed)
	{
		float middle = new System.Random(seed).NextSingle() * Mathf.Tau;

		return Enumerable.Range(0, Run.PlayerCount)
			.Select(i => Vector2.FromAngle(middle + (i - (Run.PlayerCount - 1) / 2f) * StartGap) * StartPlaceRadius)
			.ToArray();
	}

	// Between two sections
	public override Vector2 PickHangarPlace()
	{
		return Vector2.Up.Rotated(GetAngle(GD.RandRange(0, Sections - 1) + 0.5f)) * HatchPlace;
	}

	public override void _Process(double delta)
	{
		base._Process(delta);

		if (_wasExposed || Run.IsPaused || !IsExposed(Run))
			return;

		_wasExposed = true;
		_suppliesUntil = Time.GetTicksMsec() + SupplyTextTime;
		FightSounds.PlayWarning(FightSound.BossPhase);
		MusicPlayer.MakeTense();
	}

	public override string GetStatus()
	{
		if (Run.IsPaused)
			return base.GetStatus();

		int left = CountSections(Run) - CountArmed(Run) / 2;
		string text = left > 0
			? Words.T($"{Data.EncounterName}: Destroy armed sections ({left} more until the Eye is open)")
			: Words.T($"{Data.EncounterName}: Destroy the Eye");

		if (Time.GetTicksMsec() < _suppliesUntil)
			text += Words.T($"\nSupplies: +{SupplyAmmo * 100f:0}% ammo and +{SupplyHull:0} hull");

		return text;
	}

	// =========================
	// HOST
	// =========================

	public override void Tick(double delta)
	{
		_exitIn -= delta;
		base.Tick(delta);

		if (_isHalf || !IsExposed(Run))
			return;

		_isHalf = true;
		Run.Say("The Eye opens, and a second beam comes out of the other side!", true);
		SupplyAll();
	}

	protected override void OnEnemyArrived(Enemy enemy)
	{
		if (enemy.Stage > 0)
			return;

		_exitIn = ExitPause;
		enemy.Rotation = enemy.Position.Angle() - Mathf.Pi / 2f;
		enemy.LeavesTo = enemy.Position.Normalized() * ExitPlace;
	}

	public override void OnEnemyDestroyed(Enemy enemy)
	{
		if (enemy is not RingPart || Run.Enemies.Any(other => other is RingPart && other.Chain == enemy.Chain && other.IsAlive))
			return;

		float angle = GetAngle(enemy.Chain);

		for (int i = 0; i < 5; i++)
		{
			Run.Flash(
				Vector2.Up.Rotated(angle + (float)GD.RandRange(-0.3, 0.3)) * (float)GD.RandRange(Inside, Inside + 260.0),
				(float)GD.RandRange(140.0, 300.0),
				BlastColor
			);
		}

		// This can be inside of the collision of a shot
		for (int i = 0; i < WrecksPerSection; i++)
		{
			float place = angle + (i - (WrecksPerSection - 1) / 2f) * 0.32f;
			Run.SpawnNextTick(Wreck, Vector2.Up.Rotated(place) * (Inside - 60f), GD.Randf() * Mathf.Tau);
		}
	}
}
