using System.Linq;
using Godot;

// What this player has met so far, on the main menu: all enemies with a line about each,
// and the names of the forty-one ships, the opening and the endings. One page at a time,
// because nothing scrolls here.
public partial class Logbook : VBoxContainer
{
	private const float PageWidth = 990f;
	private const float PageHeight = 456f;

	private const float PictureSize = 50f;
	private const int Gap = 5;
	private const float BigPicture = 120f;
	private const float DetailHeight = 138f;

	private const int NameColumns = 6;
	private const float NameWidth = 160f;
	private const float NameHeight = 25f;

	private static readonly Color UnknownColor = new(0f, 0f, 0f, 0.85f);

	// On paper it is a marker, and metal gets more light
	private static Color PickedColor => UiLook.IsLogbook
		? new Color(1f, 0.88f, 0.52f)
		: UiLook.IsGunmetal ? new Color(1.9f, 1.8f, 1.65f) : new Color(0.45f, 0.92f, 1f);


	private readonly MarginContainer _page = new() { CustomMinimumSize = new Vector2(PageWidth, PageHeight) };
	private readonly Button[] _tabs;

	// What is explained at the bottom of the open page
	private HBoxContainer _detail;
	private Button _picked;

	public static void Open(Node parent) => Popup.Open(parent, "Logbook", new Logbook(parent));

	// Godot creates one of these without arguments when it loads the script
	public Logbook()
	{
	}

	private Logbook(Node parent)
	{
		string level = Progress.BeatenLevel switch
		{
			< 0 => "No run won yet",
			0 => "Highest level beaten: without NG+",
			_ => Words.T($"Highest level beaten: NG+{Progress.BeatenLevel}")
		};

		AddThemeConstantOverride("separation", 8);

		var top = new HBoxContainer();

		top.AddThemeConstantOverride("separation", 8);
		_tabs = new[]
		{
			CreateTab("Enemies", ShowEnemies),
			CreateTab("The forty-one", ShowLostShips)
		};

		foreach (Button tab in _tabs)
			top.AddChild(tab);

		Label runs = Popup.CreateLabel(Words.T($"Won runs: {Progress.WonRuns}      {level}"), 14, UiStyle.Quiet);
		var factions = new Button { Text = "Factions", CustomMinimumSize = new Vector2(110f, 32f) };

		runs.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		runs.HorizontalAlignment = HorizontalAlignment.Center;
		factions.Pressed += () => FactionList.Open(parent);
		top.AddChild(runs);
		top.AddChild(factions);

		AddChild(top);
		AddChild(_page);
		_tabs[0].ButtonPressed = true;
		ShowEnemies();
	}

	private Button CreateTab(string name, System.Action show)
	{
		var tab = new Button
		{
			Text = name,
			ToggleMode = true,
			CustomMinimumSize = new Vector2(140f, 32f)
		};

		tab.Pressed += () =>
		{
			foreach (Button other in _tabs)
				other.ButtonPressed = other == tab;

			show();
		};
		return tab;
	}

	private VBoxContainer StartPage()
	{
		foreach (Node child in _page.GetChildren())
		{
			_page.RemoveChild(child);
			child.QueueFree();
		}

		var rows = new VBoxContainer();

		rows.AddThemeConstantOverride("separation", 4);
		_page.AddChild(rows);
		_picked = null;
		_detail = new HBoxContainer { CustomMinimumSize = new Vector2(PageWidth, DetailHeight) };
		_detail.AddThemeConstantOverride("separation", 16);
		return rows;
	}

	private static void Mark(Button button, Color color)
	{
		// Only the line around it, or the picture too
		if (UiLook.IsPlain)
			button.SelfModulate = color;
		else
			button.Modulate = color;
	}

	// Picture is null for what has none
	private void Explain(Button button, Control picture, string title, string quiet, string text)
	{
		foreach (Node child in _detail.GetChildren())
			child.QueueFree();

		if (IsInstanceValid(_picked))
			Mark(_picked, Colors.White);

		_picked = button;
		Mark(_picked, PickedColor);

		var lines = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
		Label story = Popup.CreateLabel(text, 16, Colors.White);

		lines.AddThemeConstantOverride("separation", 4);
		story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		story.CustomMinimumSize = new Vector2(PageWidth - (picture == null ? 0f : BigPicture + 16f), 0f);

		if (picture != null)
			_detail.AddChild(picture);

		_detail.AddChild(lines);
		lines.AddChild(Popup.CreateLabel(title, 20, UiStyle.Power));

		if (quiet != "")
			lines.AddChild(Popup.CreateLabel(quiet, 14, UiStyle.Quiet));

		lines.AddChild(story);
	}

	// =========================
	// ENEMIES
	// =========================

	private void ShowEnemies()
	{
		VBoxContainer rows = StartPage();
		var small = new HBoxContainer();
		(Button Button, EnemyBook.Entry Entry)? first = null;

		small.AddThemeConstantOverride("separation", 26);

		foreach (EnemyBook.Group group in EnemyBook.Groups)
		{
			var box = new VBoxContainer();
			var cells = new HFlowContainer();
			int known = group.Entries.Count(entry => EnemyBook.CountDestroyed(entry) > 0);

			box.AddThemeConstantOverride("separation", 2);
			cells.AddThemeConstantOverride("h_separation", Gap);
			cells.AddThemeConstantOverride("v_separation", Gap);
			box.AddChild(Popup.CreateLabel(Words.T($"{group.Name}  {known}/{group.Entries.Length}"), 13, UiStyle.Quiet));
			box.AddChild(cells);

			// The short groups fit next to each other
			bool isShort = group.Entries.Length <= 6;

			cells.CustomMinimumSize = isShort
				? new Vector2(group.Entries.Length * (PictureSize + Gap), 0f)
				: new Vector2(PageWidth, 0f);

			if (isShort)
				small.AddChild(box);
			else
				rows.AddChild(box);

			if (isShort && small.GetParent() == null)
				rows.AddChild(small);

			foreach (EnemyBook.Entry entry in group.Entries)
			{
				Button cell = CreateCell(entry);

				cell.Pressed += () => ExplainEnemy(cell, entry);
				cells.AddChild(cell);

				if (first == null || (EnemyBook.CountDestroyed(first.Value.Entry) == 0 && EnemyBook.CountDestroyed(entry) > 0))
					first = (cell, entry);
			}
		}

		rows.AddChild(_detail);
		ExplainEnemy(first.Value.Button, first.Value.Entry);
	}

	private static Button CreateCell(EnemyBook.Entry entry)
	{
		var cell = new Button { CustomMinimumSize = Vector2.One * PictureSize, ThemeTypeVariation = "CardButton" };
		PanelContainer picture = CreatePicture(entry, PictureSize);

		picture.SetAnchorsPreset(LayoutPreset.FullRect);
		picture.OffsetLeft = picture.OffsetTop = 2f;
		picture.OffsetRight = picture.OffsetBottom = -2f;
		cell.AddChild(picture);
		return cell;
	}

	// Only its shape, until the first one was destroyed
	private static PanelContainer CreatePicture(EnemyBook.Entry entry, float size)
	{
		PanelContainer picture = UiStyle.CreatePicture(GameData.GetEnemy(entry.Load()).Picture, size);

		picture.CustomMinimumSize = Vector2.Zero;

		if (EnemyBook.CountDestroyed(entry) == 0)
			((CanvasItem)picture.GetChild(0)).Modulate = UnknownColor;
		else if (entry.Scene == BadShip.SceneName)
			((CanvasItem)picture.GetChild(0)).Material = BadShip.CreatePaint();

		return picture;
	}

	private void ExplainEnemy(Button button, EnemyBook.Entry entry)
	{
		int destroyed = EnemyBook.CountDestroyed(entry);
		PanelContainer picture = CreatePicture(entry, BigPicture);

		picture.CustomMinimumSize = Vector2.One * BigPicture;

		if (destroyed == 0)
		{
			Explain(button, picture, "?", "", entry.IsLeader ? "Not beaten yet" : "None destroyed yet");
			return;
		}

		string count = entry.IsLeader ? Words.T($"Beaten {destroyed}×") : Words.T($"{destroyed} destroyed");
		string tip = GameData.GetEnemy(entry.Load()).Tip;

		Explain(button, picture, EnemyBook.GetName(entry), Words.T($"{count}  ·  {tip}"), entry.Lore);
	}

	// =========================
	// THE FORTY-ONE
	// =========================

	private void ShowLostShips()
	{
		VBoxContainer rows = StartPage();
		int found = Enumerable.Range(0, LostShips.All.Length).Count(Progress.HasFound);
		Label intro = Popup.CreateLabel(
			Words.T($"The night that Meridian fell, forty-one ships stayed behind so that the others could get away. A piece of one of them " +
				$"drifts through every run. Whoever knows her name can call her. Found: {found} of {LostShips.All.Length}"),
			14,
			UiStyle.Quiet
		);

		intro.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		intro.CustomMinimumSize = new Vector2(PageWidth, 0f);
		rows.AddChild(intro);

		// Read from the top to the bottom
		var columns = new HBoxContainer();
		int perColumn = Mathf.CeilToInt((float)LostShips.All.Length / NameColumns);
		(Button Button, LostShip Ship)? first = null;

		columns.AddThemeConstantOverride("separation", 6);
		rows.AddChild(columns);

		for (int column = 0; column < NameColumns; column++)
		{
			var names = new VBoxContainer();

			names.AddThemeConstantOverride("separation", 0);
			columns.AddChild(names);

			for (int i = column * perColumn; i < Mathf.Min((column + 1) * perColumn, LostShips.All.Length); i++)
			{
				LostShip ship = LostShips.All[i];
				bool isFound = Progress.HasFound(i);
				Button name = CreateLine(isFound ? ship.Name : "· · ·", isFound);

				name.CustomMinimumSize = new Vector2(NameWidth, NameHeight);
				names.AddChild(name);

				if (!isFound)
					continue;

				name.Pressed += () => Explain(name, null, ship.Name, "", ship.Story);
				first ??= (name, ship);
			}
		}

		rows.AddChild(CreateStory());
		_detail.CustomMinimumSize = new Vector2(PageWidth, 90f);
		rows.AddChild(_detail);

		if (first is { } shown)
			Explain(shown.Button, null, shown.Ship.Name, "", shown.Ship.Story);
	}

	// The opening, and the endings that were seen
	private HBoxContainer CreateStory()
	{
		var row = new HBoxContainer();

		void Add(string text, bool isKnown, float width, System.Func<System.Action, EndingPages> create)
		{
			Button button = CreateLine(text, isKnown);

			button.CustomMinimumSize = new Vector2(width, 28f);
			button.Flat = false;
			row.AddChild(button);

			if (isKnown)
				button.Pressed += () => OpenPages(create);
		}

		row.AddThemeConstantOverride("separation", 10);
		row.AddChild(Popup.CreateLabel("Story", 14, UiStyle.Quiet));
		Add(Opening.Title, true, 100f, Opening.Create);

		foreach (Ending ending in Endings.All)
		{
			bool isSeen = Progress.HasSeen(ending);

			Add(isSeen ? Endings.GetTitle(ending) : Endings.GetHint(ending), isSeen, 266f, onClosed => new EndingPages(
				Endings.GetTitle(ending),
				Endings.GetPages(ending, LostShips.GetName(Progress.CalledShip)),
				onClosed
			));
		}

		return row;
	}

	// Above the popup that this page is in
	private void OpenPages(System.Func<System.Action, EndingPages> create)
	{
		var layer = new CanvasLayer { Layer = 20 };

		GetTree().Root.AddChild(layer);
		layer.AddChild(create(layer.QueueFree));
	}

	private static Button CreateLine(string text, bool isKnown)
	{
		var line = new Button
		{
			Text = text,
			Flat = true,
			Disabled = !isKnown,
			ClipText = true,
			Alignment = HorizontalAlignment.Left
		};

		line.AddThemeFontSizeOverride("font_size", 14);
		return line;
	}
}
