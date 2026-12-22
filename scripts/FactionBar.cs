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

	public void ShowXp(int xp)
	{
		var (now, cost) = Factions.GetProgress(xp);

		Show(
			Factions.GetLevel(xp) == Factions.MaxLevel ? "Highest level" : $"{now} / {cost} XP",
			cost,
			(now, Factions.GetColor(_faction))
		);
	}

	// Fills up from what there was before. Starts again at zero with every new level.
	public void Grow(int from, int to)
	{
		ShowXp(from);
		CreateTween()
			.TweenMethod(Callable.From<float>(xp => ShowXp(Mathf.RoundToInt(xp))), (float)from, (float)to, FillTime)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out)
			.SetDelay(0.4);
	}
}
