using System.Linq;
using Godot;

// Holds on to a gun, which can't do anything as long as it is there. The biggest
// guns come first.
public partial class Breacher : ClingingEnemy
{
	// How close it has to be to a gun to block it. Every machine works that out
	// by itself.
	private const float BlockDistance = 24f;

	public bool Blocks(GunMountScript mount)
	{
		return IsAlive && GlobalPosition.DistanceTo(mount.GlobalPosition) < BlockDistance;
	}

	protected override Vector2? PickPlace(Ship ship)
	{
		GunMountScript mount = ship.Mounts
			.Where(mount => mount.Weapon is { IsHangar: false })
			.Where(mount => !Run.Enemies.Any(enemy =>
				enemy != this && enemy is Breacher other && other.Blocks(mount)))
			.OrderByDescending(mount => mount.SlotType)
			.ThenBy(mount => mount.GlobalPosition.DistanceSquaredTo(GlobalPosition))
			.FirstOrDefault();

		return mount?.GlobalPosition;
	}

	protected override bool Cling(double delta) => true;
}
