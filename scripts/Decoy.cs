using Godot;

// Enemies that are close shoot at this instead of ships. Every machine makes
// its own, so nothing is sent for it.
public partial class Decoy : StaticBody2D
{
	private static readonly Color PulseColor = new(2f, 1.5f, 0.5f);

	public double TimeLeft;

	private double _age;

	public override void _Ready()
	{
		CollisionLayer = Layers.Decoys;
		CollisionMask = 0;
		AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 30f } });
	}

	public override void _PhysicsProcess(double delta)
	{
		_age += delta;
		TimeLeft -= delta;

		if (TimeLeft <= 0.0)
			QueueFree();
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		// Rings that spread out again and again
		float wave = (float)(_age % 1.0);

		DrawCircle(Vector2.Zero, 12f, PulseColor);
		DrawArc(Vector2.Zero, 30f, 0f, Mathf.Tau, 32, new Color(PulseColor, 0.8f), 3f);
		DrawArc(
			Vector2.Zero,
			30f + 90f * wave,
			0f,
			Mathf.Tau,
			48,
			new Color(PulseColor, 0.6f * (1f - wave)),
			3f
		);
	}
}
