using Godot;

// Stands still, and small craft come out of it as long as it is there.
public partial class JumpGate : Enemy
{
	private static readonly Color GateColor = new(0.5f, 1.3f, 2.4f);

	private float _turn;

	public override bool TakesTurns => false;
	protected override bool HasSmallGuns => false;

	public override void _Process(double delta)
	{
		_turn += (float)delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		float pulse = 0.5f + 0.5f * Mathf.Sin(_turn * 3f);

		DrawCircle(Vector2.Zero, 56f, new Color(GateColor, 0.10f + 0.06f * pulse));

		for (int i = 0; i < 3; i++)
		{
			float from = _turn * (0.8f + 0.3f * i) + i * 2f;
			DrawArc(Vector2.Zero, 50f - i * 13f, from, from + 2.4f, 20, new Color(GateColor, 0.75f), 3f);
		}
	}
}
