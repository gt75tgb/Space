// The sounds of fights that don't belong to a gun, each with a file in
// audio/fight. Guns have theirs in their scene, see Gun.FireSound.
public enum FightSound
{
	// Hits on somebody else, and on the own ship
	HitShield,
	HitArmor,
	HitHull,
	HurtArmor,
	HurtHull,
	Bump,

	ExplosionSmall,
	ExplosionMedium,
	ExplosionLarge,
	JumpWarning,
	Jump,
	Collect,
	Wormhole,
	WormholeClose,
	Rift,
	Flare,

	// Things in built arenas
	Zap,
	Hiss,
	DoorShut,
	Found,

	EnemyMissile,
	EnemyTorpedo,
	MineDrop,

	// About the own ship and its weapons
	Reloaded,
	Empty,

	// Warnings. They make everything else quieter for a moment.
	WarnShieldBroken,
	WarnShieldBack,
	WarnLowHull,
	WarnMissile,
	WarnTorpedo,
	WarnAim,
	WarnCharge,
	WarnLastSeconds,
	WarnWormhole,
	WarnFlare,
	BossPhase,

	// Utility items, with the same names as UtilityKind
	UseAfterburner,
	UseEmpPulse,
	UseDecoy,
	UseRepairKit,
	UseTeleport,
	UseDirectedShield,
	UseShieldWave,
	UseShieldLink,
	UseSlowField,
	UseOvercharge,
	UsePowerWave,
	UseFireAtWill,
	UseAnchor,
	UseSmokeScreen,
	UseSentryTurret,
	UseSupplyDrone,
	UseFastCharger,
	UseCountermeasures
}
