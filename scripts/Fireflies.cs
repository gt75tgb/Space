using Godot;

// Tiny lights that are left where a beam has been. They wander around for a moment and
// fade away.
public partial class Fireflies : Node2D
{
	private const float LifeTime = 0.4f;

	// One for so many pixels of the beam, and never more than this
	private const float Gap = 6f;
	private const int Most = 260;

	private const float Side = 5f;
	private const float SlowSpeed = 18f;
	private const float FastSpeed = 60f;

	private struct Light
	{
		public Vector2 Place;
		public float Angle;
		public float Turn;
		public float Speed;
		public float Size;
		public float Phase;
	}

	private readonly Light[] _lights;
	private readonly Color _color;
	private float _age;

	// The amount is from 0 to 1
	public Fireflies(Vector2 from, Vector2 to, Color color, float amount)
	{
		_color = color;

		int most = Mathf.Clamp((int)(from.DistanceTo(to) / Gap), 8, Most);
		_lights = new Light[Mathf.CeilToInt(most * amount)];
		ZIndex = 1;

		Vector2 side = (to - from).Normalized().Orthogonal();

		for (int i = 0; i < _lights.Length; i++)
		{
			_lights[i] = new Light
			{
				Place = from.Lerp(to, GD.Randf()) + side * (float)GD.RandRange(-Side, Side),
				Angle = GD.Randf() * Mathf.Tau,
				Turn = (float)GD.RandRange(-14.0, 14.0),
				Speed = (float)GD.RandRange(SlowSpeed, FastSpeed),
				Size = (float)GD.RandRange(0.9, 2.1),
				Phase = GD.Randf() * Mathf.Tau
			};
		}
	}

	// Godot creates one of these without arguments when it loads the script
	public Fireflies()
	{
		_lights = new Light[0];
	}

	public override void _Process(double delta)
	{
		_age += (float)delta;

		if (_age >= LifeTime)
		{
			QueueFree();
			return;
		}

		for (int i = 0; i < _lights.Length; i++)
		{
			ref Light light = ref _lights[i];

			// They never fly straight, and change their mind all the time
			light.Angle += light.Turn * Mathf.Cos(_age * 16f + light.Phase) * (float)delta;
			light.Place += Vector2.FromAngle(light.Angle) * light.Speed * (float)delta;
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		float left = 1f - _age / LifeTime;

		foreach (Light light in _lights)
		{
			float shine = left * (0.7f + 0.3f * Mathf.Sin(_age * 30f + light.Phase));
			DrawCircle(light.Place, light.Size, new Color(_color, shine));
		}
	}
}
