using Godot;

// The three parts of a run. Each one has a map of its own and ends with a boss. Depth is
// how far a party is over all of them, from 0 to 29. It isn't the number of the stop,
// because a sector has more stops than steps of the depth, see RunMap.GetDepth.
public static class Sectors
{
	public const int Count = 3;

	// Of the depth in every sector, and also in every round of an arena
	public const int Steps = 10;
	public const int Depth = Count * Steps;

	private static readonly string[] Names = { "The human worlds", "The stone front", "The nests" };
	private static readonly string[] Places = { "in the human worlds", "at the stone front", "in the nests" };

	// What is said about them on the way there. The first one has the opening instead.
	private static readonly string[] Lines =
	{
		"",
		"They held it for sixty years. Now they hold it for somebody else.",
		"Nobody from the Accord has ever been here and come back."
	};

	// The mirrors around the black hole, in the second half of the last sector
	public const string LoomLine = "Eleven million mirrors, and all of them look at you";

	// Of the stars and everything else behind the map
	private static readonly Color[] Colors =
	{
		new(0.75f, 0.87f, 1f),
		new(0.6f, 1f, 0.86f),
		new(1f, 0.6f, 0.56f)
	};

	// How much tougher and more dangerous enemies are there, because the party gets
	// better all the time
	private static readonly float[] Strengths = { 1f, 1.25f, 1.6f };
	private static readonly float[] Damages = { 1f, 1.15f, 1.3f };

	// Normal enemies get tougher and more dangerous with every stop, and this is how much more
	// at the last one. Fights with an elite or a boss only follow the sector, because they are
	// balanced one by one.
	private const float LastStrength = 0.64f;
	private const float LastDamage = 0.3f;

	// What comes on top of that after the first boss, see GetLateness
	private const float LateStrength = 0.2f;
	private const float LateDamage = 0.15f;

	// Below 1, so that most of it is already there in the second sector
	private const float LatenessCurve = 0.6f;

	// Below 1, so that it rises faster in the first half of a run
	private const float AggressionCurve = 0.65f;

	// An arena goes on after the last sector. What every further round adds.
	private const float StrengthPerRound = 0.15f;
	private const float DamagePerRound = 0.05f;

	public static string GetName(int sector) => Names[Mathf.Min(sector, Count - 1)];
	public static string GetLine(int sector) => Lines[Mathf.Min(sector, Count - 1)];

	// Where a party is, and the same in the middle of a sentence
	public static string GetPlace(int depth) => IsAtBlackHole(depth) ? "The Loom" : Names[Get(depth)];
	public static string DescribePlace(int depth) => IsAtBlackHole(depth) ? "at the Loom" : Places[Get(depth)];

	public static Color GetColor(int sector) => Colors[sector % Count];
	public static float GetStrength(int depth) => Strengths[Get(depth)] * (1f + StrengthPerRound * GetLateRounds(depth));
	public static float GetDamage(int depth) => Damages[Get(depth)] * (1f + DamagePerRound * GetLateRounds(depth));

	// Hardness is the depth without steps, see RunMap.GetHardness
	public static float GetNormalStrength(float hardness) =>
		(1f + LastStrength * GetAggression(hardness) + LateStrength * GetLateness(hardness)) * (1f + StrengthPerRound * GetLateRounds((int)hardness));
	public static float GetNormalDamage(float hardness) =>
		(1f + LastDamage * GetAggression(hardness) + LateDamage * GetLateness(hardness)) * (1f + DamagePerRound * GetLateRounds((int)hardness));

	// How boldly enemies fight, from 0 at the first stop to 1 at the last one: how close
	// they come, how many attack at once, how long they wait between two attacks, and how
	// much of the threat goes into strong ones. Nobody flies faster because of it.
	public static float GetAggression(float hardness) =>
		Mathf.Pow(Mathf.Clamp(hardness / (Depth - 1), 0f, 1f), AggressionCurve);

	// How far the party is after the first sector, which nothing of this makes harder: 0 until
	// its boss, and 1 at the last stop.
	public static float GetLateness(float hardness)
	{
		const float start = Steps - 1;
		return Mathf.Pow(Mathf.Clamp((hardness - start) / (Depth - 1 - start), 0f, 1f), LatenessCurve);
	}

	// Always 0 in a run
	private static int GetLateRounds(int depth) => Mathf.Max(depth / Steps - (Count - 1), 0);

	public static int Get(int depth) => Mathf.Clamp(depth / Steps, 0, Count - 1);

	// The second half of the last sector, and everything after it in an arena
	public static bool IsAtBlackHole(int depth) => depth >= Depth - Steps / 2;

	// For example "stop 4 of 36"
	public static string DescribeStop(int stop) => Words.T($"stop {stop + 1} of {Count * RunMap.Rows}");
}
