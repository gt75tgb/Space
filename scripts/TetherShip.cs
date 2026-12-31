using System.Linq;
using Godot;

// One of two small ships with a burning beam between them. They fly past a ship on both
// sides, so that the beam sweeps over it, turn around and come back. The planner only
// knows the first one, which brings the other one along. Alone they only have a light gun.
public partial class TetherShip : Enemy
{
	// The beam breaks when they are further apart, and needs a moment to come back
	private const float BeamReach = 420f;
	private const float BeamWidth = 8f;
	private const double BeamDelay = 1.2;

	// Per second
	private const float BeamDamage = 7f;

	// How far each of them is from the middle of the beam, and how far they fly past the
	// ship before they turn around
	private const float HalfGap = 202f;
	private const float RunOut = 330f;
	private const float TooFar = 840f;

	// How far ahead of them the place is that they fly to
	private const float Lead = 120f;

	// They wait for each other when one is this far from its place
	private const float OutOfPlace = 110f;
	private const float WaitSpeed = 0.35f;

	private const double LookPause = 0.1;
	private const double WavePause = 0.25;

	private const float AloneDistance = 430f;

	[Export]
	public PackedScene Other;

	private double _burnsFor;
	private double _lookIn;
	private double _waveIn;
	private bool _isClear;

	// Host only, and only the first one uses them
	private Vector2 _way;
	private float _along;
	private float _side = 1f;

	// The first one has no number, and the other one that of the first
	private TetherShip Partner => Run.Enemies
		.OfType<TetherShip>()
		.FirstOrDefault(other => other.IsAlive && (other.Chain == Id || (Chain != 0 && other.Id == Chain)));

	private bool IsFirst => Chain == 0;

	// They fly to both sides of a ship, so they can't keep away from it
	protected override bool AvoidsShips => Partner == null;

	protected override bool WantsToFire => Partner == null;

	protected override void Arrive()
	{
		if (!IsFirst || Other == null)
			return;

		Vector2 side = Vector2.Right.Rotated(Rotation) * Size * 3f;
		Vector2 place = Run.Encounter.KeepInside(Position + side);
		Enemy other = Run.SpawnEnemy(Other, place, Rotation, Variant, chain: (int)Id, trick: TrickKind);

		if (!IsAwake)
			other.FallAsleep();
	}

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		TetherShip partner = Partner;

		if (partner == null)
		{
			CircleAlone(delta);
			return;
		}

		TetherShip first = IsFirst ? this : partner;

		if (IsFirst)
			PlanRun(partner);

		// Not decided yet
		if (first._way == Vector2.Zero || first.CurrentTarget == null)
			return;

		// The one that is ahead waits, or the beam would break in every turn
		SpeedFactor = IsInPlace(first) && !partner.IsInPlace(first) ? WaitSpeed : 1f;
		FlyToward(Run.Encounter.KeepInside(GetPlace(first)), delta);
		TurnToward(partner.GlobalPosition - GlobalPosition, delta);
	}

	private Vector2 GetPlace(TetherShip first)
	{
		float side = IsFirst ? first._side : -first._side;

		return first.CurrentTarget.GlobalPosition +
			first._way * first._along +
			first._way.Orthogonal() * HalfGap * side;
	}

	private bool IsInPlace(TetherShip first) => GlobalPosition.DistanceTo(GetPlace(first)) < OutOfPlace;

	// From one side of the ship to the other, always a bit ahead of where they are
	private void PlanRun(TetherShip partner)
	{
		Vector2 middle = (GlobalPosition + partner.GlobalPosition) / 2f - Target.GlobalPosition;

		if (_way == Vector2.Zero || middle.Dot(_way) > RunOut || middle.Length() > TooFar)
		{
			// Back over it, and not always on the same line
			_way = (-middle).Normalized().Rotated((float)GD.RandRange(-0.4, 0.4));

			// Each of them stays on the side where it is, so that they don't cross
			Vector2 apart = GlobalPosition - partner.GlobalPosition;
			_side = apart.Dot(_way.Orthogonal()) < 0f ? -1f : 1f;
		}

		_along = middle.Dot(_way) + Lead;
	}

	private void CircleAlone(double delta)
	{
		Vector2 center = Target.GlobalPosition;
		float side = Id % 2 == 0 ? 0.5f : -0.5f;
		float angle = center.AngleToPoint(GlobalPosition) + side;

		SpeedFactor = 1f;
		FlyToFight(Run.Encounter.KeepInside(center + Vector2.FromAngle(angle) * AloneDistance), delta);
		TurnToward(center - GlobalPosition, delta);
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);

		// Only the first one has the beam
		if (!IsFirst || Run.IsPaused)
			return;

		TetherShip partner = Partner;

		QueueRedraw();

		if (partner == null || IsUnseen || GlobalPosition.DistanceTo(partner.GlobalPosition) > BeamReach)
		{
			_burnsFor = 0.0;
			return;
		}

		_lookIn -= delta;

		if (_lookIn <= 0.0)
		{
			_lookIn = LookPause;
			_isClear = Run.Encounter.HasClearView(GlobalPosition, partner.GlobalPosition);
		}

		if (!_isClear || IsStunned || partner.IsStunned)
		{
			_burnsFor = 0.0;
			return;
		}

		_burnsFor += delta;

		if (_burnsFor < BeamDelay)
			return;

		_waveIn -= delta;

		bool waves = _waveIn <= 0.0;

		if (waves)
			_waveIn = WavePause;

		EnemyBeam.Burn(
			Run, GlobalPosition, partner.GlobalPosition, BeamWidth,
			BeamDamage * (float)delta, Multiplayer.IsServer(), waves, (Pilot != null ? this : partner).AsAttacker);
	}

	public override void _Draw()
	{
		if (IsFirst && _burnsFor > 0.0 && Partner is { } partner)
		{
			EnemyBeam.Draw(
				this, ToLocal(partner.GlobalPosition), BeamWidth,
				(float)(_burnsFor / BeamDelay), _burnsFor);
		}
	}
}
