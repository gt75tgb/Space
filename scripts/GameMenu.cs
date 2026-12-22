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
	private Button _openPortButton;
	private Button _copyButton;
	private Label _addressLabel;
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

		_nameInput = GetNode<LineEdit>("NameInput");
		_openPortButton = GetNode<Button>("AddressPanel/OpenPortButton");
		_copyButton = GetNode<Button>("AddressPanel/CopyButton");
		_addressLabel = GetNode<Label>("AddressPanel/AddressLabel");
		_hintLabel = GetNode<Label>("HintLabel");
		_playerEntryScene =
			GD.Load<PackedScene>("res://PlayerEntry.tscn");

		_lobby.LobbyUpdated += RefreshPlayerList;
		_networkManager.PortStatusChanged += RefreshAddress;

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
		GetNode<Label>("ShipPanel/ShipLabel").Text =
			$"{ship.ShipName}\n{ship.MaxHull} hull\n{ship.Description}";
		GetNode<Control>("ShipPanel/ShipButton").Visible = LobbyManager.CanChooseShip;
		GetNode<Control>("ShipPanel/OtherShipsLabel").Visible = !LobbyManager.CanChooseShip;
	}


	private void OnShipButtonPressed()
	{
		_lobby.SelectNextShip();
		_lobby.SendLocalShip();
		ShowShip();
	}


	// The one from the internet when there is one
	private void OnCopyButtonPressed()
	{
		DisplayServer.ClipboardSet(_networkManager.BestAddress);
		_copyButton.Text = "Copied!";
	}


	// These managers outlive this screen, so let go of them
	public override void _ExitTree()
	{
		_lobby.LobbyUpdated -= RefreshPlayerList;
		_networkManager.PortStatusChanged -= RefreshAddress;
	}


	// Only the host has the save
	private void ShowSavedRun()
	{
		RunState saved = _lobby.IsHost ? SavedRun.Load() : null;

		_resumeButton.Visible = saved != null;

		if (saved != null)
			_resumeButton.Text = $"Continue: {SavedRun.Describe(saved)}";
	}


	// Only called when somebody picks one, not when it is changed from here
	private void OnDifficultySelected(int index)
	{
		_lobby.SetDifficulty((Difficulty)index);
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

		_copyButton.Text = "Copy address";
		_copyButton.Disabled = _networkManager.BestAddress == "";

		string addresses = string.Join("  or  ", NetworkManager.GetLocalAddresses());

		if (addresses == "")
			addresses = "no network found";

		_addressLabel.Text =
			$"{addresses}\n{_networkManager.PortStatus}";

		// One attempt at a time, and no second one after it worked
		_openPortButton.Disabled =
			_networkManager.PortStatus.StartsWith("Asking") ||
			_networkManager.PortStatus.StartsWith("Internet");
	}


	private void RefreshPlayerList()
	{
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
