using System.Collections.Generic;
using Godot;

public partial class UI : Control
{
	private static readonly string[] AddressRows = { "InternetRow", "LocalRow", "TailscaleRow" };

	private NetworkManager _networkManager;
	private LineEdit _nameInput;
	private LineEdit _addressInput;
	private Button _hostButton;
	private Button _joinButton;
	private Label _statusLabel;

	// The host has said "not yet", and the button stops trying
	private bool _isWaiting;

	public override void _Ready()
	{
		_networkManager = GetNode<NetworkManager>("/root/NetworkManager");
		_nameInput = GetNode<LineEdit>("NameInput");
		_addressInput = GetNode<LineEdit>("AddressInput");
		_hostButton = GetNode<Button>("HostButton");
		_joinButton = GetNode<Button>("JoinButton");
		_statusLabel = GetNode<Label>("StatusLabel");

		GetNode<Button>("LogbookButton").Pressed += () => Logbook.Open(this);

		_networkManager.JoinFailed += OnJoinFailed;
		_networkManager.JoinWaits += OnJoinWaits;
		_networkManager.PublicAddressChanged += ShowPublicAddress;

		_nameInput.Text = Settings.PlayerName;
		_addressInput.Text = Settings.LastAddress;

		_statusLabel.Text = _networkManager.LastMessage;

		foreach (string row in AddressRows)
			GetNode<Button>($"AddressPanel/{row}/CopyButton").Pressed += () => OnCopyPressed(row);

		Backdrop.Tint = Sectors.GetColor(0);
		ShowAddresses();
		News.ShowNew(this);
	}

	public override void _ExitTree()
	{
		_networkManager.JoinFailed -= OnJoinFailed;
		_networkManager.JoinWaits -= OnJoinWaits;
		_networkManager.PublicAddressChanged -= ShowPublicAddress;
	}

	private void ShowAddresses()
	{
		List<string> addresses = NetworkManager.GetLocalAddresses();
		string local = addresses.Find(address => !NetworkManager.IsTailscale(address)) ?? "";
		string tailscale = addresses.Find(NetworkManager.IsTailscale) ?? "";

		ShowAddress("LocalRow", local, "No network found");
		ShowAddress("TailscaleRow", tailscale, "");

		// Most players don't have it, so the panel only grows for those who do
		var tailscaleRow = GetNode<Control>("AddressPanel/TailscaleRow");
		tailscaleRow.Visible = tailscale != "";

		if (tailscaleRow.Visible)
			GetNode<Control>("AddressPanel").Size += new Vector2(0f, 60f);

		string thisPc = local == "" ? "this PC" : $"this PC ({local})";

		GetNode<Label>("GuidePanel/GuideLabel").Text =
			$"1. Open UDP port {NetworkManager.Port} in your router " +
			$"(port forwarding) to {thisPc}. The lobby has a button that tries this for you.\n" +
			"2. If Windows asks about the firewall, allow the game.\n" +
			"3. Press Host, and send your internet address to your friends.\n\n" +
			"Same home: no port needed, use the other address.\n\n" +
			"Can't open the port? Install Tailscale on every PC and use its address.\n\n" +
			"Joining needs no open port.";

		ShowPublicAddress();
		_networkManager.FindPublicAddress();
	}

	private void ShowPublicAddress()
	{
		ShowAddress(
			"InternetRow",
			_networkManager.PublicAddress,
			_networkManager.IsFindingPublicAddress ? "Looking it up..." : "Not found"
		);
	}

	private void ShowAddress(string row, string address, string missing)
	{
		GetNode<Label>($"AddressPanel/{row}/Address").Text = address == "" ? missing : address;

		var copyButton = GetNode<Button>($"AddressPanel/{row}/CopyButton");
		copyButton.Disabled = address == "";
		copyButton.Text = "Copy";
	}

	private void OnCopyPressed(string row)
	{
		// Only one of them is in the clipboard
		foreach (string other in AddressRows)
			GetNode<Button>($"AddressPanel/{other}/CopyButton").Text = other == row ? "Copied!" : "Copy";

		DisplayServer.ClipboardSet(GetNode<Label>($"AddressPanel/{row}/Address").Text);
	}

	private void SaveSettings()
	{
		Settings.PlayerName = _nameInput.Text.Trim();
		Settings.LastAddress = _addressInput.Text.Trim();
	}

	private void OnHostButtonPressed()
	{
		SaveSettings();
		_statusLabel.Text = _networkManager.HostGame(_nameInput.Text) ?? "";
	}

	private void OnJoinButtonPressed()
	{
		if (_isWaiting)
		{
			_networkManager.StopJoining();
			OnJoinFailed("");
			return;
		}

		string address = _addressInput.Text.Trim();

		if (address == "")
		{
			_statusLabel.Text = "Type the host's IP address first.";
			return;
		}

		SaveSettings();
		SetBusy(true);
		_statusLabel.Text = $"Connecting to {address}...";
		_networkManager.JoinGame(address, _nameInput.Text);
	}

	private void OnOptionsButtonPressed()
	{
		OptionsMenu.Open(this);
	}

	private void OnAddressSubmitted(string address)
	{
		if (!_joinButton.Disabled && !_isWaiting)
			OnJoinButtonPressed();
	}

	private void OnJoinFailed(string reason)
	{
		_isWaiting = false;
		_joinButton.Text = "Join";
		SetBusy(false);
		_statusLabel.Text = reason;
	}

	private void OnJoinWaits(string reason)
	{
		_isWaiting = true;
		_joinButton.Text = "Stop";
		_joinButton.Disabled = false;
		_statusLabel.Text = reason;
	}

	private void SetBusy(bool busy)
	{
		_hostButton.Disabled = busy;
		_joinButton.Disabled = busy;
	}
}
