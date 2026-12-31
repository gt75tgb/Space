using Godot;

// Flies straight ahead until it jumps away with the rest of the convoy. Getting
// hit makes it hurry for a moment.
public partial class Freighter : Enemy
{
	// It only knows one way
	public override bool CanBeFlown => false;

	// Only has one way to go, so ships can get in its way
	protected override bool AvoidsShips => false;

	private const float PanicSpeed = 1.6f;
	private const double PanicTime = 3.0;
	private const double PanicPause = 12.0;

	// Seconds before the jump in which it glows more and more
	private const float GlowTime = 5f;

	// Above 1, so that it glows
	private static readonly Color GlowColor = new(2.5f, 4f, 6f);

	// Counts down through the panic and the pause after it
	private double _calmIn;

	private Sprite2D _sprite;
	private float _glow;

	public override void _Ready()
	{
		base._Ready();
		_sprite = GetNode<Sprite2D>("Sprite2D");
	}

	protected override void Move(double delta)
	{
		_calmIn -= delta;
		SpeedFactor = _calmIn > PanicPause ? PanicSpeed : 1f;
		Fly(Vector2.Up.Rotated(Rotation) * Speed * SpeedFactor, delta);
	}

	protected override void OnHit()
	{
		if (_calmIn <= 0.0)
			_calmIn = PanicTime + PanicPause;
	}

	// Every machine knows how much time is left
	public override void _Process(double delta)
	{
		float left = Run.Encounter?.TimeLeft ?? -1f;

		_glow = left < 0f ? 0f : 1f - Mathf.Clamp(left / GlowTime, 0f, 1f);
		_sprite.SelfModulate = Colors.White.Lerp(GlowColor, _glow * _glow);
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_glow <= 0f || !IsAlive)
			return;

		// Wide and faint around small and bright
		for (int i = 1; i <= 4; i++)
		{
			DrawCircle(
				Vector2.Zero,
				Size * (0.4f + 0.3f * i) * (0.6f + 0.4f * _glow),
				new Color(GlowColor, 0.05f * _glow)
			);
		}
	}
}
