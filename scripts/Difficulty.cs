// Chosen by the host in the lobby. Decides how much threat fights have to spend
// on enemies, and nothing else.
public enum Difficulty
{
	Easy,
	Normal,
	Hard,
	Brutal
}

public static class DifficultyRules
{
	// 1 is what the fights were made for
	public static float GetBudget(Difficulty difficulty) => difficulty switch
	{
		Difficulty.Easy => 0.7f,
		Difficulty.Hard => 1.4f,
		Difficulty.Brutal => 1.8f,
		_ => 1f
	};
}
