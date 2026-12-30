using Godot;

// The beam of a GrowingBeamGun, along its own right side. When it ends it is gone at once,
// and leaves particles if it took a lot of power.
public partial class GrowingBeam : Node2D
{
	[Export]
	public float Range = 900f;

	// Seconds until it is as strong as it gets
	[Export]
	public float GrowTime = 2.5f;

	// Per second, at the beginning and at the end
	[Export]
	public float StartDamage = 8f;

	[Export]
	public float Damage = 100f;

	[Export]
	public float StartWidth = 1f;

	[Export]
	public float Width = 11f;

	// What it takes at the beginning, as a part of the power that its weapon needs per
	// second at the end
	[Export]
	public float StartPower = 0.12f;

	// After GrowTime, damage and power keep growing by this part of what they are then,
	// every second, until both stop at MostGrowth
	[Export]
	public float PowerGrowth = 0f;

	// Against bosses, as a part of the normal damage
	[Export]
	public float BossDamage = 1f;

	// How fast the weapon still turns at the end, as a part of its normal speed
	[Export]
	public float EndTurning = 0.1f;

	[Export]
	public float SlowSeconds = 0f;

	// What the target is covered in
	[Export]
	public PackedScene TargetEffect;

	// Above 1, so that it glows. Not much more, or nobody could see how wide it is.
	[Export]
	public Color BeamColor = new(1.7f, 0.06f, 0.05f);

	[Export]
	public Color FireflyColor = new(3.2f, 0.25f, 0.2f);

	// How many times its Damage and power the beam of a player reaches when it stays on long enough
	public const float MostGrowth = 2f;

	// It leaves particles when it took more than this at the end, as a part of the power that
	// its weapon needs after GrowTime. The more it took, the more of them, up to MostGrowth.
	private const float ParticlePower = 1f;

	// Seconds between two hits, so that they are heard as single ones
	private const float HitInterval = 0.1f;

	// How much stronger it gets on the same enemy with Focus, and how long that takes
	private const float FocusFactor = 0.8f;
	private const float FocusTime = 3f;

	private const int MostInLine = 12;

	private Gun _gun;
	private Node _parent;
	private bool _dealsDamage;
	private uint _mask;
	private float _power;
	private float _reach;

	private double _timeLeft;
	private float _hitIn;
	private float _pending;
	private float _length;
	private Node2D _focused;
	private float _focusedFor;

	// Host only, how much stronger it is right now because of an overcharge
	public float Rate { get; set; } = 1f;

	public bool IsOn { get; private set; }

	// From 0 to 1 during GrowTime
	public float Strength { get; private set; }

	// From 1 to MostGrowth after that. Enemies with a weapon of the players stay at 1,
	// because they never run out of power.
	public float Growth => _gun?.OwnerId > 0
		? Mathf.Min(1f + PowerGrowth * _strongFor, MostGrowth)
		: 1f;

	public float Turning => Mathf.Lerp(1f, EndTurning, Strength);
	public float PowerPart => Strength < 1f
		? Mathf.Lerp(StartPower, 1f, Strength)
		: Growth;

	// Seconds since GrowTime was over
	private float _strongFor;

	private float WidthNow => Mathf.Lerp(StartWidth, Width, Strength) * Mathf.Sqrt(Growth);

	// Starts it, or keeps it on for this many seconds more
	public void Pulse(Gun gun, Node parent, bool dealsDamage, uint mask, double seconds)
	{
		_timeLeft = seconds;

		if (IsOn)
			return;

		_gun = gun;
		_parent = parent;
		_dealsDamage = dealsDamage;
		_mask = mask;
		_reach = Range * gun.ReachFactor;

		// The first moment decides, so an ambush makes all of it stronger
		_power = gun.DamageFactor;

		// The mounts of enemies are often smaller, but the beam reaches just as far
		GlobalScale = Vector2.One;

		IsOn = true;
		Strength = 0f;
		_strongFor = 0f;
		_length = 0f;
		_pending = 0f;
		_hitIn = HitInterval;
		_focused = null;
	}

	// The host does this right away, all others when no pulse comes any more
	public void Stop()
	{
		if (!IsOn)
			return;

		if (_pending > 0f)
			Cast(_pending);

		// Both are gone with its Strength
		float width = WidthNow;
		float amount = Mathf.InverseLerp(ParticlePower, MostGrowth, PowerPart);

		IsOn = false;
		Strength = 0f;

		if (amount <= 0f || !IsInstanceValid(_parent))
			return;

		Vector2 end = ToGlobal(new Vector2(_length, 0f));

		_parent.AddChild(new Fireflies(GlobalPosition, end, FireflyColor, amount));
		_parent.AddChild(new BeamEmbers(GlobalPosition, end, width, FireflyColor, amount));
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsOn)
			return;

		_timeLeft -= delta;

		if (_timeLeft <= 0.0)
		{
			Stop();
			return;
		}

		float growTime = _gun.Upgrades.HasFlag(Upgrade.QuickStart) ? GrowTime / 2f : GrowTime;

		_pending += Mathf.Lerp(StartDamage, Damage, Strength) * Growth * _power * _gun.Weakness * Rate * (float)delta;

		if (Strength >= 1f)
			_strongFor += (float)delta;

		Strength = Mathf.Min(Strength + (float)delta / growTime, 1f);
		_focusedFor += (float)delta;
		_hitIn -= (float)delta;

		bool hits = _hitIn <= 0f;

		Cast(hits ? _pending : 0f);

		if (!hits)
			return;

		_hitIn += HitInterval;
		_pending = 0f;
	}

	private void Cast(float damage)
	{
		Vector2 from = GlobalPosition;
		Vector2 to = from + Vector2.Right.Rotated(GlobalRotation) * _reach;
		var passed = new Godot.Collections.Array<Rid>();
		bool sweeps = _gun.Upgrades.HasFlag(Upgrade.Sweep);

		_length = _reach;

		for (int i = 0; i < MostInLine; i++)
		{
			var ray = PhysicsRayQueryParameters2D.Create(from, to, _mask, passed);
			var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);

			if (hit.Count == 0)
				return;

			Node2D body = ShieldBubble.GetBody(hit["collider"].As<Node2D>());

			if (damage > 0f)
				ShieldBubble.ShowHit(body, hit["position"].AsVector2(), damage);

			if (damage > 0f)
				Touch(body, damage, i == 0);

			if (!sweeps || body is not Enemy { IsObstacle: false })
			{
				_length = from.DistanceTo(hit["position"].AsVector2());
				return;
			}

			passed.Add(hit["rid"].AsRid());

			// Its shield and its hull are the same enemy
			if (body is CollisionObject2D other)
				passed.Add(other.GetRid());
		}
	}

	private void Touch(Node2D body, float damage, bool isFirst)
	{
		if (isFirst && body != _focused)
		{
			_focused = body;
			_focusedFor = 0f;
		}

		if (body is not IDamageable target)
			return;

		if (TargetEffect != null)
			ClingingEffect.AddTo(body, TargetEffect);

		if (SlowSeconds > 0f && body is ISlowable slowable)
			slowable.Slow(SlowSeconds);

		if (!_dealsDamage)
			return;

		if (body == _focused && _gun.Upgrades.HasFlag(Upgrade.Focus))
			damage *= 1f + FocusFactor * Mathf.Min(_focusedFor / FocusTime, 1f);

		if (body is Enemy { IsBoss: true })
			damage *= BossDamage;

		target.TakeDamage(damage, _gun.Kind, new Attacker(_gun.OwnerId, _gun.ItemId));
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		if (!IsOn || _length <= 0f)
			return;

		var end = new Vector2(_length, 0f);

		DrawLine(Vector2.Zero, end, BeamColor, WidthNow, true);
		DrawCircle(Vector2.Zero, WidthNow / 2f, BeamColor, true, -1f, true);

		if (_length < _reach)
			DrawCircle(end, WidthNow * 0.8f, BeamColor, true, -1f, true);
	}
}
