using System.Linq;
using Godot;

// Nearly as big as the ships of the players. Circles with its side to the ship
// it fights, because that is where its guns are. Those and its engine are parts
// of their own, see CruiserPart. Without the engine it can hardly move.
public partial class Cruiser : Enemy
{
	private const float FightDistance = 640f;
	private const float LookAhead = 0.45f;
	private const float NoEngineSpeed = 0.2f;

	// From its middle, pointing up
	private static readonly Vector2[] TurretPlaces =
	{
		new(-70f, -38f), new(70f, -38f), new(-70f, 62f), new(70f, 62f)
	};

	private static readonly Vector2 EnginePlace = new(0f, 166f);

	[Export]
	public PackedScene Turret;

	[Export]
	public PackedScene Engine;

	// Its turrets fire, a bit further than that
	protected override float AttackReach => 900f;

	private ShipParts _parts;
	private CruiserPart _engine;
	private float _side;

	private bool HasEngine =>
		IsInstanceValid(_engine) && _engine.IsAlive && !_engine.IsQueuedForDeletion();

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		SpeedFactor = HasEngine ? 1f : NoEngineSpeed;

		Vector2 center = Target.GlobalPosition;
		float angle = center.AngleToPoint(GlobalPosition) + LookAhead * _side;

		FlyToFight(
			Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * FightDistance),
			delta
		);

		// Its side points at the ship while it flies around it
		if (HasEngine && Velocity.Length() > 4f)
			TurnToward(Velocity, delta);
	}

	// How many of its turrets still work when it arrives
	private int _turrets = TurretPlaces.Length;

	public override void ComeDamaged(float share)
	{
		base.ComeDamaged(share);
		_turrets = TurretPlaces.Length / 2;
	}

	protected override void Arrive()
	{
		_side = Id % 2 == 0 ? 1f : -1f;
		_parts = new ShipParts(Run, this);

		// One on each side first
		foreach (Vector2 place in TurretPlaces.Take(_turrets))
			_parts.Add(Turret, place);

		_engine = _parts.Add(Engine, EnginePlace);
	}

	public override void OnDestroyed() => _parts?.DestroyAll();
}
