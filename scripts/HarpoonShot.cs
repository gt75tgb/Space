using System.Linq;
using Godot;

// Pulls a small enemy toward the ship that fired it. A Bulwark is too heavy for
// that, so it only gets turned around.
public partial class HarpoonShot : Bullet
{
	private const float PullSpeed = 260f;
	private const double PullTime = 2.2;

	private static readonly Color CableColor = new(0.75f, 0.7f, 0.62f, 0.8f);

	private Ship _ship;

	public override void _Ready()
	{
		base._Ready();
		_ship = (GetTree().CurrentScene as Run)?.Ships
			.FirstOrDefault(ship => ship.OwnerId == OwnerId);
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	protected override void OnBodyEntered(Node2D body)
	{
		Node2D hit = ShieldBubble.GetBody(body);

		base.OnBodyEntered(body);

		if (!DealsDamage || !IsInstanceValid(_ship))
			return;

		if (hit is BulwarkPlate plate)
			plate.Bulwark.Rotation += Mathf.Pi;
		else if (hit is Bulwark bulwark)
			bulwark.Rotation += Mathf.Pi;
		else if (hit is Enemy enemy)
			enemy.Pull(_ship, ItemId, PullSpeed, PullTime);
	}

	public override void _Draw()
	{
		if (IsInstanceValid(_ship))
			DrawLine(Vector2.Zero, ToLocal(_ship.GlobalPosition), CableColor, 2f);
	}
}
