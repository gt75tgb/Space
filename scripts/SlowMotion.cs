using Godot;

// The moment after a boss was beaten: everything gets very slow, and then normal again.
// Every machine does it by itself when it hears that the fight is won. Nothing can happen to
// anybody any more then, so it doesn't matter that they aren't slow at the same time.
public partial class SlowMotion : Node
{
	private const float Slowest = 0.16f;

	// In real seconds
	private const double SlowTime = 1.3;
	private const double ReturnTime = 0.9;

	private ulong _start;

	public override void _Ready()
	{
		_start = Time.GetTicksMsec();
		Engine.TimeScale = Slowest;
	}

	// The time that comes in here is slow too, so it looks at the clock
	public override void _Process(double delta)
	{
		double age = (Time.GetTicksMsec() - _start) / 1000.0;

		Engine.TimeScale = Mathf.Lerp(Slowest, 1.0, Mathf.SmoothStep(SlowTime, SlowTime + ReturnTime, age));

		if (age >= SlowTime + ReturnTime)
			QueueFree();
	}

	// Also when the run is left in the middle of it
	public override void _ExitTree() => Engine.TimeScale = 1.0;
}
