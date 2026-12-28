using Godot;

// Protect a ship until its jump drive works again. Progress is its hull in
// percent, and the reward depends on that.
public partial class StrandedEncounter : CombatEncounter
{
	[Export]
	public float JumpSeconds = 80f;

	private const float SafeShare = 0.5f;
	private const float LostShare = 0.25f;

	private StrandedShip _ship;
	private bool _isLost;
	private bool _hasJumped;

	public override float RewardShare =>
		_isLost ? LostShare : SafeShare + (1f - SafeShare) * Progress / 100f;

	public override bool IsSmallReward => _isLost;

	public override string ResultText => _isLost ? "The ship was destroyed" : "The ship got away!";

	protected override MoreEnemies More => MoreEnemies.WhenQuiet;

	public override bool IsWon => _isLost || _hasJumped;

	public override bool LeftoversEscape => true;

	public override void _Ready()
	{
		base._Ready();
		Progress = 100f;
		TimeLeft = JumpSeconds;
	}

	protected override void OnEnemyArrived(Enemy enemy)
	{
		if (enemy is StrandedShip ship)
			_ship = ship;
	}

	public override void OnEnemyDestroyed(Enemy enemy)
	{
		_isLost |= enemy is StrandedShip;
	}

	public override void Tick(double delta)
	{
		base.Tick(delta);
		TimeLeft = Mathf.Max(TimeLeft - (float)delta, 0f);

		if (_isLost || _hasJumped || !IsInstanceValid(_ship))
			return;

		Progress = 100f * _ship.Hull / _ship.MaxHull;

		if (TimeLeft > 0f)
			return;

		_hasJumped = true;
		Run.JumpAway(_ship);
	}

	public override string GetStatus()
	{
		return Words.T($"{base.GetStatus()} (its hull: {Mathf.CeilToInt(Progress)}%)");
	}
}
