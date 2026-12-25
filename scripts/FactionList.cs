using Godot;

// The page with all levels of both factions, in the lobby and the logbook.
public static class FactionList
{
	private const float ColumnWidth = 420f;
	private const float RowHeight = 44f;
	private const float SlotSize = 42f;

	private static Color WaitingColor => UiLook.Waiting(0.45f);

	public static void Open(Node parent)
	{
		var rows = new VBoxContainer();
		var columns = new HBoxContainer();

		rows.AddThemeConstantOverride("separation", 14);
		columns.AddThemeConstantOverride("separation", 40);
		rows.AddChild(Popup.CreateLabel(
			Words.T($"Every finished stop of a run gives {Factions.XpPerStop} XP, and every wave of an arena {Factions.XpPerStop * RunMap.StopsPerWave}, " +
				$"to the faction that you picked. " +
				$"The levels of the host count for the whole party."),
			15,
			UiStyle.Quiet
		));
		rows.AddChild(columns);

		foreach (Faction faction in Factions.All)
			columns.AddChild(CreateColumn(faction));

		Popup.Open(parent, "Factions", rows);
	}

	private static VBoxContainer CreateColumn(Faction faction)
	{
		int xp = Progress.GetXp(faction);
		int level = Factions.GetLevel(xp);
		var column = new VBoxContainer { CustomMinimumSize = new Vector2(ColumnWidth, 0f) };
		var head = new HBoxContainer();
		var texts = new VBoxContainer();
		var bar = new FactionBar(faction, new Vector2(ColumnWidth, 20f));

		// All levels have to fit on the screen
		column.AddThemeConstantOverride("separation", 5);
		head.AddThemeConstantOverride("separation", 14);
		texts.AddThemeConstantOverride("separation", 0);
		column.AddChild(head);
		head.AddChild(new FactionEmblem(faction, 54f));
		head.AddChild(texts);
		texts.AddChild(Popup.CreateLabel(
			Words.T($"{Factions.GetName(faction)}, level {level}"),
			20,
			Factions.GetColor(faction)
		));
		texts.AddChild(Popup.CreateLabel(Factions.GetText(faction), 13, UiStyle.Quiet));
		column.AddChild(bar);
		bar.ShowXp(xp);

		for (int i = 1; i <= Factions.MaxLevel; i++)
			column.AddChild(CreateRow(faction, i, i <= level));

		return column;
	}

	private static HBoxContainer CreateRow(Faction faction, int level, bool isOpen)
	{
		var row = new HBoxContainer
		{
			CustomMinimumSize = new Vector2(0f, RowHeight),
			Modulate = isOpen ? Colors.White : WaitingColor
		};

		row.AddThemeConstantOverride("separation", 10);

		Label number = Popup.CreateLabel(level.ToString(), 20, Factions.GetColor(faction));

		number.CustomMinimumSize = new Vector2(20f, 0f);
		row.AddChild(number);

		foreach (ItemData item in Factions.GetItems(faction, level))
		{
			var slot = new ItemSlot(SlotSize) { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };

			slot.ShowItem(item.ItemId, "");
			slot.FocusMode = Control.FocusModeEnum.None;
			row.AddChild(slot);
		}

		foreach (ShipData ship in Factions.GetShips(faction, level))
			row.AddChild(UiStyle.CreatePicture(ship.Icon, SlotSize));

		// A bonus that comes with an item has a line of its own, or the column gets too wide
		row.AddChild(Popup.CreateLabel(Factions.Describe(faction, level).Replace(". ", "\n"), 15, Colors.White));
		return row;
	}
}
