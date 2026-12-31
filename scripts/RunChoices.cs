using Godot;

// What is chosen before a run: mode, difficulty, NG+ and ship, and the saved run that can
// be continued. Shared by the page for one player (SoloMenu) and the lobby (GameMenu),
// whose scenes have these parts under the same names.
public abstract partial class RunChoices : Control
{
	protected NetworkManager Network { get; private set; }
	protected LobbyManager Lobby { get; private set; }
	protected RunManager Runs { get; private set; }

	protected Button StartButton { get; private set; }
	protected Button ResumeButton { get; private set; }
	protected Label HintLabel { get; private set; }

	private OptionButton _difficultyButton;
	private OptionButton _levelButton;
	private OptionButton _modeButton;

	// Which mode the saved run on the screen is from
	private RunMode _shownMode;

	public override void _Ready()
	{
		Network = GetNode<NetworkManager>("/root/NetworkManager");
		Lobby = GetNode<LobbyManager>("/root/LobbyManager");
		Runs = GetNode<RunManager>("/root/RunManager");

		StartButton = GetNode<Button>("StartButton");
		ResumeButton = GetNode<Button>("ResumeButton");
		HintLabel = GetNode<Label>("HintLabel");

		_difficultyButton = GetNode<OptionButton>("DifficultyPanel/DifficultyButton");

		foreach (string name in System.Enum.GetNames<Difficulty>())
			_difficultyButton.AddItem(name);

		_levelButton = GetNode<OptionButton>("NgPanel/NgButton");
		_levelButton.AddItem("None");

		for (int level = 1; level <= RunRules.MaxLevel; level++)
		{
			_levelButton.AddItem(Words.T($"NG+{level}"));
			_levelButton.SetItemDisabled(level, level > Progress.HighestLevel);
		}

		// In the order of RunMode
		_modeButton = GetNode<OptionButton>("ModeButton");
		_modeButton.AddItem("Run: a route and 3 sectors");
		_modeButton.AddItem("Arena: only hard waves");
		_modeButton.AddItem("Daily: a new run every day");

		// Somebody has to fly the enemies
		if (HasInvasion)
			_modeButton.AddItem("Invasion: some of you fly the enemies");

		ShowSavedRun();
		ShowShip();

		Lobby.LobbyUpdated += Refresh;
	}

	// These managers outlive this screen, so let go of them
	public override void _ExitTree()
	{
		Lobby.LobbyUpdated -= Refresh;
	}

	protected virtual void Refresh()
	{
		_difficultyButton.Select((int)Lobby.Difficulty);
		_difficultyButton.Disabled = !Lobby.IsHost;
		ShowLevel();
		ShowMode();
	}

	protected abstract void ShowShip();

	protected virtual bool HasInvasion => false;

	protected void OnShipButtonPressed()
	{
		LobbyManager.SelectNextShip(Seats.First);
		Lobby.SendLocalShip();
		ShowShip();
	}

	// Only the host has the save
	private void ShowSavedRun()
	{
		RunState saved = Lobby.IsHost ? SavedRun.Load(Lobby.Mode) : null;

		_shownMode = Lobby.Mode;

		ResumeButton.Visible = saved != null;

		if (saved != null)
			ResumeButton.Text = Words.T($"Continue: {SavedRun.Describe(saved)}");
	}

	// Only called when somebody picks one, not when it is changed from here
	private void OnDifficultySelected(int index)
	{
		Lobby.SetDifficulty((Difficulty)index);
	}

	private void OnModeSelected(int index)
	{
		Lobby.SetMode((RunMode)index);
	}

	private void ShowMode()
	{
		_modeButton.Select((int)Lobby.Mode);
		_modeButton.Disabled = !Lobby.IsHost;
		GetNode<Label>("ModeLabel").Text = Lobby.Mode switch
		{
			RunMode.Arena => DescribeArena(),
			RunMode.Daily => DescribeDaily(),
			RunMode.Invasion => "A run where players buy and fly enemies",
			_ => "Fights, markets and events, with 3 bosses"
		};

		// Each mode has a save of its own
		if (_shownMode != Lobby.Mode)
			ShowSavedRun();
	}

	private string DescribeArena()
	{
		int best = Progress.GetBestWave(Lobby.Difficulty);

		return best > 0
			? Words.T($"Your best on {Lobby.Difficulty}: {best} waves")
			: Words.T($"No map or shops. Won after {RunState.WavesToWin} waves");
	}

	// The day changes at the same moment for everybody
	private static string DescribeDaily()
	{
		int best = Progress.GetDailyBest(DailyRun.Today);
		string today = best >= RunMap.Rows * Sectors.Count
			? "You have won today's run"
			: best > 0 ? Words.T($"Your best today: {best} stops") : DailyRun.Describe(DailyRun.Today);

		return Words.T($"{today}. A new one in {DailyRun.DescribeTimeLeft()}");
	}

	private void OnLevelSelected(int index)
	{
		Lobby.SetLevel(index);
	}

	private void OnLevelListPressed()
	{
		NgList.Open(this, Lobby.Level);
	}

	private void ShowLevel()
	{
		_levelButton.Select(Lobby.Level);
		_levelButton.Disabled = !Lobby.IsHost || Progress.HighestLevel == 0;

		string text;

		if (Lobby.Level > 0)
		{
			var (name, rule, _) = RunRules.Levels[Lobby.Level - 1];
			text = Words.T($"{name}: {rule}") + (Lobby.Level > 1 ? Words.T(", and all before it") : "");
		}
		else
		{
			text = Progress.HighestLevel > 0
				? Words.T($"Open up to NG+{Progress.HighestLevel}")
				: "Win a run on Normal or higher to open NG+1";
		}

		GetNode<Label>("NgPanel/NgRuleLabel").Text = text;
	}
}
