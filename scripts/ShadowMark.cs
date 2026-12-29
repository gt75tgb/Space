using Godot;

// What a Sundial throws: nothing flies there. A circle appears where the shot points, and
// bursts after a while.
public partial class ShadowMark : MortarShell
{
	private static readonly Color MarkColor = new(2.2f, 0.45f, 0.3f);
	private static readonly Color FloorColor = new(0.8f, 0.12f, 0.08f);

	private const float HandWidth = 3f;

	[Export]
	public float WaitTime = 2f;

	private float _age;

	public override void _Ready()
	{
		Position += Vector2.Right.Rotated(Rotation) * Distance;
		Rotation = 0f;
		base._Ready();
	}

	public override void _PhysicsProcess(double delta)
	{
		_age += (float)delta;
		QueueRedraw();

		if (_age >= WaitTime)
			Burst();
	}

	// A dial whose hand goes around once
	public override void _Draw()
	{
		float part = Mathf.Clamp(_age / WaitTime, 0f, 1f);

		DrawCircle(Vector2.Zero, ExplosionRadius, new Color(FloorColor, 0.06f + 0.12f * part));
		DrawArc(Vector2.Zero, ExplosionRadius, 0f, Mathf.Tau, 48, MarkColor, 3f, true);
		DrawArc(Vector2.Zero, ExplosionRadius * 0.9f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * part, 48, new Color(MarkColor, 0.7f), 2f, true);
		DrawLine(
			Vector2.Zero,
			Vector2.FromAngle(-Mathf.Pi / 2f + Mathf.Tau * part) * ExplosionRadius * 0.85f,
			MarkColor,
			HandWidth,
			true
		);
	}
}
