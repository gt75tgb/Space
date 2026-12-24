using System.Linq;
using Godot;

// Drifts slowly through the arena. The first ship that touches it brings
// something for everyone.
public partial class SupplyWreck : Enemy
{
	private const float Reach = 60f;
	private const int Credits = 60;
	private const float AmmoPercent = 20f;

	private static readonly Color CollectColor = new(0.6f, 1.8f, 0.8f);

	public override bool IsFriendly => true;
	public override bool Leaks => true;

	public override void _Ready()
	{
		base._Ready();

		// Shots and ships go through it
		CollisionLayer = 0;
	}

	protected override void Move(double delta)
	{
		Dash(Vector2.Up.Rotated(Rotation) * Speed);
		Position = Run.Encounter.KeepInside(Position);

		if (!Run.Ships.Any(ship => ship.Position.DistanceTo(Position) < ship.Radius + Size + Reach) ||
			!Run.RemoveEnemy(this))
		{
			return;
		}

		Run.ResupplyAll(AmmoPercent);
		Run.Flash(Position, 130f, CollectColor, BlastKind.Collect);
		Run.GiveCredits(Credits, $"Got it: {Run.DescribePay(Credits)} and {AmmoPercent:0}% ammo for everyone");
	}
}
