using Godot;

// In the middle of the Ring. Turns all the time, with a beam that reaches the ring. Only
// what is solid stops it. When the Eye can be hurt a second beam comes out of its back.
public partial class RingEye : Enemy
{
	// Radians per second. Every ship is faster than the beam within 900 px of the Eye.
	private const float BeamTurn = 3f * Mathf.Pi / 180f;

	// Seconds until the first one burns, and the second one
	private const double FirstDelay = 5.0;
	private const double SecondDelay = 4.0;

	private const float BeamDamage = 12f;
	private const float BeamWidth = 24f;
	private const float BeamStart = 190f;
	private const float BeamReach = RingEncounter.Inside + 40f;

	// Wrecks only last for a while. Rocks of a surprise too.
	private const float WreckDamage = 22f;

	private const double WavePause = 0.3;

	private double _burnsFor;
	private double _secondFor;
	private double _waveIn;

	// How far each of the two beams gets, worked out by every machine
	private readonly float[] _reach = { BeamReach, BeamReach };

	// The guns only begin when it can be hurt. Before that the party has to be close to it,
	// to get away from the beam.
	protected override bool WantsToFire => !IsProtected;

	protected override void Arrive()
	{
		// Away from the party, so that nobody starts in it
		Rotation = Run.Encounter.GetStartPoint(0).Angle() - Mathf.Pi / 2f;
	}

	protected override void Move(double delta)
	{
		Rotation += BeamTurn * (float)delta;
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);

		if (Run.IsPaused || !IsAlive)
			return;

		_burnsFor += delta;
		_secondFor = IsProtected ? 0.0 : _secondFor + delta;
		_waveIn -= delta;

		bool waves = _waveIn <= 0.0;

		if (waves)
			_waveIn = WavePause;

		if (_burnsFor > FirstDelay)
			Burn(0, waves, (float)delta);

		if (_secondFor > SecondDelay)
			Burn(1, waves, (float)delta);
	}

	private Vector2 GetWay(int beam) => Vector2.Up.Rotated(GlobalRotation + beam * Mathf.Pi);

	private void Burn(int beam, bool waves, float delta)
	{
		Vector2 way = GetWay(beam);
		Vector2 from = GlobalPosition + way * BeamStart;
		Vector2 to = GlobalPosition + way * BeamReach;
		var hit = GetWorld2D().DirectSpaceState.IntersectRay(
			PhysicsRayQueryParameters2D.Create(from, to, Layers.Obstacles));

		if (hit.Count > 0)
		{
			to = hit["position"].AsVector2();

			if (Multiplayer.IsServer() && hit["collider"].AsGodotObject() is Enemy wreck)
				wreck.TakeDamage(WreckDamage * delta);
		}

		_reach[beam] = GlobalPosition.DistanceTo(to);
		EnemyBeam.Burn(Run, from, to, BeamWidth, BeamDamage * delta, Multiplayer.IsServer(), waves);
	}

	public override void _Process(double delta) => QueueRedraw();

	// Below its picture, so the beams come out of it
	public override void _Draw()
	{
		if (Run == null || Run.IsPaused || !IsAlive)
			return;

		EnemyBeam.Draw(this, Vector2.Up * _reach[0], BeamWidth, (float)(_burnsFor / FirstDelay), _burnsFor);

		if (_secondFor > 0.0)
			EnemyBeam.Draw(this, Vector2.Down * _reach[1], BeamWidth, (float)(_secondFor / SecondDelay), _secondFor);
	}
}
