using Godot;

// A short bright line from one enemy to the next, for damage that goes on
public partial class Streak : Node2D
{
	private const double Duration = 0.35;

	private static readonly Color Color = new(2.2f, 1.1f, 0.5f);

	private readonly Vector2 _way;
	private double _age;

	public Streak(Vector2 from, Vector2 to)
	{
		Position = from;
		ZIndex = 1;
		_way = to - from;
	}

	// Godot creates one of these without arguments when it loads the script
	public Streak()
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

		// The front is there right away, and the end follows it
		DrawLine(_way * part * part, _way, new Color(Color, 0.35f * (1f - part)), 9f);
		DrawLine(_way * part * part, _way, new Color(Color, 1f - part), 2.5f);
	}
}
