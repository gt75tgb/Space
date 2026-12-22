using System.Linq;
using Godot;

// Shoots down the missiles of the players. Every machine does that by itself with
// what it shows, so nothing is sent. It has as many tiny guns against craft as a
// big ship, see SmallGuns.
public partial class Screener : OrbitingEnemy
{
	private const float Reach = 330f;
	private const double ShotPause = 0.55;
	private const double BeamTime = 0.14;

	// Above 1, so that it glows
	private static readonly Color BeamColor = new(0.6f, 1.4f, 2.6f);

	private double _shotIn;
	private double _beamLeft;
	private Vector2 _beamTo;

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);

		_shotIn -= delta;
		_beamLeft -= delta;
		QueueRedraw();

		if (_shotIn > 0.0 || !IsAlive || IsStunned || Run.IsPaused)
			return;

		Bullet missile = Run.Shots
			.Where(shot =>
				shot.CanBeShotDown &&
				shot.GlobalPosition.DistanceTo(GlobalPosition) < Reach)
			.MinBy(shot => shot.GlobalPosition.DistanceSquaredTo(GlobalPosition));

		if (missile == null)
			return;

		_shotIn = ShotPause;
		_beamLeft = BeamTime;
		_beamTo = missile.GlobalPosition;
		missile.ShootDown();
	}

	public override void _Draw()
	{
		DrawArc(Vector2.Zero, Reach, 0f, Mathf.Tau, 64, new Color(BeamColor, 0.05f), 2f);

		if (_beamLeft <= 0.0)
			return;

		Vector2 end = ToLocal(_beamTo);

		DrawLine(Vector2.Zero, end, new Color(BeamColor, 0.3f), 9f);
		DrawLine(Vector2.Zero, end, BeamColor, 2.5f);
	}
}
