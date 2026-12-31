using Godot;

// Turns toward the closest ship, weaving from side to side, and explodes on
// impact. Can be shot down.
public partial class Missile : Enemy
{
	public const string Group = "missiles";

	private const float WeaveSpeed = 3f;

	[Export]
	public float Damage = 9.6f;

	[Export]
	public float ExplosionRadius = 90f;

	[Export]
	public double Lifetime = 14.0;

	// How far it goes to each side, in radians
	[Export]
	public float Weave = 0.45f;

	// How fast it is right after its launch, as a part of its speed, and how many
	// seconds it takes to reach all of it. 0 for one that is fast right away.
	[Export]
	public float StartPart = 1f;

	[Export]
	public float SpeedUpTime = 0f;

	private float Pace => SpeedUpTime <= 0f
		? Speed
		: Speed * Mathf.Lerp(StartPart, 1f, Mathf.Min((float)Age / SpeedUpTime, 1f));

	// Flies through shields and hurts what is inside
	[Export]
	public bool IgnoresShields = false;

	// Whether its launch makes a sound
	protected virtual bool IsHeard => true;

	// Too fast and too simple for that, so you can hide behind rocks
	protected override bool AvoidsObstacles => false;
	protected override bool AvoidsShips => false;

	public override void _Ready()
	{
		base._Ready();
		AddToGroup(Group);

		if (IsHeard)
			FightSounds.Play(IgnoresShields ? FightSound.EnemyTorpedo : FightSound.EnemyMissile, GlobalPosition);

		CollisionMask = Layers.HitByEnemies & ~Layers.Gas;

		if (IgnoresShields)
			CollisionMask &= ~Layers.Shields;
	}

	// Host only. A craft that it was fired at, instead of the closest ship.
	public WingCraft Prey { get; set; }

	// Some ships can shake them off for a moment
	// The ship that an invader has picked. It still looks for others when that is gone.
	public Ship Chosen { get; set; }

	protected override Node2D PickTarget()
	{
		if (IsInstanceValid(Chosen) && !Chosen.IsQueuedForDeletion() && !Chosen.IsSlippery)
			return Chosen;

		if (IsInstanceValid(Prey) && Prey.IsAlive && !Prey.IsQueuedForDeletion())
			return Prey;

		Node2D target = base.PickTarget();
		return target is Ship { IsSlippery: true } ? null : target;
	}

	// Host only. It flies straight on until it finds somebody again.
	public void Lose(Ship ship)
	{
		if (Target == ship)
			Target = null;
	}

	// Breaks apart on every machine, no matter what has destroyed it. Added a moment
	// later, because the tree is changing right now, and not when the fight is over.
	public override void _ExitTree()
	{
		Run run = Run;

		if (run?.Encounter == null ||
			ShotDebris.Create(this, GlobalPosition, Vector2.Up.Rotated(GlobalRotation), Vector2.Zero) is not { } debris)
		{
			return;
		}

		Callable.From(() =>
		{
			if (IsInstanceValid(run) && run.IsInsideTree() && run.Encounter != null)
				run.AddEffect(debris);
			else
				debris.Free();
		}).CallDeferred();
	}

	// Host only, every tick
	protected virtual void Steer(double delta)
	{
		if (Target != null)
			TurnToward(Target.GlobalPosition - GlobalPosition, delta);
	}

	protected override void Move(double delta)
	{
		Lifetime -= delta;

		Steer(delta);

		float weave = Weave * Mathf.Sin((float)Age * WeaveSpeed + Id);
		Fly(Vector2.Up.Rotated(Rotation + weave) * Pace, delta);

		if (Lifetime <= 0.0 || GetSlideCollisionCount() > 0)
			Finish();
	}

	// Host only, when it has hit something or has flown for too long
	protected virtual void Finish()
	{
		Run.DetonateEnemy(
			this,
			ExplosionRadius,
			Damage,
			Layers.HitByBlasts,
			IgnoresShields,
			attacker: new Attacker(0, LaunchedBy)
		);
	}
}
