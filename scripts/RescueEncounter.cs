using System.Linq;
using Godot;

// Survivors wait in lifepods somewhere in the debris. Over when every pod is saved,
// or when the time is up and their air has run out. The reward depends on how many
// were saved. Progress is that number.
public partial class RescueEncounter : CombatEncounter
{
	[Export]
	public float Seconds = 150f;

	// A bit more time for every further player, because the field is bigger
	[Export]
	public float SecondsPerPlayer = 15f;

	private static readonly Color RescueColor = new(0.6f, 1.8f, 0.8f);

	protected override MoreEnemies More => MoreEnemies.WhenQuiet;

	private bool _hasStarted;

	public override float RewardShare => ProgressMax > 0f ? Progress / ProgressMax : 0f;

	public override string ResultText => $"You saved {Progress} of {ProgressMax} survivors";

	public override bool IsWon => _hasStarted && !Run.Enemies.Any(enemy => enemy is Lifepod && enemy.IsAlive);

	// Nothing can hit the pods, so nobody should waste shots on them
	public override bool MayTarget(Enemy enemy, Node2D target) => target is not Lifepod;

	// The enemies have nothing left to look for
	public override bool LeftoversEscape => true;

	public override void _Ready()
	{
		base._Ready();
		TimeLeft = Seconds + SecondsPerPlayer * (Run.PlayerCount - 1);
	}

	public override void Tick(double delta)
	{
		base.Tick(delta);

		// The pods belong to the arena, so they are all there before the first tick
		if (!_hasStarted)
		{
			ProgressMax = Run.Enemies.Count(enemy => enemy is Lifepod);
			_hasStarted = true;
		}

		TimeLeft = Mathf.Max(TimeLeft - (float)delta, 0f);

		if (TimeLeft > 0f)
			return;

		// A copy, because they are taken out
		foreach (Lifepod pod in Run.Enemies.OfType<Lifepod>().ToArray())
			Run.RemoveEnemy(pod);
	}

	// Host only
	public void Rescue(Lifepod pod)
	{
		Vector2 place = pod.Position;

		if (!Run.RemoveEnemy(pod))
			return;

		Progress++;
		Run.Flash(place, 90f, RescueColor, BlastKind.Collect);
	}

	public override string GetStatus()
	{
		return Words.T($"{base.GetStatus()} ({Progress} of {ProgressMax} saved)");
	}
}
