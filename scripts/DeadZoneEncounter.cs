using System.Linq;

// Won by destroying every jammer. The rest only defends them.
public partial class DeadZoneEncounter : CombatEncounter
{
	protected override MoreEnemies More => MoreEnemies.WhenQuiet;

	private bool _hasStarted;

	public override bool IsWon =>
		_hasStarted && !Run.Enemies.Any(enemy => enemy is Jammer && enemy.IsAlive);

	protected override void OnEnemyArrived(Enemy enemy)
	{
		_hasStarted |= enemy is Jammer;
	}

	public override string GetStatus()
	{
		int left = Run.Enemies.Count(enemy => enemy is Jammer && enemy.IsAlive);
		return Words.T($"{base.GetStatus()} ({left} left)");
	}
}
