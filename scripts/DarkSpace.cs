using System.Linq;
using Godot;

// Enemies can only be seen close to a ship of the party, or while they fire.
public partial class DarkSpace : FightCondition
{
	private const float Sight = 900f;
	private const float WingSight = 400f;

	private static readonly Color Darkness = new(0f, 0f, 0.015f, 0.55f);

	public override bool HasArrows => false;

	public override void _Ready()
	{
		// Over the stars, and below everything else
		ZIndex = -9;
	}

	public override bool CanBeSeen(Enemy enemy)
	{
		// What belongs to the arena, and what is on its way to hit somebody
		if (enemy.IsObstacle || enemy.IsFriendly || enemy is Missile || enemy.WarningLeft > 0.0)
			return true;

		return enemy.Mounts.Any(mount => mount.Gun?.CooldownLeft > 0.0) ||
			Run.Wings.All.Any(wing => wing.IsOwn && wing.Count > 0 && wing.Center.DistanceTo(enemy.Position) < WingSight) ||
			Run.Ships.Any(ship => ship.Position.DistanceTo(enemy.Position) - enemy.Size < Sight);
	}

	public override void _Process(double delta)
	{
		foreach (Enemy enemy in Run.Enemies)
			enemy.Visible = CanBeSeen(enemy);
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(-Encounter.ArenaSize, Encounter.ArenaSize * 2f), Darkness);
	}
}
