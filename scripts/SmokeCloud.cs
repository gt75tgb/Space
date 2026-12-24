using Godot;

// A cloud around the ship that made it. Inside, the rules of a nebula count.
public partial class SmokeCloud : Node2D
{
	// The smoke needs a moment to get thin
	private const double FadeTime = 2.5;

	public float Radius { get; set; } = 330f;
	public double TimeLeft { get; set; } = 8.0;
	public Color Color { get; set; } = Colors.White;

	// Host only, with its option: small enemies in it can't fire
	public Run ChokesEnemiesOf { get; set; }
	private const double ChokeTime = 0.3;

	private CpuParticles2D _smoke;

	public bool Covers(Vector2 point)
	{
		return TimeLeft > 0.0 && GlobalPosition.DistanceTo(point) < Radius;
	}

	public override void _Ready()
	{
		_smoke = Effects.Load("res://weapons/effects/smoke_cloud.tscn")
			.Instantiate<CpuParticles2D>();
		_smoke.EmissionSphereRadius = Radius * 0.75f;
		_smoke.Modulate = Color;
		AddChild(_smoke);
	}

	public override void _PhysicsProcess(double delta)
	{
		TimeLeft -= delta;

		if (TimeLeft <= 0.0)
			_smoke.Emitting = false;

		if (TimeLeft > 0.0 && ChokesEnemiesOf != null)
		{
			foreach (Enemy enemy in ChokesEnemiesOf.Enemies)
			{
				if (!enemy.IsFriendly && Covers(enemy.GlobalPosition))
					enemy.Silence(ChokeTime);
			}
		}

		if (TimeLeft < -FadeTime)
			QueueFree();
	}
}
