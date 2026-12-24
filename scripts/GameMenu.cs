using Godot;

public partial class GameMenu : Control
{
	private NetworkManager _networkManager;
	private LobbyManager _lobby;
	private RunManager _run;
	private LineEdit _nameInput;
	private VBoxContainer _partyList;
	private Button _startButton;
	private Button _resumeButton;
	private OptionButton _difficultyButton;
	private OptionButton _levelButton;
	private OptionButton _modeButton;

	// Which mode the saved run on the screen is from
	private RunMode _shownMode;
	private Button _openPortButton;
	private Button _copyButton;
	private Label _addressLabel;
	private Label _codeLabel;
	private Label _hintLabel;

	private PackedScene _playerEntryScene;


	public override void _Ready()
	{
		_networkManager =
			GetNode<NetworkManager>("/root/NetworkManager");
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_run = GetNode<RunManager>("/root/RunManager");

		_partyList = GetNode<VBoxContainer>("PartyList");
		_startButton = GetNode<Button>("StartButton");
		_resumeButton = GetNode<Button>("ResumeButton");
		_difficultyButton = GetNode<OptionButton>("DifficultyPanel/DifficultyButton");

		foreach (string name in System.Enum.GetNames<Difficulty>())
			_difficultyButton.AddItem(name);

		_levelButton = GetNode<OptionButton>("NgPanel/NgButton");
		_levelButton.AddItem("None");

		for (int level = 1; level <= RunRules.MaxLevel; level++)
		{
			_levelButton.AddItem($"NG+{level}");
			_levelButton.SetItemDisabled(level, level > Progress.HighestLevel);
		}

		// In the order of RunMode
		_modeButton = GetNode<OptionButton>("ModeButton");
		_modeButton.AddItem("Run: a route and 3 sectors");
		_modeButton.AddItem("Arena: only hard waves");

		_nameInput = GetNode<LineEdit>("NameInput");
		_openPortButton = GetNode<Button>("AddressPanel/OpenPortButton");
		_copyButton = GetNode<Button>("AddressPanel/CopyButton");
		_addressLabel = GetNode<Label>("AddressPanel/AddressLabel");
		_codeLabel = GetNode<Label>("AddressPanel/CodeLabel");
		_hintLabel = GetNode<Label>("HintLabel");
		_playerEntryScene =
			GD.Load<PackedScene>("res://PlayerEntry.tscn");

		_lobby.LobbyUpdated += RefreshPlayerList;
		_networkManager.PortStatusChanged += RefreshAddress;
		_networkManager.CodeChanged += RefreshAddress;

		RefreshAddress();
		ShowSavedRun();
		RefreshPlayerList();
		ShowShip();

		// The others only know the ship of the last run, or none at all
		_lobby.SendLocalShip();
		_lobby.SendLocalFaction();
	}


	private void ShowShip()
	{
		ShipData ship = _lobby.LocalShip;

		var place = GetNode<Control>("ShipPanel/ShipPicture");

		foreach (Node child in place.GetChildren())
			child.QueueFree();

		place.AddChild(UiStyle.CreatePicture(ship.Icon, place.Size.Y));
		ShowShipText();
		GetNode<Control>("ShipPanel/ShipButton").Visible = LobbyManager.CanChooseShip;
		GetNode<Control>("ShipPanel/OtherShipsLabel").Visible = !LobbyManager.CanChooseShip;
	}


	// The hull also depends on the levels of the host
	private void ShowShipText()
	{
		ShipData ship = _lobby.LocalShip;

		GetNode<Label>("ShipPanel/ShipLabel").Text =
			$"{ship.ShipName}\n{ship.MaxHull + _lobby.Unlocks.ExtraHull} hull\n{ship.Description}";
	}


	private void OnShipButtonPressed()
	{
		_lobby.SelectNextShip();
		_lobby.SendLocalShip();
		ShowShip();
	}


	// The code, or else the address, from the internet when there is one
	private void OnCopyButtonPressed()
	{
		string code = _networkManager.Code;
		DisplayServer.ClipboardSet(code != "" ? code : _networkManager.BestAddress);
		_copyButton.Text = "Copied!";
	}


	// These managers outlive this screen, so let go of them
	public override void _ExitTree()
	{
		_lobby.LobbyUpdated -= RefreshPlayerList;
		_networkManager.PortStatusChanged -= RefreshAddress;
		_networkManager.CodeChanged -= RefreshAddress;
	}


	// Only the host has the save
	private void ShowSavedRun()
	{
		RunState saved = _lobby.IsHost ? SavedRun.Load(_lobby.Mode) : null;

		_shownMode = _lobby.Mode;

		_resumeButton.Visible = saved != null;

		if (saved != null)
			_resumeButton.Text = $"Continue: {SavedRun.Describe(saved)}";
	}


	// Only called when somebody picks one, not when it is changed from here
	private void OnDifficultySelected(int index)
	{
		_lobby.SetDifficulty((Difficulty)index);
	}


	private void OnModeSelected(int index)
	{
		_lobby.SetMode((RunMode)index);
	}


	private void ShowMode()
	{
		int best = Progress.GetBestWave(_lobby.Difficulty);

		_modeButton.Select((int)_lobby.Mode);
		_modeButton.Disabled = !_lobby.IsHost;
		GetNode<Label>("ModeLabel").Text = _lobby.Mode == RunMode.Run
			? "Fights, markets and events, with 3 bosses"
			: best > 0
				? $"Your best on {_lobby.Difficulty}: {best} waves"
				: $"No map or shops. Won after {RunState.WavesToWin} waves";

		// Each mode has a save of its own
		if (_shownMode != _lobby.Mode)
			ShowSavedRun();
	}


	private void OnLevelSelected(int index)
	{
		_lobby.SetLevel(index);
	}


	private void OnLevelListPressed()
	{
		NgList.Open(this, _lobby.Level);
	}


	private void ShowLevel()
	{
		_levelButton.Select(_lobby.Level);
		_levelButton.Disabled = !_lobby.IsHost || Progress.HighestLevel == 0;

		string text;

		if (_lobby.Level > 0)
		{
			var (name, rule) = RunRules.Levels[_lobby.Level - 1];
			text = $"{name}: {rule}" + (_lobby.Level > 1 ? ", and all before it" : "");
		}
		else
		{
			text = Progress.HighestLevel > 0
				? $"Open up to NG+{Progress.HighestLevel}"
				: "Win a run on Normal or higher to open NG+1";
		}

		GetNode<Label>("NgPanel/NgRuleLabel").Text = text;
	}


	private void OnResumeButtonPressed()
	{
		if (!_run.ResumeRun())
			_hintLabel.Text = "Nobody here has a ship in that run";
	}


	private void OnStartButtonPressed()
	{
		_run.StartLoadout();
	}


	private void OnReadyToggled(bool ready)
	{
		_lobby.SetLocalReady(ready);
	}


	private void OnNameSubmitted(string newName)
	{
		_lobby.SetLocalName(newName);

		// Whoever loses the connection comes back with this name
		if (newName.Trim() != "")
			Settings.PlayerName = newName.Trim();
	}


	private void OnOpenPortButtonPressed()
	{
		_networkManager.OpenPort();
	}


	private void OnDisconnectButtonPressed()
	{
		_networkManager.LeaveGame();
	}


	private void RefreshAddress()
	{
		GetNode<Control>("AddressPanel").Visible = _lobby.IsHost;

		if (!_lobby.IsHost)
			return;

		string code = _networkManager.Code;
		bool hasCode = code != "";

		_codeLabel.Text = hasCode ? code : _networkManager.CodeProblem;
		_codeLabel.AddThemeFontSizeOverride("font_size", hasCode ? 32 : 13);

		_copyButton.Text = hasCode ? "Copy code" : "Copy address";
		_copyButton.Disabled = !hasCode && _networkManager.BestAddress == "";

		// With a code nobody needs an open port
		_openPortButton.Visible = !hasCode;

		string addresses = string.Join("  or  ", NetworkManager.GetLocalAddresses());

		if (addresses == "")
			addresses = "no network found";

		_addressLabel.Text = hasCode
			? $"They type this code. In the same home the address works, too:\n{addresses}"
			: $"{addresses}\n{_networkManager.PortStatus}";

		// One attempt at a time, and no second one after it worked
		_openPortButton.Disabled =
			_networkManager.PortStatus.StartsWith("Asking") ||
			_networkManager.PortStatus.StartsWith("Internet");
	}


	private void RefreshPlayerList()
	{
		ShowShipText();

		// Remove old entries
		foreach (Node child in _partyList.GetChildren())
			child.QueueFree();

		long ownId = Multiplayer.GetUniqueId();

		// Create new entries
		foreach (LobbyManager.PlayerInfo player in _lobby.Players.Values)
		{
			PlayerEntry entry =
				_playerEntryScene.Instantiate<PlayerEntry>();

			entry.Setup(
				player,
				player.Id == _lobby.LeaderId,
				player.Id == ownId,
				UiStyle.GetPlayerColor(_lobby.Players.Keys, player.Id)
			);

			if (_lobby.CanPickLeader)
			{
				entry.TooltipText = "Click to make this player the leader";
				entry.Pressed += () => _lobby.PassLeadership(player.Id);
			}

			_partyList.AddChild(entry);
		}

		_difficultyButton.Select((int)_lobby.Difficulty);
		_difficultyButton.Disabled = !_lobby.IsHost;
		ShowLevel();
		ShowMode();

		bool allReady = _lobby.AreAllPlayersReady();
		bool hasFaction = Progress.PickedFaction != Faction.None;

		GetNode<CheckButton>("ReadyToggle").Disabled = !hasFaction;

		_startButton.Visible = _lobby.IsLeader;
		_startButton.Disabled = !allReady;
		_resumeButton.Disabled = !allReady;

		if (!hasFaction)
			_hintLabel.Text = "Pick a faction on the left first";
		else if (!allReady)
			_hintLabel.Text = "Waiting until everyone is ready";
		else if (_lobby.IsLeader)
			_hintLabel.Text = "Everyone is ready";
		else
			_hintLabel.Text = "Waiting for the leader to start";
	}
}
