using Godot;

// A piece of a lost section of the Ring. Drifts to the inside and stays there, and stops
// the beam until that has burnt it away.
public partial class RingWreck : BreakableRock
{
	// The longest ships need about 430 px to turn around, on both sides of a wreck
	private const float ClosestStop = 960f;
	private const float FurthestStop = 1300f;

	private float _spin;
	private float _stop;

	public override void _Ready()
	{
		base._Ready();

		// The edge of the arena doesn't stop it
		CollisionMask = 0;
	}

	protected override void Arrive()
	{
		_spin = (float)GD.RandRange(-0.12, 0.12);
		_stop = (float)GD.RandRange(ClosestStop, FurthestStop);
	}

	protected override void Move(double delta)
	{
		Rotation += _spin * (float)delta;

		float left = Position.Length() - _stop;

		// Slower and slower. Ships that are in the way are pushed.
		Velocity = -Position.Normalized() * Mathf.Clamp(left * 0.4f, 0f, Speed);
		MoveAndSlide();
	}
}
