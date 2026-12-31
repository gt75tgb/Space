using System.Collections.Generic;
using System.Linq;
using Godot;

// The party: who is in it, who leads it, who is ready and what they fly.
// The host owns this list and sends it to everyone whenever it changes.
public partial class LobbyManager : Node
{
	public class PlayerInfo
	{
		public long Id;
		public string Name;
		public bool Ready;
		public int ShipId;

		// Who gets the XP of this player
		public Faction Faction;

		// Flies enemies instead of a ship of the party. Only means something in an invasion, see
		// IsInvader.
		public bool IsInvader;

		// Only known on the host
		public Dictionary<int, int> Weapons = new();
	}

	[Signal]
	public delegate void LobbyUpdatedEventHandler();

	// After changing the language
	public void RefreshTexts()
	{
		if (Players.Count > 0)
			EmitSignal(SignalName.LobbyUpdated);
	}

	public Dictionary<long, PlayerInfo> Players { get; } = new();

	public long LeaderId { get; private set; } = 1;

	// For the next run. Only the host can change it.
	public Difficulty Difficulty { get; private set; } = Difficulty.Normal;

	// A run, an arena or a daily run
	public RunMode Mode { get; private set; }

	// Whether this player is on the side of the enemies
	public bool IsInvader(long id) => Mode == RunMode.Invasion && Players.TryGetValue(id, out PlayerInfo player) && player.IsInvader;

	// Those who fly the ships. Everybody but in an invasion.
	public IEnumerable<PlayerInfo> Party => Players.Values.Where(player => !IsInvader(player.Id));

	// Whose ready marks count: during a run nobody waits for the invaders
	public IEnumerable<PlayerInfo> Asked => _run.CurrentPhase == RunManager.Phase.Lobby ? Players.Values : Party;

	public IEnumerable<PlayerInfo> Invaders => Players.Values.Where(player => IsInvader(player.Id));

	// An invasion needs somebody on both sides
	public bool HasBothSides => Mode != RunMode.Invasion || (Party.Any() && Invaders.Any());

	// Everybody can start on another side, and change it until the run begins
	public void PickSide(bool invades)
	{
		RpcId(1, MethodName.RequestSide, invades);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestSide(bool invades)
	{
		if (!TryGetSender(out PlayerInfo player) || _run.CurrentPhase != RunManager.Phase.Lobby)
			return;

		player.IsInvader = invades;
		BroadcastLobbyState();
	}

	// For the next run: the ones after them fly the ships now, so that everybody gets their turn
	public void ChangeSides()
	{
		RpcId(1, MethodName.RequestChange);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestChange()
	{
		if (!TryGetSender(out PlayerInfo sender) ||
			(sender.Id != LeaderId && sender.Id != 1) ||
			_run.CurrentPhase != RunManager.Phase.Lobby ||
			Mode != RunMode.Invasion ||
			!HasBothSides)
		{
			return;
		}

		PlayerInfo[] all = Players.Values.OrderBy(player => player.Id).ToArray();
		int size = Party.Count();
		int last = System.Array.FindLastIndex(all, player => !player.IsInvader);

		for (int i = 0; i < all.Length; i++)
			all[(last + 1 + i) % all.Length].IsInvader = i >= size;

		BroadcastLobbyState();
	}

	// NG+ on top of that, 0 without it
	public int Level { get; private set; }

	// What the host has unlocked, which counts for everybody
	public FactionLevels Unlocks { get; private set; }

	// The day of the daily run that is about to start, 0 for any other run. The host sets
	// it once, so that midnight between the loadout and the first stop changes nothing.
	public int DailyDate { get; set; }

	public bool IsHost => Multiplayer.IsServer();

	public bool IsLeader => IsLeading(Multiplayer.GetUniqueId());

	public bool IsLeading(long playerId) => LeaderId == playerId;

	private NetworkManager _network;
	private RunManager _run;

	// The difficulty and the level are those of somebody else then
	private bool _isGuest;

	public override void _Ready()
	{
		_network = GetNode<NetworkManager>("/root/NetworkManager");
		_run = GetNode<RunManager>("/root/RunManager");

		_network.Hosted += OnHosted;
		_network.Joined += OnJoined;
		_network.PeerJoined += OnPeerJoined;
		_network.PeerLeft += OnPeerLeft;
		_network.Closed += OnClosed;
	}

	// The ships that a run can start with
	public static ShipData[] Starters =>
		GameData.Ships.Ships.Where(ship => ship.IsStarter).ToArray();

	// With only one there is nothing to choose
	public static bool CanChooseShip => Starters.Length > 1;

	public static void SelectNextShip(Seat seat)
	{
		ShipData[] ships = Starters;
		seat.Ship = ships[(System.Array.IndexOf(ships, seat.Ship) + 1) % ships.Length];
		seat.Items.Clear();
	}

	// Tells everyone what this player flies. The ready mark sends it again.
	public void SendLocalShip()
	{
		RpcId(1, MethodName.RequestShip, Seats.Current.Ship.ShipId);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestShip(int shipId)
	{
		if (!TryGetSender(out PlayerInfo player) ||
			_run.CurrentPhase != RunManager.Phase.Lobby ||
			GameData.GetShip(shipId) is not { IsStarter: true })
		{
			return;
		}

		player.ShipId = shipId;
		BroadcastLobbyState();
	}

	// Only means something for the player who picks. The others just see it.
	public void PickFaction(Faction faction)
	{
		Progress.PickedFaction = faction;
		SendLocalFaction();
	}

	public void SendLocalFaction()
	{
		RpcId(1, MethodName.RequestFaction, (int)Progress.PickedFaction);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestFaction(int faction)
	{
		if (!TryGetSender(out PlayerInfo player) || !System.Enum.IsDefined((Faction)faction))
			return;

		player.Faction = (Faction)faction;
		BroadcastLobbyState();
	}

	// At the stops of a run nobody waits for the invaders, because they have nothing to do there
	public bool AreAllPlayersReady()
	{
		PlayerInfo[] asked = Asked.ToArray();

		return asked.Length > 0 && asked.All(player => player.Ready);
	}

	public bool IsReady(long id) => Players.TryGetValue(id, out PlayerInfo player) && player.Ready;

	// Host only, for somebody who comes back and was done already
	public void MarkReady(long id)
	{
		Players[id].Ready = true;
		BroadcastLobbyState();
	}

	// Host only
	public void ClearReady()
	{
		foreach (PlayerInfo player in Players.Values)
			player.Ready = false;

		BroadcastLobbyState();
	}

	// =========================
	// JOINING AND LEAVING
	// =========================

	private void OnHosted(string playerName)
	{
		_isGuest = false;
		LeaderId = 1;

		foreach (Seat seat in Seats.All)
			AddPlayer(seat.Id, Seats.IsSplit ? seat.Name : playerName == "" ? "Host" : playerName);

		OpenLobby();
	}

	private void OnJoined()
	{
		_isGuest = true;
		OpenLobby();
	}

	// Also after a run. Whoever plays alone has a page without a party.
	public void OpenLobby()
	{
		SplitScreen.ChangeScene(GetTree(), Seats.IsSplit ? "res://SplitMenu.tscn"
			: _network.IsAlone ? "res://SoloMenu.tscn"
			: "res://Lobby.tscn");
	}

	private void OnPeerJoined(long id, string playerName)
	{
		// During a run only those can join who were in it before
		playerName = _run.FindReturning(playerName) ?? playerName;
		AddPlayer(id, playerName == "" ? $"Player {Players.Count + 1}" : playerName);
	}

	private void AddPlayer(long id, string playerName)
	{
		// The host is the one who can lose something, and they see everything without a delay.
		// Whoever comes back is on the side where they were.
		bool invades = _run.State == null ? id != 1 : _run.WasInvader(playerName);

		Players[id] = new PlayerInfo { Id = id, Name = playerName, IsInvader = invades };
		BroadcastLobbyState();
	}

	// Somebody at this PC takes a place, or gives it back
	public void AddSeat(Seat seat)
	{
		AddPlayer(seat.Id, seat.Name);

		if (_run.CurrentPhase == RunManager.Phase.Lobby)
			LeadWithFirst();
	}

	public void RemoveSeat(long id) => OnPeerLeft(id);

	// The one whose faction and levels count is also the one who decides
	private void LeadWithFirst()
	{
		if (LeaderId == Seats.First.Id)
			return;

		LeaderId = Seats.First.Id;
		BroadcastLobbyState();
	}

	// Two with the same name couldn't come back to their own ships
	public void RenameSeat(Seat seat, string name)
	{
		seat.Name = Seats.FindFreeName(name, seat);
		Players[seat.Id].Name = seat.Name;
		BroadcastLobbyState();
	}

	private void OnPeerLeft(long id)
	{
		if (!Players.Remove(id, out PlayerInfo player))
			return;

		if (LeaderId == id)
			LeaderId = Seats.IsSplit ? Seats.First.Id : 1;

		// Before the others hear about it, because that can already open the next stop
		_run.RemovePlayer(id, player.Ready);
		BroadcastLobbyState();
	}

	private void OnClosed()
	{
		Players.Clear();
		LeaderId = 1;

		// The next host may not have unlocked all of it
		Seats.End();
		Seats.First.Items.Clear();

		// That needs others
		if (Mode == RunMode.Invasion)
			Mode = RunMode.Run;

		if (!_isGuest)
			return;

		// This player may not even have reached that level
		_isGuest = false;
		Difficulty = Difficulty.Normal;
		Level = 0;
		Mode = RunMode.Run;
	}

	// =========================
	// NAME
	// =========================

	public void SetLocalName(string playerName)
	{
		RpcId(1, MethodName.RequestName, playerName);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestName(string playerName)
	{
		playerName = NetworkManager.CleanName(playerName);

		if (playerName == "" || !TryGetSender(out PlayerInfo player))
			return;

		player.Name = playerName;
		BroadcastLobbyState();
	}

	// =========================
	// LEADER
	// =========================

	// The leader can pass the crown on. The host can always reassign it, so
	// the party is never stuck with a leader who walked away.
	public bool CanPickLeader => IsLeader || IsHost;

	public void PassLeadership(long playerId)
	{
		RpcId(1, MethodName.RequestLeader, playerId);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestLeader(long playerId)
	{
		if (!TryGetSender(out PlayerInfo sender) || !Players.ContainsKey(playerId))
			return;

		if (sender.Id != LeaderId && sender.Id != 1)
			return;

		LeaderId = playerId;
		BroadcastLobbyState();
	}

	// =========================
	// DIFFICULTY
	// =========================

	public void SetDifficulty(Difficulty difficulty)
	{
		if (!Multiplayer.IsServer() || difficulty == Difficulty)
			return;

		Difficulty = difficulty;
		BroadcastLobbyState();
	}

	public void SetMode(RunMode mode)
	{
		if (!Multiplayer.IsServer() || mode == Mode)
			return;

		Mode = mode;
		BroadcastLobbyState();
	}

	// Only what this host has opened
	public void SetLevel(int level)
	{
		if (!Multiplayer.IsServer() || level == Level || level < 0 || level > Progress.HighestLevel)
			return;

		Level = level;
		BroadcastLobbyState();
	}

	// =========================
	// READY
	// =========================

	// Sends the current ship and weapons along with the ready mark.
	public void SetLocalReady(bool ready)
	{
		var mountIds = new List<int>();
		var weaponIds = new List<int>();

		Seat seat = Seats.Current;

		foreach (var pair in seat.Items)
		{
			mountIds.Add(pair.Key);
			weaponIds.Add(pair.Value.ItemId);
		}

		RpcId(
			1,
			MethodName.RequestReady,
			(int)_run.CurrentPhase,
			ready,
			seat.Ship.ShipId,
			mountIds.ToArray(),
			weaponIds.ToArray()
		);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestReady(
		int phase,
		bool ready,
		int shipId,
		int[] mountIds,
		int[] weaponIds)
	{
		if (!TryGetSender(out PlayerInfo player))
			return;

		// A ready mark meant for the previous screen must not count for this one
		if (phase != (int)_run.CurrentPhase)
			return;

		if (GameData.GetShip(shipId) is not { IsStarter: true } || mountIds.Length != weaponIds.Length)
		{
			GD.PrintErr($"Invalid loadout from player {player.Id}");
			return;
		}

		var mounts = GameData.GetMounts(shipId);

		for (int i = 0; i < mountIds.Length; i++)
		{
			ItemData item = GameData.GetItem(weaponIds[i]);

			// The ID also has to be the plain one, without any upgrades
			if (item?.ItemId != weaponIds[i] ||
				!mounts.TryGetValue(mountIds[i], out SlotType slotType) ||
				slotType != item.SlotType ||
				item.FirstRow > 0 ||
				!Unlocks.Has(item))
			{
				GD.PrintErr($"The loadout of player {player.Id} isn't possible");
				return;
			}
		}

		if (RunState.GetCreditsLeft(weaponIds) < 0)
		{
			GD.PrintErr($"Player {player.Id} can't afford that loadout");
			return;
		}

		player.Ready = ready;
		player.ShipId = shipId;
		player.Weapons.Clear();

		for (int i = 0; i < mountIds.Length; i++)
			player.Weapons[mountIds[i]] = weaponIds[i];

		BroadcastLobbyState();
	}

	// =========================
	// LOBBY STATE
	// =========================

	// The host calls its own requests locally, where the sender ID is its own.
	private bool TryGetSender(out PlayerInfo player)
	{
		player = null;

		return Multiplayer.IsServer() &&
			Players.TryGetValue(Seats.GetAsker(Multiplayer), out player);
	}

	private void BroadcastLobbyState()
	{
		var ids = new List<long>();
		var names = new List<string>();
		var readyIds = new List<long>();
		var shipIds = new List<int>();
		var factions = new List<int>();
		var invaderIds = new List<long>();

		Unlocks = Progress.FactionLevels;

		foreach (PlayerInfo player in Players.Values)
		{
			ids.Add(player.Id);
			names.Add(player.Name);
			shipIds.Add(player.ShipId);
			factions.Add((int)player.Faction);

			if (player.Ready)
				readyIds.Add(player.Id);

			if (player.IsInvader)
				invaderIds.Add(player.Id);
		}

		Rpc(
			MethodName.ReceiveLobbyState,
			ids.ToArray(),
			names.ToArray(),
			readyIds.ToArray(),
			shipIds.ToArray(),
			factions.ToArray(),
			LeaderId,
			(int)Difficulty,
			Level,
			(int)Mode,
			Unlocks.Meridian,
			Unlocks.Skarn,
			Unlocks.Clues,
			invaderIds.ToArray()
		);

		EmitSignal(SignalName.LobbyUpdated);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ReceiveLobbyState(
		long[] ids,
		string[] names,
		long[] readyIds,
		int[] shipIds,
		int[] factions,
		long leaderId,
		int difficulty,
		int level,
		int mode,
		int meridian,
		int skarn,
		int clues,
		long[] invaderIds)
	{
		Players.Clear();

		for (int i = 0; i < ids.Length; i++)
		{
			Players[ids[i]] = new PlayerInfo
			{
				Id = ids[i],
				Name = names[i],
				ShipId = shipIds[i],
				Faction = (Faction)factions[i],
				IsInvader = System.Array.IndexOf(invaderIds, ids[i]) >= 0,
				Ready = System.Array.IndexOf(readyIds, ids[i]) >= 0
			};
		}

		LeaderId = leaderId;
		Difficulty = (Difficulty)difficulty;
		Level = level;
		Mode = (RunMode)mode;
		Unlocks = new FactionLevels(meridian, skarn, clues);
		EmitSignal(SignalName.LobbyUpdated);
	}
}
