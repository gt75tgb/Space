using Godot;

// The level in a faction and the XP for the next one.
public partial class FactionBar : StatBar
{
	private const float FillTime = 1.2f;

	private Faction _faction;

	public FactionBar(Faction faction, Vector2 size)
	{
		_faction = faction;
		CustomMinimumSize = size;
	}

	// Godot creates one of these without arguments when it loads the script
	public FactionBar()
	{
	}

	public void ShowXp(int xp) => ShowXp(xp, Factions.GetLevel(xp));

	// With the level before it the bar is full, instead of empty in the next one
	private void ShowXp(int xp, int level)
	{
		if (level == Factions.MaxLevel)
		{
			Show("Highest level", 1f, (1f, Factions.GetColor(_faction)));
			return;
		}

		int before = Factions.GetTotalXp(level);
		int cost = Factions.GetTotalXp(level + 1) - before;

		Show(Words.T($"{xp - before} / {cost} XP"), cost, (xp - before, Factions.GetColor(_faction)));
	}

	// Fills up from what there was before, at most to the end of that level
	public Tween Grow(int from, int to)
	{
		int level = Factions.GetLevel(from);
		Tween tween = CreateTween();

		ShowXp(from, level);
		tween.TweenMethod(
				Callable.From<float>(xp => ShowXp(Mathf.RoundToInt(xp), level)),
				(float)from,
				(float)to,
				FillTime
			)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out)
			.SetDelay(0.4);
		return tween;
	}
}
