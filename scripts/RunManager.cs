using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Moves the party from the lobby to the map, and from there to a stop and back
// until the boss is beaten. Also carries the messages that are
// sent during a run. It is an autoload, so its path is the same on
// every machine no matter which scene is open.
public partial class RunManager : Node
{
	public enum Phase
	{
		Lobby,
		Loadout,
		Loading,

		// From here on the run scene is open
		Map,
		Encounter,
		Market,
		Event,
		Reward,
		Complete
	}

	// Seconds that everyone has to look at the enemies before a fight
	private const double FightPause = 3.0;

	// Seconds between the end of a fight and the next screen
	private const double ResultPause = 2.5;

	// The run's state, the votes on the map or the suggestions in an event changed
	[Signal]
	public delegate void RunChangedEventHandler();

	// After changing the language
	public void RefreshTexts()
	{
		if (State != null)
			EmitSignal(SignalName.RunChanged);
	}

	public Phase CurrentPhase { get; private set; } = Phase.Lobby;

	// The NG+ level that the last won run has opened on this machine, null without
	// one
	public int? OpenedLevel { get; private set; }

	// This player has never beaten that many waves of an arena before
	public bool HasNewBest { get; private set; }

	// The XP that this player got since this run was started or continued
	public int EarnedXp { get; private set; }

	// Null outside a run
	public RunState State { get; private set; }

	// What this machine has already written into its logbook, see RunState.Destroyed. Null
	// until the first screen of a run.
	private Dictionary<string, int> _logged;

	// Player ID -> the map node or the choice of an event that they vote for,
	// see GetSuggestion
	public Dictionary<long, int> Suggestions { get; } = new();

	// The page of the event and the party that the suggestions are for
	private string _suggestedFor = "";

	// More than an event ever has
	private const int MostChoices = 100;

	// Host only, null on all others and outside a run
	public RunLog Log { get; private set; }

	private NetworkManager _network;
	private LobbyManager _lobby;

	// The open run scene, null outside a run
	private Run _run;

	// Host only: the result is clear, but the fight is still on the screen
	private bool _isFightOver;

	// Host only: players who have seen who comes, and whether the fight still
	// waits for somebody
	private readonly HashSet<long> _readyToFight = new();
	private bool _isFightWaiting;

	// Host only: the saved run that is being continued, null for a new one
	private RunState _resumed;

	// Host only: players whose run scene is ready
	private readonly HashSet<long> _loaded = new();

	// Host only: players who come back and are still loading. The party can't go on
	// until they are here.
	private readonly HashSet<long> _arriving = new();

	public override void _Ready()
	{
		_network = GetNode<NetworkManager>("/root/NetworkManager");
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");

		_lobby.LobbyUpdated += OnLobbyUpdated;
		_network.PeerJoined += OnPeerJoined;
		_network.AskReturn = AnswerReturn;
		_network.Closed += OnClosed;
	}

	private void OnLobbyUpdated()
	{
		if (!Multiplayer.IsServer())
			return;

		// Only invaders are left, and they have nobody to fight
		if (CurrentPhase == Phase.Loadout && !_lobby.Party.Any())
		{
			_network.AcceptingPlayers = true;
			Rpc(MethodName.EnterLobby);
			_lobby.ClearReady();
			return;
		}

		// Also reached when somebody leaves, so the rest never wait for them
		if (CurrentPhase == Phase.Loadout && _lobby.AreAllPlayersReady())
			StartRun();
		else if (CurrentPhase == Phase.Loading)
			StartWhenAllLoaded();
		else if (CurrentPhase is Phase.Reward or Phase.Market or Phase.Event &&
			_arriving.Count == 0 &&
			_lobby.AreAllPlayersReady())
		{
			LeaveStop();
		}
	}

	// Host only, when somebody leaves or loses the connection. Their ship is kept
	// as it is now, for when they come back.
	public void RemovePlayer(long id, bool wasReady)
	{
		_arriving.Remove(id);
		_run?.RemoveShip(id);

		if (State == null)
			return;

		// The game flies their enemy on
		if (State.SetInvaderAway(id))
		{
			_run?.ReleasePilot(id);
			BroadcastState();
			GoOnWithout();
			return;
		}

		int? vote = CurrentPhase == Phase.Map && Suggestions.TryGetValue(id, out int index)
			? index
			: null;

		// The numbers of these change with the party, so everybody forgets them
		var choices = CurrentPhase == Phase.Event
			? Suggestions.Select(pair => (pair.Key, ReadSuggestion(pair.Value).Index, ReadSuggestion(pair.Value).PlayerId)).ToArray()
			: Array.Empty<(long, int, long)>();

		// Gone again before they were really back
		if (!State.SetAway(id, wasReady, vote, CurrentPhase == Phase.Encounter))
		{
			GoOnWithout();
			return;
		}

		BroadcastState();

		foreach (var (voter, choice, about) in choices)
		{
			if (State.Players.ContainsKey(voter) && (about == 0 || State.Players.ContainsKey(about)))
				Rpc(MethodName.ReceiveSuggestion, voter, GetSuggestion(choice, about));
		}

		// The only one who fights has left
		if (CurrentPhase == Phase.Encounter && State.IsDuelLost && !State.IsPartyDestroyed)
		{
			FinishFight(false);
			return;
		}

		GoOnWithout();
	}

	private void GoOnWithout()
	{
		// Whoever comes back may bring a ship
		if (_arriving.Count > 0)
			return;

		if (!State.IsPartyDestroyed)
		{
			StartFightWhenAllReady();
			TravelWhenAllVoted();
			ChooseWhenAllVoted();
			return;
		}

		// Theirs was the last ship. In a market and after a fight the others can
		// still buy one, see LeaveStop.
		if (CurrentPhase == Phase.Encounter)
			FinishFight(false);
		else if (CurrentPhase is Phase.Map or Phase.Event || State.Players.Count == 0)
			StopRun();
	}

	// =========================
	// COMING BACK
	// =========================

	// The name of somebody who was in this run, null when there is nobody like that.
	// Without a name it is clear as long as only one is missing.
	public string FindReturning(string playerName) => State?.FindAway(playerName) ?? State?.FindAwayInvader(playerName);

	// Host only
	private NetworkManager.ReturnAnswer AnswerReturn(string playerName)
	{
		const string TooLate = "That run has already started.";

		if (State == null || CurrentPhase == Phase.Complete)
			return new(false, false, TooLate);

		string name = FindReturning(playerName);

		// The host may need some seconds to notice that a connection is dead, and
		// two with the same name can't take the same ship
		bool isTaken = name == null
			? _lobby.Players.Values.Any(player => player.Id != 1 && player.Name == playerName)
			: _arriving.Count(id => _lobby.Players[id].Name == name) >=
				AllAwayNames.Count(other => other == name);

		if (isTaken)
			return new(false, true, "The host still sees you as connected. Trying again...");

		if (name == null)
		{
			string[] missing = AllAwayNames.ToArray();

			return new(false, false, missing.Length == 0
				? TooLate
				: $"{TooLate} Only somebody who was in it can come back: {string.Join(", ", missing)}");
		}

		// The last wave is still on the screen of the others. Godot would send its ships and
		// enemies to somebody whose run scene isn't open yet, so they have to go first.
		if (CurrentPhase == Phase.Reward && State.IsArena)
		{
			_run.RemoveEverything();
			State.Places.Clear();
		}

		// Godot can't show a fight to somebody who comes in the middle of it
		return CurrentPhase switch
		{
			Phase.Encounter => new(
				false,
				true,
				WasInvader(name)
					? "The others are in a fight. You join when it is over."
					: "The others are in a fight. You join with your ship when it is over."
			),
			Phase.Loading => new(false, true, "The run is just starting. You join in a moment."),
			_ => new(true)
		};
	}

	// Host only. The others are in the run already, so this one skips the loadout.
	private void OnPeerJoined(long id, string playerName)
	{
		if (State == null)
			return;

		_arriving.Add(id);
		RpcId(id, MethodName.LoadRun);
	}

	// Host only, when the run scene of somebody who comes back is open
	private void LetIn(long id)
	{
		int? vote = null;
		bool isDone = false;

		if (_lobby.IsInvader(id))
			State.ReturnInvader(id, _lobby.Players[id].Name);
		else
		{
			(vote, isDone) = State.Return(
				id,
				_lobby.Players[id].Name,
				CurrentPhase is Phase.Reward or Phase.Market
			);
		}

		BroadcastState();

		if (isDone && CurrentPhase is Phase.Reward or Phase.Market or Phase.Event)
			_lobby.MarkReady(id);

		RpcId(id, MethodName.EnterPhase, (int)CurrentPhase);

		if (CurrentPhase == Phase.Map)
		{
			foreach (var pair in Suggestions.Where(pair => State.Players.ContainsKey(pair.Key)))
				RpcId(id, MethodName.ReceiveSuggestion, pair.Key, pair.Value);

			if (vote is int index)
				Rpc(MethodName.ReceiveSuggestion, id, index);
		}

		// Only now, because everything above has to arrive before the next stop
		_arriving.Remove(id);
		TravelWhenAllVoted();
		ChooseWhenAllVoted();
		OnLobbyUpdated();
	}

	// =========================
	// SPLIT SCREEN
	// =========================

	// Whether somebody can stop here without ending it for the others
	public bool CanLeaveSeat => Seats.IsSplit && _run != null && State != null && Seats.All.Count > 1 && CurrentPhase != Phase.Complete;

	// They have stopped playing, and the others go on. The same as a lost connection.
	public void LeaveSeat(Seat seat)
	{
		if (!CanLeaveSeat)
			return;

		bool wasBack = IsBack(seat.Id);

		Seats.Remove(seat);
		_run.RemoveSeat(seat);

		// The big page was theirs
		if (wasBack)
			_run.ShowStop(null, Seats.First);

		_lobby.RemoveSeat(seat.Id);
	}

	// What is said on the map while somebody is away, empty when nobody is
	public string DescribeAway()
	{
		return CurrentPhase == Phase.Map && State?.AwayNames.Any() == true
			? Words.T($"{string.Join(", ", State.AwayNames):raw} can come back: press a button on a free controller")
			: "";
	}

	// Somebody without a seat has pressed a button. They take the first ship without a player,
	// but not in a fight, because it has no room for one more.
	public void BringBack(int device)
	{
		if (_run == null || CurrentPhase != Phase.Map || State?.AwayNames.FirstOrDefault() is not { } name)
			return;

		Seat seat = Seats.Add(name, device);

		_lobby.AddSeat(seat);

		var (vote, _) = State.Return(seat.Id, name, false);

		_run.AddSeat(seat);
		BroadcastState();

		if (vote is int index)
			Rpc(MethodName.ReceiveSuggestion, seat.Id, index);

		TravelWhenAllVoted();
	}

	// Host only, when nobody who is still here has a ship. Keeps the saved run,
	// because whoever left may come back.
	private void StopRun()
	{
		State.IsWon = State.HasWonArena;
		Log?.End("stopped");
		BroadcastState();
		ChangePhase(Phase.Complete);
	}

	private void OnClosed()
	{
		_isFightWaiting = false;
		CurrentPhase = Phase.Lobby;
		State = null;
		Log = null;
		_resumed = null;
		_arriving.Clear();
		Suggestions.Clear();
		ForgetChoice();
	}

	private bool SenderIsLeader()
	{
		return Multiplayer.IsServer() &&
			Seats.GetAsker(Multiplayer) == _lobby.LeaderId;
	}

	// =========================
	// LOBBY -> LOADOUT
	// =========================

	public void StartLoadout()
	{
		RpcId(1, MethodName.RequestLoadout);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestLoadout()
	{
		if (!SenderIsLeader() ||
			CurrentPhase != Phase.Lobby ||
			!_lobby.HasBothSides ||
			!_lobby.AreAllPlayersReady())
		{
			return;
		}

		_network.AcceptingPlayers = false;
		_lobby.ClearReady();

		// The first package of an arena is there instead of a loadout
		if (_lobby.Mode == RunMode.Arena)
			StartRun();
		else
			Rpc(MethodName.EnterLoadout, _lobby.Mode == RunMode.Daily ? DailyRun.Today : 0);
	}

	// Host only, because the save is on this machine. Skips the loadout. False
	// when nobody in the lobby has a ship in that run.
	public bool ResumeRun()
	{
		if (!Multiplayer.IsServer() ||
			CurrentPhase != Phase.Lobby ||
			!_lobby.HasBothSides ||
			!_lobby.AreAllPlayersReady())
		{
			return false;
		}

		_resumed = SavedRun.Load(_lobby.Mode);
		_resumed?.Rejoin(_lobby.Party);

		if (_resumed == null || _resumed.IsPartyDestroyed)
		{
			_resumed = null;
			return false;
		}

		_network.AcceptingPlayers = false;
		_lobby.ClearReady();
		StartRun();
		return true;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void EnterLoadout(int dailyDate)
	{
		CurrentPhase = Phase.Loadout;
		_lobby.DailyDate = dailyDate;

		foreach (Seat seat in Seats.All)
		{
			seat.LoadoutSeed = dailyDate > 0
				? DailyRun.Mix(dailyDate, (int)SeedUse.Loadout)
				: new Random().Next();
		}

		SplitScreen.ChangeScene(GetTree(), Seats.IsSplit
			? "res://SplitLoadout.tscn"
			: _lobby.IsInvader(Seats.First.Id) ? "res://InvaderRoom.tscn" : "res://ShipSetup.tscn");
	}

	// =========================
	// LOADOUT -> RUN
	// =========================

	private void StartRun()
	{
		_loaded.Clear();
		Rpc(MethodName.LoadRun);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void LoadRun()
	{
		CurrentPhase = Phase.Loading;
		EarnedXp = 0;
		HasNewBest = false;
		_logged = null;
		SplitScreen.ChangeScene(GetTree(), "res://Run.tscn");
	}

	// Called by the run scene once it is in the tree
	public void OnRunLoaded(Run run)
	{
		_run = run;
		Seats.ForAll(_ => RpcId(1, MethodName.ReportLoaded));
	}

	public void OnRunClosed()
	{
		_run = null;
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void ReportLoaded()
	{
		if (!Multiplayer.IsServer())
			return;

		if (_arriving.Contains(Seats.GetAsker(Multiplayer)))
		{
			LetIn(Seats.GetAsker(Multiplayer));
			return;
		}

		if (CurrentPhase != Phase.Loading)
			return;

		_loaded.Add(Seats.GetAsker(Multiplayer));
		StartWhenAllLoaded();
	}

	private void StartWhenAllLoaded()
	{
		foreach (long id in _lobby.Players.Keys)
		{
			if (!_loaded.Contains(id))
				return;
		}

		State = _resumed ?? RunState.Create(
			_lobby.Party,
			_lobby.Difficulty,
			_lobby.Level,
			Progress.FactionLevels,
			_lobby.Mode,
			_lobby.Mode == RunMode.Daily ? _lobby.DailyDate : 0
		);

		if (_resumed != null)
			State.Rejoin(_lobby.Party);
		else
			TestAugments.Give(State);

		if (State.IsInvasion)
			State.SetInvaders(_lobby.Invaders);

		Log = new RunLog(State, _resumed != null);
		_resumed = null;
		BroadcastState();

		// Somebody can leave while everything is loading
		if (State.IsPartyDestroyed)
		{
			StopRun();
		}
		else if (State.IsArena)
		{
			// Taking away the ready marks calls this again, and then nobody is loaded
			_loaded.Clear();
			State.OfferPackages(new Random(), true);
			OpenStop(Phase.Reward);
		}
		else
		{
			ChangePhase(Phase.Map);
		}
	}

	// =========================
	// RUN STATE
	// =========================

	// Host only. Call after every change to State.
	private void BroadcastState()
	{
		Rpc(MethodName.ReceiveState, State.ToDictionary());
		ForgetOldSuggestions();
		EmitSignal(SignalName.RunChanged);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ReceiveState(Godot.Collections.Dictionary state)
	{
		State = RunState.FromDictionary(state);
		ForgetOldSuggestions();
		EmitSignal(SignalName.RunChanged);
	}

	// The next page of an event has other choices with the same numbers. Every
	// machine notices that by itself.
	private void ForgetOldSuggestions()
	{
		string now = $"{State.EventPage}|{string.Join(",", State.Players.Keys.Order())}";

		if (CurrentPhase == Phase.Event && now != _suggestedFor)
			Suggestions.Clear();

		_suggestedFor = now;
	}

	// A choice of an event as one number, together with who it is about. Player is
	// 0 when it is about everyone.
	public int GetSuggestion(int index, long playerId)
	{
		int place = State.Players.Keys.Order().ToList().IndexOf(playerId) + 1;
		return index + place * MostChoices;
	}

	private (int Index, long PlayerId) ReadSuggestion(int suggestion)
	{
		int place = suggestion / MostChoices;

		return (suggestion % MostChoices, place == 0 ? 0 : State.Players.Keys.Order().ElementAtOrDefault(place - 1));
	}

	// Host only. The state has to be sent first, because the next screen
	// reads it.
	private void ChangePhase(Phase phase)
	{
		_network.SetPatience(false);

		// The last wave of an arena can still be there
		if (phase == Phase.Complete)
			_run?.RemoveEverything();

		State.EnterRoom(phase is Phase.Reward or Phase.Market);

		if (IsBetweenStops(phase))
		{
			State.FinishStop();

			SavedRun.Save(State);
		}

		Rpc(MethodName.EnterPhase, (int)phase);
	}

	// When the last stop is finished and the run is saved. An arena has no map, so that is
	// when everybody picks a package.
	private bool IsBetweenStops(Phase phase) => phase == (State.IsArena ? Phase.Reward : Phase.Map);

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void EnterPhase(int phase)
	{
		// Somebody who comes back is still loading, and gets this again afterwards
		if (_run == null || !Seats.All.Any(seat => State?.Players.ContainsKey(seat.Id) == true || IsInvader(seat.Id)))
			return;

		if (CurrentPhase == Phase.Map && (Phase)phase is not (Phase.Map or Phase.Complete))
			Sounds.Play(Sound.Travel);

		CurrentPhase = (Phase)phase;
		Suggestions.Clear();
		ForgetChoice();

		// What the party has destroyed and won isn't theirs, but they get the same XP
		bool isInvader = IsInvader(Seats.First.Id);

		if (!isInvader)
			LogDestroyed();

		// Every machine writes down its own progress
		if (CurrentPhase == Phase.Complete)
			OpenedLevel = State.IsWon && !State.IsArena && !isInvader ? Progress.AddWin(State.Rules) : null;

		// Not only at the end, so that nobody loses XP with the connection
		if (IsBetweenStops(CurrentPhase))
			State.FinishStop();

		if (IsBetweenStops(CurrentPhase) || CurrentPhase == Phase.Complete)
		{
			EarnedXp += Progress.AddStops(Progress.PickedFaction, State.RunId, State.FinishedStops);

			if (State.IsArena)
				HasNewBest |= Progress.AddWaves(State.Difficulty, State.BeatenWaves);

			if (State.IsDaily)
				Progress.AddDailyStops(State.DailyDate, State.FinishedStops);
		}

		_run.ShowPhase(CurrentPhase);
	}

	// What was destroyed since the last screen. Nothing of what the others did before this
	// player was there, also in a run that is continued.
	private void LogDestroyed()
	{
		var before = _logged ?? State.Destroyed;
		var added = State.Destroyed
			.Select(pair => new KeyValuePair<string, int>(pair.Key, pair.Value - before.GetValueOrDefault(pair.Key)))
			.Where(pair => pair.Value > 0)
			.ToArray();

		_logged = new Dictionary<string, int>(State.Destroyed);

		if (added.Length > 0)
			Progress.AddDestroyed(added);
	}

	// =========================
	// MAP -> ENCOUNTER
	// =========================

	// Takes a vote back
	private const int NoNode = -1;

	// A vote for the next stop. It can be changed until everyone has voted. A vote for the
	// stop where the party is means going back there, see IsBack.
	public void SelectNode(int index)
	{
		RpcId(1, MethodName.RequestNode, index);
	}

	// Whether somebody has gone back from the map to the current stop, for what they have
	// left there. The phase is still the map, and the party can't travel without them.
	public bool IsBack(long playerId)
	{
		return CurrentPhase == Phase.Map &&
			State?.CurrentNode != null &&
			Suggestions.TryGetValue(playerId, out int vote) &&
			vote == State.Position;
	}

	// Anybody at this PC
	public bool IsLocalBack => Seats.All.Any(seat => IsBack(seat.Id));

	// Whether this player votes for a stop that comes next
	public bool HasVoted(long playerId) => Suggestions.ContainsKey(playerId) && !IsBack(playerId);

	// The whole party is at such a stop, or only this player has gone back to it
	private bool IsAt(long playerId, Phase stop)
	{
		return CurrentPhase == stop || (IsBack(playerId) && State.FindOpenStop(playerId) == stop);
	}

	// Whoever is asking is done with the screen of a stop. Whoever has gone back there sees the
	// map again.
	public void FinishHere()
	{
		if (IsBack(Seats.Current.Id))
			SelectNode(NoNode);
		else
			_lobby.SetLocalReady(true);
	}

	// The ready marks of a stop stay until the next one, so they mean nothing after going back
	public bool HasFinishedHere(long playerId) => !IsBack(playerId) && _lobby.IsReady(playerId);

	// What a screen says about the others. Done is what they are, for example "ready".
	public string DescribeWaiting(long playerId, string done)
	{
		if (IsBack(playerId))
			return State.Players.Count > 1 ? "The others wait on the map" : "";

		int ready = _lobby.Party.Count(player => player.Ready);
		return Words.T($"{ready} of {_lobby.Party.Count()} players {done}");
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestNode(int index)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (!Multiplayer.IsServer() || CurrentPhase != Phase.Map || !State.Players.ContainsKey(id))
			return;

		if (index == NoNode)
		{
			if (!IsBack(id))
				return;

			// What they did there belongs to the run
			SavedRun.Save(State);
			Rpc(MethodName.ReceiveSuggestion, id, NoNode);
			return;
		}

		bool goesBack = index == State.Position && State.FindOpenStop(id) != null;

		if (!goesBack && !State.CanTravelTo(index))
			return;

		Rpc(MethodName.ReceiveSuggestion, id, index);
		TravelWhenAllVoted();
	}

	// Host only. Also reached when somebody leaves, so the rest never wait for them.
	private void TravelWhenAllVoted()
	{
		if (CurrentPhase != Phase.Map ||
			_arriving.Count > 0 ||
			!State.Players.Keys.All(HasVoted))
		{
			return;
		}

		TravelTo(FindWinner());
	}

	// What has the most votes. In a tie it is what the host wants.
	private int FindWinner()
	{
		return State.Players.Keys
			.GroupBy(id => Suggestions[id])
			.OrderByDescending(votes => votes.Count())
			.ThenByDescending(votes => votes.Contains(1))
			.First()
			.Key;
	}

	private void TravelTo(int index)
	{
		State.TravelTo(index);

		switch (State.CurrentNode.Type)
		{
			case NodeType.Shop:
				State.OpenMarkets(State.CreateRandom(SeedUse.Market));
				OpenStop(Phase.Market);
				break;

			case NodeType.Repair:
				State.OfferRepairs(State.CreateRandom(SeedUse.Repairs));
				OpenStop(Phase.Reward);
				break;

			case NodeType.Salvage:
				State.OfferSalvage(State.CreateRandom(SeedUse.Salvage));
				OpenStop(Phase.Reward);
				break;

			case NodeType.Event:
				State.StartEvent(State.CreateRandom(SeedUse.Event));
				OpenStop(Phase.Event);
				break;

			default:
				StartFight();
				break;
		}
	}

	// Host only. At a stop, ready means "done here".
	private void OpenStop(Phase phase)
	{
		BroadcastState();
		_lobby.ClearReady();
		ChangePhase(phase);
	}

	// Host only, when everyone is done
	private void LeaveStop()
	{
		if (CurrentPhase == Phase.Event && !State.IsEventDecided)
			return;

		if (State.IsPartyDestroyed)
		{
			State.FinishStop();
			StopRun();
		}
		else if (State.IsArena)
		{
			// The ships come back with their new equipment, in the same places
			_run.RemoveEverything();
			State.GoToNextWave();
			StartFight();
		}
		// Nobody is left for a duel when the one who wanted it is gone
		else if (CurrentPhase == Phase.Event && State.EventStartsFight && !State.IsDuelLost)
			StartFight();
		else if (CurrentPhase == Phase.Event && State.MarketPrices > 0f)
			OpenEventMarket();
		else
			ChangePhase(Phase.Map);
	}

	private void OpenEventMarket()
	{
		State.OpenMarkets(State.CreateRandom(SeedUse.EventMarket), State.MarketPrices);
		OpenStop(Phase.Market);
	}

	private void StartFight()
	{
		_isFightOver = false;
		_isFightWaiting = false;
		State.PickEncounter(State.CreateRandom(SeedUse.Fight, State.BossesBeaten), !Settings.KnowsControls);
		Log?.BeginFight(State);
		BroadcastState();
		ChangePhase(Phase.Encounter);
		_run.SpawnParty(State.Players);
	}

	// Host only, when the fight is planned. The game stays paused until
	// everyone has seen this, and for a moment after that.
	public void StartWhenReady(FightPreview preview)
	{
		_readyToFight.Clear();
		_isFightWaiting = true;
		Rpc(MethodName.ReceivePreview, preview.Enemies, preview.Counts, preview.Primes, preview.Fliers);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceivePreview(string[] enemies, int[] counts, int[] primes, string[] fliers)
	{
		ForgetChoice();
		_run.ShowPreview(new FightPreview(enemies, counts, primes, fliers));
		Seats.ForAll(_ => RpcId(1, MethodName.ReportReadyToFight));
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void ReportReadyToFight()
	{
		if (!Multiplayer.IsServer())
			return;

		_readyToFight.Add(Seats.GetAsker(Multiplayer));
		StartFightWhenAllReady();
	}

	// Also reached when somebody leaves, so the rest never wait for them
	private void StartFightWhenAllReady()
	{
		if (!_isFightWaiting)
			return;

		foreach (long id in AllPlayers)
		{
			if (!_readyToFight.Contains(id))
				return;
		}

		_isFightWaiting = false;
		_network.SetPatience(true);

		// A boss is shown first
		bool isBoss = GameData.GetEncounter(State.EncounterId).Type == NodeType.Boss;

		Rpc(MethodName.ReceiveCountdown, FightPause + (isBoss ? BossEntrance.Duration : 0.0));
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveCountdown(double seconds)
	{
		_run.StartCountdown(seconds);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveSuggestion(long playerId, int index)
	{
		bool wasBack = IsBack(playerId);

		if (index == NoNode)
			Suggestions.Remove(playerId);
		else
			Suggestions[playerId] = index;

		EmitSignal(SignalName.RunChanged);

		if (IsBack(playerId) != wasBack && Seats.Find(playerId) is { } seat)
			_run?.ShowStop(wasBack ? null : State.FindOpenStop(playerId), seat);
	}

	// =========================
	// MARKET
	// =========================

	public void BuyFromMarket(int offerIndex)
	{
		RpcId(1, MethodName.RequestBuy, offerIndex);
	}

	public void SellToMarket(int mountId)
	{
		RpcId(1, MethodName.RequestSell, mountId);
	}

	// Some points at a time, see RunState.ServiceAmount
	public void BuyArmor()
	{
		RpcId(1, MethodName.RequestArmor);
	}

	public void BuyRepair()
	{
		RpcId(1, MethodName.RequestRepair);
	}

	public void BuyResupply()
	{
		RpcId(1, MethodName.RequestResupply);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestResupply()
	{
		if (CanTrade(Seats.GetAsker(Multiplayer)) &&
			State.TryBuyResupply(Seats.GetAsker(Multiplayer)))
		{
			BroadcastState();
		}
	}

	public void OpenLargeMount()
	{
		RpcId(1, MethodName.RequestLargeMount);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestLargeMount()
	{
		if (CanTrade(Seats.GetAsker(Multiplayer)) &&
			IsAt(Seats.GetAsker(Multiplayer), Phase.Market) &&
			State.TryOpenLargeMount(Seats.GetAsker(Multiplayer)))
		{
			BroadcastState();
		}
	}

	// In a market, or anywhere else for players whose ship was destroyed. Those can also get
	// back what was on it. That is in the same number, because a message with more in it would
	// break playing together with older builds, which don't know such a ship and ignore it.
	public void BuyShip(int shipId, bool withItems = false)
	{
		RpcId(1, MethodName.RequestShip, withItems ? -1 - shipId : shipId);
	}

	// RunState.SendAmount at a time
	public void SendCredits(long playerId)
	{
		RpcId(1, MethodName.RequestSend, playerId);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestShip(int shipId)
	{
		long id = Seats.GetAsker(Multiplayer);
		bool isMarket = IsAt(id, Phase.Market);
		bool withItems = shipId < 0;

		if (withItems)
			shipId = -1 - shipId;

		if (Multiplayer.IsServer() &&
			(isMarket || IsAt(id, Phase.Reward)) &&
			State.TryBuyShip(id, shipId, isMarket, withItems, State.CreateRandom(SeedUse.NewShip)))
		{
			BroadcastState();
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestSend(long playerId)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (Multiplayer.IsServer() &&
			(IsAt(id, Phase.Market) || IsAt(id, Phase.Reward)) &&
			State.TrySendCredits(id, playerId))
		{
			BroadcastState();
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestArmor()
	{
		if (CanTrade(Seats.GetAsker(Multiplayer)) &&
			State.TryBuyArmor(Seats.GetAsker(Multiplayer)))
		{
			BroadcastState();
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestRepair()
	{
		if (CanTrade(Seats.GetAsker(Multiplayer)) &&
			State.TryBuyRepair(Seats.GetAsker(Multiplayer)))
		{
			BroadcastState();
		}
	}

	public void SellStored(int itemId)
	{
		RpcId(1, MethodName.RequestSellStored, itemId);
	}

	public void StoreItem(int mountId)
	{
		RpcId(1, MethodName.RequestStore, mountId);
	}

	public void EquipStored(int itemId)
	{
		RpcId(1, MethodName.RequestEquip, itemId);
	}

	// Place is RunState.ToMount
	public void EquipStoredAt(int itemId, int place) => MoveItem(itemId, RunState.ItemStorage, place - 1);

	// In the place of an augment: it is about an item. An own message would break playing together
	// with older builds, which just ignore this.
	private const int ItemMove = -100;

	// From and to are a mount or the storage (RunState.ItemStorage). What is there takes its place.
	public void MoveItem(int itemId, int from, int to)
	{
		if (to == RunState.ItemStorage)
		{
			StoreItem(from);
		}
		else if (from == RunState.ItemStorage && State.IsArena)
		{
			SendPlaces(new[] { RunState.ToMount(to) });
			EquipStored(itemId);
		}
		else
		{
			RpcId(1, MethodName.RequestMoveAugment, ItemMove, from, to, itemId);
		}
	}

	// Host only: where players want what they ask for next, see SendPlaces
	private readonly Dictionary<long, List<int>> _places = new();

	// An arena has no rewards, so their message says there where things go, right before the
	// request itself. Older builds ignore that and pick the places themselves, while another
	// message or more values in one would break playing together with them.
	private void SendPlaces(IReadOnlyList<int> places)
	{
		for (int i = 0; i < places.Count; i++)
			PickReward(i, places[i]);
	}

	private void KeepPlace(long playerId, int index, int place)
	{
		// The first one starts a new list
		if (index == 0)
			_places[playerId] = new List<int>();

		if (_places.TryGetValue(playerId, out List<int> places) && index == places.Count && index < MostPlaces)
			places.Add(place);
	}

	private List<int> TakePlaces(long playerId)
	{
		return _places.Remove(playerId, out List<int> places) ? places : new List<int>();
	}

	// More things than any package has
	private const int MostPlaces = 20;

	// In a market, or right after buying a new ship
	private bool CanTrade(long playerId)
	{
		return Multiplayer.IsServer() &&
			(IsAt(playerId, Phase.Market) || (IsAt(playerId, Phase.Reward) && State.IsFittingOut(playerId)));
	}

	// Any time between two fights, because the user wants that
	private bool CanChangeEquipment(long playerId)
	{
		return CanTrade(playerId) || (CanChangeAugments(playerId) && State.Players[playerId].HasShip);
	}

	// Players only say what they want. The host looks up the price and checks
	// the credits, and always for the player who asked.
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestBuy(int offerIndex)
	{
		if (CanTrade(Seats.GetAsker(Multiplayer)) &&
			State.TryBuy(Seats.GetAsker(Multiplayer), offerIndex))
		{
			BroadcastState();
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestSell(int mountId)
	{
		if (CanTrade(Seats.GetAsker(Multiplayer)) &&
			State.TrySell(Seats.GetAsker(Multiplayer), mountId))
		{
			BroadcastState();
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestSellStored(int itemId)
	{
		if (CanTrade(Seats.GetAsker(Multiplayer)) &&
			State.TrySellStored(Seats.GetAsker(Multiplayer), itemId))
		{
			BroadcastState();
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestStore(int mountId)
	{
		if (CanChangeEquipment(Seats.GetAsker(Multiplayer)) &&
			State.TryStore(Seats.GetAsker(Multiplayer), mountId))
		{
			FinishChange();
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestEquip(int itemId)
	{
		if (CanChangeEquipment(Seats.GetAsker(Multiplayer)) &&
			State.TryEquip(
				Seats.GetAsker(Multiplayer),
				itemId,
				TakePlaces(Seats.GetAsker(Multiplayer)).FirstOrDefault()))
		{
			FinishChange();
		}
	}

	// =========================
	// ENCOUNTER -> REWARD -> MAP
	// =========================

	// Host only, called when a fight is won or the whole party is destroyed
	public void FinishFight(bool won)
	{
		if (_isFightOver)
			return;

		_isFightOver = true;
		Log?.EndFight(won, _run.FightTime);

		// The others are still there after a duel
		string defeat = State.DuelistId != 0 && !State.IsPartyDestroyed
			? "The duel is lost"
			: "The whole party was destroyed";

		Rpc(
			MethodName.AnnounceResult,
			won ? _run.Encounter.ResultText : defeat,
			won
		);

		RunState state = State;

		GetTree().CreateTimer(ResultPause).Timeout += () =>
		{
			// The host may have left in the meantime
			if (State == state)
				LeaveFight(won);
		};
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void AnnounceResult(string text, bool won)
	{
		_run.ShowResult(text, won);
	}

	private void LeaveFight(bool won)
	{
		if (won && State.IsArena)
		{
			FinishWave();
			return;
		}

		float rewardShare = _run.Encounter.RewardShare;
		bool isSmallReward = _run.Encounter.IsSmallReward;
		bool hasGoal = won && !_run.Encounter.Goal.IsLost;
		_run.SaveAmmo();
		_run.RemoveEverything();

		// A lost duel isn't the end for the others
		if (State.DuelistId != 0 && !State.IsPartyDestroyed)
		{
			LeaveDuel(won);
			return;
		}

		if (won && State.CurrentNode.Type == NodeType.Boss && State.HasAnotherBoss)
		{
			State.GoToNextBoss();
			StartFight();
			return;
		}

		if (won && State.CurrentNode.Type == NodeType.Boss && !State.IsLastSector)
		{
			State.ClearWrecks();
			State.EnterNextSector(State.CreateRandom(SeedUse.SectorRewards));
			OpenStop(Phase.Reward);
			return;
		}

		// Only lost because somebody with a ship was disconnected, so the save stays
		if (!won && State.HasLostConnection)
		{
			StopRun();
			return;
		}

		if (!won || State.CurrentNode.Type == NodeType.Boss)
		{
			// An arena can also be lost after it was won
			State.IsWon = won || State.HasWonArena;

			if (won)
				State.FinishStop();

			Log?.End(State.IsWon ? "won" : "lost");
			SavedRun.Delete(State.Mode);
			BroadcastState();
			ChangePhase(Phase.Complete);
			return;
		}

		State.ClearWrecks();
		State.RestoreAmmoAfterFight();

		if (rewardShare > 0f)
			State.GiveRewards(rewardShare, isSmallReward, hasGoal, State.CreateRandom(SeedUse.Rewards));
		else
			State.ClearRewards();

		// Without a reward there is nothing to do, unless somebody needs a ship
		bool isOver = rewardShare <= 0f && State.Players.Values.All(player => player.HasShip);

		OpenStop(isOver ? Phase.Map : Phase.Reward);
	}

	// Everything stays where it is on the screen, until everybody has picked a package
	private void FinishWave()
	{
		_run.KeepObstacles();
		_run.SavePlaces(State.Places);
		State.FinishWave(new Random());
		OpenStop(Phase.Reward);
	}

	private void LeaveDuel(bool won)
	{
		State.ClearWrecks();
		State.RestoreAmmoAfterFight();

		if (won)
		{
			State.GiveRewards(1f, false, false, State.CreateRandom(SeedUse.Rewards));
			State.GiveDuelPrize(State.CreateRandom(SeedUse.DuelPrize));
		}
		else
		{
			State.ClearRewards();
		}

		State.EndDuel();
		OpenStop(Phase.Reward);
	}

	// A vote, which can be changed until everyone has voted, like on the map.
	// Player is for choices that only one of them does, 0 for all others.
	public void ChooseInEvent(int index, long playerId = 0)
	{
		RpcId(1, MethodName.RequestChoice, index, playerId);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestChoice(int index, long playerId)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (!Multiplayer.IsServer() ||
			CurrentPhase != Phase.Event ||
			!State.Players.ContainsKey(id) ||
			!State.CanChoose(index, playerId))
		{
			return;
		}

		Rpc(MethodName.ReceiveSuggestion, id, GetSuggestion(index, playerId));
		ChooseWhenAllVoted();
	}

	// Host only. Also reached when somebody leaves, so the rest never wait for them.
	private void ChooseWhenAllVoted()
	{
		if (CurrentPhase != Phase.Event || State.IsEventDecided || _arriving.Count > 0)
			return;

		// What it needs can be in a storage by now
		foreach (var (voter, suggestion) in Suggestions.ToArray())
		{
			var (choice, about) = ReadSuggestion(suggestion);

			if (!State.CanChoose(choice, about))
				Rpc(MethodName.ReceiveSuggestion, voter, NoNode);
		}

		if (!State.Players.Keys.All(Suggestions.ContainsKey))
			return;

		var (index, playerId) = ReadSuggestion(FindWinner());
		Random random = State.CreateRandom(SeedUse.Choice, State.EventPage * MostChoices + index);

		if (!State.TryChoose(index, playerId, random))
			return;

		BroadcastState();

		// Nobody was ready with the result before it was there
		_lobby.ClearReady();
	}

	// Choice is which of the two upgrades, 0 or 1, or where an item or an augment goes (RunState.ToMount)
	public void PickReward(int index, int choice = 0)
	{
		RpcId(1, MethodName.RequestReward, index, choice);
	}

	// The same in an arena. Places are where its items go.
	public void PickPackage(int index, IReadOnlyList<int> places)
	{
		SendPlaces(places);
		RpcId(1, MethodName.RequestPackage, index);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestPackage(int index)
	{
		if (Multiplayer.IsServer() &&
			CurrentPhase == Phase.Reward &&
			State.IsArena &&
			State.TryPickPackage(
				Seats.GetAsker(Multiplayer),
				index,
				TakePlaces(Seats.GetAsker(Multiplayer))))
		{
			BroadcastState();
		}
	}

	// The one that the market sells
	public void BuyUpgrade(int choice)
	{
		RpcId(1, MethodName.RequestUpgrade, choice);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestUpgrade(int choice)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (!CanTrade(id) || !State.Players.TryGetValue(id, out RunState.PlayerState player))
			return;

		// Both are gone from the state afterwards
		int itemId = player.MarketUpgrade;
		var offer = RunState.GetOffer(player, itemId);

		if (!State.TryBuyUpgrade(id, choice))
			return;

		Log?.AddUpgrade(State, id, "market", itemId, offer, choice);
		BroadcastState();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestReward(int index, int choice)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (!Multiplayer.IsServer() ||
			!IsAt(id, Phase.Reward) ||
			!State.Players.TryGetValue(id, out RunState.PlayerState player))
		{
			return;
		}

		if (State.IsArena)
		{
			KeepPlace(id, index, choice);
			return;
		}

		// Both are gone from the state afterwards
		Reward reward = player.Rewards.ElementAtOrDefault(index);
		Augment[] augments = player.Rewards.Where(other => other.Kind == RewardKind.Augment).Select(other => (Augment)other.Value).ToArray();
		var offer = RunState.GetOffer(player, reward.Value);

		if (!State.TryPickReward(id, index, choice))
			return;

		string source = State.CurrentNode?.Type == NodeType.Repair ? "station" : "reward";

		if (reward.Kind == RewardKind.Upgrade)
			Log?.AddUpgrade(State, id, source, reward.Value, offer, choice);
		else if (reward.Kind == RewardKind.Augment)
			Log?.AddAugment(State, id, source, augments, (Augment)reward.Value);

		BroadcastState();
	}

	// =========================
	// AUGMENTS
	// =========================

	// Any time between two fights, also while everybody picks a package in an arena
	private bool CanChangeAugments(long playerId)
	{
		return Multiplayer.IsServer() &&
			CurrentPhase is Phase.Map or Phase.Market or Phase.Event or Phase.Reward &&
			State?.Players.ContainsKey(playerId) == true;
	}

	// On the map the run was saved before this
	private void FinishChange()
	{
		if (CurrentPhase == Phase.Map)
			SavedRun.Save(State);

		BroadcastState();
	}

	// From and to are a mount or the storage (RunState.AugmentStorage), and to can also be
	// RunState.AugmentWaste. Without is the one whose place it takes, none for a free one.
	public void MoveAugment(Augment augment, int from, int to, Augment without = Augment.None)
	{
		RpcId(1, MethodName.RequestMoveAugment, (int)augment, from, to, (int)without);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestMoveAugment(int augment, int from, int to, int without)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (augment == ItemMove)
		{
			if (CanChangeEquipment(id) && State.TryMoveItem(id, without, from, to))
				FinishChange();

			return;
		}

		if (CanChangeAugments(id) && State.TryMoveAugment(id, (Augment)augment, from, to, (Augment)without))
			FinishChange();
	}

	// The free one after strong enemies. Place is where it goes (RunState.ToMount, ToStorage),
	// for all of these.
	public void PickAugment(int index, int place)
	{
		RpcId(1, MethodName.RequestAugment, index, place);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestAugment(int index, int place)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (!Multiplayer.IsServer() || !IsAt(id, Phase.Reward) || !State.Players.TryGetValue(id, out RunState.PlayerState player))
			return;

		Augment[] offered = player.AugmentOffers.ToArray();

		if (!State.TryPickAugment(id, index, place))
			return;

		Log?.AddAugment(State, id, "free", offered, offered[index]);
		BroadcastState();
	}

	// One that an event came with
	public void TakeEventAugment(int index, int place)
	{
		RpcId(1, MethodName.RequestEventAugment, index, place);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestEventAugment(int index, int place)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (!Multiplayer.IsServer() || !IsAt(id, Phase.Event) || !State.Players.TryGetValue(id, out RunState.PlayerState player))
			return;

		Augment[] offered = player.EventAugments.ToArray();

		if (!State.TryTakeEventAugment(id, index, place))
			return;

		Log?.AddAugment(State, id, "event", offered, offered[index]);
		BroadcastState();
	}

	public void BuyAugment(int index, int place)
	{
		RpcId(1, MethodName.RequestBuyAugment, index, place);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestBuyAugment(int index, int place)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (!CanTrade(id) || !State.Players.TryGetValue(id, out RunState.PlayerState player))
			return;

		Augment[] offered = player.MarketAugments.Select(offer => offer.Augment).ToArray();

		if (!State.TryBuyAugment(id, index, place))
			return;

		Log?.AddAugment(State, id, "market", offered, offered[index]);
		BroadcastState();
	}

	// =========================
	// THE END OF AN ARENA
	// =========================

	// It goes on until everybody is destroyed, or the leader has had enough
	public void EndArena()
	{
		RpcId(1, MethodName.RequestEnd);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestEnd()
	{
		// Not while somebody is still loading, because they would never see the end
		if (!SenderIsLeader() || CurrentPhase != Phase.Reward || !State.HasWonArena || _arriving.Count > 0)
			return;

		State.IsWon = true;
		Log?.End("won");
		SavedRun.Delete(State.Mode);
		BroadcastState();
		ChangePhase(Phase.Complete);
	}

	// =========================
	// RUN -> LOBBY
	// =========================

	public void ReturnToLobby()
	{
		RpcId(1, MethodName.RequestLobby);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestLobby()
	{
		// They sit next to each other
		if (!(SenderIsLeader() || Seats.IsSplit) || CurrentPhase != Phase.Complete)
			return;

		_network.AcceptingPlayers = true;
		Rpc(MethodName.EnterLobby);
		_lobby.ClearReady();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void EnterLobby()
	{
		CurrentPhase = Phase.Lobby;
		State = null;
		Log = null;
		_arriving.Clear();
		ForgetChoice();
		_lobby.OpenLobby();
	}

	// =========================
	// DURING AN ENCOUNTER
	// =========================

	// Host only
	public void DamageShip(long ownerId, float damage, DamageKind kind, bool onlyHull = false)
	{
		// What is still flying around after the fight doesn't matter any more
		if (_isFightOver)
			return;

		State.Players.TryGetValue(ownerId, out RunState.PlayerState player);

		float hull = player == null ? 0f : RunLog.GetHull(player);
		float armor = player == null ? 0f : RunLog.GetArmor(player);
		bool isDestroyed = State.DamageShip(ownerId, damage, kind, onlyHull);

		if (player != null)
		{
			// Bulkheads bring back a part of the hull, but all of it was gone before
			float left = player.SavedBySlot >= 0 ? 0f : RunLog.GetHull(player);

			Log?.AddHullLoss(ownerId, hull - left, armor - RunLog.GetArmor(player), onlyHull);
		}

		if (State.TakeRescue(ownerId) is int slot)
		{
			Rpc(MethodName.ReceiveRescue, ownerId, slot, RunState.SafeSeconds);
			BroadcastState();
		}

		if (!isDestroyed)
			return;

		Log?.AddDestroyed(ownerId, _run.FightTime);

		if (_run.FindShip(ownerId)?.LastInvader is >= 0 and { } number && State.FindInvader(number) is { } invader)
			invader.ShipsDestroyed++;

		_run.DestroyShip(ownerId);
		BroadcastState();

		if (State.IsPartyDestroyed || State.IsDuelLost)
			FinishFight(false);
	}

	// Host only. What it does is shown on every machine. Targets are the enemies that it is for.
	public void SendAugment(long ownerId, Augment augment, float strength, Vector2 position, long[] targets)
	{
		Rpc(MethodName.ReceiveAugment, ownerId, (int)augment, strength, position, targets);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveAugment(long ownerId, int augment, float strength, Vector2 position, long[] targets)
	{
		if (CurrentPhase == Phase.Encounter)
			_run?.ShowAugment(ownerId, (Augment)augment, strength, position, targets);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveRescue(long ownerId, int slot, float seconds)
	{
		_run?.SaveShip(ownerId, slot, seconds);
	}

	// The linked guns share a number with the utility items. An older host then only sees the
	// active gun, instead of not understanding the message at all.
	private const int LinkedShift = 8;
	private const int LinkedBits = 0xffff;

	// Above them, in one of so many directions, and 0 for none. Only there while a teleporter is
	// pressed, because the big guns wait on an older host for as long.
	private const int JumpShift = 24;
	private const int JumpWays = 127;

	private static int WriteJumpWay(Vector2 way)
	{
		return way == Vector2.Zero ? 0 : (Mathf.PosMod(Mathf.RoundToInt(way.Angle() / Mathf.Tau * JumpWays), JumpWays) + 1) << JumpShift;
	}

	private static Vector2 ReadJumpWay(int utilities)
	{
		int number = (utilities >> JumpShift) & JumpWays;

		return number == 0 ? Vector2.Zero : Vector2.FromAngle((number - 1) * Mathf.Tau / JumpWays);
	}

	public void SendInput(ShipInput input)
	{
		RpcId(
			1,
			MethodName.ReceiveInput,
			input.Thrust,
			input.Turn,
			input.Aim,
			input.Fire,
			input.Weapon,
			input.Utilities | (input.Linked << LinkedShift) | WriteJumpWay(input.JumpWay),
			input.ChargesShield,
			input.Special,
			input.Focuses
		);
	}

	// The ship is picked by who sent this, so nobody can steer another ship.
	[Rpc(
		MultiplayerApi.RpcMode.AnyPeer,
		TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
	private void ReceiveInput(
		float thrust,
		float turn,
		Vector2 aim,
		bool fire,
		int weapon,
		int utilities,
		bool chargesShield,
		bool special,
		bool focuses)
	{
		if (!Multiplayer.IsServer())
			return;

		if (!float.IsFinite(thrust) || !float.IsFinite(turn) || !aim.IsFinite())
			return;

		_run?.SetShipInput(
			Seats.GetAsker(Multiplayer),
			new ShipInput(
				Mathf.Clamp(thrust, -1f, 1f),
				Mathf.Clamp(turn, -1f, 1f),
				aim,
				fire,
				weapon,
				utilities & ((1 << LinkedShift) - 1),
				chargesShield,
				special,
				focuses,
				(utilities >> LinkedShift) & LinkedBits,
				ReadJumpWay(utilities)
			)
		);
	}

	public void SendSnapshot(
		double time,
		int[] ids,
		Vector2[] positions,
		float[] rotations,
		byte[] mountCounts,
		float[] mountRotations,
		int[] hulls,
		int[] armors,
		int[] shields,
		int[] projected,
		int[] shieldModes,
		int[] powers,
		int[] ammo,
		float progress,
		float progressMax,
		float timeLeft)
	{
		Rpc(
			MethodName.ReceiveSnapshot,
			time,
			ids,
			positions,
			rotations,
			mountCounts,
			mountRotations,
			hulls,
			armors,
			shields,
			projected,
			shieldModes,
			powers,
			ammo,
			progress,
			progressMax,
			timeLeft
		);
	}

	[Rpc(
		MultiplayerApi.RpcMode.Authority,
		TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
	private void ReceiveSnapshot(
		double time,
		int[] ids,
		Vector2[] positions,
		float[] rotations,
		byte[] mountCounts,
		float[] mountRotations,
		int[] hulls,
		int[] armors,
		int[] shields,
		int[] projected,
		int[] shieldModes,
		int[] powers,
		int[] ammo,
		float progress,
		float progressMax,
		float timeLeft)
	{
		// The last ones can arrive after the fight
		if (CurrentPhase != Phase.Encounter)
			return;

		_run?.AddSnapshot(
			time,
			ids,
			positions,
			rotations,
			mountCounts,
			mountRotations,
			hulls,
			armors,
			shields,
			projected,
			shieldModes,
			powers,
			ammo,
			progress,
			progressMax,
			timeLeft
		);
	}

	// The host has decided who gets hurt, so this is only for the eyes
	public void SendExplosion(Vector2 position, float radius, Color color, BlastKind kind)
	{
		Rpc(MethodName.ReceiveExplosion, position, radius, color, (int)kind);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ReceiveExplosion(Vector2 position, float radius, Color color, int kind)
	{
		_run?.ShowExplosion(position, radius, color, (BlastKind)kind);
	}

	// Host only, right before a big enemy is removed
	public void SendWreck(long enemyId)
	{
		Rpc(MethodName.ReceiveWreck, enemyId);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ReceiveWreck(long enemyId)
	{
		_run?.ShowWreck(enemyId);
	}

	// Host only. The effect happens on every machine.
	// Power is the shield that a shield wave uses, or the power of a power wave.
	public void SendUtility(long ownerId, int slot, Vector2 position, Vector2 target, float power)
	{
		Rpc(MethodName.ReceiveUtility, ownerId, slot, position, target, power);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveUtility(
		long ownerId,
		int slot,
		Vector2 position,
		Vector2 target,
		float power)
	{
		_run?.UseUtility(ownerId, slot, position, target, power);
	}

	// A Relic has gone back, see TimeTrail
	public void SendTurnBack(long ownerId, Vector2 from, Vector2 to)
	{
		Rpc(MethodName.ReceiveTurnBack, ownerId, from, to);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveTurnBack(long ownerId, Vector2 from, Vector2 to)
	{
		_run?.ShowTurnBack(ownerId, from, to);
	}

	// What the wings of this player should do. Mount is -1 for all of them.
	public void OrderWings(int mountIndex, long targetId)
	{
		RpcId(1, MethodName.RequestWings, mountIndex, targetId);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestWings(int mountIndex, long targetId)
	{
		if (!Multiplayer.IsServer() || CurrentPhase != Phase.Encounter)
			return;

		long id = Seats.GetAsker(Multiplayer);

		if (IsInvader(id))
			_run?.CommandInvaderWings(id, targetId);
		else
			_run?.Wings.Command(id, mountIndex, targetId);
	}

	// Host only
	public void SendWingOrder(int wing, long ownerId, int mountIndex, int order, long targetId)
	{
		Rpc(MethodName.ReceiveWingOrder, wing, ownerId, mountIndex, order, targetId);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveWingOrder(int wing, long ownerId, int mountIndex, int order, long targetId)
	{
		if (CurrentPhase == Phase.Encounter)
			_run?.Wings.ShowOrder((byte)wing, ownerId, mountIndex, (WingOrder)order, targetId);
	}

	// Host only. What an enemy wing is going to do in a moment.
	public void SendWingPlan(int wing, int plan, long targetId, double seconds)
	{
		Rpc(MethodName.ReceiveWingPlan, wing, plan, targetId, seconds);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveWingPlan(int wing, int plan, long targetId, double seconds)
	{
		if (CurrentPhase == Phase.Encounter)
			_run?.Wings.ShowPlan((byte)wing, (WingOrder)plan, targetId, seconds);
	}

	// Host only, see Run.SendCraft for what is in there
	public void SendCraft(double time, byte[] craft)
	{
		Rpc(MethodName.ReceiveCraft, time, craft);
	}

	[Rpc(
		MultiplayerApi.RpcMode.Authority,
		TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
	private void ReceiveCraft(double time, byte[] craft)
	{
		if (CurrentPhase == Phase.Encounter)
			_run?.AddCraft(time, craft);
	}

	// Marks an enemy, or a place when there is none, for the whole party
	public void SendPing(long enemyId, Vector2 position)
	{
		RpcId(1, MethodName.RequestPing, enemyId, position);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestPing(long enemyId, Vector2 position)
	{
		long sender = Seats.GetAsker(Multiplayer);

		if (Multiplayer.IsServer() &&
			CurrentPhase == Phase.Encounter &&
			position.IsFinite() &&
			_run?.MayPing(sender) == true)
		{
			// Only their own side may see it
			foreach (long id in AllPlayers.Where(id => IsInvader(id) == IsInvader(sender)))
				RpcId(id, MethodName.ReceivePing, sender, enemyId, position);
		}
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceivePing(long playerId, long enemyId, Vector2 position)
	{
		if (State != null)
			_run?.ShowPing(playerId, enemyId, position);
	}

	// Host only. Somebody has looked at the ClueSite. Everybody gets the clue that is the next
	// one for them, because one player has found more than another.
	public void SendClue()
	{
		State.FindClue();
		_patched.Clear();
		BroadcastState();
		Rpc(MethodName.ReceiveClue, State.Sector, Sectors.IsAtBlackHole(State.Depth));
	}

	// Host only: who has already got their hull for the last one
	private readonly HashSet<long> _patched = new();

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveClue(int sector, bool isAtLoom)
	{
		// It was meant for the party
		if (IsInvader(Seats.First.Id))
			return;

		int clue = Clues.FindNext(sector, isAtLoom);

		if (clue >= 0)
		{
			Progress.AddClue(clue);
			_run?.ShowClue(Clues.All[clue]);
			return;
		}

		Seats.ForAll(_ => RpcId(1, MethodName.RequestPatch));
		_run?.ShowClue(null);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestPatch()
	{
		long sender = Seats.GetAsker(Multiplayer);

		if (Multiplayer.IsServer() &&
			CurrentPhase == Phase.Encounter &&
			State.HasFoundClue &&
			State.Players.TryGetValue(sender, out RunState.PlayerState player) &&
			_patched.Add(sender))
		{
			State.RepairShip(sender, player.MaxHull * Clues.PatchPart);
		}
	}

	public void SendRadio(string text, bool isWarning)
	{
		Rpc(MethodName.ReceiveRadio, text, isWarning);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveRadio(string text, bool isWarning)
	{
		if (CurrentPhase == Phase.Encounter)
			_run?.ShowRadio(text, isWarning);
	}

	// See TwistView for what the numbers mean
	public void SendTwist(int view, Vector2 place, float size, float seconds)
	{
		Rpc(MethodName.ReceiveTwist, view, place, size, seconds);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveTwist(int view, Vector2 place, float size, float seconds)
	{
		if (CurrentPhase == Phase.Encounter)
			_run?.ShowTwist((TwistView)view, place, size, seconds);
	}

	// Host only, during a fight
	public void GiveCredits(int credits)
	{
		State.GiveCredits(credits);
		BroadcastState();
	}

	// Host only
	public void SendChain(long enemyId, int chain)
	{
		Rpc(MethodName.ReceiveChain, enemyId, chain);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveChain(long enemyId, int chain)
	{
		_run?.ShowChain(enemyId, chain);
	}

	// Host only
	public void SendWarning(long enemyId, double seconds)
	{
		Rpc(MethodName.ReceiveWarning, enemyId, seconds);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveWarning(long enemyId, double seconds)
	{
		_run?.ShowWarning(enemyId, seconds);
	}

	public void SendShot(
		double time,
		long shooterId,
		int mountIndex,
		Vector2 position,
		float rotation,
		float distance)
	{
		Rpc(MethodName.ReceiveShot, time, shooterId, mountIndex, position, rotation, distance);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ReceiveShot(
		double time,
		long shooterId,
		int mountIndex,
		Vector2 position,
		float rotation,
		float distance)
	{
		_run?.AddShot(time, shooterId, mountIndex, position, rotation, distance);
	}
}
