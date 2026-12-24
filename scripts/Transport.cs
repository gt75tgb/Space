using Godot;

// The ship that the party escorts. Flies straight ahead through the whole arena,
// and enemies want it.
public partial class Transport : Enemy
{
	public override bool IsFriendly => true;
	public override bool IsTarget => true;

	protected override bool AvoidsShips => false;

	// After this many seconds without getting ahead it pushes through whatever is in
	// front, for a moment. Otherwise a fuel tank could hold it up forever, and the
	// fight would never end.
	private const double Patience = 1.0;
	private const double PushTime = 5.0;
	private const float StuckShare = 0.25f;

	private double _stuckFor;
	private double _pushLeft;

	// On the other side of the arena
	public bool HasArrived { get; private set; }

	// How many seconds of its way are behind it. Stands still while something is in
	// its way.
	public float SecondsFlown => (GlobalPosition - _start).Dot(Ahead) / Speed;

	private Vector2 _start;

	private Vector2 Ahead => Vector2.Up.Rotated(Rotation);

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Players;
		_start = GlobalPosition;
	}

	protected override void Move(double delta)
	{
		// From the middle of the arena to the edge in front of it
		float edge = Ahead.Abs().Dot(Run.Encounter.ArenaSize) / 2f;

		Fly(Ahead * Speed, delta);
		PushThrough(delta);
		HasArrived |= GlobalPosition.Dot(Ahead) > edge - Size;
	}

	private void PushThrough(double delta)
	{
		bool isStuck = GetRealVelocity().Dot(Ahead) < Speed * StuckShare;

		_pushLeft -= delta;
		_stuckFor = isStuck ? _stuckFor + delta : 0.0;

		if (_stuckFor > Patience)
			_pushLeft = PushTime;

		CollisionMask = _pushLeft > 0.0 ? 0 : Layers.Obstacles;
	}
}
