using Godot;

// The look of a wormhole, the same on every machine. The host decides what comes
// out of it, see WormholeSurprise.
public partial class Wormhole : Node2D
{
	private const double OpenTime = 2.8;
	private const double CloseTime = 0.45;

	// How much bigger it is than what comes out of it
	private const float SizeFactor = 2.9f;
	private const float SmallestRadius = 170f;

	private const int Sparks = 46;

	private static readonly Color Violet = new(0.62f, 0.25f, 1f);
	private static readonly Color SparkColor = new(1.6f, 0.7f, 2.6f);

	// Both set before it enters the tree
	public float EnemySize { get; set; } = 100f;
	public double Duration { get; set; } = 5.0;

	private ShaderMaterial _material;
	private ColorRect _hole;
	private PointLight2D _light;
	private float _radius;
	private double _age;
	private bool _hasClosed;

	// Angle, distance and speed of every spark that spins into it
	private readonly Vector3[] _sparks = new Vector3[Sparks];

	public override void _Ready()
	{
		_radius = Mathf.Max(EnemySize * SizeFactor, SmallestRadius);
		ZIndex = -1;

		_material = new ShaderMaterial
		{
			Shader = GD.Load<Shader>("res://weapons/effects/wormhole.gdshader")
		};
		_material.SetShaderParameter("bends", Settings.HasFewerEffects ? 0f : 1f);

		_hole = new ColorRect
		{
			Size = Vector2.One * _radius * 2f,
			Position = -Vector2.One * _radius,
			Material = _material,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		AddChild(_hole);

		var texture = GD.Load<Texture2D>("res://weapons/effects/light.tres");

		_light = new PointLight2D
		{
			Texture = texture,
			TextureScale = _radius * 5f / texture.GetWidth(),
			Color = Violet,
			Energy = 0f
		};
		AddChild(_light);

		for (int i = 0; i < Sparks; i++)
			_sparks[i] = NewSpark((float)GD.RandRange(0.3, 1.0));

		FightSounds.Play(FightSound.Wormhole, GlobalPosition, 3f);
		FightSounds.PlayWarning(FightSound.WarnWormhole);
		Show(0f);
	}

	private Vector3 NewSpark(float distance)
	{
		return new Vector3(
			GD.Randf() * Mathf.Tau,
			_radius * distance * 1.1f,
			(float)GD.RandRange(0.7, 1.5)
		);
	}

	public override void _Process(double delta)
	{
		_age += delta;

		double left = Duration - _age;

		if (left <= 0.0)
		{
			QueueFree();
			return;
		}

		if (left <= CloseTime && !_hasClosed)
		{
			_hasClosed = true;
			FightSounds.Play(FightSound.WormholeClose, GlobalPosition, 2f);
		}

		// Grows slowly at first, and falls shut all at once
		float open = (float)Mathf.Clamp(_age / OpenTime, 0.0, 1.0);

		open = open * open * (3f - 2f * open);
		Show(open * (float)Mathf.Clamp(left / CloseTime, 0.0, 1.0));
		MoveSparks((float)delta);
		QueueRedraw();
	}

	private void Show(float open)
	{
		_material.SetShaderParameter("open", open);
		_light.Energy = 3.2f * VisualStyle.LightFactor * open * (0.9f + 0.1f * Mathf.Sin((float)_age * 21f));
	}

	private void MoveSparks(float delta)
	{
		for (int i = 0; i < Sparks; i++)
		{
			Vector3 spark = _sparks[i];

			// Faster the closer it gets
			float closer = 1f - spark.Y / (_radius * 1.2f);

			spark.X += spark.Z * (1.4f + 5f * closer) * delta;
			spark.Y -= spark.Z * (40f + 190f * closer) * delta;
			_sparks[i] = spark.Y < _radius * 0.3f ? NewSpark(1f) : spark;
		}
	}

	public override void _Draw()
	{
		float strength = (float)Mathf.Clamp(_age / OpenTime, 0.0, 1.0);

		foreach (Vector3 spark in _sparks)
		{
			Vector2 place = Vector2.FromAngle(spark.X) * spark.Y;
			Vector2 tail = Vector2.FromAngle(spark.X - 0.09f) * (spark.Y + 5f);

			DrawLine(tail, place, new Color(SparkColor, 0.8f * strength), 2f);
		}
	}
}
