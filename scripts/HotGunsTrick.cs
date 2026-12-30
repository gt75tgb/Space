using Godot;

// Takes less damage until its guns are hot. Then they cool for a moment, and until that is
// over it can't fire and takes a lot more. The state is how hot they are, or that they cool.
public class HotGunsTrick : Trick
{
	private const double HotAfter = 6.0;
	private const double CoolTime = 3.0;

	private const float HotFactor = 0.7f;
	private const float CoolFactor = 1.6f;

	// It counts as firing for this long after a shot. Without that it only gets warm half as
	// fast, so that nobody has to wait forever.
	private const double FiresFor = 1.2;
	private const double IdleSpeed = 0.5;

	private const int Steps = 6;
	private const int Cools = Steps;

	private const int Clouds = 10;
	private static readonly Color SteamColor = new(1.2f, 1.25f, 1.35f);

	private double _heat;
	private double _firesFor;
	private double _coolLeft;

	// On every machine
	private bool IsCooling => State == Cools;

	public override bool MayFire => _coolLeft <= 0.0;

	public override float GetFactor(DamageKind kind) => _coolLeft > 0.0 ? CoolFactor : HotFactor;

	public override void OnFired() => _firesFor = FiresFor;

	public override void Tick(double delta)
	{
		if (_coolLeft > 0.0)
		{
			_coolLeft -= delta;

			if (_coolLeft <= 0.0)
				SetState(0);

			return;
		}

		_firesFor -= delta;
		_heat += _firesFor > 0.0 ? delta : delta * IdleSpeed;

		if (_heat < HotAfter)
		{
			SetState((int)(_heat / HotAfter * Steps));
			return;
		}

		_heat = 0.0;
		_coolLeft = CoolTime;
		SetState(Cools);
	}

	// A ring that fills up, and then steam
	public override void Draw(EnemyStatus canvas)
	{
		float reach = Enemy.Size * 1.2f;

		if (!IsCooling)
		{
			canvas.DrawArc(Vector2.Zero, reach, 0f, Mathf.Tau, 40, new Color(SignColor, 0.12f), 3f);

			if (State > 0)
				canvas.DrawArc(Vector2.Zero, reach, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * State / Steps, 40, new Color(SignColor, 0.8f), 3f);

			return;
		}

		for (int i = 0; i < Clouds; i++)
		{
			float age = Mathf.PosMod((float)Run.Time * 0.9f + i / (float)Clouds, 1f);
			Vector2 place = Vector2.FromAngle(i * 2.4f) * Enemy.Size * (0.35f + 0.9f * age);

			float size = Enemy.Size * (0.2f + 0.4f * age);

			// Soft at the edge
			for (int ring = 1; ring <= 3; ring++)
				canvas.DrawCircle(place, size * ring / 3f, new Color(SteamColor, 0.2f * (1f - age)));
		}
	}
}
