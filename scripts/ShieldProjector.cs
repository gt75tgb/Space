using System.Collections.Generic;
using Godot;

// The extra shield of the directed shield item. It sits on the ship like a gun
// mount, so it turns toward the mouse and is sent to everyone the same way.
public partial class ShieldProjector : GunMountScript
{
	// A bit faster than guns, which turn at 1
	private const float TurnSpeed = 1.3f;

	// How far around the ship it reaches, in radians
	private const float ArcAngle = 1.75f;

	private const float Thickness = 14f;
	private const int ArcPieces = 12;

	// Seconds that a hit can be seen
	private const float FlashTime = 0.3f;

	// Above 1, so that it glows
	private static readonly Color ShieldColor = new(0.6f, 1.7f, 2f);

	// How much it can still stop. Clients get this from the host.
	public float Charge { get; set; }

	public bool IsUp => Charge > 0f && _timeLeft > 0.0;

	// Seconds that it sends shots back
	private double _reflectLeft;
	public bool Reflects => IsUp && _reflectLeft > 0.0;

	// The item that lets it send shots back
	public int ReflectorId;

	private readonly float _radius;
	private readonly ShieldBarrier _barrier;
	private float _fullCharge = 1f;
	private double _timeLeft;
	private float _lastCharge;
	private float _flash;

	// Waves run along it from where it was hit, to both sides
	private const int MostWaves = 6;
	private const int WavePieces = 48;
	private const float WaveTime = 0.6f;
	private const float WaveWay = 1.3f;
	private const float WaveWidth = 0.07f;
	private const float WaveHeight = 16f;
	private const float FaintWave = 0.15f;

	// Brighter than the shield, or nobody could see them on it
	private static readonly Color WaveColor = new(2f, 2.8f, 3f);
	private const float ShareTime = 0.1f;

	private readonly List<(float Angle, float Strength, float Age)> _waves = new();
	private readonly Vector2[] _wavePoints = new Vector2[WavePieces + 1];
	private readonly Color[] _waveColors = new Color[WavePieces + 1];

	public ShieldProjector(float radius)
	{
		_radius = radius;
		RotationSpeed = TurnSpeed;

		// No real mount has this, so nothing can be equipped on it
		MountId = -1;
		ZIndex = 1;

		_barrier = new ShieldBarrier { Projector = this, CollisionMask = 0, SyncToPhysics = false };
		_barrier.AddChild(new CollisionPolygon2D { Polygon = CreateArc() });
		_barrier.CollisionLayer = 0;
		AddChild(_barrier);
	}

	// Godot creates one of these without arguments when it loads the script
	public ShieldProjector()
	{
	}

	// A broken one comes back with this part of its charge
	private const float ReturnsAt = 0.3f;

	private bool _staysUp;
	private float _chargePerSecond;
	private float _rebuilt;

	// For ships that have one built in. Called on every machine.
	public void KeepUp(float charge, float chargePerSecond)
	{
		_staysUp = true;
		_fullCharge = charge;
		_lastCharge = charge;
		_chargePerSecond = chargePerSecond;
		_timeLeft = double.PositiveInfinity;
		Charge = charge;
	}

	// Host only, called every tick
	public void Recharge(double delta)
	{
		if (!_staysUp)
			return;

		if (Charge > 0f)
		{
			// Never takes away what an item has added
			if (Charge < _fullCharge)
				Charge = Mathf.Min(Charge + _chargePerSecond * (float)delta, _fullCharge);

			return;
		}

		_rebuilt += _chargePerSecond * (float)delta;

		if (_rebuilt < _fullCharge * ReturnsAt)
			return;

		Charge = _rebuilt;
		_rebuilt = 0f;
	}

	// Called on every machine
	public void Raise(float charge, double seconds, bool reflects)
	{
		_reflectLeft = reflects ? seconds : 0.0;

		if (_staysUp)
		{
			Charge += charge;
			_lastCharge = Charge;
			return;
		}

		_fullCharge = charge;
		_lastCharge = charge;
		_timeLeft = seconds;
		Charge = charge;
	}

	// Called on every machine, see ShieldBubble.ShowHit
	public void ShowHit(Vector2 from, float damage)
	{
		// Fast guns and beams would cover all of it otherwise
		if (!IsUp || (_waves.Count > 0 && _waves[^1].Age < ShareTime))
			return;

		if (_waves.Count == MostWaves)
			_waves.RemoveAt(0);

		_waves.Add((Vector2.Up.AngleTo(ToLocal(from)), ShieldWaves.GetStrength(damage / _fullCharge), 0f));
	}

	// The way that a shot flies after it has hit this from outside
	public float Reflect(Vector2 place, float rotation)
	{
		Vector2 normal = (place - GlobalPosition).Normalized();
		return Vector2.FromAngle(rotation).Bounce(normal).Angle();
	}

	// Who it belongs to
	public long OwnerId => GetParent<Ship>().OwnerId;

	// Whether something there is in front of it
	public bool Covers(Vector2 point)
	{
		float direction = GlobalPosition.AngleToPoint(point) + Mathf.Pi / 2f;

		return IsUp &&
			GlobalPosition.DistanceTo(point) > _radius * 0.9f &&
			Mathf.Abs(Mathf.AngleDifference(GlobalRotation, direction)) < ArcAngle / 2f;
	}

	// The outer edge one way and the inner edge back
	private Vector2[] CreateArc()
	{
		var points = new Vector2[(ArcPieces + 1) * 2];

		for (int i = 0; i <= ArcPieces; i++)
		{
			float angle = ArcAngle * ((float)i / ArcPieces - 0.5f);
			Vector2 direction = Vector2.Up.Rotated(angle);

			points[i] = direction * (_radius + Thickness);
			points[^(i + 1)] = direction * _radius;
		}

		return points;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_barrier == null)
			return;

		_timeLeft -= delta;
		_reflectLeft -= delta;
		_barrier.CollisionLayer = IsUp ? Layers.PlayerShields : 0;
	}

	public override void _Process(double delta)
	{
		if (Charge < _lastCharge - 0.01f)
			_flash = 1f;

		_lastCharge = Charge;
		_flash = Mathf.Max(_flash - (float)delta / FlashTime, 0f);

		for (int i = _waves.Count - 1; i >= 0; i--)
		{
			_waves[i] = _waves[i] with { Age = _waves[i].Age + (float)delta };

			if (_waves[i].Age >= WaveTime)
				_waves.RemoveAt(i);
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		if (!IsUp)
			return;

		float strength = 0.35f + 0.45f * Mathf.Min(Charge / _fullCharge, 1f);

		// Wide and faint around thin and bright
		DrawLayer(Thickness * 2.5f, 0.12f + 0.3f * _flash);
		DrawLayer(Thickness * (Reflects ? 0.9f : 0.5f), strength + 0.2f * _flash);
		DrawWaves();
	}

	// A line on top of it that bulges where the waves are
	private void DrawWaves()
	{
		if (_waves.Count == 0)
			return;

		for (int i = 0; i <= WavePieces; i++)
		{
			float angle = ArcAngle * ((float)i / WavePieces - 0.5f);
			float height = 0f;

			foreach (var (middle, strength, age) in _waves)
			{
				float left = 1f - age / WaveTime;
				float from = (Mathf.Abs(angle - middle) - WaveWay * (1f - left * left)) / WaveWidth;

				height += Mathf.Exp(-from * from) * left *
					Mathf.Lerp(FaintWave, 0.5f + 0.5f * strength, ShieldWaves.GetBigness(strength));
			}

			height = Mathf.Min(height, 1f);
			_wavePoints[i] = Vector2.Up.Rotated(angle) * (_radius + Thickness / 2f + WaveHeight * height);
			_waveColors[i] = new Color(WaveColor, height);
		}

		DrawPolylineColors(_wavePoints, _waveColors, 4f);
	}

	private void DrawLayer(float width, float alpha)
	{
		DrawArc(
			Vector2.Zero,
			_radius + Thickness / 2f,
			-Mathf.Pi / 2f - ArcAngle / 2f,
			-Mathf.Pi / 2f + ArcAngle / 2f,
			32,
			new Color(ShieldColor, alpha),
			width
		);
	}
}
