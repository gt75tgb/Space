using System.Linq;
using Godot;

// One of two ships with a burning beam between them. When one is destroyed, the
// other one brings it back after a while.
public partial class BinaryShip : Enemy
{
	private const double ReturnTime = 10.0;
	private const float ReturnHull = 0.5f;
	private const double BeamDelay = 3.0;

	private const float BeamDamage = 9f;
	private const float BeamWidth = 14f;

	private const float Distance = 560f;
	private const float TurnRate = 0.16f;

	// How far apart they are, seen from the party, in radians
	private const float Apart = 1.9f;

	private static readonly Color BeamColor = new(2.6f, 0.9f, 0.5f);

	private double _returnIn = ReturnTime;
	private double _burnsFor;
	private bool _hadPartner;

	public override bool TakesTurns => false;

	private BinaryShip Partner => Run.Enemies
		.OfType<BinaryShip>()
		.FirstOrDefault(other => other != this && other.IsAlive);

	protected override void Move(double delta)
	{
		BinaryShip partner = Partner;

		if (partner == null)
			BringBack(delta);

		if (Run.Ships.Count == 0)
			return;

		// Both around the middle of the party, so that the beam sweeps over it
		Vector2 center = Run.Ships.Aggregate(Vector2.Zero, (sum, ship) => sum + ship.Position) / Run.Ships.Count;
		float side = partner == null || Id > partner.Id ? 0.5f : -0.5f;
		float angle = (float)Run.Time * TurnRate + Apart * side;

		FlyToward(Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * Distance), delta);
		TurnToward(center - GlobalPosition, delta);

		// Only one of them does the damage
		if (partner == null || Id < partner.Id)
			return;

		_returnIn = ReturnTime;

		if (_burnsFor < BeamDelay)
			return;

		EnemyBeam.Burn(Run, Position, partner.Position, BeamWidth, BeamDamage * (float)delta, true, false, (Pilot != null ? this : partner).AsAttacker);
	}

	private void BringBack(double delta)
	{
		if (!_hadPartner)
			return;

		if (_returnIn >= ReturnTime - 0.001)
			Run.Say("It will bring the other one back in 10 seconds. Destroy it before that!", true);

		_returnIn -= delta;

		if (_returnIn > 0.0)
			return;

		_returnIn = ReturnTime;

		var place = Run.Encounter.KeepInside(Position + Vector2.Right.Rotated(Rotation) * 260f);
		Enemy other = Run.SpawnEnemy(Effects.Load(SceneFilePath), place, Rotation, Variant, true);

		other.ComeDamaged(ReturnHull);
		Run.Flash(place, 200f, BeamColor, BlastKind.Jump);
	}

	// On every machine
	public override void _Process(double delta)
	{
		BinaryShip partner = Partner;

		_hadPartner |= partner != null;
		_burnsFor = partner == null ? 0.0 : _burnsFor + delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		// The one with the higher ID draws for both
		if (Partner is not { } partner || Id < partner.Id)
			return;

		EnemyBeam.Draw(
			this, ToLocal(partner.GlobalPosition), BeamWidth,
			(float)(_burnsFor / BeamDelay), _burnsFor);
	}
}
