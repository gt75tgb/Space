using System.Linq;
using Godot;

// Won when everyone who is left has reached the top of the arena. New squads come for as
// long as that takes, and faster and faster, so it pays to hurry.
public partial class BlockadeEncounter : CombatEncounter
{
	private static readonly Color ZoneColor = new(0.4f, 1.3f, 0.8f);

	// Height of the zone at the top
	[Export]
	public float ZoneHeight = 420f;

	private static readonly MoreEnemies Stream = new(0.2f, 10.0, 12.0, 5.0);

	protected override MoreEnemies More => Stream;
	protected override float StartThreat => 0.75f;

	private float ZoneEdge => -ArenaSize.Y / 2f + ZoneHeight;

	private bool IsAcross(Ship ship) => ship.GlobalPosition.Y < ZoneEdge;

	public override string ResultText => "You got through!";

	public override bool IsWon => Run.Ships.Count > 0 && Run.Ships.All(IsAcross);

	public override string GetStatus()
	{
		int across = Run.Ships.Count(IsAcross);
		return Words.T($"{base.GetStatus()} ({across} of {Run.Ships.Count} are there)");
	}

	public override void _Draw()
	{
		base._Draw();

		var zone = new Rect2(-ArenaSize / 2f, new Vector2(ArenaSize.X, ZoneHeight));

		DrawRect(zone, new Color(ZoneColor, 0.07f));
		DrawLine(
			new Vector2(-ArenaSize.X / 2f, ZoneEdge),
			new Vector2(ArenaSize.X / 2f, ZoneEdge),
			new Color(ZoneColor, 0.7f),
			5f
		);
	}
}
