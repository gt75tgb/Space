using Godot;

// The lobby: the party, how friends can join, and what the host has chosen
public partial class GameMenu : RunChoices
{
	private VBoxContainer _partyList;
	private Button _openPortButton;
	private Button _copyButton;
	private Label _addressLabel;
	private Label _codeLabel;

	private PackedScene _playerEntryScene;

	// Only in an invasion
	private Button _sideButton;
	private Button _swapButton;

	protected override bool HasInvasion => true;

	public override void _Ready()
	{
		base._Ready();

		_partyList = GetNode<VBoxContainer>("PartyList");
		_openPortButton = GetNode<Button>("AddressPanel/OpenPortButton");
		_copyButton = GetNode<Button>("AddressPanel/CopyButton");
		_addressLabel = GetNode<Label>("AddressPanel/AddressLabel");
		_codeLabel = GetNode<Label>("AddressPanel/CodeLabel");
		_playerEntryScene =
			GD.Load<PackedScene>("res://PlayerEntry.tscn");
		_sideButton = GetNode<Button>("SideButton");
		_swapButton = GetNode<Button>("SwapButton");
		_sideButton.Pressed += () => Lobby.PickSide(!Lobby.IsInvader(Multiplayer.GetUniqueId()));
		_swapButton.Pressed += Lobby.ChangeSides;

		Network.PortStatusChanged += RefreshAddress;
		Network.CodeChanged += RefreshAddress;

		RefreshAddress();
		Refresh();

		// The others only know the ship of the last run, or none at all
		Lobby.SendLocalShip();
		Lobby.SendLocalFaction();
	}


	private bool IsInvader => Lobby.IsInvader(Multiplayer.GetUniqueId());

	// What the panel was last filled for
	private bool _showsInvader;

	protected override void ShowShip()
	{
		ShipData ship = Seats.First.Ship;

		_showsInvader = IsInvader;

		var place = GetNode<Control>("ShipPanel/ShipPicture");

		foreach (Node child in place.GetChildren())
			child.QueueFree();

		place.AddChild(UiStyle.CreatePicture(_showsInvader ? PlayerEntry.InvaderPicture : ship.Icon, place.Size.Y));
		ShowShipText();
		GetNode<Label>("ShipPanel/ShipTitle").Text = _showsInvader ? "You are an invader" : "Your ship";
		GetNode<Control>("ShipPanel/ShipButton").Visible = LobbyManager.CanChooseShip && !_showsInvader;
		GetNode<Control>("ShipPanel/OtherShipsLabel").Visible = !LobbyManager.CanChooseShip && !_showsInvader;
	}


	// The hull also depends on the levels of the host
	private void ShowShipText()
	{
		ShipData ship = Seats.First.Ship;

		GetNode<Label>("ShipPanel/ShipLabel").Text = _showsInvader
			? "You buy an enemy before every fight, and fly it against the party"
			: Words.T($"{ship.ShipName}\n{ship.MaxHull + Lobby.Unlocks.ExtraHull} hull\n{ship.Description}");
	}


	// The code, or else the address, from the internet when there is one
	private void OnCopyButtonPressed()
	{
		string code = Network.Code;
		DisplayServer.ClipboardSet(code != "" ? code : Network.BestAddress);
		_copyButton.Text = "Copied!";
	}


	public override void _ExitTree()
	{
		base._ExitTree();
		Network.PortStatusChanged -= RefreshAddress;
		Network.CodeChanged -= RefreshAddress;
	}


	private void OnResumeButtonPressed()
	{
		if (!Runs.ResumeRun())
			HintLabel.Text = "Nobody here has a ship in that run";
	}


	private void OnStartButtonPressed()
	{
		Runs.StartLoadout();
	}


	private void OnReadyToggled(bool ready)
	{
		Lobby.SetLocalReady(ready);
	}


	private void OnNameSubmitted(string newName)
	{
		Lobby.SetLocalName(newName);

		// Whoever loses the connection comes back with this name
		if (newName.Trim() != "")
			Settings.PlayerName = newName.Trim();
	}


	private void OnOpenPortButtonPressed()
	{
		Network.OpenPort();
	}


	private void OnDisconnectButtonPressed()
	{
		Network.LeaveGame();
	}


	private void RefreshAddress()
	{
		GetNode<Control>("AddressPanel").Visible = Lobby.IsHost;

		if (!Lobby.IsHost)
			return;

		string code = Network.Code;
		bool hasCode = code != "";

		_codeLabel.Text = hasCode ? code : Network.CodeProblem;
		_codeLabel.AddThemeFontSizeOverride("font_size", hasCode ? 32 : 13);

		_copyButton.Text = hasCode ? "Copy code" : "Copy address";
		_copyButton.Disabled = !hasCode && Network.BestAddress == "";

		// With a code nobody needs an open port, and in a mobile network there is none to open
		_openPortButton.Visible = !hasCode && !FightInput.IsTouch;

		string addresses = string.Join(Words.T("  or  "), NetworkManager.GetLocalAddresses());

		if (addresses == "")
			addresses = Words.T("no network found");

		_addressLabel.Text = hasCode
			? Words.T($"They type this code. In the same home the address works, too:\n{addresses}")
			: $"{addresses}\n{Words.Read(Network.PortStatus)}";

		// One attempt at a time, and no second one after it worked
		_openPortButton.Disabled =
			Network.PortStatus.StartsWith("Asking") ||
			Network.PortStatus.StartsWith("Internet");
	}


	protected override void Refresh()
	{
		base.Refresh();

		if (_showsInvader != IsInvader)
			ShowShip();
		else
			ShowShipText();

		// Remove old entries
		foreach (Node child in _partyList.GetChildren())
			child.QueueFree();

		long ownId = Multiplayer.GetUniqueId();

		// Create new entries
		foreach (LobbyManager.PlayerInfo player in Lobby.Players.Values)
		{
			PlayerEntry entry =
				_playerEntryScene.Instantiate<PlayerEntry>();

			entry.Setup(
				player,
				player.Id == Lobby.LeaderId,
				player.Id == ownId,
				UiStyle.GetPlayerColor(Lobby.Players.Keys, player.Id),
				Lobby.IsInvader(player.Id)
			);

			if (Lobby.CanPickLeader)
			{
				entry.TooltipText = FightInput.IsTouch ? "Tap to make this player the leader" : "Click to make this player the leader";
				entry.Pressed += () => Lobby.PassLeadership(player.Id);
			}

			_partyList.AddChild(entry);
		}

		bool allReady = Lobby.AreAllPlayersReady();
		bool hasFaction = Progress.PickedFaction != Faction.None;

		GetNode<CheckButton>("ReadyToggle").Disabled = !hasFaction;

		StartButton.Visible = Lobby.IsLeader;
		StartButton.Disabled = !allReady || !Lobby.HasBothSides;
		ResumeButton.Disabled = !allReady || !Lobby.HasBothSides;

		bool isInvasion = Lobby.Mode == RunMode.Invasion;

		_sideButton.Visible = isInvasion;
		_sideButton.Text = IsInvader ? "Join the party" : "Be an invader";
		_swapButton.Visible = isInvasion && (Lobby.IsLeader || Lobby.IsHost) && Lobby.Players.Count > 1 && Lobby.HasBothSides;

		if (!hasFaction)
			HintLabel.Text = "Pick a faction on the left first";
		else if (!Lobby.HasBothSides)
			HintLabel.Text = "An invasion needs somebody in the party and an invader";
		else if (!allReady)
			HintLabel.Text = "Waiting until everyone is ready";
		else if (Lobby.IsLeader)
			HintLabel.Text = "Everyone is ready";
		else
			HintLabel.Text = "Waiting for the leader to start";
	}
}
