using Godot;

// One augment to choose: its sign, what it does, which weapons it is for and which of those
// the player has. Four of them fit on the reward screen: in two rows, or next to each other on
// a phone.
public partial class AugmentCard : Button
{
	public static readonly Vector2 Low = new(315f, 177f);
	public static readonly Vector2 High = new(236f, 244f);

	private const float PictureSize = 44f;

	private readonly Label _note;

	// Godot creates one of these without arguments when it loads the script
	public AugmentCard()
	{
	}

	public AugmentCard(RunState.PlayerState player, Augment augment, Vector2 size)
	{
		Augments.Info info = Augments.Get(augment);

		ThemeTypeVariation = "CardButton";
		CustomMinimumSize = size;
		ClipContents = true;

		var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
		var picture = new AugmentPicture(augment, PictureSize);
		VBoxContainer lines = CreateLines();

		margin.SetAnchorsPreset(LayoutPreset.FullRect);

		foreach (string side in new[] { "left", "top", "right", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", side is "left" or "right" ? 14 : 9);

		AddChild(margin);

		HBoxContainer top = CreateRow();
		VBoxContainer titles = CreateLines();

		titles.Alignment = BoxContainer.AlignmentMode.Center;
		margin.AddChild(lines);
		lines.AddChild(top);
		top.AddChild(picture);
		top.AddChild(titles);
		AddTitle(titles, info);
		lines.AddThemeConstantOverride("separation", 4);

		var (fit, fits) = AugmentTexts.DescribeFit(player, augment);

		AddLine(lines, AugmentTexts.Describe(augment), 14, Colors.White, true);
		AddLine(lines, AugmentTexts.GetTarget(augment), 13, UiStyle.Quiet, true);
		_note = AddLine(lines, fit, 13, fits ? UiStyle.Good : UiStyle.Bad, true);
		_note.MaxLinesVisible = 2;
		_note.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
	}

	private static VBoxContainer CreateLines()
	{
		var lines = new VBoxContainer
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			MouseFilter = MouseFilterEnum.Ignore
		};

		lines.AddThemeConstantOverride("separation", 0);
		return lines;
	}

	private static HBoxContainer CreateRow()
	{
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };

		row.AddThemeConstantOverride("separation", 14);
		return row;
	}

	private static void AddTitle(Container lines, Augments.Info info)
	{
		AddLine(lines, AugmentTexts.GetName(info.Augment), 17, Rarities.GetColor(info.Rarity), false);
		AddLine(
			lines,
			Augments.CountCopies(info.Augment) > 1
				? Words.T($"Two augments  ·  {info.Rarity}")
				: Words.T($"Augment  ·  {info.Rarity}"),
			12,
			UiStyle.Quiet,
			false
		);
	}

	private static Label AddLine(Container lines, string text, int size, Color color, bool isLong)
	{
		Label label = Popup.CreateLabel(text, size, color);

		label.MouseFilter = MouseFilterEnum.Ignore;

		if (isLong)
		{
			label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			label.AddThemeConstantOverride("line_spacing", 0);
		}
		else
		{
			label.ClipText = true;
			label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
		}

		lines.AddChild(label);
		return label;
	}

	// For example that it was taken
	public void SetNote(string text, Color color)
	{
		_note.Text = text;
		UiStyle.SetTextColor(_note, color);
	}
}
