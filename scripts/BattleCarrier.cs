using System.Linq;
using Godot;

// A big ship with six fighters and four point defences, which are parts of their own and
// stop missiles and craft. Its single gun is one of the players, and the only thing on it
// that hurts ships.
public partial class BattleCarrier : HangarShip
{
	private const int GunId = 1;

	// Per second. A bit more than a gun on a Reaver does, because it is the only one.
	private const float GunDamage = 3.6f;

	// From its middle, pointing up. The first two are on different sides.
	private static readonly Vector2[] TurretPlaces =
	{
		new(-68f, -44f), new(68f, 66f), new(68f, -44f), new(-68f, 66f)
	};

	[Export]
	public PackedScene Turret;

	private ShipParts _parts;
	private float _reach;

	// How many of its turrets still work when it arrives
	private int _turrets = TurretPlaces.Length;

	protected override bool WantsToFire => Pilot != null || TargetDistance < _reach;

	// Before the mount enters the tree, because it looks for its gun then
	public override void _EnterTree()
	{
		base._EnterTree();
		_reach = ReaverShip.PutWeapon(Mounts[0], GunId, GunDamage);
	}

	public override void ComeDamaged(float share)
	{
		base.ComeDamaged(share);
		_turrets = TurretPlaces.Length / 2;
	}

	protected override void Arrive()
	{
		base.Arrive();
		_parts = new ShipParts(Run, this);

		foreach (Vector2 place in TurretPlaces.Take(_turrets))
			_parts.Add(Turret, place);
	}

	public override void OnDestroyed() => _parts?.DestroyAll();
}
