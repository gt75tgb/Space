// The collision layers, as the bits that layer and mask properties use.
public static class Layers
{
	public const uint Players = 1;
	public const uint Enemies = 2;

	// Stops everything, such as asteroids
	public const uint Obstacles = 4;

	// Stops ships but not bullets, such as the edge of the arena
	public const uint Walls = 8;

	// Only stops what enemies fire
	public const uint Decoys = 16;

	// Explodes when energy hits it. Nothing else notices it, see Gun.ShotMask.
	public const uint Gas = 32;

	// Shield bubbles, and the directed shields of players. They only stop what
	// the other side fires, and never ships.
	public const uint PlayerShields = 64;
	public const uint EnemyShields = 128;
	public const uint Shields = PlayerShields | EnemyShields;

	// Missiles and mines don't hurt their own side
	public const uint HitByBlasts = Players | PlayerShields | Decoys;

	// Gas and volatile enemies hurt both sides
	public const uint BothSides = Players | Enemies | Shields;

	public const uint HitByPlayers = Enemies | EnemyShields | Obstacles | Gas;
	public const uint HitByEnemies = Players | PlayerShields | Obstacles | Decoys | Gas;
}
