using Godot;

// Utility items and shields of ships inside its circle don't recharge.
public partial class Jammer : ApproachingEnemy
{
	protected override bool GunsFightCraft => true;

	// Above 1, so that it glows
	private static readonly Color FieldColor = new(1.9f, 0.5f, 1.6f);

	[Export]
	public float FieldRadius = 450f;

	public bool Reaches(Ship ship)
	{
		return IsAlive && GlobalPosition.DistanceTo(ship.GlobalPosition) < FieldRadius;
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (!IsAlive)
			return;

		// A second ring that keeps running inward
		float wave = 1f - (float)(Run.Time * 0.4 % 1.0);

		DrawCircle(Vector2.Zero, FieldRadius, new Color(FieldColor, 0.035f));
		DrawArc(Vector2.Zero, FieldRadius, 0f, Mathf.Tau, 96, new Color(FieldColor, 0.6f), 4f);
		DrawArc(
			Vector2.Zero,
			FieldRadius * wave,
			0f,
			Mathf.Tau,
			96,
			new Color(FieldColor, 0.2f * wave),
			3f
		);
	}
}
