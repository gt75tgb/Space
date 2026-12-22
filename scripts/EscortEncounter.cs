using Godot;

// Over when the transport is on the other side or destroyed. The reward
// depends on what is left of it. Progress is its hull in percent.
public partial class EscortEncounter : CombatEncounter
{
	// What an almost destroyed transport is still worth
	private const float SafeShare = 0.5f;

	// And a lost one
	private const float LostShare = 0.25f;

	private Transport _transport;
	private bool _isLost;

	public override float RewardShare =>
		_isLost ? LostShare : SafeShare + (1f - SafeShare) * Progress / 100f;

	public override bool IsSmallReward => _isLost;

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
		return $"{base.GetStatus()} (transport {Mathf.CeilToInt(Progress)}%)";
	}
}
