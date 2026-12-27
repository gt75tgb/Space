using Godot;

// Thin rings that close around an enemy that pulls the others to it
public partial class PullRing : Node2D
{
	private const double Duration = 0.7;
	private const int Rings = 3;

	// Gray, because blue is for shields and violet for wormholes
	private static readonly Color Color = new(0.75f, 0.8f, 0.85f);

	private readonly float _radius;
	private double _age;

	public PullRing(Vector2 place, float radius)
	{
		Position = place;
		ZIndex = -1;
		_radius = radius;
	}

	// Godot creates one of these without arguments when it loads the script
	public PullRing()
	{
	}

	public override void _Process(double delta)
	{
		_age += delta;
		QueueRedraw();

		if (_age >= Duration)
			QueueFree();
	}

	public override void _Draw()
	{
		float part = (float)(_age / Duration);

		for (int i = 0; i < Rings; i++)
		{
			float left = 1f - part - i * 0.18f;

			if (left > 0f)
				DrawArc(Vector2.Zero, _radius * left, 0f, Mathf.Tau, 48, new Color(Color, 0.4f * Mathf.Sin(Mathf.Pi * part)), 1.5f);
		}
	}
}
