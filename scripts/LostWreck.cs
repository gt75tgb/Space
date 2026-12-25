using System.Linq;
using Godot;

// A piece of one of the forty-one ships that stayed behind, see LostShips. It calls once
// every nine seconds. A ship that stays next to it for a moment reads the name, and then
// everybody in the party has it in the logbook. Every machine counts by itself, because all
// of them see the same ships, and the host says when it is done.
public partial class LostWreck : Enemy
{
	private const float Reach = 230f;
	private const double ReadTime = 2.5;

	private const double CallInterval = 9.0;
	private const double CallTime = 3.2;
	private const float CallSize = 760f;

	private static readonly Color OldColor = new(0.55f, 1.05f, 1.2f);

	public override bool IsFriendly => true;
	public override bool Leaks => false;
	public override bool HasStatus => false;
	public override bool TakesTurns => false;

	// Whoever wants to find it has to look for the rings
	public override bool HasArrow => _progress > 0.0 && !Run.HasFoundLostShip;

	private double _progress;

	public override void _Ready()
	{
		base._Ready();

		// Shots and ships go past it
		CollisionLayer = 0;
	}

	public override void _Process(double delta)
	{
		QueueRedraw();

		if (Run.IsPaused || Run.HasFoundLostShip)
			return;

		bool isClose = Run.Ships.Any(ship => ship.Position.DistanceTo(Position) < Reach + ship.Radius);
		_progress = Mathf.Clamp(_progress + (isClose ? delta : -delta), 0.0, ReadTime);
	}

	protected override void Move(double delta)
	{
		if (_progress >= ReadTime && !Run.HasFoundLostShip)
			Run.ReadLostShip();
	}

	public override void _Draw()
	{
		if (Run.HasFoundLostShip)
			return;

		float part = (float)(Run.Time % CallInterval / CallTime);

		if (part < 1f)
		{
			DrawArc(Vector2.Zero, 60f + CallSize * part, 0f, Mathf.Tau, 72, new Color(OldColor, 0.4f * (1f - part)), 4f);
			DrawArc(Vector2.Zero, 60f + CallSize * part * 0.7f, 0f, Mathf.Tau, 72, new Color(OldColor, 0.2f * (1f - part)), 3f);
		}

		DrawArc(Vector2.Zero, Reach, 0f, Mathf.Tau, 72, new Color(OldColor, 0.1f), 2f);

		if (_progress > 0.0)
		{
			DrawArc(
				Vector2.Zero,
				130f,
				-Mathf.Pi / 2f,
				-Mathf.Pi / 2f + Mathf.Tau * (float)(_progress / ReadTime),
				48,
				OldColor,
				4f
			);
		}
	}
}
