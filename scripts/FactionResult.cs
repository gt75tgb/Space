using System.Linq;
using Godot;

// The XP that a run has given, on the last screen.
public partial class FactionResult : Control
{
	private const float EmblemSize = 60f;
	private const float TextLeft = 78f;

	public override void _Ready()
	{
		Faction faction = Progress.PickedFaction;

		if (faction == Faction.None)
			return;

		int xp = Progress.GetXp(faction);
		int earned = GetNode<RunManager>("/root/RunManager").EarnedXp;
		int before = Factions.GetLevel(xp - earned);
		int level = Factions.GetLevel(xp);
		float width = Size.X - TextLeft;

		AddChild(new FactionEmblem(faction, EmblemSize) { Size = Vector2.One * EmblemSize });

		AddText($"{Factions.GetName(faction)}, level {level}", 0f, width, Factions.GetColor(faction));

		Label gain = AddText($"+{earned} XP", 0f, width, Colors.White);
		gain.HorizontalAlignment = HorizontalAlignment.Right;

		var bar = new FactionBar(faction, Vector2.Zero)
		{
			Position = new Vector2(TextLeft, 28f),
			Size = new Vector2(width, 22f)
		};
		AddChild(bar);
		bar.Grow(xp - earned, xp);

		if (level > before)
		{
			AddText(
				"New: " + string.Join(". ", Factions.DescribeNew(faction, before, level)),
				54f,
				width,
				UiStyle.Good
			);
		}
	}

	private Label AddText(string text, float top, float width, Color color)
	{
		Label label = Popup.CreateLabel(text, 16, color);

		label.Position = new Vector2(TextLeft, top);
		label.Size = new Vector2(width, 24f);
		AddChild(label);
		return label;
	}
}
