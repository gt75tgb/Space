using System.Linq;
using Godot;

// Fetch a box on one side of the arena and carry it to the other one. New squads come for
// as long as that takes, and faster and faster, so it pays to hurry. Progress is 1 while
// somebody has the box.
public partial class BlackBoxEncounter : CombatEncounter
{
	private static readonly Color ExitColor = new(0.4f, 1.3f, 0.8f);

	[Export]
	public Vector2 Exit = new(-1450f, 0f);

	[Export]
	public float ExitRadius = 300f;

	private bool _isDone;

	// Weaker and slower than in the Blockade run, because the way is twice as long and
	// whoever has the box can't fire the big weapons
	private static readonly MoreEnemies Stream = new(0.15f, 15.0, 14.0, 7.0);

	protected override MoreEnemies More => Stream;
	protected override float StartThreat => 0.75f;

	public override bool IsWon => _isDone;

	public override bool LeftoversEscape => true;

	public override string ResultText => "The box is safe!";

	public override Vector2? GoalPlace => Progress > 0f ? Exit : null;

	public override void Tick(double delta)
	{
		base.Tick(delta);

		BlackBox box = Run.Enemies.OfType<BlackBox>().FirstOrDefault();

		if (box == null)
			return;

		Progress = box.IsCarried ? 1f : 0f;
		_isDone = box.IsCarried && box.Position.DistanceTo(Exit) < ExitRadius;
	}

	public override string GetStatus()
	{
		return Progress > 0f
			? Words.T($"{Data.EncounterName}: Carry the box into the green circle in the west")
			: base.GetStatus();
	}

	public override void _Draw()
	{
		base._Draw();
		DrawCircle(Exit, ExitRadius, new Color(ExitColor, 0.05f));
		DrawArc(Exit, ExitRadius, 0f, Mathf.Tau, 72, new Color(ExitColor, 0.7f), 4f);
	}
}
