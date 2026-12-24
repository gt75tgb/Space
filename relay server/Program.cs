using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

// Passes the packets of the game on between a host and their friends, so that
// nobody has to open a port. It knows nothing about the game. See README.md.

const int CodePort = 9998;          // TCP: asking for codes
const int FirstLanePort = 10000;    // UDP: one port for each friend
const int LaneCount = 160;
const int LanesPerParty = 8;
const int MostConnections = 200;
const int ConnectionsPerAddress = 10;
const int LongestLine = 100;

// No 0, O, 1 or I, because they look the same
const string CodeLetters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

var parties = new Dictionary<string, Party>();
var lanes = new Dictionary<int, Lane>();
var connections = new Dictionary<IPAddress, int>();

// Everything above is only touched while holding this
var door = new object();

var listener = new TcpListener(IPAddress.Any, CodePort);
listener.Start();
Log("The relay is running");

while (true)
{
	TcpClient client;

	try
	{
		client = listener.AcceptTcpClient();
	}
	catch (SocketException)
	{
		// Gone again before it was let in
		continue;
	}

	new Thread(() => Serve(client)) { IsBackground = true }.Start();
}

// =========================
// CODES (TCP)
// =========================

// Talks to one host or one friend until they are gone
void Serve(TcpClient client)
{
	IPAddress? address = null;
	string? code = null;
	NetworkStream? stream = null;

	try
	{
		address = ((IPEndPoint)client.Client.RemoteEndPoint!).Address;

		if (!LetIn(address))
		{
			address = null;
			return;
		}

		// A host has to say something from time to time, or they count as gone
		client.ReceiveTimeout = (int)Lane.Patience.TotalMilliseconds;
		client.SendTimeout = 5000;
		stream = client.GetStream();

		while (ReadLine(stream) is { } line)
		{
			string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

			switch (words)
			{
				case ["HOST"] when code == null:
					code = OpenParty(stream);
					Send(stream, DescribeCode(code));
					break;

				// The line of this host was broken, and they want their code back
				case ["HOST", var old, var key] when code == null:
					code = TakeBack(old, key, stream) ? old : OpenParty(stream);
					Send(stream, DescribeCode(code));
					break;

				case ["JOIN", var wanted]:
					Send(stream, Join(wanted.ToUpperInvariant()));
					return;

				case ["PING"]:
					break;

				default:
					Send(stream, "ERROR unknown");
					return;
			}
		}
	}
	catch (Exception error) when (error is IOException or SocketException or InvalidOperationException)
	{
		// Silent for too long, or the connection broke
	}
	finally
	{
		client.Dispose();

		lock (door)
		{
			if (address != null && --connections[address] == 0)
				connections.Remove(address);

			// The lanes stay, so a fight goes on when only this line breaks. The
			// host may already have the code back with a new line.
			if (code != null && parties.TryGetValue(code, out Party? party) && party.Host == stream)
			{
				parties.Remove(code);
				Log($"A party closed, {parties.Count} open");
			}
		}
	}
}

bool LetIn(IPAddress address)
{
	lock (door)
	{
		int count = connections.GetValueOrDefault(address);

		if (count >= ConnectionsPerAddress || connections.Values.Sum() >= MostConnections)
			return false;

		connections[address] = count + 1;
		return true;
	}
}

string OpenParty(NetworkStream host)
{
	lock (door)
	{
		string code;

		do
			code = RandomNumberGenerator.GetString(CodeLetters, 6);
		while (parties.ContainsKey(code));

		parties[code] = new Party(host, RandomNumberGenerator.GetHexString(32));
		Log($"A party opened, {parties.Count} open");
		return code;
	}
}

// Also when the server was started again in the meantime and knows nothing
bool TakeBack(string code, string key, NetworkStream host)
{
	if (code.Length != 6 || code.Any(letter => !CodeLetters.Contains(letter)))
		return false;

	lock (door)
	{
		if (parties.TryGetValue(code, out Party? party) && party.Key != key)
			return false;

		parties[code] = new Party(host, key);
		Log($"A party has its code back, {parties.Count} open");
		return true;
	}
}

string DescribeCode(string code)
{
	lock (door)
		return $"CODE {code} {parties[code].Key}";
}

// Opens a lane between a friend and the host, and returns the answer for the friend
string Join(string code)
{
	Party? party;
	Lane? lane = null;

	lock (door)
	{
		if (!parties.TryGetValue(code, out party))
			return "ERROR wrong";

		if (lanes.Values.Count(other => other.Code == code) >= LanesPerParty)
			return "ERROR full";

		for (int port = FirstLanePort; port < FirstLanePort + LaneCount && lane == null; port++)
		{
			if (lanes.ContainsKey(port))
				continue;

			try
			{
				lanes[port] = lane = new Lane(port, code);
			}
			catch (SocketException)
			{
				// Another program has this port, so take the next one
			}
		}

		if (lane == null)
			return "ERROR busy";
	}

	new Thread(() =>
	{
		lane.Run();

		lock (door)
			lanes.Remove(lane.Port);
	})
	{ IsBackground = true }.Start();

	Send(party.Host, $"LANE {lane.Port} {lane.HostSecret}");
	return $"LANE {lane.Port} {lane.FriendSecret}";
}

// Null when the other side has hung up. Too long lines count as that, too.
static string? ReadLine(NetworkStream stream)
{
	string line = "";

	while (line.Length < LongestLine)
	{
		int letter = stream.ReadByte();

		if (letter == -1)
			return null;

		if (letter == '\n')
			return line.TrimEnd('\r');

		line += (char)letter;
	}

	return null;
}

// Friends also write to the stream of the host, so only one at a time
static void Send(NetworkStream stream, string line)
{
	lock (stream)
		stream.Write(System.Text.Encoding.ASCII.GetBytes(line + "\n"));
}

static void Log(string text) => Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm} {text}");

// The key is only known to the host, who can have the code back with it
record Party(NetworkStream Host, string Key);

// =========================
// PACKETS (UDP)
// =========================

// One port between the host and one friend. Whatever one of them sends goes to
// the other one. Both have to show their secret first, and nobody else gets
// anything from here.
class Lane
{
	// How long somebody can be silent before they count as gone
	public static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

	public int Port { get; }
	public string Code { get; }
	public string HostSecret { get; } = RandomNumberGenerator.GetHexString(32);
	public string FriendSecret { get; } = RandomNumberGenerator.GetHexString(32);

	private readonly Socket _socket = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

	public Lane(int port, string code)
	{
		Port = port;
		Code = code;

		// Windows reports it as an error of ours when somebody else hangs up
		if (OperatingSystem.IsWindows())
			_socket.IOControl(-1744830452, [0], null);

		_socket.ReceiveTimeout = 1000;
		_socket.Bind(new IPEndPoint(IPAddress.Any, port));
	}

	public void Run()
	{
		var packet = new byte[2048];
		byte[] hostSecret = System.Text.Encoding.ASCII.GetBytes(HostSecret);
		byte[] friendSecret = System.Text.Encoding.ASCII.GetBytes(FriendSecret);

		EndPoint? host = null;
		EndPoint? friend = null;
		DateTime hostSeen = DateTime.UtcNow;
		DateTime friendSeen = DateTime.UtcNow;

		while (DateTime.UtcNow - hostSeen < Patience && DateTime.UtcNow - friendSeen < Patience)
		{
			try
			{
				EndPoint sender = new IPEndPoint(IPAddress.Any, 0);
				int length = _socket.ReceiveFrom(packet, ref sender);
				ReadOnlySpan<byte> data = packet.AsSpan(0, length);

				// The address can change in the middle of a fight, so the
				// secrets come again and again
				if (data.SequenceEqual(hostSecret))
				{
					host = sender;
					hostSeen = DateTime.UtcNow;
				}
				else if (data.SequenceEqual(friendSecret))
				{
					friend = sender;
					friendSeen = DateTime.UtcNow;
				}
				else if (sender.Equals(host))
				{
					hostSeen = DateTime.UtcNow;

					if (friend != null)
						_socket.SendTo(data, friend);
				}
				else if (sender.Equals(friend))
				{
					friendSeen = DateTime.UtcNow;

					if (host != null)
						_socket.SendTo(data, host);
				}
			}
			catch (SocketException)
			{
				// Nothing came for a second, or one packet couldn't be sent
			}
		}

		_socket.Dispose();
	}
}
