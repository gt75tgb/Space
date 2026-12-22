using Godot;

// What everyone sees before a fight starts: the scene of every kind of enemy
// and how many there are, and where the first group comes from.
public readonly record struct FightPreview(string[] Enemies, int[] Counts, int[] Primes, Vector2[] Places);
