// What everyone sees before a fight starts: the scene of every kind of enemy
// and how many there are, but not where they are. Primes is 0 for
// normal ones, and for prime ones the number of their trick and one more.
public readonly record struct FightPreview(string[] Enemies, int[] Counts, int[] Primes);
