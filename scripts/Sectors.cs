using Godot;

// The three parts of a run. Each one has a map of its own and ends with a boss. Depth is
// how far a party is over all of them: 0 is the first stop of the run and 29 the last.
public static class Sectors
{
	public const int Count = 3;
	public const int Depth = Count * RunMap.Rows;

	private static readonly string[] Names = { "The border", "The deep", "The core" };

	// Of the stars and everything else behind the map
	private static readonly Color[] Colors =
	{
		new(0.75f, 0.87f, 1f),
		new(0.6f, 1f, 0.86f),
		new(1f, 0.74f, 0.62f)
	};

	// How much tougher and more dangerous enemies are there, because the party gets
	// better all the time
	private static readonly float[] Strengths = { 1f, 1.2f, 1.45f };
	private static readonly float[] Damages = { 1f, 1.1f, 1.2f };

	// And how much more everything costs
	private static readonly float[] Prices = { 1f, 1.15f, 1.3f };

	public static string GetName(int sector) => Names[sector];
	public static Color GetColor(int sector) => Colors[sector];
	public static float GetStrength(int depth) => Strengths[Get(depth)];
	public static float GetDamage(int depth) => Damages[Get(depth)];
	public static float GetPrices(int sector) => Prices[sector];

	public static int Get(int depth) => Mathf.Clamp(depth / RunMap.Rows, 0, Count - 1);

	// For example "stop 4 of 30"
	public static string DescribeStop(int depth) => $"stop {depth + 1} of {Depth}";
}
