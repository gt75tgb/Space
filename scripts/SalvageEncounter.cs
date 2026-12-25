using System.Linq;
using Godot;

// Over when every crate is collected or stolen. The reward depends on how many
// the party got. Progress is that number.
public partial class SalvageEncounter : CombatEncounter
{
	private static readonly Color CollectColor = new(0.6f, 1.8f, 0.8f);

	public override float RewardShare => ProgressMax > 0f ? Progress / ProgressMax : 0f;

	public override string ResultText => $"You got {Progress} of {ProgressMax} crates";

	public override bool IsWon =>
		ProgressMax > 0f && !Run.Enemies.Any(enemy => enemy is Crate);

	protected override void OnEnemyArrived(Enemy enemy)
	{
		if (enemy is Crate)
			ProgressMax++;
	}

	// Host only
	public void Collect(Crate crate)
	{
		if (!Run.RemoveEnemy(crate))
			return;

		Progress++;
		Run.Flash(crate.Position, 90f, CollectColor, BlastKind.Collect);
	}

	public override string GetStatus()
	{
		return Words.T($"{base.GetStatus()} ({Progress} of {ProgressMax} collected)");
	}
}
