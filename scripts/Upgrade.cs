using System;

// The four upgrades of every firing type, in the order of FiringType. Each one is
// a single bit, so a gun can carry all that it has in one number.
[Flags]
public enum Upgrade : uint
{
	None = 0,

	// Guns
	HeavyRounds = 1u << 0,
	Piercing = 1u << 1,
	Ranging = 1u << 2,
	StoppingPower = 1u << 3,

	// Blasts
	BigBlast = 1u << 4,
	DirectHit = 1u << 5,
	MoreShells = 1u << 6,
	Cloud = 1u << 7,

	// Missiles
	BigWarheads = 1u << 8,
	Homing = 1u << 9,
	FastLoading = 1u << 10,
	FastStart = 1u << 11,

	// Beams
	QuickStart = 1u << 12,
	Focus = 1u << 13,
	Sweep = 1u << 14,
	Efficient = 1u << 15,

	// Lightning
	HighVoltage = 1u << 16,
	MoreBolts = 1u << 17,
	Discharge = 1u << 18,
	Paralysis = 1u << 19,

	// Small guns
	SmallHeavyRounds = 1u << 20,
	SharpEyes = 1u << 21,
	Interceptor = 1u << 22,
	RapidFire = 1u << 23,

	// Helpers
	StrongBeam = 1u << 24,
	LongArm = 1u << 25,
	TwoAtOnce = 1u << 26,
	Afterglow = 1u << 27,

	// Hangars
	BiggerWing = 1u << 28,
	Dogfighters = 1u << 29,
	FirstStrike = 1u << 30,
	QuickDeck = 1u << 31
}
