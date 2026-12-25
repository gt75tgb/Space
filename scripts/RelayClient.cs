using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Godot;

// Talks to our relay server, so that friends can join with a code and nobody has
// to open a port. What is said there is in "relay server/README.md".
// The game itself still runs over the normal connection. This only makes sure
// that its packets find the way: whoever plays through a lane has to show their
// secret to the server, from the same socket that the game uses.
public partial class RelayClient : Node
{
	// The server that everybody uses who hasn't typed another one on the start
	// page. Empty until there is one.
	private const string DefaultServer = "";

	private const int CodePort = 9998;
	private const int CodeLength = 6;

	// No 0, O, 1 or I, because they look the same
	private const string CodeLetters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

	private const double AnswerTime = 5.0;
	private const double RetryTime = 5.0;

	// The server thinks we are gone after a minute without a word
	private const double PingTime = 20.0;

	// Often at the start, because the first ones open the way
	private const double FirstSecretTime = 0.25;
	private const int FirstSecrets = 20;
	private const double SecretTime = 5.0;

	// The way to one friend, or to the host
	public sealed record Lane(string Address, int Port, string Secret);

	// Either a lane or the reason why there is none
	public readonly record struct Answer(Lane Lane, string Problem);

	private sealed class OpenLane
	{
		public Lane Lane;
		public int Sent;
		public double TimeLeft;
	}

	[Signal]
	public delegate void ChangedEventHandler();

	// What friends type in, empty while there is none
	public string Code { get; private set; } = "";

	// Why there is no code
	public string Problem { get; private set; } = "";

	public static string Server
	{
		get
		{
			string typed = Settings.RelayServer.Trim();
			return typed == "" ? DefaultServer : typed;
		}
	}

	private readonly ENetMultiplayerPeer _peer;
	private readonly List<OpenLane> _lanes = new();
	private readonly CancellationTokenSource _gone = new();

	// Host only
	private NetworkStream _line;
	private double _pingLeft = PingTime;

	// To get the same code back after the line was broken
	private string _lastCode = "";
	private string _key = "";

	// Godot needs one without values
	public RelayClient()
	{
	}

	public RelayClient(ENetMultiplayerPeer peer)
	{
		_peer = peer;
	}

	// How a code is written, or empty when this isn't one
	public static string ReadCode(string text)
	{
		text = text.Replace(" ", "").ToUpperInvariant();
		return text.Length == CodeLength && text.All(CodeLetters.Contains) ? text : "";
	}

	public override void _ExitTree()
	{
		_gone.Cancel();
	}

	public override void _Process(double delta)
	{
		SendSecrets(delta);

		_pingLeft -= delta;

		if (_line == null || _pingLeft > 0.0)
			return;

		_pingLeft = PingTime;

		try
		{
			Say(_line, "PING");
		}
		catch (Exception error) when (IsBroken(error))
		{
			// Whoever listens to the line notices it, too
		}
	}

	// =========================
	// LANES
	// =========================

	public void Use(Lane lane)
	{
		// The server gives a port to somebody else when a lane is closed
		_lanes.RemoveAll(open => open.Lane.Port == lane.Port);
		_lanes.Add(new OpenLane { Lane = lane });
	}

	// They go on for the whole game, because routers can change the address
	private void SendSecrets(double delta)
	{
		if (_lanes.Count == 0 ||
			_peer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Disconnected)
		{
			return;
		}

		foreach (OpenLane open in _lanes)
		{
			open.TimeLeft -= delta;

			if (open.TimeLeft > 0.0)
				continue;

			open.Sent++;
			open.TimeLeft = open.Sent < FirstSecrets ? FirstSecretTime : SecretTime;
			_peer.Host.SocketSend(open.Lane.Address, open.Lane.Port, open.Lane.Secret.ToAsciiBuffer());
		}
	}

	// =========================
	// HOST
	// =========================

	// Asks for a code and keeps it for as long as this node is there
	public async void KeepCode()
	{
		CancellationToken gone = _gone.Token;

		if (Server == "")
		{
			SetCode("", "No code, because no server for codes is set on the Multiplayer page.");
			return;
		}

		SetCode("", "Asking for a code...");

		while (!gone.IsCancellationRequested)
		{
			try
			{
				using TcpClient client = await Connect(gone);
				using NetworkStream line = client.GetStream();
				using var reader = new StreamReader(line);

				Say(line, _lastCode == "" ? "HOST" : $"HOST {_lastCode} {_key}");
				_line = line;
				_pingLeft = PingTime;

				while (await reader.ReadLineAsync(gone) is { } text)
					Hear(text, client);
			}
			catch (Exception error) when (IsBroken(error))
			{
				if (!gone.IsCancellationRequested)
					GD.Print($"No line to the relay server: {error.Message}");
			}

			_line = null;

			if (gone.IsCancellationRequested)
				return;

			SetCode("", "The server for codes doesn't answer. Trying again...");

			try
			{
				await Task.Delay(TimeSpan.FromSeconds(RetryTime), gone);
			}
			catch (OperationCanceledException)
			{
				return;
			}
		}
	}

	private void Hear(string text, TcpClient client)
	{
		// The host has stopped in the meantime
		if (_gone.IsCancellationRequested)
			return;

		switch (text.Split(' '))
		{
			case ["CODE", var code, var key]:
				_lastCode = code;
				_key = key;
				SetCode(code, "");
				break;

			case ["LANE", var port, var secret] when int.TryParse(port, out int number):
				Use(new Lane(GetAddress(client), number, secret));
				break;
		}
	}

	private void SetCode(string code, string problem)
	{
		if (code == Code && problem == Problem)
			return;

		Code = code;
		Problem = problem;
		EmitSignal(SignalName.Changed);
	}

	// =========================
	// FRIEND
	// =========================

	// Asks for the way to the host with this code
	public static async Task<Answer> AskForLane(string code)
	{
		if (Server == "")
			return new(null, "Codes need a server. Type its address in the field on the right.");

		using var tooLong = new CancellationTokenSource(TimeSpan.FromSeconds(AnswerTime));

		try
		{
			using TcpClient client = await Connect(tooLong.Token);
			using NetworkStream line = client.GetStream();
			using var reader = new StreamReader(line);

			Say(line, $"JOIN {code}");
			string text = await reader.ReadLineAsync(tooLong.Token) ?? "";

			return text.Split(' ') switch
			{
				["LANE", var port, var secret] when int.TryParse(port, out int number) =>
					new(new Lane(GetAddress(client), number, secret), ""),
				["ERROR", "wrong"] => new(null, Words.T($"There is no party with the code {code}. Ask the host if it is still the same.")),
				["ERROR", "full"] => new(null, "Too many are trying to join that party. Try again in a minute."),
				["ERROR", "busy"] => new(null, "The server for codes is full. Try again later, or join by IP address."),
				_ => new(null, "The server for codes didn't understand the game. One of them may be too old.")
			};
		}
		catch (Exception error) when (IsBroken(error))
		{
			GD.Print($"No answer from the relay server: {error.Message}");
			return new(null, Words.T($"The server for codes ({Server}) doesn't answer. Joining by IP address still works."));
		}
	}

	// =========================
	// THE LINE
	// =========================

	private static async Task<TcpClient> Connect(CancellationToken stop)
	{
		using var tooLong = CancellationTokenSource.CreateLinkedTokenSource(stop);
		tooLong.CancelAfter(TimeSpan.FromSeconds(AnswerTime));

		// The lanes of the server only know the old kind of addresses
		var client = new TcpClient(AddressFamily.InterNetwork) { SendTimeout = 2000 };

		try
		{
			await client.ConnectAsync(Server, CodePort, tooLong.Token);
			return client;
		}
		catch
		{
			client.Dispose();
			throw;
		}
	}

	private static void Say(NetworkStream line, string text)
	{
		line.Write((text + "\n").ToAsciiBuffer());
	}

	private static string GetAddress(TcpClient client)
	{
		return ((IPEndPoint)client.Client.RemoteEndPoint!).Address.ToString();
	}

	private static bool IsBroken(Exception error)
	{
		return error is IOException or SocketException or OperationCanceledException or ObjectDisposedException;
	}
}
