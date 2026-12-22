using System.Linq;
using Godot;

// What this player has beaten so far, on the opening page.
public static class Logbook
{
	private const int Columns = 7;
	private const float PictureSize = 84f;
	private const float CellWidth = 118f;

	private static readonly Color UnknownColor = new(0f, 0f, 0f, 0.85f);

	public static void Open(Node parent)
	{
		var rows = new VBoxContainer();
		string level = Progress.BeatenLevel switch
		{
			< 0 => "No run won yet",
			0 => "Highest level beaten: without NG+",
			_ => $"Highest level beaten: NG+{Progress.BeatenLevel}"
		};

		rows.AddThemeConstantOverride("separation", 12);

		var top = new HBoxContainer();
		var factions = new Button { Text = "Factions", CustomMinimumSize = new Vector2(120f, 32f) };

		factions.Pressed += () => FactionList.Open(parent);
		rows.AddChild(top);

		Label runs = Popup.CreateLabel(
			$"Won runs: {Progress.WonRuns}        {level}        Open: " +
				(Progress.HighestLevel > 0 ? $"NG+{Progress.HighestLevel}" : "no NG+ yet"),
			16,
			Colors.White
		);

		runs.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		top.AddChild(runs);
		top.AddChild(factions);
		rows.AddChild(Popup.CreateLabel("Elites and bosses", 15, UiStyle.Quiet));

		var grid = new GridContainer { Columns = Columns };

		grid.AddThemeConstantOverride("h_separation", 8);
		grid.AddThemeConstantOverride("v_separation", 10);
		rows.AddChild(grid);

		foreach (EncounterData fight in GameData.Encounters.Encounters
			.Where(data => data.Type is NodeType.Elite or NodeType.Boss)
			.OrderBy(data => data.Type))
		{
			grid.AddChild(CreateCell(fight));
		}

		Popup.Open(parent, "Logbook", rows);
	}

	private static VBoxContainer CreateCell(EncounterData fight)
	{
		int beaten = Progress.CountBeaten(fight.EncounterId);
		var cell = new VBoxContainer { CustomMinimumSize = new Vector2(CellWidth, 0f) };
		PanelContainer picture = UiStyle.CreatePicture(
			GameData.GetEnemy(fight.Targets.Last()).Picture,
			PictureSize
		);

		cell.AddThemeConstantOverride("separation", 2);
		picture.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
		cell.AddChild(picture);

		// Only its shape, until it was beaten once
		if (beaten == 0 && picture.GetChild(0) is CanvasItem shape)
			shape.Modulate = UnknownColor;

		Label name = Popup.CreateLabel(beaten > 0 ? fight.EncounterName : "?", 13, Colors.White);
		Label count = Popup.CreateLabel(beaten > 0 ? $"×{beaten}" : "", 13, UiStyle.Quiet);

		foreach (Label label in new[] { name, count })
		{
			label.HorizontalAlignment = HorizontalAlignment.Center;
			cell.AddChild(label);
		}

		return cell;
	}
}
