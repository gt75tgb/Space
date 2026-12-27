using System;

// Damage goes through the shield first, then the armor and then the hull. Every
// kind of damage is better against some of them than against others.
public static class DamageRules
{
	public static float VersusShield(DamageKind kind) => kind switch
	{
		DamageKind.Energy => 0.75f,
		DamageKind.Kinetic => 1.25f,
		DamageKind.Plasma => 0.5f,
		_ => 1f
	};

	// Nothing is strong against armor, because it is rarer than shields and hull
	public static float VersusArmor(DamageKind kind) => kind switch
	{
		DamageKind.Kinetic => 0.5f,
		_ => 1f
	};

	public static float VersusHull(DamageKind kind) => kind switch
	{
		DamageKind.Kinetic => 0.75f,
		DamageKind.Plasma => 1.25f,
		_ => 1f
	};

	// Small weapons are made for drones and missiles, so they do more to missiles, and
	// less to enemies that are as big as a medium ship or bigger. Size is that of
	// Enemy.Size.
	public const float SmallVersusMissile = 2f;
	public const float MediumSize = 65f;
	public const float LargeSize = 140f;

	public static float VersusTarget(bool isSmallWeapon, Godot.Node2D body)
	{
		if (!isSmallWeapon || body is not Enemy { IsObstacle: false, IsFriendly: false } enemy)
			return 1f;

		if (enemy is Missile)
			return SmallVersusMissile;

		return enemy.Size >= LargeSize ? 0.7f : enemy.Size >= MediumSize ? 0.8f : 1f;
	}

	// Takes what it can from one layer. Returns the damage that is left for the
	// next one, without the factor of this one.
	public static float Absorb(ref float layer, float damage, float factor)
	{
		float left = Math.Max(damage - layer / factor, 0f);

		layer = Math.Max(layer - damage * factor, 0f);
		return left;
	}

	// For the market and the loadout, empty when there is nothing special
	public static string Describe(DamageKind kind) => kind switch
	{
		DamageKind.Energy => "Energy: weak against shields",
		DamageKind.Kinetic => "Kinetic: strong against shields, not armor",
		DamageKind.Plasma => "Plasma: strong against hull",
		_ => ""
	};
}
