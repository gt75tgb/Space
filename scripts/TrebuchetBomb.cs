using Godot;

// A bomb that a Trebuchet throws through a hole. First there is only a circle where it is
// going to be. Then the hole opens there with the bomb in it, and it can be shot until it
// explodes. Every machine counts by itself.
public partial class TrebuchetBomb : Missile
{
	// As long as the Trebuchet aims and throws, and then how long the hole is open
	public const double MarkTime = 3.0;
	public const double HoleTime = 1.5;

	private const float HoleRadius = 46f;
	private const float FirstSize = 0.3f;

	private static readonly Color WarningColor = new(2.2f, 0.45f, 0.3f);
	private static readonly Color HoleColor = new(0.02f, 0f, 0.05f);
	private static readonly Color RimColor = new(0.62f, 0.32f, 1.7f);

	private double _age;
	private uint _layer;
	private Sprite2D _sprite;
	private Vector2 _size;

	// Out of the hole, so that it can be hit
	public bool IsHere { get; private set; }

	public override bool IsCloaked => !IsHere;
	public override bool LeavesWake => false;
	public override bool HasStatus => false;
	protected override bool IsHeard => false;
	protected override bool IsShut => !IsHere;

	public override void _Ready()
	{
		base._Ready();

		_layer = CollisionLayer;
		CollisionLayer = 0;
		_sprite = GetNode<Sprite2D>("Sprite2D");
		_size = _sprite.Scale;
		_sprite.Visible = false;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!Run.IsPaused)
		{
			_age += delta;

			if (!IsHere && _age >= MarkTime)
				ComeOut();
		}

		base._PhysicsProcess(delta);
	}

	private void ComeOut()
	{
		IsHere = true;
		CollisionLayer = _layer;
		_sprite.Visible = true;
		FightSounds.Play(FightSound.Rift, GlobalPosition, 4f);
	}

	// It lies still, and nothing else than the time sets it off
	protected override void Move(double delta)
	{
		if (_age >= MarkTime + HoleTime)
			Run.DetonateEnemy(this, ExplosionRadius, Damage, Layers.HitByBlasts, false, DamageKind.Normal, new Attacker(0, LaunchedBy));
	}

	// Nothing breaks apart when it never came
	public override void _ExitTree()
	{
		if (IsHere)
			base._ExitTree();
	}

	public override void _Process(double delta)
	{
		float open = Mathf.Clamp((float)((_age - MarkTime) / 0.35), 0f, 1f);

		_sprite.Scale = _size * Mathf.Lerp(FirstSize, 1f, open);
		QueueRedraw();
	}

	public override void _Draw()
	{
		float closer = Mathf.Clamp((float)(_age / (MarkTime + HoleTime)), 0f, 1f);

		DrawCircle(Vector2.Zero, ExplosionRadius, new Color(WarningColor, 0.015f + 0.035f * closer));
		DrawArc(Vector2.Zero, ExplosionRadius, 0f, Mathf.Tau, 64, WarningColor, 3f, true);
		DrawArc(Vector2.Zero, ExplosionRadius * (1f - closer), 0f, Mathf.Tau, 48, WarningColor, 2f, true);

		if (!IsHere)
			return;

		float grown = Mathf.Clamp((float)((_age - MarkTime) / 0.25), 0f, 1f);
		float radius = HoleRadius * grown * (1f + 0.05f * Mathf.Sin((float)_age * 21f));

		DrawCircle(Vector2.Zero, radius, new Color(RimColor, 0.35f));
		DrawCircle(Vector2.Zero, radius * 0.86f, HoleColor);
		DrawArc(Vector2.Zero, radius * 0.88f, 0f, Mathf.Tau, 40, RimColor, 3f, true);
	}
}
