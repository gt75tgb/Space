using System.Linq;
using Godot;

// A siege ship. Throws a heavy bomb through a small hole, which opens right at its target,
// however far away that is. Slow in everything, and has nothing against ships that are close.
// It goes for a station when there is one.
public partial class Trebuchet : Enemy
{
	private const double LoadTime = 9.0;

	// The last part of its warning, when the bomb flies into the ring
	private const double ThrowTime = 0.5;

	// Ships closer than this are inside of its reach
	private const float MinRange = 400f;

	// How far from the middle of its target a bomb can come out. Big things are easy to hit.
	private const float Scatter = 60f;
	private const float ScatterOnStation = 200f;

	// It goes on flying until it is this far inside of its range
	private const float RangePart = 0.9f;

	private const float AimedAngle = 0.15f;

	// What happens when it is destroyed with a bomb on board
	private const float OwnBlastRadius = 170f;
	private const float OwnBlastDamage = 45f;

	// In the picture, from its middle
	private static readonly Vector2 Cradle = new(0f, 12f);
	private static readonly Vector2 Ring = new(0f, -100f);
	private const float RingRadius = 21f;
	private const float LampDistance = 34f;
	private const int Lamps = 5;

	private static readonly Color LampColor = new(1.1f, 0.6f, 2.4f);
	private static readonly Color HoleColor = new(0.02f, 0f, 0.05f);
	private static readonly Color RimColor = new(0.62f, 0.32f, 1.7f);

	[Export]
	public PackedScene Bomb;

	private Sprite2D _picture;
	private Sprite2D _loaded;
	private Node2D _lights;

	// Seconds until the next bomb is ready. Every machine counts by itself, and they all see
	// the same warnings.
	private double _loadLeft;
	private bool _isAiming;

	// Host only, while it aims
	private TrebuchetBomb _bomb;

	public override bool DrawsOwnWarning => true;

	// The clocks of two machines are never exactly the same
	private const double CountingRoom = 1.0;

	public override double? StrikeIn => _isAiming ? LoadTime : _loadLeft;

	private bool HasBomb => _loadLeft <= 0.0 || _isAiming;

	public override void _Ready()
	{
		base._Ready();

		_picture = GetNode<Sprite2D>("Sprite2D");
		_loaded = _picture.GetNode<Sprite2D>("Bomb");

		// They take turns
		_loadLeft = LoadTime * (0.35 + 0.25 * Mathf.PosMod(Id, 3));

		// Above the picture, and as big as it
		_lights = new Node2D();
		_lights.Draw += DrawLamps;
		_picture.AddChild(_lights);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!Run.IsPaused)
			Load(delta);

		base._PhysicsProcess(delta);
	}

	private void Load(double delta)
	{
		// Whatever shocks it makes it lose the bomb that it is about to throw
		if (_isAiming && (IsShocked || WarningLeft <= 0.0))
		{
			if (IsShocked)
				CancelBomb();

			_bomb = null;
			_isAiming = false;
			_loadLeft = LoadTime;
		}
		else if (!_isAiming && WarningLeft > 0.0 && _loadLeft < CountingRoom)
		{
			_isAiming = true;
		}
		else if (!IsShocked)
		{
			_loadLeft -= delta;
		}
	}

	protected override Node2D PickTarget()
	{
		return Run.Enemies.OfType<Station>().FirstOrDefault(station => station.IsAlive) ?? base.PickTarget();
	}

	// Host only
	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		Vector2 way = Target.GlobalPosition - GlobalPosition;

		TurnToward(way, delta);

		if (_isAiming || (Pilot == null && way.Length() < FireRange * RangePart))
			Fly(Vector2.Zero, delta);
		else
			FlyToward(Target.GlobalPosition, delta);

		if (HasBomb && !_isAiming && WarningLeft <= 0.0 && CanThrow(way))
			Throw();
	}

	private bool CanThrow(Vector2 way)
	{
		return MayStrike &&
			way.Length() < FireRange &&
			way.Length() > MinRange &&
			Mathf.Abs(Vector2.Up.Rotated(Rotation).AngleTo(way)) < AimedAngle;
	}

	// The bomb is there from now on, but only as a circle until the hole opens
	private void Throw()
	{
		float scatter = Target is Station ? ScatterOnStation : Scatter;
		Vector2 place = Target.GlobalPosition +
			Vector2.FromAngle(GD.Randf() * Mathf.Tau) * scatter * Mathf.Sqrt(GD.Randf());

		_bomb = (TrebuchetBomb)Run.SpawnEnemy(Bomb, Run.Encounter.KeepInside(place), 0f);

		HandOver(_bomb);

		if (IsPrime)
			_bomb.Damage *= PrimeBombDamage;

		Warn(TrebuchetBomb.MarkTime);
	}

	private const float PrimeBombDamage = 1.25f;

	// Host only. Too late for one that has already come out of the hole.
	private void CancelBomb()
	{
		if (IsInstanceValid(_bomb) && !_bomb.IsHere)
			Run.RemoveEnemy(_bomb);
	}

	public override void OnDestroyed()
	{
		CancelBomb();

		if (HasBomb)
			Run.ExplodeAt(Position, OwnBlastRadius, OwnBlastDamage, Layers.BothSides);
	}

	// =========================
	// WHAT IT LOOKS LIKE
	// =========================

	public override void _Process(double delta)
	{
		// From 0 to 1 while the bomb flies through the ring
		float thrown = _isAiming
			? Mathf.Clamp(1f - (float)(WarningLeft / ThrowTime), 0f, 1f)
			: 0f;

		_loaded.Position = Cradle.Lerp(Ring, thrown * thrown);
		_loaded.Scale = Vector2.One * Mathf.Lerp(1f, 0.35f, thrown);

		// The next one comes up in the second half of the loading
		_loaded.Modulate = new Color(
			Colors.White,
			HasBomb ? 1f : Mathf.Clamp(1f - (float)(_loadLeft / (LoadTime / 2.0)), 0f, 1f)
		);

		_lights.QueueRedraw();
		QueueRedraw();
	}

	// The hole in the ring, below the picture
	public override void _Draw()
	{
		if (!_isAiming || !IsAlive)
			return;

		float open = 1f - Mathf.Clamp((float)((WarningLeft - ThrowTime) / (TrebuchetBomb.MarkTime - ThrowTime)), 0f, 1f);
		Vector2 place = Ring * _picture.Scale;
		float radius = RingRadius * 1.2f * _picture.Scale.X * open;

		DrawCircle(place, radius, RimColor);
		DrawCircle(place, radius * 0.85f, HoleColor);
	}

	// One after the other while it loads, and all of them when it is about to throw
	private void DrawLamps()
	{
		float loaded = HasBomb ? 1f : 1f - Mathf.Clamp((float)(_loadLeft / LoadTime), 0f, 1f);
		int lit = Mathf.FloorToInt(loaded * Lamps + 0.001f);

		for (int i = 0; i < lit; i++)
		{
			Vector2 place = Ring + Vector2.FromAngle(-Mathf.Pi / 2f + i * Mathf.Tau / Lamps) * LampDistance;

			_lights.DrawCircle(place, 4.5f, LampColor);
			_lights.DrawCircle(place, 8f, new Color(LampColor, 0.25f));
		}
	}
}
