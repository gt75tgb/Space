using Godot;

// For a while, the shield of one ship also protects another one. Every machine
// shows its own, the host uses it when the other ship is hit.
public partial class ShieldLink : Node2D
{
	// Above 1, so that it glows
	private static readonly Color LinkColor = new(0.5f, 1.3f, 2.3f);

	public Ship From;
	public Ship To;
	public double TimeLeft;

	public bool IsActive => TimeLeft > 0.0 && AreShipsThere && From.Shield?.IsUp == true;

	private bool AreShipsThere => IsInstanceValid(From) && IsInstanceValid(To);

	public override void _Ready()
	{
		ZIndex = 1;
		To.Link = this;
	}

	public override void _PhysicsProcess(double delta)
	{
		TimeLeft -= delta;

		if (TimeLeft <= 0.0 || !AreShipsThere)
			QueueFree();
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (!AreShipsThere)
			return;

		// Faint while the shield behind it is empty
		float strength = IsActive ? 1f : 0.25f;
		Vector2 from = ToLocal(From.GlobalPosition);
		Vector2 to = ToLocal(To.GlobalPosition);

		DrawLine(from, to, new Color(LinkColor, 0.2f * strength), 16f);
		DrawLine(from, to, new Color(LinkColor, 0.8f * strength), 3f);
		DrawArc(to, 175f, 0f, Mathf.Tau, 64, new Color(LinkColor, 0.5f * strength), 4f);
	}
}
