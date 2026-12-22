using Godot;

// Disappears where it hits or where the player points, without an explosion. What it
// leaves behind does the rest, see RiftHole.
public partial class RiftMissile : Bullet
{
	// Of the normal speed, with the upgrade
	private const float QuickStart = 1.6f;

	protected override bool BreaksApart => false;

	// Before it enters the tree, so that it still ends where the player points
	public void StartFast() => Speed *= QuickStart;

	protected override void Explode()
	{
		Explosion explosion = CreateExplosion();

		// Added later by the hole, and freed by it when the fight ends before that
		GetParent().AddChild(new RiftHole(explosion, OwnerId > 0));
	}
}
