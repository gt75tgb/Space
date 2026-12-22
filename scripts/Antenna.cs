using Godot;

// Calls one kind of squad for the Commander, see CommanderShip.
public partial class Antenna : Enemy
{
	[Export]
	public PackedScene Calls;

	[Export]
	public int CallCount = 4;

	protected override bool HasSmallGuns => false;

	private const float CallDistance = 150f;

	private static readonly Color SignalColor = new(2.2f, 0.9f, 0.4f);

	public override bool TakesTurns => false;
	public override bool DrawsOwnWarning => true;

	// Host only
	public void Announce(double seconds)
	{
		Warn(seconds);

		string who = GameData.GetEnemy(Calls).Name.ToLower();
		Run.Say($"The Commander is calling: {who}. Destroy the blinking antenna to stop it", false);
	}

	public void Call()
	{
		int count = CallCount + CallCount / 2 * (Run.PlayerCount - 1);

		for (int i = 0; i < count; i++)
		{
			if (!Run.Encounter.HasRoom)
				return;

			Vector2 way = Vector2.FromAngle(i * Mathf.Tau / count);
			Enemy enemy = Run.SpawnEnemy(Calls, Position + way * 40f, way.Angle() + Mathf.Pi / 2f);

			enemy.LeavesTo = Run.Encounter.KeepInside(Position + way * CallDistance);
		}

		Run.Flash(Position, 160f, Run.JumpColor, BlastKind.Jump);
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		if (WarningLeft <= 0.0)
			return;

		for (int i = 0; i < 3; i++)
		{
			float part = Mathf.PosMod((float)-WarningLeft * 0.8f + i / 3f, 1f);
			DrawArc(Vector2.Zero, 40f + 170f * part, 0f, Mathf.Tau, 48, new Color(SignalColor, 1f - part), 4f);
		}
	}
}
