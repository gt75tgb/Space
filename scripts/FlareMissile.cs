using Godot;

// One of ten tiny missiles that leave a Swarm frigate together, like the flares of a
// plane. It is thrown out to the side, curves forward into its own part of the fan, and
// can only turn a little after that.
public partial class FlareMissile : Missile
{
	// Seconds until the curve is over, and how fast it turns in it
	private const double CurveTime = 1.1;
	private const float CurveTurn = 1.9f;

	// Right after the launch, as a part of its speed
	private const float ThrowSpeed = 1.5f;

	// Host only. Where its part of the fan points, in the way that enemies are turned.
	public float Heading { get; set; }

	// They leave in pairs, and ten sounds would be too many
	protected override bool IsHeard => Id % 4 == 0;

	protected override void Arrive()
	{
		Velocity = Vector2.Up.Rotated(Rotation) * Speed * ThrowSpeed;
	}

	protected override void Steer(double delta)
	{
		if (Age < CurveTime)
			Rotation = Mathf.RotateToward(Rotation, Heading, CurveTurn * (float)delta);
		else
			base.Steer(delta);
	}
}
