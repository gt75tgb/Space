// Something that is put on one weapon and makes it better, all by itself. Saves and messages
// have these numbers, so a new one gets a number that was never used, and none ever changes.
public enum Augment
{
	None = 0,

	// These do something to whoever is hit, see ShipAugments
	PlasmaFire = 61,
	Electrified = 62,
	HighVelocity = 63,
	DeepFrost = 64,
	Siphon = 65,
	Grudge = 66,
	PointBlank = 67,
	Ambush = 68,
	Overkill = 69,
	ChainReaction = 70,
	Undertow = 71,
	Recycler = 72,
	Finisher = 73,
	BlindSide = 74,
	Rampage = 75,
	Suppression = 76,
	Bypass = 77,
	BeamSustainer = 78,
	HeavyProjectiles = 79,

	// And these change the gun and its shots. 100 and more is the bit of the Upgrade that
	// they are, see Augments.GetUpgrade.
	HeavyRounds = 100,
	Piercing = 101,
	Ranging = 102,
	StoppingPower = 103,
	BigBlast = 104,
	DirectHit = 105,
	MoreShells = 106,
	Cloud = 107,
	BigWarheads = 108,
	Homing = 109,
	FastLoading = 110,
	FastStart = 111,
	QuickStart = 112,
	Focus = 113,
	Sweep = 114,
	Efficient = 115,
	HighVoltage = 116,
	MoreBolts = 117,
	Discharge = 118,
	Paralysis = 119,

	HotLoads = 120,
	SharpEyes = 121,
	Interceptor = 122,
	RapidFire = 123,
	StrongBeam = 124,
	LongArm = 125,
	TwoAtOnce = 126,
	Afterglow = 127,
	BiggerWing = 128,
	Dogfighters = 129,
	FirstStrike = 130,
	QuickDeck = 131
}
