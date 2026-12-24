using Godot;

// The lithoid frigate. Its two cannons take turns, so there is hardly a break, and two
// Spikes fly in between.
public partial class Basalt : OrbitingEnemy
{
	private const double CannonTime = 2.2;

	protected override bool MayFire(int mount)
	{
		// The cannons are the first two mounts
		return Mounts[mount].SlotType == SlotType.Small ||
			Mathf.PosMod(Age, CannonTime * 2.0) >= CannonTime == (mount == 1);
	}
}
