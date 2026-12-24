// The root of every scene a gun can fire.
public interface IShot
{
	// Only true on the host. Everywhere else a shot is just a picture.
	bool DealsDamage { get; set; }

	float Damage { get; set; }

	DamageKind Kind { get; set; }

	// The player who fired it, 0 for enemies
	long OwnerId { get; set; }

	// The item that fired it, see Attacker
	int ItemId { get; set; }

	// The layers it can hit, so the same shot works for both sides
	uint CollisionMask { get; set; }

	// What the levels of its gun have given it
	Upgrade Upgrades { get; set; }

	// Fired by a small weapon, see DamageRules.VersusTarget
	bool IsSmall { get; set; }
}
