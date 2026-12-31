using Godot;

// A careful fighter. Fires in bursts while it circles, changes direction, and
// backs off when its shield is nearly gone until it has recharged.
public partial class Gunship : OrbitingEnemy
{
	private const double BurstRound = 3.2;
	private const double BurstTime = 1.3;

	private const double MinTurnPause = 4.0;
	private const double MaxTurnPause = 8.0;

	// Parts of the full shield
	private const float RetreatBelow = 0.15f;
	private const float ReturnAbove = 0.7f;
	private const float BoldReturnAbove = 0.35f;

	private const float RetreatDistance = 950f;
	private const float RetreatSpeed = 1.35f;

	// It doesn't hide forever when somebody follows it
	private const double MaxRetreat = 12.0;
	private const double BoldMaxRetreat = 5.0;

	private double _turnIn = MaxTurnPause;
	private double _retreatLeft;
	private bool _canRetreat = true;

	protected override bool WantsToFire =>
		Pilot != null || Mathf.PosMod(Age + Id * 1.1, BurstRound) < BurstTime;

	protected override (double Fire, double Pause) FireRhythm => (BurstTime, BurstRound - BurstTime);

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		_turnIn -= delta;

		if (_turnIn <= 0.0)
		{
			_turnIn = GD.RandRange(MinTurnPause, MaxTurnPause);
			Side = -Side;
		}

		UpdateRetreat(delta);
		SpeedFactor = _retreatLeft > 0.0 ? RetreatSpeed : 1f;
		Circle(_retreatLeft > 0.0 ? RetreatDistance : OrbitDistance, delta, _retreatLeft <= 0.0);
	}

	private void UpdateRetreat(double delta)
	{
		float charge = Shield.Current / Shield.Max;

		if (charge > Mathf.Lerp(ReturnAbove, BoldReturnAbove, Boldness))
		{
			_retreatLeft = 0.0;
			_canRetreat = true;
		}

		_retreatLeft -= delta;

		if (charge < RetreatBelow && _canRetreat)
		{
			_retreatLeft = Mathf.Lerp(MaxRetreat, BoldMaxRetreat, Boldness);
			_canRetreat = false;
		}
	}
}
