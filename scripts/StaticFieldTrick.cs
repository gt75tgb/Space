using Godot;

// Ships close to it only get half of their power back.
public class StaticFieldTrick : Trick
{
	private const float Range = 380f;
	private const float Part = 0.5f;
	private const double Holds = 0.2;

	private const int Bolts = 5;

	public override void Tick(double delta)
	{
		foreach (Ship ship in Run.Ships)
		{
			if (GetDistance(ship) < Range)
				ship.SlowPower(Part, Holds);
		}
	}

	public override void Draw(EnemyStatus canvas)
	{
		canvas.DrawCircle(Vector2.Zero, Range, new Color(SignColor, 0.012f));
		canvas.DrawArc(Vector2.Zero, Range, 0f, Mathf.Tau, 96, new Color(SignColor, 0.3f), 2f);

		// Short pieces of it that run around
		for (int i = 0; i < Bolts; i++)
		{
			float start = (float)Run.Time * 0.35f + i * Mathf.Tau / Bolts;
			canvas.DrawArc(Vector2.Zero, Range, start, start + 0.22f, 8, new Color(SignColor, 0.75f), 4f);
		}
	}
}
