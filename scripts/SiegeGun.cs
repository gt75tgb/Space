using System.Linq;
using Godot;

// The huge gun of the Capital ship. Shows a wide lane, stops turning and then
// fires one shot that hurts everything in it. The two take turns, and the last
// one fires more often.
public partial class SiegeGun : Enemy
{
	private const double WarningTime = 5.0;

	// It doesn't turn any more in the last part of the warning. Ships are slow,
	// so whoever keeps moving needs about this long to leave the lane.
	private const double LockTime = 3.0;

	private const double Pause = 8.0;
	private const double LastPause = 5.0;

	// How far to each side of straight down it can turn, in radians
	private const float MaxTurn = 1.1f;

	// Above 1, so that it glows
	private static readonly Color FlashColor = new(2.6f, 0.7f, 2f);

	private double _pauseLeft;
	private double _warningLeft;

	public override float WarningLength => 3200f;
	public override float WarningWidth => 100f;

	// It only fires the shot it has aimed
	protected override bool WantsToFire => false;
	public override double? StrikeIn => _warningLeft > 0.0 ? Pause : _pauseLeft;

	public override void _Ready()
	{
		base._Ready();

		// One of them starts right away, the other one half a round later
		_pauseLeft = Position.X < 0f ? 1.5 : 1.5 + (Pause + WarningTime) / 2.0;
	}

	protected override void Move(double delta)
	{
		if (IsProtected || Target == null)
			return;

		if (_warningLeft > 0.0)
		{
			_warningLeft -= delta;

			if (_warningLeft > LockTime)
				Aim(delta);

			if (_warningLeft <= 0.0)
				Fire();

			return;
		}

		Aim(delta);
		_pauseLeft -= delta;

		if (_pauseLeft > 0.0 || !MayStrike)
			return;

		_warningLeft = WarningTime;
		Warn(WarningTime);
	}

	// Never toward its own ship
	private void Aim(double delta)
	{
		Vector2 way = Target.GlobalPosition - GlobalPosition;
		float side = Mathf.Clamp(Vector2.Down.AngleTo(way), -MaxTurn, MaxTurn);

		TurnToward(Vector2.Down.Rotated(side), delta);
	}

	private void Fire()
	{
		bool isLast = Run.Enemies.Count(enemy => enemy is SiegeGun && enemy.IsAlive) <= 1;

		_pauseLeft = isLast ? LastPause : Pause;
		Run.FireGun(Id, Mounts, 0);
		Run.Flash(Mounts[0].Gun.MuzzlePosition, 130f, FlashColor, BlastKind.Silent);
	}
}
