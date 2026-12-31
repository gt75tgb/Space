using System;
using System.Linq;
using Godot;

// Shown while the game is paused before a fight: every kind of enemy with a
// tip, and how long the pause still takes.
public partial class FightIntro : PanelContainer
{
	private const float PictureSize = 48f;
	private const float ColumnWidth = 300f;

	// How far above the middle of the screen it is, because the bars of the own
	// ship are below it
	private const float Raised = 30f;

	// More kinds than this are shown in two columns, and more than that in three
	private const int OneColumn = 3;
	private const int TwoColumns = 12;

	private Label _wave;
	private Label _time;
	private GridContainer _list;
	private Label _rules;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;

		var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
		var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };

		foreach (string side in new[] { "left", "right", "top", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", 8);

		rows.AddThemeConstantOverride("separation", 10);

		_wave = CreateLabel(34, Colors.White);
		_wave.HorizontalAlignment = HorizontalAlignment.Center;
		_wave.Visible = false;

		_time = CreateLabel(22, Colors.White);
		_time.HorizontalAlignment = HorizontalAlignment.Center;

		_rules = CreateLabel(14, UiStyle.Credits);
		_rules.HorizontalAlignment = HorizontalAlignment.Center;

		_list = new GridContainer { MouseFilter = MouseFilterEnum.Ignore };
		_list.AddThemeConstantOverride("h_separation", 18);
		_list.AddThemeConstantOverride("v_separation", 8);

		AddChild(margin);
		margin.AddChild(rows);
		rows.AddChild(_wave);
		rows.AddChild(_time);
		rows.AddChild(_rules);
		rows.AddChild(_list);
	}

	private static Label CreateLabel(int size, Color color)
	{
		var label = new Label();

		label.AddThemeFontSizeOverride("font_size", size);
		UiStyle.SetTextColor(label, color);
		return label;
	}

	// 0 outside of an arena
	public void ShowWave(int wave)
	{
		_wave.Visible = wave > 0;
		_wave.Text = Words.T($"Wave {wave}");
	}

	// What is special about this fight
	public void ShowRules(TwistKind condition, BonusGoal goal)
	{
		var lines = new System.Collections.Generic.List<string>();

		if (condition != TwistKind.None)
		{
			Twists.Twist twist = Twists.Get(condition);
			lines.Add(Words.T($"{twist.Name}: {twist.Text}"));
		}

		if (goal != BonusGoal.None)
			lines.Add(Words.T($"Bonus: {FightGoal.Describe(goal)} ({FightGoal.GetCredits(goal)} credits)"));

		_rules.Text = string.Join("\n", lines);
		_rules.Visible = lines.Count > 0;
	}

	// Targets come first. Bad ship is only there when somebody flies the ship of a player.
	public void ShowEnemies(FightPreview preview, Func<string, bool> isTarget, ShipCopy badShip)
	{
		var (enemies, counts, primes, fliers) = preview;

		foreach (Node child in _list.GetChildren())
		{
			_list.RemoveChild(child);
			child.QueueFree();
		}

		_list.Columns = enemies.Length <= OneColumn ? 1 : enemies.Length <= TwoColumns ? 2 : 3;

		foreach (int i in Enumerable.Range(0, enemies.Length).OrderBy(i => isTarget(enemies[i]) ? 0 : 1))
			_list.AddChild(CreateRow(enemies[i], counts[i], primes[i], isTarget(enemies[i]), badShip, fliers[i]));
	}

	// As big as it has to be, also after a fight with more kinds
	public override void _Process(double delta)
	{
		if (!Visible)
			return;

		Size = GetCombinedMinimumSize();
		Position = (GetViewportRect().Size - Size) / 2f + Vector2.Up * Raised;
	}

	private static HBoxContainer CreateRow(string enemy, int count, int prime, bool isTarget, ShipCopy badShip, string flier)
	{
		GameData.EnemyInfo info = GameData.GetEnemy(GD.Load<PackedScene>(enemy));
		bool isPrime = prime != 0;

		// Older hosts only say that it is a prime one
		var trick = (PrimeTrick)Mathf.Max(prime - 1, 0);
		bool isBad = badShip != null && enemy.GetFile().GetBaseName() == BadShip.SceneName;

		if (isBad)
		{
			info = info with
			{
				Name = badShip.Title,
				Tip = Words.T($"What {badShip.Name:raw} flew before the last {(badShip.IsFromArena ? "package" : "market")}"),
				Picture = GameData.GetShip(badShip.ShipId).Icon
			};
		}

		var row = new HBoxContainer
		{
			CustomMinimumSize = new Vector2(ColumnWidth, 0f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		var texts = new VBoxContainer
		{
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
			MouseFilter = MouseFilterEnum.Ignore
		};
		Label name = CreateLabel(16, isTarget ? UiStyle.Target : isPrime ? UiStyle.Bad : Colors.White);
		Label tip = CreateLabel(13, UiStyle.Quiet);

		string called = isPrime ? Words.T($"Prime {info.Name}") : info.Name;

		name.Text = count > 1 ? Words.T($"{called} ×{count}") : called;
		tip.Text = trick == PrimeTrick.None ? info.Tip : PrimeTricks.Describe(trick);

		// An invader
		if (flier != "")
		{
			name.Text = Words.T($"{called} ({flier:raw})");
			UiStyle.SetTextColor(name, UiStyle.Bad);
		}

		if (isTarget)
			name.Text = Words.T(name.Text) + Words.T("  -  TARGET");

		row.AddThemeConstantOverride("separation", 10);
		texts.AddThemeConstantOverride("separation", 0);
		PanelContainer picture = UiStyle.CreatePicture(info.Picture, PictureSize);

		if (isPrime)
			picture.GetChild<TextureRect>(0).Material = Enemy.CreatePrimeMaterial();
		else if (isBad)
			picture.GetChild<TextureRect>(0).Material = BadShip.CreatePaint();

		row.AddChild(picture);
		row.AddChild(texts);
		texts.AddChild(name);
		texts.AddChild(tip);
		return row;
	}

	// Null while somebody is still loading
	public void ShowTime(double? seconds)
	{
		_time.Text = seconds is { } left
			? Words.T($"Starts in {Mathf.Max(Mathf.CeilToInt(left), 1)}")
			: "Waiting for the other players...";
	}
}
