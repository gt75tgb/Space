using Godot;

// A kamikaze drone. Circles around a ship until it is its turn, lights up, and
// then dives with its afterburner. It can hardly turn while it does that. When it
// misses, its fuel is gone and it has to circle again.
public partial class Dart : Enemy
{
	// The first part of the warning: it glows, but it only turns
	private const double AimTime = 0.8;
	private const double BurnTime = 2.4;

	private const float BurnSpeed = 420f;
	private const float BurnTurn = 0.77f;

	private const double MinPause = 2.5;
	private const double MaxPause = 5.5;

	private const float DiveRange = 570f;

	// How far ahead on the circle it flies, in radians
	private const float LookAhead = 0.6f;

	private const float FlameFrameTime = 0.05f;

	[Export]
	public float CircleDistance = 380f;

	[Export]
	public float BlastRadius = 80f;

	[Export]
	public float BlastDamage = 8f;

	private double _diveIn = GD.RandRange(MinPause, MaxPause);
	private double _aimLeft;
	private double _burnLeft;

	private Node2D _normal;
	private Node2D _lit;
	private Sprite2D _flame;

	// On every machine, because the warning is sent to all of them
	private bool IsLit => WarningLeft > 0.0;

	protected override bool HuntsCraft => true;
	protected override float AttackReach => DiveRange;
	public override double? StrikeIn => _aimLeft > 0.0 || _burnLeft > 0.0 ? MinPause : _diveIn;

	// It lights up instead of showing a lane
	public override bool DrawsOwnWarning => true;

	// Nothing that rams others runs away from them
	public override bool IsSmall => false;

	public override void _Ready()
	{
		base._Ready();

		_normal = GetNode<Node2D>("Sprite2D");
		_lit = GetNode<Node2D>("Lit");
		_flame = GetNode<Sprite2D>("Lit/Flame");

		// Shots hit it there, but ships don't bump into it. It explodes instead.
		CollisionLayer = Layers.EnemyShields;
	}

	public override void _Process(double delta)
	{
		_normal.Visible = !IsLit;
		_lit.Visible = IsLit;

		// It only glows while it still aims
		_flame.Visible = WarningLeft < BurnTime;
		_flame.Frame = (int)(Time.GetTicksMsec() / (FlameFrameTime * 1000f)) % _flame.Hframes;
	}

	protected override void Move(double delta)
	{
		if (_burnLeft > 0.0)
		{
			Burn(delta);
			return;
		}

		if (Target == null)
			return;

		if (_aimLeft > 0.0)
		{
			_aimLeft -= delta;
			Fly(Vector2.Zero, delta);
			TurnToward(Target.GlobalPosition - GlobalPosition, delta);

			if (_aimLeft <= 0.0)
				StartBurning();

			return;
		}

		Circle(delta);
		_diveIn -= delta;

		if (_diveIn > 0.0 ||
			TargetDistance > DiveRange ||
			!Run.Encounter.CanSee(this, Target) ||
			!Run.Encounter.Director.MayAttack(this))
		{
			return;
		}

		_aimLeft = AimTime;
		Warn(AimTime + BurnTime);
	}

	private void Circle(double delta)
	{
		Vector2 center = Target.GlobalPosition;
		float side = Id % 2 == 0 ? 1f : -1f;
		float angle = center.AngleToPoint(GlobalPosition) + LookAhead * side;

		// Some closer, some further, and all of them swaying in and out
		float distance = CircleDistance +
			Mathf.PosMod(Id, 3) * 50f - 50f +
			40f * Mathf.Sin((float)Age * 1.9f + Id);

		FlyToFight(Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * distance), delta);
		TurnToward(Velocity, delta);
	}

	private void StartBurning()
	{
		_burnLeft = BurnTime;

		// Whatever is in the way sets it off, also a rock
		CollisionMask = Layers.HitByEnemies & ~Layers.Gas;
	}

	private void Burn(double delta)
	{
		_burnLeft -= delta;

		if (Target != null)
		{
			float wanted = GlobalPosition.AngleToPoint(Target.GlobalPosition) + Mathf.Pi / 2f;
			Rotation = Mathf.RotateToward(Rotation, wanted, BurnTurn * (float)delta);
		}

		Dash(Vector2.Up.Rotated(Rotation) * BurnSpeed * SlowFactor);

		if (GetSlideCollisionCount() > 0)
		{
			Run.DestroyEnemy(this);
			return;
		}

		if (_burnLeft > 0.0 && Run.Encounter.IsInside(GlobalPosition))
			return;

		_burnLeft = 0.0;
		_diveIn = GD.RandRange(MinPause, MaxPause) * PauseFactor;
		CollisionMask = Layers.Obstacles;
	}

	public override void Stun(double seconds)
	{
		// The afterburner goes out
		_aimLeft = _burnLeft = 0.0;
		CollisionMask = Layers.Obstacles;
		base.Stun(seconds);
	}

	// With a burning engine it also explodes when it is shot down, which is best
	// next to its friends
	public override void OnDestroyed()
	{
		if (_burnLeft > 0.0)
			Run.ExplodeAt(Position, BlastRadius, BlastDamage, Layers.BothSides | Layers.Decoys, AsAttacker);
	}
}
