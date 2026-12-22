using System.Linq;
using Godot;

// A weapon that puts mines into space instead of shots. The host does that, and
// everyone sees them like enemies.
public partial class CraftLauncher : Gun
{
	// How many there can be at once. The oldest one makes room for a new one.
	[Export]
	public int MaxCraft = 3;

	// Behind the ship, or in front of the barrel
	[Export]
	public bool DropsBehind = false;

	private const float DropRoom = 34f;

	public override void SpawnBullet(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance = 0f)
	{
		int count = WeaponUpgrades.CountShells(this);

		for (int i = 0; i < count; i++)
			Drop(position, rotation, dealsDamage, (i - (count - 1) / 2f) * DropSide);
	}

	// How far apart two mines of the same shot are
	private const float DropSide = 70f;

	private void Drop(Vector2 position, float rotation, bool dealsDamage, float side)
	{
		CooldownLeft = 1.0 / FireRate;
		FightSounds.PlayShot(FireSound, position, OwnerId);

		// Only true on the host
		if (!dealsDamage || GetTree().CurrentScene is not Run run)
			return;

		Ship ship = run.Ships.FirstOrDefault(other => other.OwnerId == OwnerId);

		if (ship == null)
			return;

		Enemy[] mine = run.Enemies
			.Where(enemy => enemy.SceneFilePath == BulletScene.ResourcePath && IsMine(enemy, ship))
			.OrderByDescending(enemy => enemy.Id)
			.ToArray();

		if (mine.Length >= MaxCraft)
			run.JumpAway(mine[0]);

		Vector2 place = DropsBehind
			? ship.ToGlobal(new Vector2(side, ship.Radius + DropRoom))
			: position;
		Enemy craft = run.SpawnEnemy(BulletScene, place, rotation + Mathf.Pi / 2f);

		if (craft is OwnMine dropped)
			dropped.BelongTo(OwnerId, ItemId, DamageFactor, Upgrades);
	}

	private static bool IsMine(Enemy enemy, Ship ship)
	{
		return enemy is OwnMine mine && mine.OwnerId == ship.OwnerId;
	}
}
