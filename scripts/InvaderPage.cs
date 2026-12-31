using System.Collections.Generic;
using Godot;

// What an invader sees between two fights, while the party votes, shops and picks rewards: the
// map, the ships that they will meet, and what they have done so far. There is nothing to do.
public partial class InvaderPage : Control
{
	private const float MapScale = 0.7f;

	// The map is wider on phones, where the ships have a tab of their own
	private static readonly float RightSide = FightInput.IsTouch ? 1300f : 836f;
	private const float RightWidth = 292f;

	private RunManager _run;
	private Label _title;
	private Label _stats;

	public override void _Ready()
	{
		_run = GetNode<RunManager>("/root/RunManager");
		SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
		OffsetLeft = -576f;
		OffsetRight = 576f;
		OffsetTop = -324f;
		OffsetBottom = 324f;
		MouseFilter = MouseFilterEnum.Ignore;

		_title = AddText(30, Colors.White, new Rect2(24f, 20f, 784f, 44f));
		_title.Name = "TitleLabel";

		Label hint = AddText(14, UiStyle.Quiet, new Rect2(24f, 66f, 784f, 24f));

		hint.Name = "HintLabel";
		hint.Text = "Your turn comes with the next fight. Look at what they bring";

		Control map = MapScreen.CreateToLook(MapScale);

		map.Name = "Map";
		map.Position = new Vector2(24f, 104f);
		map.Size = map.CustomMinimumSize;
		AddChild(map);

		_stats = AddText(16, Colors.White, new Rect2(24f, 462f, 784f, 150f));
		_stats.Name = "StatsLabel";
		_stats.VerticalAlignment = VerticalAlignment.Top;

		AddChild(new PartyGear(RightWidth) { Name = "Party", Position = new Vector2(RightSide, 104f) });

		_run.RunChanged += Refresh;
		Refresh();
	}

	public override void _ExitTree() => _run.RunChanged -= Refresh;

	private Label AddText(int size, Color color, Rect2 place)
	{
		Label label = Popup.CreateLabel("", size, color);

		// Before the size, or a long text makes it wider
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		label.Position = place.Position;
		label.Size = place.Size;
		AddChild(label);
		return label;
	}

	private void Refresh()
	{
		if (!IsInsideTree() || _run.State?.Invaders.GetValueOrDefault(Seats.First.Id) is not { } own)
			return;

		_title.Text = _run.CurrentPhase switch
		{
			RunManager.Phase.Market => "The party is at a market",
			RunManager.Phase.Event => "Something happens to the party",
			RunManager.Phase.Reward => "The party picks what it takes",
			_ => "The party picks its next stop"
		};

		string best = own.BestEnemy == ""
			? ""
			: Words.T($"\nYour best one was a {own.BestEnemy}, with {own.BestDamage:0} damage");

		_stats.Text = Words.T($"Enemies that you flew: {own.EnemiesFlown}\nDamage to the party: {own.Damage:0}\nShips destroyed: {own.ShipsDestroyed}") + best;
	}
}
