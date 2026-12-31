using System.Linq;
using Godot;

// Stays close and swings a beam from one side to the other, once from the left and once from
// the right. Then it rests, while the echo of its beam swings where it was.
public partial class Pendulum : OrbitingEnemy
{
	private float _side = 1f;
	private double _beamTime;
	private bool _wasBusy;

	private Gun Weapon => Mounts[0].Gun;

	// While its beam is there. Every machine knows it from the shot.
	private bool IsBusy => Weapon.CooldownLeft > 1.0 / Weapon.FireRate - _beamTime;

	// The way that the next beam swings, see SweepBeam.Side
	public override float ShotDistance => _side;

	public override bool DrawsOwnWarning => true;

	public override void _Ready()
	{
		base._Ready();

		SweepBeam beam = Weapon.BulletScene.Instantiate<SweepBeam>();
		_beamTime = beam.Duration;
		beam.Free();

		Weapon.FireRate /= PauseFactor;
		_side = Id % 2 == 0 ? 1f : -1f;
	}

	protected override bool WantsToFire => !IsBusy;
	protected override (double Fire, double Pause) FireRhythm => (0.0, 0.0);
	public override double? StrikeIn => Weapon.CooldownLeft;

	protected override void Move(double delta)
	{
		if (_wasBusy && !IsBusy)
			_side = -_side;

		_wasBusy = IsBusy;

		if (Target == null)
			return;

		// It holds still while the beam swings, or the echo would be somewhere else
		if (IsBusy)
			Fly(Vector2.Zero, delta);
		else
			base.Move(delta);
	}
}
