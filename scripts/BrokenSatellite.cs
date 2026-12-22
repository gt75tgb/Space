using Godot;

// Full of old electronics. Whoever shoots it makes small weapons useless for a
// while, for both sides.
public partial class BrokenSatellite : Enemy
{
	private const float Seconds = 10f;

	private static readonly Color FlashColor = new(0.6f, 1.4f, 2.2f);

	public override bool IsObstacle => true;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Obstacles;
	}

	public override void OnDestroyed()
	{
		Run.Interfere(Seconds);
		Run.Flash(Position, 420f, FlashColor, BlastKind.Silent);
		Run.Say("Interference! Small weapons miss for 10 seconds", false);
	}
}
