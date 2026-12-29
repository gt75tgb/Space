using System.Linq;
using Godot;

// Something that the first ones have left behind, see Clues. Nobody sees it until a ship is
// close, but it calls once every nine seconds, and the rings show roughly where it is. A ship
// that stays next to it for a moment reads it, and then everybody in the
// party has their next clue. Every machine counts by itself, because all of them see the
// same ships, and the host says when it is done.
public partial class ClueSite : Enemy
{
	private const float FoundDistance = 500f;
	private const float Reach = 230f;
	private const double FadeTime = 0.8;
	private const double ReadTime = 2.5;

	private const double CallInterval = 9.0;
	private const double CallTime = 3.2;
	private const float CallSize = 760f;

	// How far from it the rings can end while nobody has found it
	private const float CallOffset = 300f;

	private static readonly Color ColdColor = new(0.55f, 1.05f, 1.2f);

	public override bool IsFriendly => true;
	public override bool Leaks => false;
	public override bool HasStatus => false;
	public override bool TakesTurns => false;
	public override bool IsCloaked => !_isFound;
	public override bool LeavesWake => false;

	// Whoever wants to find it has to look for the rings
	public override bool HasArrow => _progress > 0.0 && !Run.HasFoundClue;

	private bool _isFound;
	private double _progress;
	private Sprite2D _picture;

	public override void _Ready()
	{
		base._Ready();

		// There is nothing that shots or ships could hit. Its shape is only for its size.
		CollisionLayer = 0;
		CollisionMask = 0;
		GetNode<CollisionShape2D>("CollisionShape2D").SetDeferred(CollisionShape2D.PropertyName.Disabled, true);

		_picture = GetNode<Sprite2D>("Sprite2D");
		_picture.Visible = false;
	}

	// Also not by what reaches everything around it
	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
	}

	public override void _Process(double delta)
	{
		QueueRedraw();

		if (Run.IsPaused)
			return;

		if (!_isFound && Run.Ships.Any(ship => ship.Position.DistanceTo(Position) < FoundDistance))
			Find();

		if (Run.HasFoundClue)
			return;

		bool isClose = Run.Ships.Any(ship => ship.Position.DistanceTo(Position) < Reach + ship.Radius);
		_progress = Mathf.Clamp(_progress + (isClose ? delta : -delta), 0.0, ReadTime);
	}

	private void Find()
	{
		_isFound = true;
		_picture.Visible = true;
		_picture.Modulate = new Color(1f, 1f, 1f, 0f);
		CreateTween().TweenProperty(_picture, "modulate:a", 1f, FadeTime);
	}

	protected override void Move(double delta)
	{
		if (_progress >= ReadTime && !Run.HasFoundClue)
			Run.ReadClue();
	}

	public override void _Draw()
	{
		if (Run.HasFoundClue)
			return;

		DrawCall();

		if (!_isFound)
			return;

		DrawArc(Vector2.Zero, Reach, 0f, Mathf.Tau, 72, new Color(ColdColor, 0.1f), 2f);

		if (_progress > 0.0)
		{
			DrawArc(
				Vector2.Zero,
				130f,
				-Mathf.Pi / 2f,
				-Mathf.Pi / 2f + Mathf.Tau * (float)(_progress / ReadTime),
				48,
				ColdColor,
				4f
			);
		}
	}

	// Backward: the rings come home instead of leaving. Somewhere close to it, another place
	// every time, until it was found.
	private void DrawCall()
	{
		float part = 1f - (float)(Run.Time % CallInterval / CallTime);

		if (part <= 0f)
			return;

		Vector2 center = Vector2.Zero;

		if (!_isFound)
		{
			// The same place on every machine
			long call = (long)(Run.Time / CallInterval);
			float angle = Mathf.PosMod(call * 2.39996f + Position.X * 0.011f + Position.Y * 0.017f, Mathf.Tau);

			center = Vector2.FromAngle(angle) * CallOffset * (0.4f + 0.6f * Mathf.PosMod(call * 0.618f, 1f));
		}

		// Without the turn of the thing itself
		DrawSetTransform(Vector2.Zero, -Rotation);
		DrawArc(center, 60f + CallSize * part, 0f, Mathf.Tau, 72, new Color(ColdColor, 0.4f * (1f - part)), 4f);
		DrawArc(center, 60f + CallSize * part * 0.7f, 0f, Mathf.Tau, 72, new Color(ColdColor, 0.2f * (1f - part)), 3f);
		DrawSetTransform(Vector2.Zero, 0f);
	}
}
