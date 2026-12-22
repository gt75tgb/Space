// A change to a normal enemy. The first ones ask for another weapon.
public enum EnemyVariant
{
	None,

	// Extra armor
	Plated,

	// Extra shield
	Charged,

	// Explodes when it is destroyed, and hurts both sides
	Volatile,

	// Rare, and stronger in everything, see Enemy.PrimeHealth
	Prime
}
