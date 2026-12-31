using Godot;

// Small craft that fly to a ship and hold on to it. An EMP pulse shakes them
// off.
public abstract partial class ClingingEnemy : Enemy
{
	private const float ClingDistance = 26f;
	private const float LeaveDistance = 520f;

	private const float ThrownOff = 70f;

	// Seconds until it tries again after it has let go
	private const double Rest = 5.0;

	// Null while it isn't holding on to anything
	protected Ship Host { get; private set; }

	// Where it sits, seen from the ship
	private Vector2 _offset;
	private double _restLeft;

	protected override bool AvoidsShips => false;
	public override bool TakesTurns => false;

	public override void _Ready()
	{
		base._Ready();

		// Shots hit it there, but ships don't bump into it. Otherwise it would
		// break on the hull before it gets to its place.
		CollisionLayer = Layers.EnemyShields;
	}

	// A place on that ship, or null when there is nothing for it
	protected abstract Vector2? PickPlace(Ship ship);

	// Called every tick while it holds on. False when it lets go.
	protected abstract bool Cling(double delta);

	protected override void Move(double delta)
	{
		if (Host != null)
		{
			if (!IsInstanceValid(Host) || Host.IsQueuedForDeletion() || !Cling(delta))
			{
				LetGo();
				return;
			}

			GlobalPosition = Host.ToGlobal(_offset);
			Rotation = Host.Rotation + (-_offset).Angle() + Mathf.Pi / 2f;
			Velocity = Vector2.Zero;
			return;
		}

		_restLeft -= delta;

		// The one that an invader aims at
		if ((Pilot != null ? Pilot.FindPrey() : Target) is not Ship ship)
			return;

		Vector2 away = (GlobalPosition - ship.GlobalPosition).Normalized();

		if (_restLeft > 0.0 || PickPlace(ship) is not Vector2 place)
		{
			FlyToward(
				Run.Encounter.KeepInside(ship.GlobalPosition + away * LeaveDistance),
				delta
			);
			TurnToward(Velocity, delta);
			return;
		}

		FlyToward(place, delta);
		TurnToward(place - GlobalPosition, delta);

		if (GlobalPosition.DistanceTo(place) > ClingDistance)
			return;

		Host = ship;
		_offset = ship.ToLocal(place);
	}

	private void LetGo()
	{
		Host = null;
		_restLeft = Rest;
	}

	public override void LoseShip(Ship ship)
	{
		if (Host == ship)
			LetGo();
	}

	public override void Stun(double seconds)
	{
		if (Host != null)
		{
			// Far enough that it doesn't hold anything while it is stunned
			GlobalPosition += (GlobalPosition - Host.GlobalPosition).Normalized() * ThrownOff;
			LetGo();
		}

		base.Stun(seconds);
	}
}
