using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using Godot;

// The connection itself: hosting, joining, leaving and deciding who gets in.
// Who is in the party lives in LobbyManager, the run itself in RunManager.
public partial class NetworkManager : Node
{
	// LeaveGame goes to the first one, or to the second when it has something to say
	public const string MainMenuScene = "res://LanderPage.tscn";
	public const string MultiplayerScene = "res://MultiplayerPage.tscn";

	public const int Port = 9999;
	public const int MaxPlayers = 4;

	private const double JoinTimeout = 5.0;

	// First the server for codes has to answer, and then the host
	private const double CodeTimeout = 12.0;
	public const int MaxNameLength = 20;

	// Answers with the address it was asked from, and nothing else
	private const string AddressService = "https://api.ipify.org";
	private const string Accepted = "ok";

	// In front of an answer that only means "not yet", and seconds until the next try
	private const string NotYet = "wait:";
	private const double RetryTime = 1.5;

	// Signals about this machine's own connection
	[Signal]
	public delegate void HostedEventHandler(string playerName);

	[Signal]
	public delegate void JoinedEventHandler();

	[Signal]
	public delegate void JoinFailedEventHandler(string reason);

	// Not let in yet, and it tries again by itself
	[Signal]
	public delegate void JoinWaitsEventHandler(string reason);

	[Signal]
	public delegate void ClosedEventHandler();

	[Signal]
	public delegate void PortStatusChangedEventHandler();

	[Signal]
	public delegate void PublicAddressChangedEventHandler();

	// The code of the party, or why there is none
	[Signal]
	public delegate void CodeChangedEventHandler();

	// Signals about other players (host only)
	[Signal]
	public delegate void PeerJoinedEventHandler(long id, string playerName);

	[Signal]
	public delegate void PeerLeftEventHandler(long id);

	// Host only: false once a run has started
	public bool AcceptingPlayers { get; set; } = true;

	// Whether somebody with this name may come back into the run
	public readonly record struct ReturnAnswer(bool IsWelcome, bool ShouldWait = false, string Text = "");

	// Host only: who decides that
	public Func<string, ReturnAnswer> AskReturn { get; set; }

	// Hosting, joined, still trying to join, or playing alone
	public bool IsInGame => _peer != null || IsAlone;

	// Playing without a connection, so nobody can join and no port is needed
	public bool IsAlone { get; private set; }

	// Why we ended up back on the start screen, if there is something to say
	public string LastMessage { get; private set; } = "";

	// The address to give to friends, empty without a network
	public string BestAddress => _internetAddress != ""
		? _internetAddress
		: GetLocalAddresses().Count > 0 ? GetLocalAddresses()[0] : "";

	// Only known once the router has opened the port
	private string _internetAddress = "";

	// What the internet sees this network as, empty when not known. Friends can
	// only use it when the port is open.
	public string PublicAddress { get; private set; } = "";
	public bool IsFindingPublicAddress { get; private set; }

	// Result of asking the router to open the port
	public string PortStatus { get; private set; } = "";

	// What friends type in to join. Friends know it, too, as long as they joined with it.
	public string Code => _joinCode != "" ? _joinCode : _relay?.Code ?? "";

	// Host only: why there is no code
	public string CodeProblem => _relay?.Problem ?? "";

	private ENetMultiplayerPeer _peer;

	// Finds the way through the relay server. Null for whoever joined by IP address.
	private RelayClient _relay;
	private RelayClient.Lane _lane;
	private string _joinCode = "";
	private bool _joining;
	private int _joinAttempt;
	private string _joinName = "";
	private string _joinAddress = "";
	private Upnp _upnp;

	// Host only: everyone we let in, including players still finishing the handshake
	private readonly Dictionary<long, string> _admitted = new();

	private SceneMultiplayer Net => (SceneMultiplayer)Multiplayer;

	private static string GameVersion =>
		ProjectSettings.GetSetting("application/config/version").AsString();

	public override void _Ready()
	{
		// Players are checked before they count as connected, so a refused
		// player never receives any game messages.
		Net.AuthCallback = Callable.From<long, byte[]>(OnAuthReceived);

		// Clients only ever talk to the host.
		Net.ServerRelay = false;

		Net.PeerAuthenticating += OnPeerAuthenticating;
		Net.PeerAuthenticationFailed += OnPeerAuthenticationFailed;
		Net.PeerConnected += OnPeerConnected;
		Net.PeerDisconnected += OnPeerDisconnected;
		Net.ConnectedToServer += OnConnectedToServer;
		Net.ConnectionFailed += OnConnectionFailed;
		Net.ServerDisconnected += OnServerDisconnected;
	}

	public override void _ExitTree()
	{
		// Tell the others right away instead of letting them time out
		_peer?.Close();
		ClosePort();
	}

	public static string CleanName(string playerName)
	{
		playerName = playerName.Trim();

		return playerName.Length > MaxNameLength
			? playerName.Substring(0, MaxNameLength)
			: playerName;
	}

	// =========================
	// ALONE
	// =========================

	// Godot has a peer for this that sends nothing and is always the host, so everything else
	// works as if this was a party of one.
	public void PlayAlone(string playerName)
	{
		CloseConnection();

		IsAlone = true;
		LastMessage = "";
		EmitSignal(SignalName.Hosted, CleanName(playerName));
	}

	// The same for everybody who sits in front of this PC (Seats), without a connection
	public void PlaySplit(System.Collections.Generic.IEnumerable<(string Name, int Device)> people)
	{
		CloseConnection();
		Seats.Begin(people.ToArray());

		IsAlone = true;
		LastMessage = "";
		EmitSignal(SignalName.Hosted, "");
	}

	// =========================
	// HOST
	// =========================

	// Returns an error message, or null when hosting started.
	public string HostGame(string playerName)
	{
		CloseConnection();

		var peer = new ENetMultiplayerPeer();

		// A few spare connections, so that a fifth player is told the party
		// is full instead of just timing out.
		Error error = peer.CreateServer(Port, MaxPlayers + 4);

		if (error != Error.Ok)
		{
			GD.PrintErr($"Failed to create server: {error}");
			return Words.T($"Could not host. Is another game already using port {Port}?");
		}

		_peer = peer;
		Net.MultiplayerPeer = peer;
		LastMessage = "";

		// Joining by IP address works at the same time, also when there is no code
		AddRelay();
		_relay.KeepCode();

		GD.Print("Server started!");
		EmitSignal(SignalName.Hosted, CleanName(playerName));
		return null;
	}

	// Addresses other players can type in, most useful first.
	public static List<string> GetLocalAddresses()
	{
		var addresses = new List<string>();

		// Android doesn't tell apps about gateways
		if (OS.HasFeature("android"))
		{
			return IP.GetLocalAddresses()
				.Where(text => IPAddress.TryParse(text, out IPAddress address) &&
					address.AddressFamily == AddressFamily.InterNetwork &&
					!IPAddress.IsLoopback(address))
				.OrderBy(text => text.StartsWith("192.168.") ? 0 : 1)
				.ToList();
		}

		foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
		{
			if (adapter.OperationalStatus != OperationalStatus.Up)
				continue;

			IPInterfaceProperties properties = adapter.GetIPProperties();

			// Virtual adapters (Docker, WSL...) have no gateway, and friends
			// can't reach them.
			bool hasGateway = false;

			foreach (GatewayIPAddressInformation gateway in properties.GatewayAddresses)
				hasGateway |= gateway.Address.AddressFamily == AddressFamily.InterNetwork;

			foreach (UnicastIPAddressInformation address in properties.UnicastAddresses)
			{
				if (address.Address.AddressFamily != AddressFamily.InterNetwork)
					continue;

				string text = address.Address.ToString();

				// Tailscale has no gateway either
				if (IsTailscale(text))
					addresses.Add(text);
				else if (hasGateway)
					addresses.Insert(0, text);
			}
		}

		return addresses;
	}

	// Tailscale hands out 100.64.0.0/10
	public static bool IsTailscale(string address)
	{
		byte[] bytes = IPAddress.Parse(address).GetAddressBytes();
		return bytes[0] == 100 && (bytes[1] & 0xC0) == 64;
	}

	// The PC only knows its address at home, so a website has to tell the one
	// from outside. The result arrives through PublicAddressChanged.
	public async void FindPublicAddress()
	{
		if (PublicAddress != "" || IsFindingPublicAddress)
			return;

		IsFindingPublicAddress = true;
		EmitSignal(SignalName.PublicAddressChanged);

		string text = "";

		// The encryption of .NET doesn't work on Android and takes the whole game down
		if (OS.HasFeature("android"))
			text = await AskWithGodot(AddressService);
		else try
		{
			// Not Godot's HttpRequest, because that fails on PCs where an
			// antivirus such as Avast scans websites. This one trusts what
			// Windows trusts.
			using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(8) };
			text = (await client.GetStringAsync(AddressService)).Trim();
		}
		catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
		{
			GD.Print($"No internet address: {error.Message}");
		}

		// The game was closed in the meantime
		if (!IsInstanceValid(this) || !IsInsideTree())
			return;

		// Login pages of hotels and such answer with something else
		bool isAddress = IPAddress.TryParse(text, out IPAddress address) &&
			address.AddressFamily == AddressFamily.InterNetwork;

		PublicAddress = isAddress ? text : "";
		IsFindingPublicAddress = false;
		EmitSignal(SignalName.PublicAddressChanged);
	}

	private async Task<string> AskWithGodot(string address)
	{
		var request = new HttpRequest { Timeout = 8.0 };

		AddChild(request);

		if (request.Request(address) != Error.Ok)
		{
			request.QueueFree();
			return "";
		}

		Variant[] answer = await ToSignal(request, HttpRequest.SignalName.RequestCompleted);

		request.QueueFree();
		return answer[0].AsInt64() == (long)HttpRequest.Result.Success && answer[1].AsInt32() == 200
			? answer[3].AsByteArray().GetStringFromUtf8().Trim()
			: "";
	}

	// =========================
	// SLEEP
	// =========================

	// A phone stops the whole game when another app is in front. Longer than this and the
	// host has already given up on us, see SetPatience.
	private const double LongestSleep = 12.0;

	private ulong _asleepSince;

	// The Multiplayer page joins again by itself
	private bool _wantsRejoin;

	public bool TakeRejoin()
	{
		bool wants = _wantsRejoin;

		_wantsRejoin = false;
		return wants;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationApplicationPaused)
			_asleepSince = Time.GetTicksMsec();
		else if (what == NotificationApplicationResumed && _asleepSince > 0)
		{
			double seconds = (Time.GetTicksMsec() - _asleepSince) / 1000.0;

			_asleepSince = 0;

			if (seconds < LongestSleep || _peer == null || _joining || Multiplayer.IsServer())
				return;

			_wantsRejoin = true;
			LeaveGame("Joining again...");
		}
	}

	// =========================
	// JOIN
	// =========================

	// Address is the one of the host, or the code of the party.
	// The result arrives through the Joined or JoinFailed signal.
	public void JoinGame(string address, string playerName)
	{
		Join(address, playerName, null);
	}

	// With a lane when there already is one from the last try
	private void Join(string address, string playerName, RelayClient.Lane lane)
	{
		CloseConnection();

		_joining = true;
		_joinName = CleanName(playerName);
		_joinAddress = address;
		_joinCode = RelayClient.ReadCode(address);
		LastMessage = "";

		int attempt = ++_joinAttempt;
		bool hasCode = _joinCode != "";

		GetTree().CreateTimer(hasCode ? CodeTimeout : JoinTimeout).Timeout += () =>
		{
			if (attempt == _joinAttempt)
			{
				FailJoin(hasCode
					? "The host doesn't answer. Check with them that the game is still open, and try again."
					: Words.T($"No answer from {address}. Check the address, that the host " +
						$"is in the lobby, and that UDP port {Port} is allowed through.")
				);
			}
		};

		GD.Print($"Connecting to {address}...");

		if (!hasCode)
			Connect(address, Port);
		else if (lane != null)
			ConnectThrough(lane);
		else
			AskForLane(_joinCode, attempt);
	}

	private async void AskForLane(string code, int attempt)
	{
		RelayClient.Answer answer = await RelayClient.AskForLane(code);

		// Stopped or closed in the meantime
		if (!IsInstanceValid(this) || attempt != _joinAttempt)
			return;

		if (answer.Lane == null)
			FailJoin(answer.Problem);
		else
			ConnectThrough(answer.Lane);
	}

	private void ConnectThrough(RelayClient.Lane lane)
	{
		if (!Connect(lane.Address, lane.Port))
			return;

		_lane = lane;
		AddRelay();
		_relay.Use(lane);
	}

	private bool Connect(string address, int port)
	{
		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateClient(address, port);

		if (error != Error.Ok)
		{
			GD.PrintErr($"Failed to create client: {error}");
			FailJoin(Words.T($"\"{address}\" is not a valid address."));
			return false;
		}

		_peer = peer;
		Net.MultiplayerPeer = peer;
		return true;
	}

	private void AddRelay()
	{
		_relay = new RelayClient(_peer);
		_relay.Changed += () => EmitSignal(SignalName.CodeChanged);
		AddChild(_relay);
	}

	private void FailJoin(string reason)
	{
		if (!_joining)
			return;

		GD.Print($"Join failed: {reason}");
		CloseConnection();
		EmitSignal(SignalName.JoinFailed, reason);
	}

	// The host wants this player, but not in the middle of a fight
	private void WaitToJoin(string reason)
	{
		if (!_joining)
			return;

		// Every try with a new lane would soon use up all of them
		RelayClient.Lane lane = _lane;

		CloseConnection();
		EmitSignal(SignalName.JoinWaits, reason);

		int attempt = ++_joinAttempt;

		GetTree().CreateTimer(RetryTime).Timeout += () =>
		{
			if (attempt == _joinAttempt)
				Join(_joinAddress, _joinName, lane);
		};
	}

	// Also while it waits for the next try
	public void StopJoining()
	{
		CloseConnection();
	}

	// Connection callbacks run while the peer is being polled, so it must not
	// be closed from inside them.
	private void FailJoinDeferred(string reason)
	{
		Callable.From(() => FailJoin(reason)).CallDeferred();
	}

	private void OnConnectedToServer()
	{
		GD.Print("Successfully connected to server!");
		_joining = false;
		EmitSignal(SignalName.Joined);
	}

	private void OnConnectionFailed()
	{
		FailJoinDeferred("Could not connect to the host.");
	}

	private void OnServerDisconnected()
	{
		Callable.From(() => LeaveGame(
			"The connection to the host was lost. If the run still goes on, press Join to come back."
		)).CallDeferred();
	}

	// =========================
	// HANDSHAKE
	// =========================

	private void OnPeerAuthenticating(long id)
	{
		// The client introduces itself, the host waits for that.
		if (!_joining)
			return;

		var hello = new Godot.Collections.Dictionary
		{
			["version"] = GameVersion,
			["name"] = _joinName
		};

		Net.SendAuth((int)id, Json.Stringify(hello).ToUtf8Buffer());
	}

	private void OnAuthReceived(long id, byte[] data)
	{
		string message = data.GetStringFromUtf8();

		if (_joining)
		{
			if (message == Accepted)
				Net.CompleteAuth((int)id);
			else if (message.StartsWith(NotYet))
				Callable.From(() => WaitToJoin(Words.Read(message[NotYet.Length..]))).CallDeferred();
			else
				FailJoinDeferred(Words.Read(message));

			return;
		}

		Variant parsed = Json.ParseString(message);

		if (parsed.VariantType != Variant.Type.Dictionary)
			return;

		var hello = parsed.AsGodotDictionary();
		string version = hello.GetValueOrDefault("version", "").AsString();
		string playerName = CleanName(hello.GetValueOrDefault("name", "").AsString());
		string refusal = GetRefusal(version, playerName);

		if (refusal != null)
		{
			// The client hangs up when it gets this. If it doesn't, the
			// handshake times out on its own.
			GD.Print($"Refused peer {id}: {refusal}");
			Net.SendAuth((int)id, refusal.ToUtf8Buffer());
			return;
		}

		_admitted[id] = playerName;
		Net.SendAuth((int)id, Accepted.ToUtf8Buffer());
		Net.CompleteAuth((int)id);
	}

	private string GetRefusal(string version, string playerName)
	{
		if (version != GameVersion)
			return $"Different game versions: the host has {GameVersion}, you have {version}.";

		if (!AcceptingPlayers)
		{
			ReturnAnswer answer = AskReturn(playerName);

			if (!answer.IsWelcome)
				return (answer.ShouldWait ? NotYet : "") + answer.Text;
		}

		// + 1 for the host
		if (_admitted.Count + 1 >= MaxPlayers)
			return $"That party is full ({MaxPlayers} players).";

		return null;
	}

	private void OnPeerAuthenticationFailed(long id)
	{
		_admitted.Remove(id);
		FailJoinDeferred("The host did not let you in. You may have different game versions.");
	}

	private void OnPeerConnected(long id)
	{
		if (!Multiplayer.IsServer())
			return;

		GD.Print($"Peer connected: {id}");

		// The run or a fight started while this player was finishing the handshake
		if (!AcceptingPlayers && !AskReturn(_admitted[id]).IsWelcome)
		{
			Net.DisconnectPeer((int)id);
			return;
		}

		EmitSignal(SignalName.PeerJoined, id, _admitted[id]);
	}

	// Host only: how long somebody can be silent before they count as gone. In a fight about
	// 15 seconds: enough for a phone that was put away for a moment, because nobody can come
	// back in the middle of one, but a ship without a pilot doesn't stay for long. Everywhere
	// else it has its normal ones, because a slow PC says nothing while it loads.
	public void SetPatience(bool isFighting)
	{
		foreach (int id in Multiplayer.GetPeers())
			_peer.GetPeer(id)?.SetTimeout(32, isFighting ? 12000 : 5000, isFighting ? 15000 : 30000);
	}

	private void OnPeerDisconnected(long id)
	{
		if (!_admitted.Remove(id))
			return;

		GD.Print($"Peer disconnected: {id}");
		EmitSignal(SignalName.PeerLeft, id);
	}

	// =========================
	// LEAVE
	// =========================

	public void LeaveGame(string message = "")
	{
		if (!IsInGame)
			return;

		CloseConnection();
		LastMessage = message;
		SplitScreen.ChangeScene(GetTree(), message == "" ? MainMenuScene : MultiplayerScene);
	}

	private void CloseConnection()
	{
		_joining = false;
		_joinAttempt++;
		_admitted.Clear();
		AcceptingPlayers = true;
		ClosePort();

		_relay?.QueueFree();
		_relay = null;
		_lane = null;
		_joinCode = "";

		if (IsAlone)
		{
			IsAlone = false;
			EmitSignal(SignalName.Closed);
			return;
		}

		if (_peer == null)
			return;

		_peer.Close();
		_peer = null;
		Net.MultiplayerPeer = new OfflineMultiplayerPeer();
		EmitSignal(SignalName.Closed);
	}

	// =========================
	// ROUTER PORT (UPNP)
	// =========================

	// Asks the router to pass the game's port through to this PC. Only done
	// when the host presses the button, and undone when hosting ends.
	public async void OpenPort()
	{
		ENetMultiplayerPeer hostedPeer = _peer;

		SetPortStatus("Asking the router...");

		var upnp = new Upnp();
		string externalAddress = null;

		// This takes a couple of seconds, so keep it off the main thread
		bool opened = await Task.Run(() =>
		{
			if (upnp.Discover() != (int)Upnp.UpnpResult.Success)
				return false;

			if (upnp.AddPortMapping(Port, Port, "Space", "UDP") != (int)Upnp.UpnpResult.Success)
				return false;

			externalAddress = upnp.QueryExternalAddress();
			return true;
		});

		// Stopped hosting in the meantime
		if (_peer != hostedPeer)
		{
			if (opened)
				upnp.DeletePortMapping(Port, "UDP");

			return;
		}

		if (!opened)
		{
			SetPortStatus(
				$"The router refused. Forward UDP {Port} by hand, or use a VPN such as Tailscale."
			);
			return;
		}

		_upnp = upnp;
		_internetAddress = externalAddress;
		SetPortStatus($"Internet address: {externalAddress}");
	}

	private void ClosePort()
	{
		_upnp?.DeletePortMapping(Port, "UDP");
		_upnp = null;
		_internetAddress = "";
		PortStatus = "";
	}

	private void SetPortStatus(string status)
	{
		PortStatus = status;
		EmitSignal(SignalName.PortStatusChanged);
	}
}
