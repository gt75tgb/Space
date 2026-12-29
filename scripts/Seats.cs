using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Everybody who sits in front of this PC. For the host a seat is a normal player, so whoever
// wants to know who "me" is asks here: a page with Of or IdOf, because each of them has pages of
// their own in split screen, and the host with Asker.
public static class Seats
{
	public const int Most = 4;

	private static readonly List<Seat> _all = new();

	// For the menu of split screen, before anybody has taken a place
	private static readonly Seat Nobody = new(1);

	// In the order of their IDs. Only empty in the menu of split screen.
	public static IReadOnlyList<Seat> All
	{
		get
		{
			if (_all.Count == 0 && !IsSplit)
				_all.Add(new Seat());

			return _all;
		}
	}

	// The one that writes down XP, and the only one without split screen
	public static Seat First => All.Count > 0 ? All[0] : Nobody;

	// Also when all but one have left
	public static bool IsSplit { get; private set; }

	// Whose click or button is being worked on right now
	private static Seat _acting;

	// For what is only about names and looks
	public static Seat Current => _acting ?? First;

	// What the connection says, 1 without one
	public static long NetworkId =>
		(Engine.GetMainLoop() as SceneTree)?.Root.Multiplayer.GetUniqueId() ?? 1;

	// =========================
	// WHO IS THIS
	// =========================

	// The person that a page belongs to
	public static Seat Of(Node node)
	{
		if (!IsSplit || !node.IsInsideTree())
			return Current;

		Viewport viewport = node.GetViewport();

		// An open list is a window of its own inside of the view
		while (viewport is Window window && window.GetParent() is { } parent)
			viewport = parent.GetViewport();

		return (viewport as SeatView)?.Seat ?? Current;
	}

	public static long IdOf(Node node) => Of(node).Id;

	// Null for everybody who isn't here
	public static Seat Find(long playerId) => All.FirstOrDefault(seat => seat.Id == playerId);

	public static bool IsHere(long playerId) => Find(playerId) != null;

	// The same one that the ship has. From is any node, to find the party.
	public static Color GetColor(Node from, Seat seat)
	{
		var party = from.GetNode<RunManager>("/root/RunManager").State?.Players.Keys as IEnumerable<long>
			?? from.GetNode<LobbyManager>("/root/LobbyManager").Players.Keys;

		return UiStyle.GetPlayerColor(party, seat.Id);
	}

	// The player who has sent a request, for the host. Those of split screen send nothing.
	public static long GetAsker(MultiplayerApi multiplayer)
	{
		if (!IsSplit)
			return multiplayer.GetRemoteSenderId();

		// In the menus before a run there is only one cursor
		if (_acting == null && SplitScreen.Open != null)
			GD.PushError("Nobody knows who asked for this. Use Seats.As around it.");

		return Current.Id;
	}

	// Everything until the end of the block is done for this person:
	// using (Seats.As(seat)) { ... }
	public static Turn As(Seat seat)
	{
		var turn = new Turn(_acting);

		_acting = seat;
		return turn;
	}

	public readonly struct Turn : IDisposable
	{
		private readonly Seat _before;

		public Turn(Seat before) => _before = before;

		public void Dispose() => _acting = _before;
	}

	// Once for each person, for what everybody here has to answer
	public static void ForAll(Action<Seat> action)
	{
		foreach (Seat seat in All.ToArray())
		{
			using (As(seat))
				action(seat);
		}
	}

	// =========================
	// COMING AND GOING
	// =========================

	// Everybody who has taken a place, before the party is there
	public static void Begin(IEnumerable<(string Name, int Device)> people)
	{
		_all.Clear();
		IsSplit = true;

		foreach (var (name, device) in people)
			Add(name, device);
	}

	public static Seat Add(string name, int device)
	{
		long id = Enumerable.Range(1, Most).First(number => _all.All(seat => seat.Id != number));
		var seat = new Seat(id) { Name = name, Device = device };

		_all.Add(seat);
		_all.Sort((one, other) => one.Id.CompareTo(other.Id));
		return seat;
	}

	// With a number behind it when somebody else here has it
	public static string FindFreeName(string name, Seat own)
	{
		string free = name;

		for (int number = 2; _all.Any(seat => seat != own && seat.Name == free); number++)
			free = $"{name} {number}";

		return free;
	}

	public static void Remove(Seat seat)
	{
		seat.Pad.LetGo();
		_all.Remove(seat);
	}

	// Back to one person with any device
	public static void End()
	{
		if (!IsSplit)
			return;

		foreach (Seat seat in _all)
			seat.Pad.LetGo();

		_all.Clear();
		IsSplit = false;
	}
}
