// What everyone sees before a fight starts: the scene of every kind of enemy
// and how many there are, but not where they are.
public readonly record struct FightPreview(string[] Enemies, int[] Counts, int[] Primes);
