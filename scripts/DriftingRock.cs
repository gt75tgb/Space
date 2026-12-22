using Godot;

// Floats around one place while it turns. Where it is depends only on the
// time of the run, so nothing is sent for it.
public partial class DriftingRock : AnimatableBody2D
{
	// How far it moves from its place, and how many seconds one round takes
	[Export]
	public float Distance = 45f;

	[Export]
	public float RoundTime = 40f;

	// Radians per second
	[Export]
	public float Spin = 0.05f;

	private Run _run;
	private float _phase;
	private Vector2 _center;
	private float _startRotation;

	// Phase is from 0 to 1, so that they don't all move the same way
	public void Setup(Run run, float phase)
	{
		_run = run;
		_phase = phase;
		_center = Position;
		_startRotation = Rotation;
		SyncToPhysics = false;
	}

	public override void _PhysicsProcess(double delta)
	{
		double round = _run.Time / RoundTime + _phase;
		float direction = _phase < 0.5f ? 1f : -1f;

		Position = _center +
			Vector2.FromAngle((float)(round % 1.0) * Mathf.Tau * direction) * Distance;
		Rotation = _startRotation + (float)(_run.Time * Spin % Mathf.Tau) * direction;
	}
}
