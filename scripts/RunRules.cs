// Everything that the difficulty and the NG+ level of a run change. Each level
// keeps the rules of all levels before it. Everything else only asks this.
public readonly record struct RunRules(Difficulty Difficulty, int Level, RunMode Mode = RunMode.Run)
{
	public const int MaxLevel = 10;

	// What each level adds, from NG+1 on, and what it means in the story: the enemy learns from
	// the wrecks that the party leaves behind
	public static readonly (string Name, string Text, string Line)[] Levels =
	{
		("More enemies", "Fights have 20% more threat", "They have found one of your wrecks. They send more."),
		("Stronger enemies", "15% more hull, armor and shield", "Their armor is new. It looks a bit like yours."),
		("Stronger elites", "25% more hull, armor and shield, and one more squad",
			"The best of them have trained against your guns."),
		("Less help", "Repairs only fill 75%, and only 15% of the ammo comes back",
			"The stations are tired, and can't say why."),
		("Stronger bosses", "25% more hull, armor and shield", "Something very big has practised."),
		("More twists", "More surprises and conditions, also both at once",
			"This day has been used so often that it tears."),
		("Heavier weapons", "Enemies do 15% more damage", "They fire your own shells at you, only bigger."),
		("The worst come early", "Special and rare enemies from stop 3 on",
			"This time they don't wait for you."),
		("Hard times", "Markets cost 20% more, and you start with 80% hull",
			"Your ships come home older than they left."),
		("The end of the line", "Two bosses, one after the other",
			"Somebody has put all the wrecks into one row, and counted them.")
	};

	private bool Has(int level) => Level >= level;

	// Every wave of an arena is a hard one, whatever the difficulty is
	private const float ArenaThreat = 1.35f;

	private bool IsArena => Mode == RunMode.Arena;

	public float Threat =>
		DifficultyRules.GetBudget(Difficulty) * (Has(1) ? 1.2f : 1f) * (IsArena ? ArenaThreat : 1f);

	// There is a prime enemy in every fight where one fits, from the first one on
	public bool AlwaysHasPrime => IsArena;

	public float EnemyStrength => Has(2) ? 1.15f : 1f;

	public float EliteStrength => Has(3) ? 1.25f : 1f;
	public int ExtraEliteSquads => Has(3) ? 1 : 0;

	// In percent
	// Of the hull and of all ammo, in percent
	public int RepairPart => Has(4) ? 75 : 100;
	public int FightAmmo => Has(4) ? 15 : 25;

	public float BossStrength => Has(5) ? 1.25f : 1f;

	// In percent, but only of the normal fights that can have one. The first fight and
	// those with a condition can't, so that 75 is about one surprise in a run.
	public int SurpriseChance => Has(6) ? 90 : 75;
	public int ConditionChance => Has(6) ? 35 : 25;
	public bool CanHaveBoth => Has(6);

	public float EnemyDamage => Has(7) ? 1.15f : 1f;

	// From which depth on enemies can be plated, charged or volatile, and how many
	// steps of it earlier than normal rare ones come
	public int FirstVariantRow => Has(8) ? 2 : Sectors.Steps;
	public int RareRowsEarlier => Has(8) ? 9 : 0;

	public float PriceFactor => Has(9) ? 1.2f : 1f;
	public int StartingHull => Has(9) ? 80 : 100;

	public bool HasTwoBosses => Has(10);

	// For example "Hard, NG+3"
	public string Name => Level > 0 ? $"{Difficulty}, NG+{Level}" : Difficulty.ToString();
}
