using Godot;

// A grate in the floor that blows out coolant for a few seconds now and then.
// Inside the cloud the rules of a nebula count. It depends only on the time of the
// fight, so every machine shows the same and nothing is sent.
public partial class CoolantVent : Node2D
{
	private const double Period = 15.0;
	private const double BlowTime = 6.0;

	public const float Radius = 290f;

	private static readonly Color GrateColor = new(0.16f, 0.17f, 0.19f);
	private static readonly Color SlotColor = new(0.05f, 0.05f, 0.06f);
	private static readonly Color CoolColor = new(0.75f, 0.95f, 1.15f);

	private Run _run;
	private double _offset;
	private CpuParticles2D _cloud;
	private bool _wasBlowing;

	public void Setup(Run run, Vector2 position, double offset)
	{
		_run = run;
		Position = position;
		_offset = offset;
	}

	private bool IsBlowing => (_run.Time + _offset) % Period < BlowTime;

	public bool Covers(Vector2 point) => IsBlowing && GlobalPosition.DistanceTo(point) < Radius;

	public override void _Ready()
	{
		_cloud = Effects.Load("res://weapons/effects/smoke_cloud.tscn").Instantiate<CpuParticles2D>();
		_cloud.EmissionSphereRadius = Radius * 0.7f;
		_cloud.Emitting = false;
		_cloud.Modulate = CoolColor;
		AddChild(_cloud);
	}

	public override void _Process(double delta)
	{
		bool isBlowing = !_run.IsPaused && IsBlowing;

		_cloud.Emitting = isBlowing;

		if (isBlowing && !_wasBlowing)
			FightSounds.Play(FightSound.Hiss, GlobalPosition);

		_wasBlowing = isBlowing;
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(-60f, -60f, 120f, 120f), GrateColor);

		for (int i = 0; i < 5; i++)
			DrawRect(new Rect2(-48f, -48f + i * 20f, 96f, 10f), SlotColor);
	}
}
