using System.Collections.Generic;
using Godot;

// The XP that a run has given, on the last screen. The bar stops at every new level, until
// the player has seen what that has opened.
public partial class FactionResult : Control
{
	private const float EmblemSize = 60f;
	private const float TextLeft = 78f;

	// So that the full bar can be seen before something covers it
	private const double FullTime = 0.25;

	private Faction _faction;
	private FactionBar _bar;
	private Label _title;
	private Label _news;

	// Where the bar is now, and where it has to go
	private int _shown;
	private int _xp;
	private int _levelBefore;

	public override void _Ready()
	{
		_faction = Progress.PickedFaction;

		if (_faction == Faction.None)
			return;

		int earned = GetNode<RunManager>("/root/RunManager").EarnedXp;
		float width = Size.X - TextLeft;

		_xp = Progress.GetXp(_faction);
		_shown = _xp - earned;
		_levelBefore = Factions.GetLevel(_shown);

		AddChild(new FactionEmblem(_faction, EmblemSize) { Size = Vector2.One * EmblemSize });

		_title = AddText(0f, width, Factions.GetColor(_faction));

		Label gain = AddText(0f, width, Colors.White);
		gain.Text = Words.T($"+{earned} XP");
		gain.HorizontalAlignment = HorizontalAlignment.Right;

		_bar = new FactionBar(_faction, Vector2.Zero)
		{
			Position = new Vector2(TextLeft, 28f),
			Size = new Vector2(width, 22f)
		};
		AddChild(_bar);

		_news = AddText(54f, width, UiStyle.Good);
		ShowLevel(_levelBefore);
		Grow();
	}

	private Label AddText(float top, float width, Color color)
	{
		Label label = Popup.CreateLabel("", 16, color);

		label.Position = new Vector2(TextLeft, top);
		label.Size = new Vector2(width, 24f);
		AddChild(label);
		return label;
	}

	private void ShowLevel(int level)
	{
		_title.Text = Words.T($"{Factions.GetName(_faction)}, level {level}");

		if (level > _levelBefore)
			_news.Text = Words.T("New: ") + string.Join(". ", Factions.DescribeNew(_faction, _levelBefore, level));
	}

	// To the next level, or as far as the XP goes
	private void Grow()
	{
		int next = Factions.GetLevel(_shown) + 1;

		if (next > Factions.MaxLevel || _xp < Factions.GetTotalXp(next))
		{
			_bar.Grow(_shown, _xp);
			return;
		}

		int full = Factions.GetTotalXp(next);
		Tween tween = _bar.Grow(_shown, full);

		tween.TweenInterval(FullTime);
		tween.TweenCallback(Callable.From(() =>
		{
			_shown = full;
			ShowUnlocks(next, new Queue<Unlock>(Unlock.Find(_faction, next)));
		}));
	}

	// One after the other, and then the bar goes on
	private void ShowUnlocks(int level, Queue<Unlock> unlocks)
	{
		if (unlocks.TryDequeue(out Unlock unlock))
		{
			UnlockPopup.Open(this, _faction, level, unlock).Closed += () => ShowUnlocks(level, unlocks);
			return;
		}

		ShowLevel(level);
		Grow();
	}
}
