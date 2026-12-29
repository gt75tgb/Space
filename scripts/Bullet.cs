using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class Bullet : Area2D, IShot
{
	[Export]
	public float Speed = 500.0f;

	[Export]
	public bool IsRocket = false;

	[Export]
	public float MaxSpeed = 700.0f;

	// How much faster time runs for it: it does everything sooner, and ends at the same place
	public float Pace { get; set; } = 1.0f;

	// Speed that a rocket gains every second, without an end: MaxSpeed doesn't count
	// then. 0 for the normal ones, which gain their first speed again every second.
	[Export]
	public float Acceleration = 0.0f;

	[Export]
	public float Damage { get; set; } = 10.0f;

	// Comes from the weapon
	public DamageKind Kind { get; set; }

	public long OwnerId { get; set; }

	public int ItemId { get; set; }

	public Upgrade Upgrades { get; set; }

	public bool IsSmall { get; set; }

	// Host only, null when it doesn't matter
	public Volley Volley { get; set; }

	// How far ahead homing missiles look, how far to each side, and how fast they
	// turn
	private const float HomingReach = 430f;
	private const float HomingAngle = 1.1f;
	private const float HomingTurn = 1.7f;
	private const float HomingLook = 0.15f;

	// How much stronger a shot that flies through everything gets with every hit
	private const float LineFactor = 1.3f;

	private const double StopSeconds = 2.0;
	private const float StopSpeed = 0.7f;
	private const float StopPush = 55f;

	protected Enemy Prey { get; private set; }
	private float _homingIn;
	private bool _hasPierced;

	// Seconds until it disappears without hitting anything
	[Export]
	public float Lifetime = 3.0f;

	// Flies on through everything it hits
	[Export]
	public bool Pierces = false;

	// Flies through shields and hurts what is inside
	[Export]
	public bool IgnoresShields = false;

	// Seconds that the shield of what it hits can't recharge
	[Export]
	public float ShockSeconds = 0.0f;

	// When above 0, the bullet explodes on impact or at the end of its
	// lifetime, and the damage goes to everything this close.
	[Export]
	public float ExplosionRadius = 0.0f;

	// Explodes where the gun aimed, so that it doesn't have to hit exactly
	[Export]
	public bool BurstsAtTarget = false;

	// Values above 1 glow
	[Export]
	public Color ExplosionColor = new(2.2f, 1.0f, 0.3f);

	public bool DealsDamage { get; set; }

	// How far it flies when it hits nothing
	public float Reach
	{
		get
		{
			if (!IsRocket)
				return Speed * Lifetime;

			if (Acceleration > 0f)
				return Speed * Lifetime + Acceleration * Lifetime * Lifetime / 2f;

			// Gains its speed every second until it can't go faster
			float seconds = Mathf.Min((MaxSpeed - Speed) / Speed, Lifetime);

			return Speed * seconds + Speed * seconds * seconds / 2f +
				MaxSpeed * (Lifetime - seconds);
		}
	}

	// By a Screener, a Battle carrier or fighters that defend
	public bool CanBeShotDown =>
		!_hasHit && OwnerId > 0 && !Upgrades.HasFlag(Upgrade.FastStart) && (IsRocket || this is SwarmMissile or SeekerMissile or RiftMissile);

	// What is left of a shot after a Mirror has sent it back
	private const float MirrorFactor = 0.2f;

	// And after a directed shield has sent one of the enemies back
	private const float ReflectorFactor = 0.5f;
	private const float ReflectedLifetime = 1.2f;
	private static readonly Color ReflectedColor = new(0.6f, 1.2f, 1.5f);

	// Where one starts that never stops getting faster, with a fast start
	private const float EndlessStart = 650f;

	private Vector2 _firedFrom;
	private float _currentSpeed;

	// Only counts for the next tick, see SlowField
	private float _slowFactor = 1f;
	private bool _hasHit;

	// Only its trail is left
	protected bool HasHit => _hasHit;

	// A shot that flies on touches the shield first and then what is inside,
	// but that is only one hit
	private readonly HashSet<Node2D> _touched = new();
	private bool _hasTouched;

	// From now on it can hit everything once more
	protected void HitAgain() => _touched.Clear();

	public override void _Ready()
	{
		_currentSpeed = !IsRocket || !Upgrades.HasFlag(Upgrade.FastStart) ? Speed
			: Acceleration > 0f ? EndlessStart : MaxSpeed;
		_firedFrom = GlobalPosition;
		BodyEntered += OnBodyEntered;

		if (IgnoresShields)
			CollisionMask &= ~Layers.Shields;
	}


	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta * Pace;

		Lifetime -= dt;

		if (Lifetime <= 0f)
		{
			Finish();
			return;
		}

		if (Upgrades.HasFlag(Upgrade.Homing))
			LookForPrey(dt);

		Steer(dt);

		if (Acceleration > 0f)
		{
			_currentSpeed += Acceleration * dt;
		}
		else if (IsRocket)
		{
			_currentSpeed += Speed * dt;
			_currentSpeed = Mathf.Min(_currentSpeed, MaxSpeed);
		}
		else
		{
			_currentSpeed = Speed;
		}

		Vector2 step =
			Vector2.Right.Rotated(GlobalRotation)
			* _currentSpeed
			* _slowFactor
			* dt;

		_slowFactor = 1f;

		if ((Acceleration <= 0f && Pace <= 1f) || !HitsOnTheWay(step))
			GlobalPosition += step;
	}


	// So fast that it could jump over something thin, so it looks at the whole way. True
	// when it has hit something there and stays.
	private bool HitsOnTheWay(Vector2 step)
	{
		var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition, GlobalPosition + step, CollisionMask);
		ray.HitFromInside = false;

		var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);

		if (hit.Count == 0 || hit["collider"].AsGodotObject() is not Node2D body || _touched.Contains(ShieldBubble.GetBody(body)))
			return false;

		float rotation = GlobalRotation;
		Vector2 before = GlobalPosition;

		GlobalPosition = hit["position"].AsVector2();
		OnBodyEntered(body);

		// It has exploded, or a mirror has sent it back
		if (_hasHit || !Mathf.IsEqualApprox(rotation, GlobalRotation))
			return true;

		GlobalPosition = before;
		return false;
	}


	public void SlowDown(float factor)
	{
		_slowFactor = factor;
	}


	// For shots that don't just fly straight, called every tick
	protected virtual void Steer(float delta)
	{
		if (IsInstanceValid(Prey))
			TurnToPrey(HomingTurn, delta);
	}


	protected void TurnToPrey(float turn, float delta)
	{
		float wanted = GlobalPosition.AngleToPoint(Prey.GlobalPosition);
		GlobalRotation = Mathf.RotateToward(GlobalRotation, wanted, turn * delta);
	}


	// Whatever is close in front of it. Every machine looks for itself, and small
	// differences don't matter, because only the host does damage.
	private void LookForPrey(float delta)
	{
		_homingIn -= delta;

		if (_homingIn > 0f)
			return;

		_homingIn = HomingLook;
		Prey = null;

		float closest = HomingReach;

		foreach (Node2D body in Nearby.Find(this, GlobalPosition, HomingReach, Layers.Enemies | Layers.EnemyShields))
		{
			if (body is not Enemy { IsAlive: true, IsFriendly: false, IsObstacle: false, IsProtected: false } enemy)
				continue;

			Vector2 way = enemy.GlobalPosition - GlobalPosition;

			if (way.Length() >= closest ||
				Mathf.Abs(Mathf.AngleDifference(GlobalRotation, way.Angle())) > HomingAngle)
			{
				continue;
			}

			closest = way.Length();
			Prey = enemy;
		}
	}


	protected virtual void OnBodyEntered(Node2D body)
	{
		// Fired from inside of a dome
		if (body is ShieldBubble { IsDome: true } dome && dome.IsAround(_firedFrom))
			return;

		// Every machine sends its own one back. From then on it belongs to the enemy.
		if (body is MirrorPlate plate && OwnerId > 0)
		{
			GlobalRotation = plate.Reflect(GlobalPosition, GlobalRotation);
			OwnerId = 0;
			CollisionMask = Layers.HitByEnemies & ~Layers.Gas;
			Damage *= MirrorFactor;
			return;
		}

		// A directed shield with a reflector. It still has to stop the shot.
		if (body is ShieldBarrier { Projector: { Reflects: true } projector } && OwnerId == 0)
		{
			ShieldBubble.ShowHit(body, GlobalPosition, Damage);

			if (DealsDamage)
				((ShieldBarrier)body).TakeDamage(Damage);

			GlobalRotation = projector.Reflect(GlobalPosition, GlobalRotation);
			OwnerId = projector.OwnerId;
			ItemId = projector.ReflectorId;
			CollisionMask = Layers.HitByPlayers & ~Layers.Gas;
			Damage *= ReflectorFactor;
			Lifetime = Mathf.Max(Lifetime, ReflectedLifetime);
			// Or it would nearly always miss, because whoever fired it has moved on
			Upgrades = Upgrade.Homing;
			Modulate = ReflectedColor;
			GetNodeOrNull<ShotLight>("Light")?.SetHue(ReflectedColor);
			return;
		}

		var bubble = body as ShieldBubble;
		body = ShieldBubble.GetBody(body);

		// Touching two things in the same tick still counts as one hit
		if (_hasHit || !_touched.Add(body))
			return;

		_hasTouched = true;

		// An explosion shows what it hits by itself
		if (ExplosionRadius <= 0f && !IgnoresShields)
			ShieldBubble.ShowHit(body, GlobalPosition, Damage);

		if (ExplosionRadius <= 0f && DealsDamage && body is IDamageable target)
		{
			float factor =
				WeaponUpgrades.GetFactor(Upgrades, body) *
				(Volley?.Hit(body) ?? 1f) *
				DamageRules.VersusTarget(IsSmall, body);
			target.TakeDamage(Damage * factor, Kind, new Attacker(OwnerId, ItemId), IgnoresShields);
		}

		if (ShockSeconds > 0f && body is IShockable shockable)
			shockable.Shock(ShockSeconds);

		if (Upgrades.HasFlag(Upgrade.StoppingPower) && body is Enemy enemy)
		{
			enemy.Slow(StopSeconds, StopSpeed);

			if (DealsDamage)
				enemy.Shove(Vector2.Right.Rotated(GlobalRotation) * StopPush);
		}

		if (Pierces)
		{
			if (Upgrades.HasFlag(Upgrade.Piercing))
				Damage *= LineFactor;

			return;
		}

		// Through the first one, but not through rocks
		if (Upgrades.HasFlag(Upgrade.Piercing) && !_hasPierced && body is Enemy { IsObstacle: false })
		{
			_hasPierced = true;
			return;
		}

		if (BreaksApart)
			BreakApart(body, bubble);

		Finish();
	}


	// Whether its pieces fly away from what it hits
	protected virtual bool BreaksApart => true;

	// It is already a bit inside of what it hits when it finds out
	private const float StepBack = 0.01f;

	// Bubble is null when no shield has stopped it
	private void BreakApart(Node2D body, ShieldBubble bubble)
	{
		Vector2 way = Vector2.Right.Rotated(GlobalRotation);
		Vector2 place = bubble?.GetEdge(GlobalPosition) ?? GlobalPosition - way * _currentSpeed * StepBack;

		// Walls and rocks have no round side, so there it comes straight back
		Vector2 normal = bubble?.GetNormal(GlobalPosition) ??
			(body is Ship or Enemy { IsObstacle: false } ? body.GlobalPosition.DirectionTo(place) : -way);
		Vector2 carried = body switch
		{
			Ship ship => ship.LinearVelocity,
			Enemy enemy => enemy.Velocity,
			_ => Vector2.Zero
		};

		// Never back into what it has hit
		Vector2 away = way.Dot(normal) < 0f ? way.Bounce(normal) : normal;
		ShowDebris(place, (away + normal).Normalized(), carried);
	}


	private void ShowDebris(Vector2 place, Vector2 way, Vector2 carried)
	{
		if (ShotDebris.Create(this, place, way, carried) is { } debris)
			GetParent().AddChild(debris);
	}


	// Without an explosion
	public void ShootDown()
	{
		if (!_hasHit)
			ShowDebris(GlobalPosition, Vector2.Right.Rotated(GlobalRotation), Vector2.Zero);

		_hasHit = true;
		FadeTrails();
	}


	protected void Finish()
	{
		if (!_hasTouched)
			Volley?.Miss();

		_hasHit = true;

		if (ExplosionRadius > 0f)
			Explode();

		FadeTrails();
	}


	protected virtual float BlastDamage => Damage;


	// Small bursts are quieter than something that is destroyed
	private const float SmallBurst = 80f;
	private const float SmallBurstVolume = -10f;


	// Not in the tree yet
	protected Explosion CreateExplosion()
	{
		Explosion explosion = Explosion.Create(Position, ExplosionRadius, ExplosionColor);
		explosion.Damage = BlastDamage;
		explosion.Kind = Kind;
		explosion.OwnerId = OwnerId;
		explosion.ItemId = ItemId;
		explosion.CollisionMask = CollisionMask;
		explosion.DealsDamage = DealsDamage;
		explosion.IgnoresShields = IgnoresShields;
		explosion.Volume = ExplosionRadius < SmallBurst ? SmallBurstVolume : 0f;
		explosion.Upgrades = Upgrades;
		explosion.IsSmall = IsSmall;
		return explosion;
	}


	protected virtual void Explode()
	{
		GetParent().AddChild(CreateExplosion());

		if (Upgrades.HasFlag(Upgrade.Cloud))
			GetParent().AddChild(new BlastCloud(Position, ExplosionRadius, BlastDamage, Kind, new Attacker(OwnerId, ItemId), DealsDamage, ExplosionColor));
	}


	// A rocket's smoke stays in the air for a moment after the rocket is gone
	private void FadeTrails()
	{
		GetNodeOrNull<ShotLight>("Light")?.Leave(_hasTouched);

		CpuParticles2D[] trails = GetChildren().OfType<CpuParticles2D>().ToArray();

		if (trails.Length == 0)
		{
			QueueFree();
			return;
		}

		foreach (CpuParticles2D trail in trails)
			trail.Emitting = false;

		GetNode<Node2D>("Sprite2D").Visible = false;

		if (GetNodeOrNull<Node2D>("Glow") is { } glow)
			glow.Visible = false;
		SetPhysicsProcess(false);

		// Goes away with the bullet when the encounter ends earlier
		CreateTween().TweenCallback(Callable.From(QueueFree))
			.SetDelay(trails.Max(trail => trail.Lifetime));
	}
}
