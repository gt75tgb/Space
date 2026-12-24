using Godot;

// A fighter or a bomber, about as big as a missile. It only flies where its wing
// wants it, and the wing decides everything else. Both sides have the same ones.
// Its shots are never sent: the host decides what they hit, and every machine
// draws them when it sees that the craft fires.
public partial class WingCraft : Enemy
{
	private const double FireTime = 0.3;
	private const float OutlineWidth = 1.6f;

	private static readonly Color EnemyColor = new(1f, 0.32f, 0.25f);

	// Above 1, so that they glow
	private static readonly Color OwnFlame = new(0.6f, 1.9f, 1.5f, 0.8f);
	private static readonly Color EnemyFlame = new(2.4f, 0.9f, 0.4f, 0.8f);

	// On the side of the party
	[Export]
	public bool IsOwn = false;

	[Export]
	public bool IsBomber = false;

	// Fires a tiny copy of the Laser instead of tracers
	[Export]
	public bool HasLaser = false;

	// To a ship, every time that it flies over one
	[Export]
	public float PassDamage = 20f;

	// To other craft and to missiles, for every hit
	[Export]
	public float CraftDamage = 3f;

	// The player it belongs to, 0 for enemies. Set before it enters the tree.
	public long OwnerId { get; set; }

	// On clients this comes with the snapshots, so it can be null for a moment
	public Wing Wing { get; set; }

	// Host only: what it chases instead of doing what the whole wing does
	public Node2D Prey { get; set; }

	// Host only: seconds until it can fire again
	public double Cooldown { get; set; }

	// Host only: the last thing it has fired at, for its first run on something
	public Node2D LastVictim { get; set; }

	// Clients set this to what the host reports
	public bool IsFiring { get; set; }

	private static AudioStream _launchSound;

	private double _fireLeft;
	private bool _wasFiring;

	public override bool IsFriendly => IsOwn;
	public override bool TakesTurns => false;
	public override bool Leaks => false;
	public override bool HasStatus => false;
	protected override bool HasSmallGuns => false;

	// One arrow is enough for all of them
	public override bool HasArrow => !IsOwn && Wing?.Lead == this;

	public override void _Ready()
	{
		base._Ready();

		// Only shots hit it, and ships fly under it
		CollisionLayer = IsOwn ? Layers.Decoys : Layers.EnemyShields;
		CollisionMask = 0;

		_launchSound ??= GD.Load<AudioStream>("res://audio/fight/gun_drone_bay.wav");
		FightSounds.PlayShot(_launchSound, GlobalPosition, OwnerId);

		if (GetNodeOrNull<Sprite2D>("Sprite2D") is not { } sprite)
			return;

		Sprite2D outline = UiStyle.CreateOutline(
			sprite.Texture,
			IsOwn ? Run.GetPlayerColor(OwnerId) : EnemyColor
		);

		((ShaderMaterial)outline.Material).SetShaderParameter("width", OutlineWidth);
		outline.ShowBehindParent = true;
		sprite.AddChild(outline);
	}

	// Those that didn't come out of a hangar find each other
	protected override void Arrive()
	{
		Wing ??= Run.Wings.Join(this);
	}

	// The wing knows what to do
	protected override Node2D PickTarget() => null;

	protected override void Move(double delta)
	{
		Cooldown -= delta;
		_fireLeft -= delta;
		IsFiring = _fireLeft > 0.0;
		Wing?.Steer(this, delta);
	}

	// Host only. It can't stand still, it only flies faster or slower, and it has to
	// fly curves.
	public void FlyTo(Vector2 goal, float pace, double delta)
	{
		Vector2 way = goal - GlobalPosition;

		if (way.Length() > 3f)
			TurnToward(way, delta);

		Velocity = Vector2.Up.Rotated(Rotation) * pace * SlowFactor;
		GlobalPosition += Velocity * (float)delta;
	}

	// A small flame behind it
	public override void _Draw()
	{
		DrawLine(new Vector2(0f, 8f), new Vector2(0f, 18f), IsOwn ? OwnFlame : EnemyFlame, 2.5f);
	}

	public bool IsFacing(Vector2 place, float tolerance)
	{
		float wanted = GlobalPosition.AngleToPoint(place) + Mathf.Pi / 2f;
		return Mathf.Abs(Mathf.AngleDifference(Rotation, wanted)) < tolerance;
	}

	// Host only
	public void ShowFire() => _fireLeft = FireTime;

	public override void _Process(double delta)
	{
		if (IsFiring && !_wasFiring)
		{
			Run.AddEffect(new CraftShot(this));
			RevealByShot();
		}

		_wasFiring = IsFiring;
	}
}
