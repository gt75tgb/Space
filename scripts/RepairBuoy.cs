using System.Linq;
using Godot;

// Repairs the first damaged ship that gets here.
public partial class RepairBuoy : Enemy
{
	private const float Reach = 190f;
	private const float Amount = 15f;

	private static readonly Color RingColor = new(0.5f, 1.8f, 0.8f);

	public override bool IsObstacle => true;
	public override bool Leaks => false;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = 0;
	}

	public override void _Process(double delta) => QueueRedraw();

	protected override void Move(double delta)
	{
		Ship ship = Run.Ships.FirstOrDefault(other =>
			other.Position.DistanceTo(Position) < Reach &&
			Run.GetHullShare(other.OwnerId) < 1f);

		if (ship != null)
			GiveTo(ship);
	}

	// Host only, when the fight is won, so that nobody has to fly there first. The closest
	// ship that needs it gets it from any distance.
	public void GiveToClosest()
	{
		Ship ship = Run.Ships
			.Where(other => Run.GetHullShare(other.OwnerId) < 1f)
			.MinBy(other => other.Position.DistanceTo(Position));

		if (ship == null)
			return;

		GiveTo(ship);

		// It can be far away from the buoy
		Run.Flash(ship.Position, 130f, RingColor, BlastKind.Collect);
	}

	private void GiveTo(Ship ship)
	{
		if (!Run.RemoveEnemy(this))
			return;

		ship.Repair(Amount);
		Run.Flash(Position, 130f, RingColor, BlastKind.Collect);
	}

	public override void _Draw()
	{
		float pulse = 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 350f);

		DrawArc(Vector2.Zero, 44f + 8f * pulse, 0f, Mathf.Tau, 40, new Color(RingColor, 0.5f), 2f);
	}
}
