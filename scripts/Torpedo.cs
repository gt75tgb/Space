using Godot;

// The slow missile of a torpedo bomber. Ignores shields, so it glows brightly
// enough that everyone sees it in time.
public partial class Torpedo : Missile
{
	// Above 1, so that it glows
	private static readonly Color GlowColor = new(3f, 0.9f, 2f);

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		float pulse = 0.5f + 0.5f * Mathf.Sin((float)Run.Time * 9f + Id);

		DrawCircle(Vector2.Zero, 46f, new Color(GlowColor, 0.03f + 0.02f * pulse));
		DrawCircle(Vector2.Zero, 28f, new Color(GlowColor, 0.05f + 0.03f * pulse));
		DrawArc(
			Vector2.Zero,
			34f + 10f * pulse,
			0f,
			Mathf.Tau,
			32,
			new Color(GlowColor, 0.7f),
			3f
		);
	}
}
