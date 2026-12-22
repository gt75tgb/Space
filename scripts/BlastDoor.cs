using System.Linq;
using Godot;

// Shuts a doorway for a while, and then opens it again. Its lights blink before it
// closes. When the time for that comes it is the same on every machine, but only
// the host moves it, and never onto a ship or an enemy: then it waits.
public partial class BlastDoor : Enemy
{
	private const double Period = 18.0;
	private const double ClosedTime = 7.0;
	private const double WarnTime = 2.0;

	private const float SlideSpeed = 380f;

	// How long it is, and the room that has to be free before it closes
	private const float Length = 680f;
	private const float Thickness = 48f;
	private const float Room = 40f;

	private static readonly Color LightColor = new(2.2f, 0.35f, 0.25f);

	public override bool IsObstacle => true;
	public override bool Leaks => false;
	public override bool HasStatus => false;
	public override bool TakesTurns => false;
	protected override bool HasSmallGuns => false;

	private Vector2 _closed;
	private Vector2 _open;
	private double _offset;
	private bool _wasShut;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Obstacles;

		// It is spawned where it closes, and slides into the wall to open
		_closed = Position;
		_open = Position + Vector2.Up.Rotated(Rotation) * (Length + Room);
		Position = _open;

		// Not all doors at the same time, but the same on every machine
		_offset = Mathf.PosMod(_closed.X * 0.013f + _closed.Y * 0.029f, (float)Period);
	}

	private double Phase => (Run.Time + _offset) % Period;

	// The time says so, but it may still wait for something in the way
	private bool WantsShut => Phase < ClosedTime;

	private bool IsWarning => Phase >= Period - WarnTime;

	protected override void Move(double delta)
	{
		Vector2 goal = WantsShut && !IsBlocked() ? _closed : _open;
		Position = Position.MoveToward(goal, SlideSpeed * (float)delta);
	}

	// Somebody in the doorway, or on the way into it
	private bool IsBlocked()
	{
		var shape = new RectangleShape2D { Size = new Vector2(Thickness + Room * 2f, Length) };

		return Nearby.Find(this, shape, new Transform2D(Rotation, _closed), Layers.Players | Layers.Enemies)
			.Any(body => body != this && body is not BlastDoor);
	}

	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
		// Nothing can break it
	}

	// It disappears into the wall while it opens
	private float Shown => Mathf.Clamp(1f - Position.DistanceTo(_closed) / Length, 0f, 1f);

	public override void _Process(double delta)
	{
		QueueRedraw();
		GetNode<Sprite2D>("Sprite2D").SelfModulate = new Color(1f, 1f, 1f, Shown);

		bool isShut = Position.DistanceTo(_closed) < 4f;

		if (isShut && !_wasShut && !Run.IsPaused)
			FightSounds.Play(FightSound.DoorShut, Position);

		_wasShut = isShut;
	}

	public override void _Draw()
	{
		bool isLit = (IsWarning || Position.DistanceTo(_closed) > 4f && WantsShut) &&
			(int)(Run.Time * 4.0) % 2 == 0;
		Color color = isLit ? LightColor : new Color(0.25f, 0.08f, 0.07f);

		// While it is open they are on the wall around the doorway, so that the
		// warning can be seen
		Vector2 offset = ToLocal(_closed);

		foreach (float y in new[] { -Length / 2f - 14f, Length / 2f + 14f })
			DrawCircle(offset + new Vector2(0f, y), 10f, color);

		if (Shown > 0f)
			DrawCircle(Vector2.Zero, 9f, new Color(color, Shown));
	}
}
