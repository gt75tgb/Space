using System.Linq;
using Godot;

// Circles far away, then jumps behind a ship, fires a burst and is gone again.
// Flashes show where it is going to appear.
public partial class Phantom : OrbitingEnemy
{
	protected override bool GunsFightCraft => true;

	private const double MinPause = 3.5;
	private const double MaxPause = 6.0;
	private const double MarkTime = 0.9;
	private const double StrikeTime = 2.2;

	// Seconds between the flashes
	private const double FlashInterval = 0.3;

	// How far behind the ship it appears
	private const float StrikeDistance = 310f;

	// Above 1, so that it glows
	private static readonly Color JumpColor = new(1.4f, 0.5f, 2.3f);

	private double _pauseLeft = GD.RandRange(1.5, MaxPause);
	private double _markLeft;
	private double _strikeLeft;
	private double _flashIn;
	private Vector2 _mark;

	protected override bool WantsToFire => _strikeLeft > 0.0;
	protected override (double Fire, double Pause) FireRhythm => (0.0, 0.0);
	public override double? StrikeIn => _strikeLeft > 0.0 || _markLeft > 0.0 ? MinPause : _pauseLeft;

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		if (_strikeLeft > 0.0)
			Strike(delta);
		else if (_markLeft > 0.0)
			ShowPlace(delta);
		else
			Wait(delta);
	}

	private void Wait(double delta)
	{
		Circle(OrbitDistance, delta, false);
		_pauseLeft -= delta;

		if (_pauseLeft > 0.0 ||
			FindPlace() is not Vector2 place ||
			!Run.Encounter.Director.MayAttack(this))
		{
			return;
		}

		_mark = place;
		_markLeft = MarkTime;
		_flashIn = 0.0;
	}

	private void ShowPlace(double delta)
	{
		_markLeft -= delta;
		_flashIn -= delta;
		Fly(Vector2.Zero, delta);

		if (_flashIn <= 0.0)
		{
			_flashIn = FlashInterval;
			Run.Flash(_mark, 70f, JumpColor, BlastKind.JumpWarning);
		}

		if (_markLeft > 0.0)
			return;

		JumpTo(_mark);

		// It has jumped to where the invader aims, so that says nothing any more
		if (Pilot?.FindPrey() is { } prey)
		{
			Rotation = (prey.GlobalPosition - GlobalPosition).Angle() + Mathf.Pi / 2f;
			_strikeLeft = StrikeTime;
			return;
		}

		Rotation = (Target.GlobalPosition - GlobalPosition).Angle() + Mathf.Pi / 2f;
		_strikeLeft = StrikeTime;
	}

	private void Strike(double delta)
	{
		_strikeLeft -= delta;
		Fly(Vector2.Zero, delta);
		TurnToward(Target.GlobalPosition - GlobalPosition, delta);

		if (_strikeLeft > 0.0)
			return;

		_pauseLeft = GD.RandRange(MinPause, MaxPause) * PauseFactor;

		// An invader flies away by themselves
		if (Pilot != null)
			return;

		// Away from the ship, to the side where it already is
		Vector2 away = (GlobalPosition - Target.GlobalPosition).Normalized();
		Vector2 place = Run.Encounter.KeepInside(
			Target.GlobalPosition + away.Rotated((float)GD.RandRange(-0.8, 0.8)) * OrbitDistance
		);

		if (IsFree(place))
			JumpTo(place);
	}

	private void JumpTo(Vector2 place)
	{
		Run.Flash(GlobalPosition, 80f, JumpColor, BlastKind.Silent);
		Velocity = Vector2.Zero;
		Position = place;
		Run.Flash(place, 80f, JumpColor, BlastKind.Jump);
	}

	// Behind the ship if there is room, otherwise beside it. Never behind a wall.
	private Vector2? FindPlace()
	{
		if (Pilot != null)
		{
			Vector2 aim = Target.GlobalPosition;

			if (Run.Encounter.IsInside(aim) && IsFree(aim))
				return aim;

			// Aiming right at a ship means it, and not the place where it is
			return Pilot.FindPrey() is { } prey && prey.GlobalPosition.DistanceTo(aim) < StrikeDistance ? FindPlaceBehind(prey) : null;
		}

		return FindPlaceBehind(Target);
	}

	private Vector2? FindPlaceBehind(Node2D ship)
	{
		foreach (float angle in new[] { 0f, 0.7f, -0.7f, 1.5f, -1.5f })
		{
			Vector2 back = Vector2.Down.Rotated(ship.GlobalRotation + angle);
			Vector2 place = ship.GlobalPosition + back * StrikeDistance;

			if (Run.Encounter.IsInside(place) &&
				IsFree(place) &&
				Run.Encounter.HasClearView(place, ship.GlobalPosition))
			{
				return place;
			}
		}

		return null;
	}

	private bool IsFree(Vector2 place)
	{
		const uint solid = Layers.Players | Layers.Enemies | Layers.Obstacles;
		return Nearby.Find(this, place, Size + 10f, solid).All(body => body == this);
	}
}
