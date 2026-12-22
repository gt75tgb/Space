using Godot;

// The ship that the party escorts. Flies straight ahead, and enemies want it.
public partial class Transport : Enemy
{
	public override bool IsFriendly => true;
	public override bool IsTarget => true;

	protected override bool AvoidsShips => false;

	// On the other side of the arena
	public bool HasArrived { get; private set; }

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Players;
	}

	protected override void Move(double delta)
	{
		Vector2 ahead = Vector2.Up.Rotated(Rotation);

		Fly(ahead * Speed, delta);
		HasArrived |= GlobalPosition.Dot(ahead) > Run.Encounter.ArenaSize.X / 2f - Size;
	}
}
