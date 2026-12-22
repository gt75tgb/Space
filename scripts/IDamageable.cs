// Anything a bullet can hurt. Only ever called on the host.
public interface IDamageable
{
	// Attacker is the player it came from and the item, default when it wasn't one.
	// Torpedoes ignore shields, so they go right to the armor.
	void TakeDamage(
		float damage,
		DamageKind kind = DamageKind.Normal,
		Attacker attacker = default,
		bool ignoresShields = false);
}
