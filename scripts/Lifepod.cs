using System.Linq;
using Godot;

// Somebody waiting in the debris. Nobody sees it until a ship is close, but now and
// then it calls, and a faint ring shows roughly where it is. A ship that stays
// next to it for a moment takes the survivors on board. Nothing can hit it or bump
// into it, and enemies leave it alone, so only the time can take it. Every machine
// finds it and counts by itself, because all of them see the same ships.
public partial class Lifepod : Enemy
{
	private const float FoundDistance = 500f;
	private const float Reach = 200f;
	private const double RescueTime = 3.0;

	// How often it calls, how long a ring grows, and how far from it the ring is
	private const double CallInterval = 15.0;
	private const double CallTime = 2.6;
	private const float CallOffset = 300f;
	private const float CallSize = 260f;

	private static readonly Color RingColor = new(0.5f, 1.6f, 0.8f);

	public bool IsFound { get; private set; }

	public override bool IsFriendly => true;
	public override bool Leaks => false;
	public override bool IsTarget => IsFound;
	public override bool IsCloaked => !IsFound;
	public override bool HasArrow => IsFound;
	public override bool HasStatus => IsFound;
	public override bool TakesTurns => false;

	private double _progress;
	private double _offset;

	public override void _Ready()
	{
		base._Ready();

		// Shots and ships go right through it. Its shape is only for its size.
		CollisionLayer = 0;
		CollisionMask = 0;
		GetNode<CollisionShape2D>("CollisionShape2D").SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
		GetNode<Sprite2D>("Sprite2D").Visible = false;

		// Not all of them at the same time, but the same on every machine
		_offset = Mathf.PosMod(Position.X * 0.011f + Position.Y * 0.017f, (float)CallInterval);
	}

	public override void _Process(double delta)
	{
		QueueRedraw();

		if (Run.IsPaused)
			return;

		if (!IsFound && Run.Ships.Any(ship => ship.Position.DistanceTo(Position) < FoundDistance))
			Find();

		if (!IsFound)
			return;

		bool isClose = Run.Ships.Any(ship => ship.Position.DistanceTo(Position) < Reach);
		_progress = Mathf.Clamp(_progress + (isClose ? delta : -delta * 2.0), 0.0, RescueTime);
	}

	// Also not by what reaches everything around it
	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
	}

	private void Find()
	{
		IsFound = true;
		GetNode<Sprite2D>("Sprite2D").Visible = true;
		FightSounds.Play(FightSound.Found, Position);
	}

	protected override void Move(double delta)
	{
		if (_progress >= RescueTime)
			(Run.Encounter as RescueEncounter)?.Rescue(this);
	}

	public override void _Draw()
	{
		if (!IsFound)
		{
			DrawCall();
			return;
		}

		DrawArc(Vector2.Zero, Reach, 0f, Mathf.Tau, 72, new Color(RingColor, 0.14f), 2f);

		if (_progress <= 0.0)
			return;

		float part = (float)(_progress / RescueTime);
		DrawArc(Vector2.Zero, 52f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * part, 40, RingColor, 4f);
	}

	// A ring that grows somewhere close to it, another place every time
	private void DrawCall()
	{
		double time = Run.Time + _offset;
		double since = time % CallInterval;

		if (since > CallTime)
			return;

		long call = (long)(time / CallInterval);
		float angle = Mathf.PosMod(call * 2.39996f + (float)_offset * 1.7f, Mathf.Tau);
		float distance = CallOffset * (0.4f + 0.6f * Mathf.PosMod(call * 0.618f, 1f));
		Vector2 center = Vector2.FromAngle(angle) * distance;
		float part = (float)(since / CallTime);

		// Drawn without the turn of the pod, so that every machine shows the same place
		DrawSetTransform(Vector2.Zero, -Rotation);
		DrawArc(center, 30f + CallSize * part, 0f, Mathf.Tau, 64, new Color(RingColor, 0.45f * (1f - part)), 4f);
		DrawArc(center, 30f + CallSize * part * 0.6f, 0f, Mathf.Tau, 48, new Color(RingColor, 0.25f * (1f - part)), 3f);
		DrawSetTransform(Vector2.Zero, 0f);
	}
}
