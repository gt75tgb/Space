using System;

// What a weapon fires. Every weapon has exactly one, in WeaponDatabase.tres. Every augment has
// one or more and only goes on weapons with one of them, see Augments.
//
// What else counts is the type of the weapon: its size and its kind of damage. FiringType is
// how it works inside, and players never read it.
[Flags]
public enum WeaponStyle
{
	// Forgotten. No augment works with such a weapon.
	None = 0,

	// Lasers, lightning, and the lines of those that help others
	Beam = 1,

	Missile = 2,

	Bullet = 4,

	// Shells and balls that burst
	Artillery = 8,

	// Hangars
	Craft = 16,

	// For augments that go with everything
	Any = Beam | Missile | Bullet | Artillery | Craft
}
