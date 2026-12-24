using System.Linq;
using Godot;

// A carrier with turrets and point defences that are parts of their own. The fleets of the
// second and the third sector have one each, and their flagships are built the same way.
public partial class ArmedCarrier : HangarShip
{
	[Export]
	public PackedScene Turret;

	[Export]
	public PackedScene GuardTurret;

	// From its middle, pointing up. The first half of them is on different sides, because
	// one that arrives damaged only has those.
	[Export]
	public Vector2[] TurretPlaces = System.Array.Empty<Vector2>();

	[Export]
	public Vector2[] GuardPlaces = System.Array.Empty<Vector2>();

	private ShipParts _parts;
	private bool _isDamaged;

	public override void ComeDamaged(float share)
	{
		base.ComeDamaged(share);
		_isDamaged = true;
	}

	protected override void Arrive()
	{
		base.Arrive();
		_parts = new ShipParts(Run, this);
		AddParts(Turret, TurretPlaces);
		AddParts(GuardTurret, GuardPlaces);
	}

	private void AddParts(PackedScene scene, Vector2[] places)
	{
		foreach (Vector2 place in places.Take(_isDamaged ? places.Length / 2 : places.Length))
			_parts.Add(scene, place);
	}

	public override void OnDestroyed() => _parts?.DestroyAll();
}
