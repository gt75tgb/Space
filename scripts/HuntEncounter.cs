using System.Linq;

// Won when every target is destroyed, also those that come later. The others
// flee then. Progress is how many are left.
public partial class HuntEncounter : CombatEncounter
{
	// The way to the core of The Hulk is long, and would be empty at the end
	protected override MoreEnemies More => Built != null ? MoreEnemies.WhenQuiet : null;

	private bool _hasStarted;

	public override bool IsWon => _hasStarted && Progress <= 0f;

	public override bool LeftoversEscape => true;

	public override void Tick(double delta)
	{
		base.Tick(delta);
		Progress = CountTargets();
		_hasStarted = true;
	}

	public override string GetStatus()
	{
		// Nothing has been counted before the fight starts
		if (Progress <= 0f)
			return base.GetStatus();

		bool isThere = Run.Enemies.Any(enemy => enemy.IsAlive && IsTarget(enemy));
		string more = isThere ? "" : ", more on the way";

		return Words.T($"{base.GetStatus()} ({Progress} left{more})");
	}
}
