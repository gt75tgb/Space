using Godot;

// The slowly moving stars behind every menu.
public partial class Backdrop : Control
{
	private const int StarCount = 170;

	// Pixels per second of the closest stars. Dim ones are further away.
	private const float Drift = 7f;

	private readonly (Vector2 Place, float Light)[] _stars = new (Vector2, float)[StarCount];
	private float _time;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;

		for (int i = 0; i < StarCount; i++)
			_stars[i] = (new Vector2(GD.Randf(), GD.Randf()), GD.Randf());
	}

	public override void _Process(double delta)
	{
		_time += (float)delta;

		if (IsVisibleInTree())
			QueueRedraw();
	}

	// Every sector looks a bit different
	public static Color Tint { get; set; } = new(0.75f, 0.87f, 1f);

	public override void _Draw()
	{
		foreach (var (place, light) in _stars)
		{
			float x = Mathf.PosMod(place.X * Size.X - _time * Drift * (0.2f + light), Size.X);

			DrawCircle(
				new Vector2(x, place.Y * Size.Y),
				0.6f + 1.1f * light,
				new Color(Tint, 0.1f + 0.42f * light)
			);
		}
	}
}
