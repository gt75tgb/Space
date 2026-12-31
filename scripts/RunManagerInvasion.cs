using System.Collections.Generic;
using System.Linq;
using Godot;

// The messages of an invasion: what the invaders buy before a fight, and which enemies they
// fly. The host checks all of them, like everything else.
public partial class RunManager
{
	// Seconds to choose before a fight. The party sees them too.
	private const double ChoiceTime = 25.0;

	// Flies enemies in this run instead of a ship of the party
	public bool IsInvader(long playerId) => State?.IsInvasion == true && State.Invaders.ContainsKey(playerId);

	// Host only, for somebody who comes back
	public bool WasInvader(string playerName)
	{
		return State.FindAway(playerName) == null && State.FindAwayInvader(playerName) != null;
	}

	private IEnumerable<string> AllAwayNames => State.AwayNames.Concat(State.AwayInvaders);

	// Those who fight, on both sides
	private IEnumerable<long> AllPlayers => State.Players.Keys.Concat(State.Invaders.Keys);

	// =========================
	// CHOOSING
	// =========================

	// What the invaders can buy right now, null when nobody is choosing. On every machine.
	public string[] OfferedKinds { get; private set; }

	// The threat that each of them has
	public int OfferedThreat { get; private set; }
	public double ChoiceLeft { get; private set; }

	// What each invader has picked so far. The first one is their own ship. The invaders see
	// what the others take, but the party doesn't.
	public Dictionary<long, string[]> Purchases { get; } = new();
	public HashSet<long> DonePicking { get; } = new();

	// Host only. False when there is nothing to choose, so the fight can be planned right away.
	public bool StartChoice(CombatEncounter encounter)
	{
		if (!State.IsInvasion || State.Invaders.Count == 0 || State.AreInvadersOut)
			return false;

		int budget = InvasionOffer.GetBudget(encounter.SquadThreat, State.Invaders.Count);

		Rpc(MethodName.ReceiveOffer, InvasionOffer.Find(encounter.Data, State.Depth, budget), budget, ChoiceTime);
		return true;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveOffer(string[] kinds, int budget, double seconds)
	{
		OfferedKinds = kinds;
		OfferedThreat = budget;
		ChoiceLeft = seconds;
		Purchases.Clear();
		DonePicking.Clear();

		if (IsInvader(Seats.First.Id))
			_run?.ShowOffer();
	}

	// Sent after every click, so that nothing is lost when the time is over
	public void Purchase(string[] kinds, bool isDone)
	{
		RpcId(1, MethodName.RequestPurchase, kinds, isDone);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestPurchase(string[] kinds, bool isDone)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (!Multiplayer.IsServer() ||
			OfferedKinds == null ||
			!IsInvader(id) ||
			!InvasionOffer.CanBuy(kinds, OfferedKinds, OfferedThreat))
		{
			return;
		}

		foreach (long invader in State.Invaders.Keys)
			RpcId(invader, MethodName.ReceivePurchase, id, kinds, isDone);

		Purchases[id] = kinds;

		if (isDone)
			DonePicking.Add(id);
		else
			DonePicking.Remove(id);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceivePurchase(long invaderId, string[] kinds, bool isDone)
	{
		Purchases[invaderId] = kinds;

		if (isDone)
			DonePicking.Add(invaderId);
		else
			DonePicking.Remove(invaderId);

		EmitSignal(SignalName.RunChanged);
	}

	// On every machine, while a fight is paused. The host goes on when all of them are done or
	// the time is over.
	public void TickChoice(double delta)
	{
		if (OfferedKinds == null)
			return;

		ChoiceLeft -= delta;

		if (!Multiplayer.IsServer() || (ChoiceLeft > 0.0 && !State.Invaders.Keys.All(DonePicking.Contains)))
			return;

		OfferedKinds = null;
		_run.PlanFight(State.Invaders.Keys
			.Select(id => InvasionOffer.CreateWave(id, Purchases.GetValueOrDefault(id)))
			.ToArray());
	}

	private void ForgetChoice()
	{
		OfferedKinds = null;
		Purchases.Clear();
		DonePicking.Clear();
	}

	// =========================
	// FLYING
	// =========================

	// Host only: who flies what. Everybody shows the name above it.
	public void SendFlown(long[] invaders, long[] enemies)
	{
		Rpc(MethodName.ReceiveFlown, invaders, enemies);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ReceiveFlown(long[] invaders, long[] enemies)
	{
		_run?.ShowFlown(invaders, enemies);
	}

	// Takes over that enemy. 0 leaves the one that they fly to the game.
	public void Fly(long enemyId)
	{
		RpcId(1, MethodName.RequestFly, enemyId);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	private void RequestFly(long enemyId)
	{
		long id = Seats.GetAsker(Multiplayer);

		if (Multiplayer.IsServer() && CurrentPhase == Phase.Encounter && IsInvader(id) && !State.AreInvadersOut)
			_run?.TakeOver(id, enemyId);
	}

	// Host only, to one invader: how long their guns can still fire, and when their main attack
	// is ready
	public void SendPilotStatus(long invaderId, float charge, bool isEmpty, float strikeIn)
	{
		RpcId(invaderId, MethodName.ReceivePilotStatus, charge, isEmpty, strikeIn);
	}

	[Rpc(
		MultiplayerApi.RpcMode.Authority,
		CallLocal = true,
		TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
	private void ReceivePilotStatus(float charge, bool isEmpty, float strikeIn)
	{
		_run?.ShowPilotStatus(charge, isEmpty, strikeIn);
	}
}
