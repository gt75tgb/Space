using Godot;

// Everything that one faction unlocks along a line, and how far this player is on it.
// Opens with a right click on the faction in the lobby, or by holding a finger on it.
public partial class FactionPath : Control
{
	private const float ColumnWidth = 150f;
	private const float SlotSize = 54f;
	private const float LineHeight = 62f;
	private const float LineY = 42f;
	private const float LineWidth = 8f;
	private const float PointRadius = 14f;
	private const float StartX = 6f;
	private const int FontSize = 15;

	private static Color BackColor => UiLook.IsLogbook ? UiLook.DimPaper : UiLook.IsGunmetal ? new Color("57504a") : new Color(0.17f, 0.23f, 0.32f);
	private static Color PointColor => UiLook.IsLogbook ? UiLook.Card : UiLook.IsGunmetal ? UiLook.Well : new Color(0.065f, 0.09f, 0.13f);
	private static Color WaitingColor => UiLook.Waiting(0.6f);

	private readonly Faction _faction;
	private readonly int _xp;

	private FactionPath(Faction faction, int xp)
	{
		_faction = faction;
		_xp = xp;
		CustomMinimumSize = new Vector2(ColumnWidth * Factions.MaxLevel, LineHeight);
		MouseFilter = MouseFilterEnum.Ignore;
	}

	// Godot creates one of these without arguments when it loads the script
	public FactionPath()
	{
	}

	public static void Open(Node parent, Faction faction)
	{
		int xp = Progress.GetXp(faction);
		int level = Factions.GetLevel(xp);
		var rows = new VBoxContainer();
		var head = new HBoxContainer();
		var texts = new VBoxContainer();
		var columns = new HBoxContainer();

		rows.AddThemeConstantOverride("separation", 6);
		head.AddThemeConstantOverride("separation", 14);
		texts.AddThemeConstantOverride("separation", 0);
		columns.AddThemeConstantOverride("separation", 0);

		string progress = level == Factions.MaxLevel
			? Words.T($"Level {level}, the highest one")
			: Words.T($"Level {level}, {Factions.GetTotalXp(level + 1) - xp} XP until level {level + 1}");

		texts.AddChild(Popup.CreateLabel(progress, 20, Factions.GetColor(faction)));
		texts.AddChild(Popup.CreateLabel(Factions.GetText(faction), 14, UiStyle.Quiet));
		head.AddChild(new FactionEmblem(faction, 54f));
		head.AddChild(texts);
		rows.AddChild(head);
		rows.AddChild(new FactionPath(faction, xp));
		rows.AddChild(columns);

		for (int i = 1; i <= Factions.MaxLevel; i++)
			columns.AddChild(CreateColumn(faction, i, i <= level));

		Popup.Open(parent, Factions.GetName(faction), rows);
	}

	// What a level gives, below its point on the line
	private static VBoxContainer CreateColumn(Faction faction, int level, bool isOpen)
	{
		var column = new VBoxContainer
		{
			CustomMinimumSize = new Vector2(ColumnWidth, 0f),
			Modulate = isOpen ? Colors.White : WaitingColor
		};

		column.AddThemeConstantOverride("separation", 4);
		column.AddChild(CreateText(Words.T($"{Factions.GetTotalXp(level)} XP"), 13, UiStyle.Quiet));

		foreach (ItemData item in Factions.GetItems(faction, level))
		{
			var slot = new ItemSlot(SlotSize)
			{
				SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
				FocusMode = FocusModeEnum.None
			};

			slot.ShowItem(item.ItemId, "");
			column.AddChild(slot);
			column.AddChild(CreateText(item.ItemName, 15, Colors.White));
		}

		foreach (ShipData ship in Factions.GetShips(faction, level))
		{
			PanelContainer picture = UiStyle.CreatePicture(ship.Icon, SlotSize);

			picture.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
			picture.MouseFilter = MouseFilterEnum.Stop;
			picture.TooltipText = ship.Description;
			column.AddChild(picture);
			column.AddChild(CreateText(Words.T($"{ship.ShipName}, a ship that markets sell"), 15, Colors.White));
		}

		if (Factions.DescribeBonus(faction, level) is { Length: > 0 } bonus)
		{
			var (value, color) = Factions.GetBonus(faction, level);

			column.AddChild(CreateText(value, 26, color));
			column.AddChild(CreateText(bonus, 14, Colors.White));
		}

		return column;
	}

	private static Label CreateText(string text, int size, Color color)
	{
		Label label = Popup.CreateLabel(text, size, color);
		var room = new Vector2(ColumnWidth - 14f, 0f);

		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		label.CustomMinimumSize = room;
		return label;
	}

	// The points are equally far apart, although later levels cost more, so that there is
	// room for what is below them
	private static float GetX(int level) => level == 0 ? StartX : ColumnWidth * (level - 0.5f);

	public override void _Draw()
	{
		Color color = UiStyle.Ink(Factions.GetColor(_faction));
		Font font = GetThemeDefaultFont();
		int level = Factions.GetLevel(_xp);
		float here = GetX(level);

		if (level < Factions.MaxLevel)
		{
			float before = Factions.GetTotalXp(level);
			float part = (_xp - before) / (Factions.GetTotalXp(level + 1) - before);

			here = Mathf.Lerp(here, GetX(level + 1), part);
		}

		DrawLine(new Vector2(StartX, LineY), new Vector2(GetX(Factions.MaxLevel), LineY), BackColor, LineWidth);
		DrawLine(new Vector2(StartX, LineY), new Vector2(here, LineY), color, LineWidth);

		for (int i = 1; i <= Factions.MaxLevel; i++)
		{
			var place = new Vector2(GetX(i), LineY);
			bool isOpen = i <= level;

			DrawCircle(place, PointRadius, isOpen ? color : BackColor, antialiased: true);

			if (!isOpen)
				DrawCircle(place, PointRadius - 2.5f, PointColor, antialiased: true);

			DrawText(font, i.ToString(), place.X, LineY + (font.GetAscent(FontSize) - font.GetDescent(FontSize)) / 2f,
				isOpen ? PointColor : UiStyle.Ink(UiStyle.Quiet));
		}

		// Where this player is
		float tip = LineY - PointRadius - 2f;

		DrawColoredPolygon(new Vector2[]
		{
			new(here, tip), new(here - 6f, tip - 8f), new(here + 6f, tip - 8f)
		}, UiStyle.Ink(Colors.White));
		DrawText(font, Words.T($"{_xp} XP"), here, tip - 11f, UiStyle.Ink(Colors.White));
	}

	// Around that place, but never over the left edge
	private void DrawText(Font font, string text, float middle, float baseline, Color color)
	{
		float width = font.GetStringSize(text, fontSize: FontSize).X;

		DrawString(font, new Vector2(Mathf.Max(middle - width / 2f, 0f), baseline), text, fontSize: FontSize, modulate: color);
	}
}
