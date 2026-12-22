using Godot;

// Thick smoke that a Veil leaves behind. Small weapons can't aim at what is
// inside. Nothing can hit the smoke itself.
public partial class VeilCloud : Enemy
{
	[Export]
	public float Radius = 210f;

	[Export]
	public double Lifetime = 15.0;

	public override bool IsObstacle => true;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = 0;
	}

	public bool Covers(Vector2 point) => GlobalPosition.DistanceTo(point) < Radius;

	protected override void Move(double delta)
	{
		Lifetime -= delta;

		if (Lifetime <= 0.0)
			Run.RemoveEnemy(this);
	}
}
