using Godot;

// The list of all NG+ levels and what each of them adds.
public static class NgList
{
	private static readonly Color WaitingColor = new(0.36f, 0.42f, 0.5f);

	// Level is the one that is chosen, so its rules and all before it count
	public static void Open(Node parent, int level)
	{
		var rows = new VBoxContainer();
		var grid = new GridContainer { Columns = 3 };

		rows.AddThemeConstantOverride("separation", 10);
		grid.AddThemeConstantOverride("h_separation", 18);
		grid.AddThemeConstantOverride("v_separation", 7);
		rows.AddChild(Popup.CreateLabel(
			"Every level keeps the rules of all levels before it. Beat the boss to open the next one.",
			15,
			UiStyle.Quiet
		));
		rows.AddChild(grid);

		for (int i = 0; i < RunRules.Levels.Length; i++)
		{
			int number = i + 1;
			bool counts = number <= level;
			bool isOpen = number <= Progress.HighestLevel;
			Color color = counts ? Colors.White : isOpen ? UiStyle.Quiet : WaitingColor;
			var (name, text) = RunRules.Levels[i];

			grid.AddChild(Popup.CreateLabel($"NG+{number}", 16, counts ? UiStyle.Credits : color));
			grid.AddChild(Popup.CreateLabel(name, 16, color));
			grid.AddChild(Popup.CreateLabel(text, 15, counts ? UiStyle.Quiet : color));
		}

		Popup.Open(parent, "NG+", rows);
	}
}
