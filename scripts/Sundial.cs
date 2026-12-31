using System.Linq;
using Godot;

// Stays far away and puts three circles down: where its target is, where it is going to be,
// and between it and the closest rock. They burst, and a bit later they burst again.
public partial class Sundial : OrbitingEnemy
{
	private const double Pause = 7.5;
	private const double FirstPause = 2.0;

	// How long a circle waits, to know where the target is then
	private const float WaitTime = 2f;

	// Two circles are never closer to each other than this
	private const float Room = 170f;

	private const float RockSight = 700f;

	private double _nextIn;

	// Where the shot goes doesn't depend on where a gun points, so it fires them by itself
	protected override bool WantsToFire => false;
	public override double? StrikeIn => _nextIn;

	public override void _Ready()
	{
		base._Ready();
		_nextIn = FirstPause + Mathf.PosMod(Id, 3);
	}

	protected override void Move(double delta)
	{
		base.Move(delta);
		_nextIn -= delta;

		if (_nextIn > 0.0 || Target == null || IsQuiet || TargetDistance > FireRange ||
			!Run.Encounter.CanSee(this, Target) || !Run.Encounter.Director.MayAttack(this))
		{
			return;
		}

		_nextIn = Pause * PauseFactor;

		Vector2 here = Target.GlobalPosition;
		Vector2 way = TargetVelocity * WaitTime;
		Vector2 side = Vector2.FromAngle(GD.Randf() * Mathf.Tau);

		if (way.Length() < Room)
			way = (way.Length() > 1f ? way.Normalized() : side) * Room;

		Vector2 cover = FindCover(here) is Vector2 rock
			? here.DirectionTo(rock)
			: way.Normalized().Rotated(Mathf.Pi / 2f * Side);

		// Not into the one ahead of it
		if (Mathf.Abs(cover.AngleTo(way)) < 0.9f)
			cover = way.Normalized().Rotated(1.1f * Side);

		foreach (Vector2 place in new[] { here, here + way, here + cover * Room })
			Run.FireGun(Id, Mounts, 0, place);
	}

	// The closest thing that somebody could hide behind
	private Vector2? FindCover(Vector2 from)
	{
		Node2D closest = Nearby.Find(this, from, RockSight, Layers.Obstacles)
			.MinBy(body => body.GlobalPosition.DistanceSquaredTo(from));

		return closest?.GlobalPosition;
	}
}
