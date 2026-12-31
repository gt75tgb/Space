using System.Linq;

// A turret or the generator of a section of the Ring. The number of the section is its
// Chain. The turrets of a section have a shield for as long as its generator is there.
public partial class RingPart : Enemy
{
	// The turrets don't count for themselves, but an invader can fire them
	public override bool CanBeFlown => IsAlive && !IsQueuedForDeletion() && Mounts.Count > 0;

	private bool IsGenerator => Mounts.Count == 0;

	// What the party should shoot at first
	public bool IsNext => IsGenerator || !HasGenerator;

	private bool HasGenerator => Run.Enemies.Any(other =>
		other is RingPart { IsGenerator: true } && other.Chain == Chain && other.IsAlive);

	// All sections together, until enough of them are gone
	public override bool Protects(Enemy other)
	{
		return base.Protects(other) && !RingEncounter.IsExposed(Run);
	}

	protected override void Move(double delta)
	{
		if (Shield is { Current: > 0f } shield && !HasGenerator)
			shield.Drain();
	}
}
