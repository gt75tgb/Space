using Godot;

// More enemies than anybody could destroy. Over when the jump drive is ready.
public partial class HoldOutEncounter : CombatEncounter
{
	[Export]
	public float Seconds = 90f;

	protected override MoreEnemies More => MoreEnemies.WhenQuiet;

	public override bool IsWon => TimeLeft <= 0f;

	public override bool LeftoversEscape => true;

	public override string ResultText => "The jump drive is ready. We are out of here!";

	public override void _Ready()
	{
		base._Ready();
		TimeLeft = Seconds;
	}

	public override void Tick(double delta)
	{
		base.Tick(delta);
		TimeLeft = Mathf.Max(TimeLeft - (float)delta, 0f);
	}
}
