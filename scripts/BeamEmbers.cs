using Godot;

// What a strong beam falls apart into when it ends: single pixels everywhere it has been, that
// are gone almost at once. The Fireflies are fewer and stay longer.
public partial class BeamEmbers : Node2D
{
	private const float LifeTime = 0.2f;

	// One for so many pixels of the beam, and never more than this
	private const float Gap = 2f;
	private const int Most = 900;

	private const float Speed = 25f;

	private readonly Vector2[] _places;
	private readonly Vector2[] _speeds;
	private readonly Color _color;
	private float _age;

	// The amount is from 0 to 1
	public BeamEmbers(Vector2 from, Vector2 to, float width, Color color, float amount)
	{
		int most = Mathf.Clamp((int)(from.DistanceTo(to) / Gap), 8, Most);
		int count = Mathf.CeilToInt(most * amount);

		if (Settings.HasFewerEffects)
			count /= 3;

		_color = color;
		_places = new Vector2[count];
		_speeds = new Vector2[count];
		ZIndex = 1;

		Vector2 side = (to - from).Normalized().Orthogonal() * width / 2f;

		for (int i = 0; i < count; i++)
		{
			_places[i] = from.Lerp(to, GD.Randf()) + side * (float)GD.RandRange(-1.0, 1.0);
			_speeds[i] = Vector2.FromAngle(GD.Randf() * Mathf.Tau) * Speed * GD.Randf();
		}
	}

	// Godot creates one of these without arguments when it loads the script
	public BeamEmbers()
	{
		_places = new Vector2[0];
		_speeds = new Vector2[0];
	}

	public override void _Process(double delta)
	{
		_age += (float)delta;

		if (_age >= LifeTime)
		{
			QueueFree();
			return;
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		float left = Mathf.Max(1f - _age / LifeTime, 0f);
		var color = new Color(_color, left * left);

		// One pixel of the screen, however far away the camera is
		Vector2 size = Vector2.One / GetGlobalTransformWithCanvas().Scale;

		for (int i = 0; i < _places.Length; i++)
			DrawRect(new Rect2(_places[i] + _speeds[i] * _age, size), color);
	}
}
