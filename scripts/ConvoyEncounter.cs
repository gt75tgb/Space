using System.Linq;
using Godot;

// Over when every freighter is destroyed, or when the time is up and the rest
// of them jump away. The reward depends on how many were destroyed. Progress is
// that number.
public partial class ConvoyEncounter : CombatEncounter
{
	[Export]
	public float EscapeSeconds = 30f;

	public override float RewardShare => ProgressMax > 0f ? Progress / ProgressMax : 0f;

	public override string ResultText =>
		$"You destroyed {Progress} of {ProgressMax} freighters";

	// Even when some escorts haven't come yet
	public override bool IsWon =>
		ProgressMax > 0f && !Run.Enemies.Any(enemy => enemy is Freighter && enemy.IsAlive);

	// The escorts have nothing left to guard
	public override bool LeftoversEscape => true;

	public override void _Ready()
	{
		base._Ready();
		TimeLeft = EscapeSeconds;
	}

	public override void Tick(double delta)
	{
		base.Tick(delta);
		TimeLeft = Mathf.Max(TimeLeft - (float)delta, 0f);

		if (TimeLeft > 0f)
			return;

		// A copy, because they are taken out
		foreach (Freighter freighter in Run.Enemies.OfType<Freighter>().ToArray())
			Run.JumpAway(freighter);
	}

	protected override void OnEnemyArrived(Enemy enemy)
	{
		if (enemy is Freighter)
			ProgressMax++;
	}

	public override void OnEnemyDestroyed(Enemy enemy)
	{
		if (enemy is Freighter)
			Progress++;
	}

	public override string GetStatus()
	{
		return Words.T($"{base.GetStatus()} ({Progress} of {ProgressMax} destroyed)");
	}
}
