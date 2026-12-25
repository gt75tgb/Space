using Godot;

// Over when the transport is on the other side or destroyed. The reward
// depends on what is left of it. Progress is its hull in percent.
public partial class EscortEncounter : CombatEncounter
{
	// What an almost destroyed transport is still worth
	private const float SafeShare = 0.5f;

	// And a lost one
	private const float LostShare = 0.25f;

	// How far to each side of the transport nothing is placed that it could run into
	private const float LaneRoom = 280f;

	private Transport _transport;
	private bool _isLost;

	public override float RewardShare =>
		_isLost ? LostShare : SafeShare + (1f - SafeShare) * Progress / 100f;

	public override bool IsSmallReward => _isLost;

	// They have come for the transport, and some are always left
	public override bool LeftoversEscape => true;

	public override string ResultText => _isLost
		? "The transport was destroyed"
		: "The transport is safe!";

	public override bool IsWon =>
		_isLost || (IsInstanceValid(_transport) && _transport.HasArrived);

	public override void _Ready()
	{
		base._Ready();
		Progress = 100f;
	}

	protected override void OnEnemyArrived(Enemy enemy)
	{
		if (enemy is Transport transport)
			_transport = transport;
	}

	// Many enemies are slower than the transport and would never catch up from behind
	public override bool MayArriveAt(Vector2 place)
	{
		return !IsInstanceValid(_transport) || place.Y < _transport.GlobalPosition.Y;
	}

	protected override bool MayPlaceThing(Vector2 place)
	{
		return !IsInstanceValid(_transport) ||
			Mathf.Abs(place.X - _transport.GlobalPosition.X) > LaneRoom;
	}

	// Waves wait for the transport and not for the clock, so that the last one always
	// comes shortly before the end, even when something has held it up
	protected override bool IsTimeFor(PlannedWave wave)
	{
		return IsInstanceValid(_transport)
			? _transport.SecondsFlown >= wave.Time
			: base.IsTimeFor(wave);
	}

	public override void OnEnemyDestroyed(Enemy enemy)
	{
		_isLost |= enemy is Transport;
	}

	public override void Tick(double delta)
	{
		base.Tick(delta);

		if (!_isLost && IsInstanceValid(_transport))
			Progress = 100f * _transport.Hull / _transport.MaxHull;
	}

	public override string GetStatus()
	{
		return Words.T($"{base.GetStatus()} (transport {Mathf.CeilToInt(Progress)}%)");
	}
}
