using System;
using System.Collections.Generic;
using System.Linq;
using Vector2 = Godot.Vector2;

// Everything there is to know about a run between two encounters. The host
// changes it and sends the whole thing to everyone. It is also what gets saved.
public partial class RunState
{
	// The loadout starts with some small weapons that are paid from this
	public const int StartingCredits = 1400;
	public const int StartingWeaponId = 9;
	public const int StartingWeapons = 2;

	private const int None = -1;

	// The Patrol
	private const int SimpleFight = 1;

	// What every market has to offer. The random ones can be anything that is left, also
	// shields and engines.
	private const int MarketShips = 2;
	private const int MarketWeapons = 2;
	private const int MarketUtilities = 2;
	private const int MarketRandom = 4;

	// How often one of the random ones is an upgrade for a utility item, and what it costs,
	// as a part of the price of that
	private const double UpgradeChance = 0.6;
	private const float UpgradePrice = 0.6f;

	// How often an event also comes with augments to pick one of
	private const double EventAugmentChance = 0.3;

	// An elite can give something this many rows early
	private const int EliteRowsAhead = 5;

	// What you get back for selling, in percent of the normal price. No market
	// sells anything for less, see PickPrice.
	private const int SellPercent = 50;


	private const int SalvageItems = 3;

	// Credits after a fight that went wrong
	private const int SmallReward = 50;

	// How many points of armor or hull a market sells at once, and what one
	// point costs
	public const int ServiceAmount = 10;
	private const int ArmorPointPrice = 5;
	private const int HullPointPrice = 4;

	// How many credits go to a teammate at once
	public const int SendAmount = 100;

	// The most armor a ship can have, as a part of the hull it starts a run
	// with. Armor plating adds the second part.
	private const float ArmorPart = 0.5f;
	public const float PlatingPart = 0.55f;
	public const float ThickPlatingPart = 0.75f;

	// What spare plates bring back after a fight
	private const int SparePlates = 15;

	// How much hull bulkheads save, and how many seconds nothing can hurt the ship then
	private const float SavedPart = 0.5f;
	public const float SafeSeconds = 2.5f;

	// Everyone who doesn't buy a better one starts with this shield
	public const int StartingShieldId = 100;

	public readonly record struct MarketOffer(int ItemId, int Price);

	// What the owner of a new ship gets to fit it out
	public const int NewShipCredits = 1000;

	public class PlayerState
	{
		public string Name;

		// Has just bought a new ship, and is in a shop like the one before the run. The
		// others are still busy with something else.
		public bool IsFittingOut;
		public int ShipId;

		// 0 means destroyed, until its owner buys a new ship
		public int Hull;
		public int MaxHull;

		public bool HasShip => Hull > 0;
		public int Credits;

		// Takes damage before the hull does, and never comes back by itself
		public int Armor;

		// More room for it than the ship has, from the levels of the host
		public int ExtraArmor;

		// Shields let parts of points through. This is what the hull and the
		// armor have already lost of their last point, only known on the host.
		public float HullWear;
		public float ArmorWear;

		// Armor platings in the storage that still have their armor, because
		// there was no free slot for them
		public int FullPlatings;

		// Mount ID -> item ID. Shields and utility items have mounts too.
		public Dictionary<int, int> Equipped = new();

		// What was on the ship that was lost, and the augments of its weapons, by mount like
		// above. Its owner can buy all of it back together with a new ship. Without what every
		// ship comes with, and empty for everybody who has a ship.
		public Dictionary<int, int> Wreck = new();
		public Dictionary<int, List<Augment>> WreckAugments = new();

		// IDs of the items this player owns but doesn't have on the ship
		public List<int> Storage = new();

		// What this player can pick one of. Empty once picked.
		public List<Reward> Rewards = new();

		// In an arena, instead of rewards: what this player can pick one of. Empty once picked.
		public List<Package> Packages = new();

		// What the current market sells to this player. Never runs out.
		public List<MarketOffer> Market = new();

		// Has been at a market in this run, and the credits that the current one gave for
		// that
		public bool HasSeenMarket;
		public int MarketGift;

		// The ships that the market sells
		public List<int> ShipsForSale = new();

		// Whether the large mount can be used, which ships start without. Belongs to the
		// player and not to the ship, so it counts for every ship until the run ends.
		public bool HasLargeMount;

		// How much faster the guns fire, in percent
		public int FireRateBonus;

		// During the whole run, shown at the end
		public float DamageDealt;
		public int EnemiesDestroyed;

		// Missiles, mines and craft
		public int ShotDown;

		// By a directed shield or for a teammate, and how much shield others got from them
		public float DamageBlocked;
		public float ShieldGiven;

		// Only on the host, for the moment right after emergency bulkheads have saved the
		// ship: the slot they were in, or -1
		public int SavedBySlot = None;

		// The ship as it was when the last market opened, null before the first one
		public ShipCopy LastShip;

		// The item that the last event gave, or -1
		public int EventItem = None;

		// The ID of a utility item -> which of its upgrades it has. For all with that ID, also
		// those that come later. Weapons have augments instead.
		public Dictionary<int, int> Upgrades = new();

		// The same ID -> the two upgrades that are offered for it, the second one times ten. Stays the same until one of them is taken.
		public Dictionary<int, int> UpgradeOffers = new();

		// The utility item that the market has an upgrade for, or -1
		public int MarketUpgrade = None;
		public int MarketUpgradePrice;

		// Mount ID -> the augments of the weapon there, in the order of its slots
		public Dictionary<int, List<Augment>> Augments = new();

		// Those that aren't on any weapon. There can be more than one of a kind.
		public List<Augment> StoredAugments = new();

		// What this player can pick one of: after strong enemies, and from the last event.
		// Empty once picked.
		public List<Augment> AugmentOffers = new();
		public List<Augment> EventAugments = new();

		// What the current market has of them
		public List<AugmentOffer> MarketAugments = new();

		// Those that came with EventItem
		public List<Augment> EventItemAugments = new();

		public bool HasAugments(int mountId) => Augments.ContainsKey(mountId);

		public bool HasAugment(int mountId, Augment augment) =>
			Augments.TryGetValue(mountId, out List<Augment> augments) && augments.Contains(augment);

		// Any that the guns don't know about, see ShipAugments
		public bool NeedsShipAugments =>
			Augments.Values.Any(augments => augments.Any(augment => global::Augments.GetUpgrade(augment) == Upgrade.None));
	}

	public RunMap Map { get; private set; }

	public Difficulty Difficulty { get; private set; } = Difficulty.Normal;

	// NG+, 0 without it
	public int Level { get; private set; }

	public RunRules Rules => new(Difficulty, RulesLevel, Mode);

	// Every round of an arena after the last sector adds the rules of one more level. Never
	// those of the last one, because there is no second boss in an arena.
	private int RulesLevel => IsArena
		? Math.Max(Level, Math.Min(Level + Math.Max(Sector - (Sectors.Count - 1), 0), RunRules.MaxLevel - 1))
		: Level;

	public bool IsArena => Map.IsArena;
	public RunMode Mode => IsArena ? RunMode.Arena : IsDaily ? RunMode.Daily : IsInvasion ? RunMode.Invasion : RunMode.Run;

	// The day whose run this is, 0 for all others, see DailyRun
	public int DailyDate { get; private set; }
	public bool IsDaily => DailyDate > 0;

	// Host only. In a daily run the same numbers for everybody at this stop. Extra is for
	// what can be asked more than once at a stop.
	public Random CreateRandom(SeedUse use, int extra = 0)
	{
		return IsDaily ? DailyRun.CreateRandom(DailyDate, Sector, Position, (int)use, extra) : new Random();
	}

	// The one that the party fights in or was in last, counted from 1. Only in an arena.
	public int Wave => Map.GetWave(CurrentNode);
	public int BeatenWaves => FinishedStops / RunMap.StopsPerWave;

	// The party can go on after that for as long as it likes, and keeps the victory
	public const int WavesToWin = Sectors.Count * RunMap.WavesPerRound;
	public bool HasWonArena => IsArena && Sector >= Sectors.Count;

	// Those of the host when the run started
	public FactionLevels Unlocks { get; private set; }

	// Every machine remembers what this run has given it already
	public int RunId { get; private set; }

	// Over all sectors. This is what XP is for.
	public int FinishedStops { get; private set; }

	// What the party has destroyed so far, by the names of EnemyBook. Every machine adds it to
	// its own logbook, see RunManager.
	public Dictionary<string, int> Destroyed { get; } = new();

	public void AddDestroyed(string enemy)
	{
		Destroyed[enemy] = Destroyed.GetValueOrDefault(enemy) + 1;
	}

	// From which stop of each sector on something of the first ones is in every normal fight,
	// until somebody has looked at it, see Clues. None in an arena.
	private int[] _clueStops = System.Array.Empty<int>();

	// One bit for each sector where it was found
	private int _foundClues;

	private const int LatestClue = 8;

	// Those of the last sector are only at the Loom
	private const int FirstClueAtLoom = 6;

	public bool HasFoundClue => (_foundClues & (1 << Sector)) != 0;

	public bool IsClueHere =>
		!HasFoundClue && !IsArena && DuelistId == 0 && CurrentNode != null &&
		Sector < _clueStops.Length && CurrentNode.Row >= _clueStops[Sector];

	public void FindClue() => _foundClues |= 1 << Sector;

	private static int[] PickClueStops(Random random)
	{
		return Enumerable.Range(0, Sectors.Count)
			.Select(sector => random.Next(sector == Sectors.Count - 1 ? FirstClueAtLoom : 1, LatestClue + 1))
			.ToArray();
	}

	// What the elite "Bad (name)" is made of in the current fight, null in all others
	public ShipCopy BadShip { get; private set; }

	// Of whoever is in the fight, by chance. Without a market so far it is what they fly now.
	private void PickBadShip(Random random)
	{
		BadShip = null;

		if (!GameData.GetEncounter(EncounterId).Targets.Any(target => target.ResourcePath.EndsWith($"/{(global::BadShip.SceneName)}.tscn")))
			return;

		PlayerState[] possible = _fighters.Order().Select(id => Players[id]).ToArray();
		PlayerState player = possible[random.Next(possible.Length)];

		BadShip = player.LastShip ?? ShipCopy.Take(player, IsArena);
	}

	// The party is done with the current stop
	public void FinishStop()
	{
		int finished = IsArena
			? Wave * RunMap.StopsPerWave
			: CurrentNode == null ? Stop : Stop + 1;

		FinishedStops = Math.Max(FinishedStops, finished);
	}

	// What makes the current fight special. Surprise is nothing that a player
	// should see before it happens.
	public TwistKind Surprise { get; private set; }
	public TwistKind Condition { get; private set; }
	public BonusGoal Goal { get; private set; }

	private TwistKind _lastSurprise;
	private TwistKind _lastCondition;

	// Credits that everyone got for the bonus goal of the last fight
	public int EarnedBonus { get; private set; }

	// Index of every node the party went to, in order
	public List<int> Visited { get; } = new();

	public Dictionary<long, PlayerState> Players { get; private set; } = new();

	// Somebody who has left or lost the connection. The ship stays as it was, and
	// nothing happens to it while the others go on.
	private class AwayPlayer
	{
		public PlayerState Player;
		public long Id;

		// Where they were, what they voted for on the map and whether they were done.
		// Only means something as long as the others are still there.
		public int Room = None;
		public int? Vote;
		public bool WasReady;
	}

	private readonly List<AwayPlayer> _away = new();

	// Host only: goes up with every screen, and what the current stop has for one player,
	// null when it has nothing. Somebody who comes back later gets it too.
	private int _room;
	private Action<PlayerState> _offer;

	// The current or last fight, see EncounterDatabase
	public int EncounterId { get; private set; }

	// Everyone who started it, also those who were destroyed since
	private readonly HashSet<long> _fighters = new();

	// Nobody who has left
	public int FighterCount => _fighters.Count(Players.ContainsKey);

	// Its obstacles: a layout ID, or -1 for empty space. The same seed puts
	// them in the same places on every machine.
	public int LayoutId { get; private set; } = None;
	public int LayoutSeed { get; private set; }

	// The current or last event, and the choice that was made, or -1
	public int EventId { get; private set; }
	public int EventChoice { get; private set; } = None;

	public bool IsEventDecided => EventChoice != None;

	// Counted from 0, for events with more than one page
	public int EventPage { get; private set; }

	// What came out of the last choice, and whether that went wrong
	public string EventNote { get; private set; } = "";
	public bool EventFailed { get; private set; }

	// The fight that an event ends in, -1 for any normal one
	private int _eventFight = None;

	// How much of the normal threat comes in it. Only the host plans fights, so
	// nobody else knows it.
	public float EventThreat { get; private set; } = 1f;

	// After an event: what a market asks for, as a part of the normal prices. 0
	// without one.
	public float MarketPrices { get; private set; }

	// The only one who fights, 0 in all normal fights
	public long DuelistId { get; private set; }

	// What events have left behind, see EventMemory
	private readonly List<int> _memories = new();
	private int _mechanicStops;

	// How much the mechanic repairs at every stop, in percent, and for how long
	private const int MechanicPercent = 5;
	private const int MechanicStops = 3;

	// In this sector
	public int BossesBeaten { get; private set; }

	public int Sector => Map.Sector;
	public bool IsLastSector => !IsArena && Sector == Sectors.Count - 1;

	// One for every sector, by chance and picked when the run starts
	private int[] _bosses = Array.Empty<int>();

	// The second one at the end of NG+10 is from the sector before: the one that the party
	// hasn't met there.
	public int BossId => IsArena
		? Map.Nodes.Values.First(node => node.Type == NodeType.Boss).EncounterId
		: BossesBeaten == 0 ? _bosses[Sector] : GetOtherBoss(Sector - BossesBeaten);
	public bool HasAnotherBoss => IsLastSector && Rules.HasTwoBosses && BossesBeaten == 0;

	private static int[] GetBosses(int sector)
	{
		return GameData.Encounters.Encounters
			.Where(data => data.Type == NodeType.Boss && Sectors.Get(data.FirstRow) == sector)
			.Select(data => data.EncounterId)
			.ToArray();
	}

	private static int[] PickBosses(Random random)
	{
		return Enumerable.Range(0, Sectors.Count)
			.Select(GetBosses)
			.Select(options => options[random.Next(options.Length)])
			.ToArray();
	}

	private RunMap CreateArena(Random random, int round)
	{
		int[] bosses = round < _bosses.Length
			? new[] { _bosses[round] }
			: Enumerable.Range(0, Sectors.Count)
				.SelectMany(GetBosses)
				.Where(boss => boss != BossId)
				.ToArray();

		return RunMap.GenerateArena(
			random,
			round,
			bosses[random.Next(bosses.Length)],
			Map?.LayoutId ?? None,
			_seenEncounters
		);
	}

	private int GetOtherBoss(int sector)
	{
		return GetBosses(sector).Where(boss => boss != _bosses[sector]).DefaultIfEmpty(_bosses[sector]).First();
	}

	public bool KnowsBoss => _memories.Contains((int)EventMemory.BossPlans);
	public bool HasMechanic => _mechanicStops > 0;

	public bool IsFighter(long playerId) => _fighters.Contains(playerId);

	// The one who fights alone has lost their ship, or is gone
	public bool IsDuelLost =>
		DuelistId != 0 && !(Players.TryGetValue(DuelistId, out PlayerState duelist) && duelist.HasShip);

	// The event ends in a fight
	public bool EventStartsFight { get; private set; }

	// The party can jump over one row of the map
	public bool CanSkipRow { get; private set; }

	// Credits that everyone got for the last fight
	public int EarnedCredits { get; private set; }

	// Whether the run ended with a victory
	public bool IsWon { get; set; }

	// So that nothing repeats before everything has been seen
	private readonly HashSet<int> _seenEncounters = new();
	private readonly HashSet<int> _seenEvents = new();

	// Index of the node the party is on
	public int Position => Visited.Count > 0 ? Visited[^1] : None;

	public MapNode CurrentNode => Map.Nodes.GetValueOrDefault(Position);

	// How far the party is over all sectors, counted from 0, see RunMap for the difference
	public int Stop => Map.GetStop(CurrentNode);
	public int Depth => Map.GetDepth(CurrentNode);
	public float Hardness => Map.GetHardness(CurrentNode);

	public static RunState Create(
		IEnumerable<LobbyManager.PlayerInfo> party,
		Difficulty difficulty,
		int level = 0,
		FactionLevels unlocks = default,
		RunMode mode = RunMode.Run,
		int dailyDate = 0)
	{
		var random = new Random();
		var state = new RunState
		{
			_bosses = PickBosses(dailyDate > 0
				? DailyRun.CreateRandom(dailyDate, (int)SeedUse.Bosses)
				: random),
			DailyDate = dailyDate,
			Difficulty = difficulty,
			Level = level,
			Unlocks = unlocks,
			IsInvasion = mode == RunMode.Invasion,
			RunId = random.Next(1, int.MaxValue)
		};

		state.Map = mode == RunMode.Arena ? state.CreateArena(random, 0) : state.CreateMap(random, 0);

		if (mode != RunMode.Arena)
		{
			state._clueStops = PickClueStops(dailyDate > 0
				? DailyRun.CreateRandom(dailyDate, (int)SeedUse.Clues)
				: random);
		}

		foreach (LobbyManager.PlayerInfo player in party)
		{
			PlayerState created = state.CreatePlayer(player);

			created.Hull = created.MaxHull * state.Rules.StartingHull / 100;
			state.Players[player.Id] = created;
		}

		return state;
	}

	private RunMap CreateMap(Random random, int sector)
	{
		return IsDaily ? RunMap.GenerateDaily(DailyDate, sector) : RunMap.Generate(random, sector);
	}

	private PlayerState CreatePlayer(LobbyManager.PlayerInfo player)
	{
		int maxHull = GameData.GetShip(player.ShipId).MaxHull + Unlocks.ExtraHull;

		var state = new PlayerState
		{
			Name = player.Name,
			ShipId = player.ShipId,
			Hull = maxHull,
			MaxHull = maxHull,
			ExtraArmor = Unlocks.ExtraArmor,
			Credits = IsArena ? 0 : GetCreditsLeft(player.Weapons.Values)
		};

		// An arena has no loadout. Everybody starts with the same small weapons and a package.
		if (IsArena)
		{
			for (int i = 0; i < StartingWeapons; i++)
				AddItem(state, StartingWeaponId);
		}
		else
		{
			state.Equipped = new Dictionary<int, int>(player.Weapons);
		}

		state.Equipped.TryAdd(GameData.ShieldMount, StartingShieldId);
		AddBuiltIns(state);
		FitWeapons(state);
		state.Armor = GameData.GetShip(player.ShipId).StartingArmor + GetPlating(state) + state.ExtraArmor;
		return state;
	}

	// For a saved run. Players get new IDs every time they connect, so they
	// are recognized by their name.
	public void Rejoin(IEnumerable<LobbyManager.PlayerInfo> party)
	{
		var saved = Players.Values.Concat(_away.Select(away => away.Player)).ToList();
		var joined = new Dictionary<long, PlayerState>();
		var strangers = new List<LobbyManager.PlayerInfo>();

		foreach (LobbyManager.PlayerInfo player in party)
		{
			PlayerState state = saved.Find(old => old.Name == player.Name);

			if (state == null)
			{
				strangers.Add(player);
				continue;
			}

			saved.Remove(state);
			joined[player.Id] = state;
		}

		// Somebody with another name takes over a ship that nobody claimed
		foreach (LobbyManager.PlayerInfo player in strangers)
		{
			PlayerState state = saved.MaxBy(old => old.Hull) ?? CreatePlayer(player);

			saved.Remove(state);
			state.Name = player.Name;
			joined[player.Id] = state;
		}

		Players = joined;

		// Nobody knows any more where the rocks were
		Places.Clear();

		// They can still come later
		_away.Clear();
		_away.AddRange(saved.Select(state => new AwayPlayer { Player = state }));
	}

	// =========================
	// LEAVING AND COMING BACK
	// =========================

	public IEnumerable<string> AwayNames => _away.Select(away => away.Player.Name);

	// Null when nobody with that name is missing. Without a name it can only be the one
	// who is.
	public string FindAway(string name)
	{
		return name == "" && _away.Count == 1
			? _away[0].Player.Name
			: AwayNames.FirstOrDefault(other => other == name);
	}

	// Somebody has left the current fight with a ship that wasn't destroyed
	public bool HasLostConnection => _away.Any(away => away.Room == _room && away.Player.HasShip);

	// False when this player isn't here
	public bool SetAway(long playerId, bool wasReady, int? vote, bool isFight)
	{
		if (!Players.Remove(playerId, out PlayerState player))
			return false;

		// The others lose it at the end of the fight
		if (isFight && !player.HasShip && !IsArena)
			LoseEverything(player);

		_away.Add(new AwayPlayer
		{
			Player = player,
			Id = playerId,
			Room = _room,
			Vote = vote,
			WasReady = wasReady
		});
		return true;
	}

	// The name has to be one from FindAway. Whoever is still at the same stop keeps what
	// they have done there. At another one they can choose like everybody else.
	public (int? Vote, bool IsDone) Return(long playerId, string name, bool isStop)
	{
		AwayPlayer away = _away.First(other => other.Player.Name == name);
		PlayerState player = away.Player;

		_away.Remove(away);
		Players[playerId] = player;

		if (away.Room == _room)
		{
			// Every connection has a new ID
			if (DuelistId == away.Id)
				DuelistId = playerId;

			return (away.Vote, away.WasReady);
		}

		player.Rewards.Clear();
		player.Packages.Clear();
		player.Market.Clear();
		player.ShipsForSale.Clear();
		player.MarketUpgrade = None;
		LeaveAugments(player);
		player.EventItem = None;
		player.IsFittingOut = false;

		if (isStop)
			_offer?.Invoke(player);

		return (null, false);
	}

	public void EnterRoom(bool isStop)
	{
		_room++;

		if (!isStop)
			_offer = null;
	}

	// Everyone who is here gets it now, and whoever comes back to this stop then
	private void OfferToAll(Action<PlayerState> offer)
	{
		_offer = offer;

		foreach (PlayerState player in Players.Values)
			offer(player);
	}

	// Credits left after buying these items. Negative when you can't.
	public static int GetCreditsLeft(IEnumerable<int> itemIds)
	{
		return StartingCredits - itemIds.Sum(id => GameData.GetItem(id)?.Price ?? 0);
	}

	public bool CanTravelTo(int index)
	{
		if (CurrentNode == null)
			return Map.Nodes.TryGetValue(index, out MapNode node) && node.Row == 0;

		return CurrentNode.Next.Contains(index) ||
			(CanSkipRow && CurrentNode.Next.Any(next => Map.Nodes[next].Next.Contains(index)));
	}

	// The screen of the current stop that this player can go back to from the map, null
	// when nothing is left there for them. Offers never change, so nobody gets new ones.
	public RunManager.Phase? FindOpenStop(long playerId)
	{
		if (IsArena || CurrentNode == null || !Players.TryGetValue(playerId, out PlayerState player))
			return null;

		if (CurrentNode.Type == NodeType.Shop)
			return RunManager.Phase.Market;

		// Everything else ends with the reward screen, also a fight that an event has started
		if (CurrentNode.Type != NodeType.Event || EventStartsFight)
		{
			return !player.HasShip || player.IsFittingOut || player.Rewards.Count > 0 || player.AugmentOffers.Count > 0
				? RunManager.Phase.Reward
				: null;
		}

		if (player.EventAugments.Count > 0)
			return RunManager.Phase.Event;

		return MarketPrices > 0f ? RunManager.Phase.Market : null;
	}

	public bool IsPartyDestroyed => Players.Values.All(player => !player.HasShip);

	// The methods below change the state, so only the host calls them.

	public void TravelTo(int index)
	{
		Visited.Add(index);
		CanSkipRow = false;
		EventStartsFight = false;
		EventThreat = 1f;
		DuelistId = 0;
		MarketPrices = 0f;

		// Only now, because until then they can go back to the shop from the map
		foreach (PlayerState player in Players.Values)
		{
			player.IsFittingOut = false;
			LeaveAugments(player);
		}

		if (_mechanicStops <= 0)
			return;

		_mechanicStops--;

		foreach (PlayerState player in Players.Values.Where(player => player.HasShip))
			player.Hull = Math.Min(player.Hull + player.MaxHull * MechanicPercent / 100, player.MaxHull);
	}

	// =========================
	// FIGHTS
	// =========================

	// Picks the fight for the current node
	// The first fight of somebody new is always the simplest one, but not in an arena.
	public void PickEncounter(Random random, bool isSimple = false)
	{
		bool isFirst = isSimple && Stop == 0 && !IsArena && !IsDaily;

		// Whoever has never flown before learns that alone, and a duel is between two
		AreInvadersOut = isFirst || DuelistId != 0;

		if (isFirst)
		{
			EncounterId = SimpleFight;
			_seenEncounters.Add(EncounterId);
			FindFighters();
			BadShip = null;
			Surprise = Condition = TwistKind.None;
			Goal = BonusGoal.None;
			PickLayout(random);
			return;
		}

		// The fights that events end in are normal ones
		NodeType type = CurrentNode.Type == NodeType.Event ? NodeType.Combat : CurrentNode.Type;

		if (CurrentNode.Type == NodeType.Boss)
		{
			EncounterId = BossId;
		}
		else if (CurrentNode.Type == NodeType.Event && _eventFight != None)
		{
			EncounterId = _eventFight;
		}

		// The map has shown it already
		else if (CurrentNode.EncounterId >= 0)
		{
			EncounterId = CurrentNode.EncounterId;
			_seenEncounters.Add(EncounterId);
		}
		else if (type == NodeType.Elite && CurrentNode.Hidden >= 0)
		{
			EncounterId = CurrentNode.Hidden;
			_seenEncounters.Add(EncounterId);
		}
		else
		{
			// In a daily run nothing may depend on what this party has seen, so there it is
			// just none of those on the map
			EncounterId = PickUnseen(
				RunMap.GetFights(type, Depth, random).Select(data => data.EncounterId),
				IsDaily ? Map.Nodes.Values.Select(node => node.EncounterId).ToHashSet() : _seenEncounters,
				random
			);
		}

		FindFighters();
		PickTwists(random);
		PickLayout(random);

		// The last one, because how many could be picked is different for every party
		PickBadShip(random);
	}

	// Conditions come more often on danger stops, where the map shows them.
	private void PickTwists(Random random)
	{
		EncounterData fight = GameData.GetEncounter(EncounterId);

		Surprise = Condition = TwistKind.None;
		Goal = BonusGoal.None;

		if (fight.Type != NodeType.Combat || DuelistId != 0)
			return;

		// There are no credits in an arena
		if (!IsArena)
			Goal = PickGoal(fight, random);

		if (CurrentNode.IsDanger)
			Condition = CurrentNode.Condition;
		else if (random.Next(100) < Rules.ConditionChance)
			Condition = PickTwist(Twists.Conditions, _lastCondition, fight, random);

		if ((Condition == TwistKind.None || Rules.CanHaveBoth) && random.Next(100) < Rules.SurpriseChance)
			Surprise = PickTwist(Twists.Surprises, _lastSurprise, fight, random);

		// Somebody from an earlier stop comes back
		if (fight.HasSurprises && _memories.Remove((int)EventMemory.Nemesis))
			Surprise = TwistKind.Nemesis;
		else if (fight.HasSurprises && _memories.Remove((int)EventMemory.Friend))
			Surprise = TwistKind.Friend;
		else if (fight.HasSurprises && _memories.Remove((int)EventMemory.Grudge))
			Surprise = TwistKind.Veteran;

		// In a daily run they can't depend on the way that the party took
		if (IsDaily)
			return;

		if (Condition != TwistKind.None)
			_lastCondition = Condition;

		if (Surprise != TwistKind.None)
			_lastSurprise = Surprise;
	}

	private TwistKind PickTwist(
		IEnumerable<Twists.Twist> all,
		TwistKind last,
		EncounterData fight,
		Random random)
	{
		TwistKind[] options = all
			.Where(twist => twist.Kind != last && twist.Fits(fight, Depth) && Map.FitsPlace(twist.Kind))
			.Select(twist => twist.Kind)
			.ToArray();

		return options.Length > 0 ? options[random.Next(options.Length)] : TwistKind.None;
	}

	private static BonusGoal PickGoal(EncounterData fight, Random random)
	{
		switch (fight.SceneName)
		{
			case "ConvoyEncounter.tscn":
				return BonusGoal.AllFreighters;

			case "SalvageEncounter.tscn":
				return BonusGoal.AllCrates;

			case "EscortEncounter.tscn" or "StrandedEncounter.tscn" or "StationEncounter.tscn":
				return BonusGoal.HealthyShip;
		}

		var options = new List<BonusGoal> { BonusGoal.NobodyHurt, BonusGoal.NobodyLow };

		if (fight.IsPlain)
			options.Add(BonusGoal.Fast);

		return options[random.Next(options.Count)];
	}

	private void FindFighters()
	{
		_fighters.Clear();

		foreach (var pair in Players)
		{
			if (pair.Value.HasShip && (DuelistId == 0 || DuelistId == pair.Key))
				_fighters.Add(pair.Key);
		}
	}

	private void PickLayout(Random random)
	{
		// The same for the whole round. Bosses have a place of their own.
		if (IsArena && CurrentNode.Type != NodeType.Boss)
		{
			LayoutId = Map.LayoutId;
			LayoutSeed = Map.LayoutSeed;
			return;
		}

		int lastLayout = LayoutId;

		LayoutId = None;
		LayoutSeed = random.Next();

		if (!GameData.GetEncounter(EncounterId).UsesLayouts)
			return;

		int[] options = GameData.Encounters.Layouts
			.Select(layout => layout.LayoutId)
			.Append(None)
			.Where(id => id != lastLayout || IsDaily)
			.Where(id => Condition != TwistKind.SolarFlare || RunMap.RockyLayouts.Contains(id))
			.ToArray();

		LayoutId = options[random.Next(options.Length)];
	}

	private static int PickUnseen(IEnumerable<int> all, HashSet<int> seen, Random random)
	{
		int[] options = all.ToArray();
		int[] unseen = options.Where(id => !seen.Contains(id)).ToArray();

		if (unseen.Length > 0)
			options = unseen;

		int picked = options[random.Next(options.Length)];
		seen.Add(picked);
		return picked;
	}

	// =========================
	// HULL
	// =========================

	// After the shield. Only hull leaves out the armor. True when this destroyed
	// the ship.
	public bool DamageShip(long playerId, float damage, DamageKind kind, bool onlyHull = false)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) || !player.HasShip)
			return false;

		if (!onlyHull)
		{
			float armor = Math.Max(player.Armor - player.ArmorWear, 0f);
			damage = DamageRules.Absorb(ref armor, damage, DamageRules.VersusArmor(kind));
			(player.Armor, player.ArmorWear) = RoundUp(armor);
		}

		float hull = player.Hull - player.HullWear - damage * DamageRules.VersusHull(kind);

		if (hull <= 0f && FindBulkheads(player) is int mountId)
		{
			// They are used up
			hull = player.MaxHull * SavedPart;
			player.Equipped.Remove(mountId);
			player.SavedBySlot = mountId - GameData.UtilityMount;
		}

		(player.Hull, player.HullWear) = RoundUp(Math.Max(hull, 0f));
		return !player.HasShip;
	}

	// The mount that they are on, null without any
	private static int? FindBulkheads(PlayerState player)
	{
		foreach (var pair in player.Equipped.OrderBy(pair => pair.Key))
		{
			if (GameData.GetItem(pair.Value) is UtilityData { Kind: UtilityKind.EmergencyBulkheads })
				return pair.Key;
		}

		return null;
	}

	// The utility slot of the bulkheads that have just saved the ship, null when they
	// haven't. Only once for every time.
	public int? TakeRescue(long playerId)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) || player.SavedBySlot == None)
			return null;

		int slot = player.SavedBySlot;

		player.SavedBySlot = None;
		return slot;
	}

	// From a repair kit
	public void AddArmor(long playerId, int amount)
	{
		if (Players.TryGetValue(playerId, out PlayerState player) && player.HasShip)
			player.Armor = Math.Max(Math.Min(player.Armor + amount, GetMaxArmor(player)), player.Armor);
	}

	// Whole points, and how much less it really is. A tiny bit more than a whole
	// number only comes from calculating with fractions.
	private static (int Points, float Wear) RoundUp(float value)
	{
		int points = (int)Math.Ceiling(value - 0.001f);
		return (points, Math.Max(points - value, 0f));
	}

	public void AddDamage(long playerId, float damage)
	{
		if (Players.TryGetValue(playerId, out PlayerState player))
			player.DamageDealt += Math.Max(damage, 0f);
	}

	public void AddKill(long playerId)
	{
		if (Players.TryGetValue(playerId, out PlayerState player))
			player.EnemiesDestroyed++;
	}

	public void AddShotDown(long playerId)
	{
		if (Players.TryGetValue(playerId, out PlayerState player))
			player.ShotDown++;
	}

	public void AddBlocked(long playerId, float damage)
	{
		if (Players.TryGetValue(playerId, out PlayerState player))
			player.DamageBlocked += Math.Max(damage, 0f);
	}

	public void AddShieldGiven(long playerId, float amount)
	{
		if (Players.TryGetValue(playerId, out PlayerState player))
			player.ShieldGiven += Math.Max(amount, 0f);
	}

	// Can't bring back a destroyed ship.
	public void RepairShip(long playerId, float amount)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) || !player.HasShip)
			return;

		// Beams repair a part of a point with every pulse, so those have to add up
		(player.Hull, player.HullWear) =
			RoundUp(Math.Min(player.Hull - player.HullWear + amount, player.MaxHull));
	}

	// The hull and the armor that it had some seconds ago. Never less than now, or repairs
	// would be lost.
	public void TurnBack(long playerId, float hull, int armor)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) || !player.HasShip)
			return;

		if (hull > player.Hull - player.HullWear)
			(player.Hull, player.HullWear) = RoundUp(Math.Min(hull, player.MaxHull));

		player.Armor = Math.Max(player.Armor, armor);
	}

	// =========================
	// AMMO
	// =========================

	// Called with what is left in a gun after a fight.
	public void SetAmmo(long playerId, int mountId, int ammo)
	{
		if (Players.TryGetValue(playerId, out PlayerState player) &&
			player.Equipped.TryGetValue(mountId, out int itemId))
		{
			player.Equipped[mountId] = GameData.WithAmmo(itemId, ammo);
		}
	}

	public void RestoreAmmoAfterFight()
	{
		foreach (PlayerState player in Players.Values)
		{
			RestoreAmmo(player, Rules.FightAmmo);

			if (player.HasShip && HasSparePlates(player))
				player.Armor = Math.Max(Math.Min(player.Armor + SparePlates, GetMaxArmor(player)), player.Armor);
		}
	}

	// Also for the weapons in the storage
	private static void RestoreAmmo(PlayerState player, int percent)
	{
		int Restore(int itemId)
		{
			int more = (int)Math.Ceiling(GameData.GetMaxAmmo(itemId) * percent / 100.0);
			return GameData.WithAmmo(itemId, GameData.GetAmmo(itemId) + more);
		}

		foreach (int mountId in player.Equipped.Keys.ToArray())
			player.Equipped[mountId] = Restore(player.Equipped[mountId]);

		for (int i = 0; i < player.Storage.Count; i++)
			player.Storage[i] = Restore(player.Storage[i]);
	}

	private static void ChangeMaxHull(PlayerState player, int amount)
	{
		player.MaxHull = Math.Max(player.MaxHull + amount, 10);
		player.Hull = amount > 0
			? player.Hull + amount
			: Math.Min(player.Hull, player.MaxHull);
	}

	// =========================
	// REWARDS
	// =========================

	// Everyone gets the same credits, and whoever still has a ship also three
	// rewards to pick one from. Share is how much of the reward was earned,
	// from 0 to 1. A small reward is only a few more credits.
	public void GiveRewards(float share, bool isSmall, bool hasGoal, Random random)
	{
		bool isElite = CurrentNode.Type == NodeType.Elite;
		EarnedCredits = (int)((isElite ? 300 : 150) * share);

		if (CurrentNode.IsDanger)
			EarnedCredits *= DangerPay;

		EarnedBonus = hasGoal ? FightGoal.GetCredits(Goal) : 0;

		bool hasAugments = !isSmall && (isElite || CurrentNode.IsDanger);
		Random augments = CreateRandom(SeedUse.Augments);

		OfferToAll(player =>
		{
			player.Credits += EarnedCredits + EarnedBonus;

			// Also for whoever has lost their ship, because augments belong to the player
			if (hasAugments)
				OfferAugments(player, augments);

			if (!player.HasShip)
			{
				player.Rewards.Clear();
				return;
			}

			if (!isSmall)
			{
				OfferRewards(player, isElite, random);
				return;
			}

			player.Rewards.Clear();
			player.Rewards.Add(new Reward(RewardKind.Credits, SmallReward));
		});
	}

	// How much more danger stops pay
	private const int DangerPay = 2;

	// During a fight, for everyone
	public void GiveCredits(int credits)
	{
		foreach (PlayerState player in Players.Values)
			player.Credits += credits;
	}

	// After a fight that earned nothing
	public void ClearRewards()
	{
		EarnedCredits = EarnedBonus = 0;
		OfferToAll(player =>
		{
			player.Rewards.Clear();
			player.AugmentOffers.Clear();
		});
	}

	// As many as fit on one page of the reward screen
	private const int RewardCount = 6;

	private void OfferRewards(PlayerState player, bool isElite, Random random)
	{
		// First, because what comes after it doesn't always roll the same number of times
		var others = new[]
		{
			new Reward(RewardKind.Credits, isElite ? 500 : 300),
			new Reward(RewardKind.MaxHull, isElite ? 20 : 10)
		};

		random.Shuffle(others);
		player.Rewards.Clear();
		player.Rewards.Add(new Reward(
			RewardKind.Item,
			WithUpgrades(player, PickItem(player, random, isElite ? EliteRowsAhead : 0).ItemId)
		));

		// Always one of them, because it also brings ammo
		player.Rewards.Add(CreateRepair(player));

		// Not those that they can pick for free before this
		AddAugmentRewards(player, random, AugmentRules.Rewards, player.AugmentOffers.ToArray());

		if (isElite && !player.HasLargeMount && GameData.GetLockedMount(player.ShipId) != null)
			player.Rewards.Add(new Reward(RewardKind.LargeMount, 0));

		player.Rewards.AddRange(others.Take(RewardCount - player.Rewards.Count));
	}

	private static void AddAugmentRewards(PlayerState player, Random random, int count, params Augment[] others)
	{
		player.Rewards.AddRange(DrawAugments(player, random, count, others)
			.Select(augment => new Reward(RewardKind.Augment, (int)augment)));
	}

	private Reward CreateRepair(PlayerState player)
	{
		return new Reward(RewardKind.Repair, player.MaxHull * Rules.RepairPart / 100);
	}

	// =========================
	// UPGRADES
	// =========================

	private static int GetBits(PlayerState player, int itemId) => player.Upgrades.GetValueOrDefault(itemId);

	private static int GetPlainId(int itemId) => GameData.GetItem(itemId).ItemId;

	// The ID of a utility item with the upgrade that its owner has for it. Weapons get theirs
	// from their mount, see FitAugments.
	private static int WithUpgrades(PlayerState player, int itemId)
	{
		ItemData item = GameData.GetItem(itemId);

		return item is UtilityData
			? GameData.AtLevel(itemId, GetBits(player, item.ItemId))
			: itemId;
	}

	// The utility items of somebody that can still get better, in a random order with rare
	// ones later. Every kind is only there once.
	private static UtilityData[] FindUpgradable(PlayerState player, Random random)
	{
		return Rarities.Shuffle(
			player.Equipped.Values
				.Concat(player.Storage)
				.Select(GameData.GetItem)
				.OfType<UtilityData>()
				.Distinct()
				.Where(item => GetBits(player, item.ItemId) == 0),
			random
		);
	}

	// The two that somebody can choose from
	private static void PrepareOffer(PlayerState player, int itemId)
	{
		player.UpgradeOffers[itemId] = 10;
	}

	// Which of its options they are, counted from 0
	public static (int First, int Second) GetOffer(PlayerState player, int itemId)
	{
		int offer = player.UpgradeOffers.GetValueOrDefault(itemId, 10);
		return (offer % 10, offer / 10);
	}

	// Choice is 0 or 1. False when that item isn't offered.
	private static bool TryUpgrade(PlayerState player, int itemId, int choice)
	{
		if (!player.UpgradeOffers.ContainsKey(itemId) || choice is < 0 or > 1)
			return false;

		var (first, second) = GetOffer(player, itemId);

		AddUpgrade(player, itemId, choice == 0 ? first : second);
		return true;
	}

	private static void AddUpgrade(PlayerState player, int itemId, int place)
	{
		player.Upgrades[itemId] = GetBits(player, itemId) | (1 << place);
		player.UpgradeOffers.Remove(itemId);

		// Everything that they have of it gets better at once
		foreach (int mountId in player.Equipped.Keys.ToArray())
			player.Equipped[mountId] = WithUpgrades(player, player.Equipped[mountId]);

		for (int i = 0; i < player.Storage.Count; i++)
			player.Storage[i] = WithUpgrades(player, player.Storage[i]);

		for (int i = 0; i < player.Market.Count; i++)
			player.Market[i] = player.Market[i] with { ItemId = WithUpgrades(player, player.Market[i].ItemId) };

		FitWeapons(player);
	}

	// Somebody finds an item that is better than normal: a weapon with as many augments, a
	// utility item with an upgrade, and everything else at that level
	private static void GiveBetterItem(PlayerState player, ItemData item, int level, Random random)
	{
		int itemId = item is WeaponData or UtilityData ? item.ItemId : GameData.AtLevel(item.ItemId, level);

		if (item is UtilityData && level > 0 && GetBits(player, item.ItemId) == 0)
			AddUpgrade(player, item.ItemId, random.Next(2));

		int? mountId = AddItem(player, itemId);

		player.EventItem = WithUpgrades(player, itemId);
		player.EventItemAugments.Clear();

		if (item is not WeaponData weapon)
			return;

		foreach (Augment augment in global::Augments.Shuffle(random).Where(augment => global::Augments.Fits(augment, weapon)).Take(level))
		{
			// The ones of the weapon that was there before could still fill the slots
			AddAugment(player, augment, mountId is int place ? ToMount(place) : ToStorage);
			player.EventItemAugments.Add(augment);
		}
	}

	// Weapons come up more often, because a ship has room for more of them.
	// Rows ahead is how much earlier than normal they can be.
	private ItemData PickItem(PlayerState player, Random random, int rowsAhead = 0)
	{
		bool isWeapon = random.Next(100) < 60;

		IEnumerable<ItemData> options = GetItemsFor(player, rowsAhead)
			.Where(item => item is WeaponData == isWeapon);

		return Rarities.Shuffle(options, random)[0];
	}

	// Each player either repairs, takes an augment or upgrades any of their utility items
	public void OfferRepairs(Random random)
	{
		EarnedCredits = EarnedBonus = 0;

		OfferToAll(player =>
		{
			player.Rewards.Clear();

			if (!player.HasShip)
				return;

			player.Rewards.Add(CreateRepair(player));

			AddAugmentRewards(player, random, AugmentRules.AtStations);

			foreach (UtilityData item in FindUpgradable(player, random))
			{
				PrepareOffer(player, item.ItemId);
				player.Rewards.Add(new Reward(RewardKind.Upgrade, item.ItemId));
			}
		});
	}

	// Each player picks one of three free items.
	public void OfferSalvage(Random random)
	{
		EarnedCredits = EarnedBonus = 0;

		OfferToAll(player =>
		{
			player.Rewards.Clear();

			if (!player.HasShip)
				return;

			ItemData[] items = Rarities.Shuffle(GetItemsFor(player), random);

			player.Rewards.AddRange(
				items.Take(SalvageItems)
					.Select(item => new Reward(RewardKind.Item, WithUpgrades(player, item.ItemId)))
			);
		});
	}

	// Where an item from a reward goes. It is sent as the choice, and 0 leaves it to the host.
	public const int ToStorage = -1;

	public static int ToMount(int mountId) => mountId + 1;

	// False when the player has nothing like that to pick. Choice is which of the two
	// upgrades, 0 or 1, and for items and augments where they go.
	public bool TryPickReward(long playerId, int index, int choice)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			index < 0 ||
			index >= player.Rewards.Count)
		{
			return false;
		}

		Reward reward = player.Rewards[index];

		if (reward.Kind == RewardKind.Augment && IsRefused(player, choice))
			return false;

		player.Rewards.Clear();

		switch (reward.Kind)
		{
			case RewardKind.Item:
				AddItem(player, reward.Value, choice);
				break;

			case RewardKind.Repair:
				RepairShip(playerId, reward.Value);
				RestoreAmmo(player, Rules.RepairPart);
				break;

			case RewardKind.Credits:
				player.Credits += reward.Value;
				break;

			case RewardKind.MaxHull:
				ChangeMaxHull(player, reward.Value);
				break;

			case RewardKind.LargeMount:
				player.HasLargeMount = true;
				break;

			case RewardKind.Upgrade:
				return TryUpgrade(player, reward.Value, choice);

			case RewardKind.Augment:
				GiveAugment(player, (Augment)reward.Value, choice);
				break;
		}

		return true;
	}

	// =========================
	// EVENTS
	// =========================

	public void StartEvent(Random random)
	{
		EventId = CurrentNode.Hidden >= 0
			? CurrentNode.Hidden
			: PickUnseen(GameData.Events.Events.Select(data => data.EventId), _seenEvents, random);
		EventChoice = None;
		EventPage = 0;
		EventNote = "";
		EventFailed = false;
		_eventFight = None;

		_hasEventAugment = random.NextDouble() < EventAugmentChance;

		foreach (PlayerState player in Players.Values)
		{
			player.EventItem = None;
			player.EventAugments.Clear();
		}
	}

	// Whether an augment comes on top of what this event does. Only known on
	// the host before it is decided.
	private bool _hasEventAugment;

	private void OfferEventAugments(Random random)
	{
		foreach (PlayerState player in Players.Values.Where(player => player.HasShip))
			player.EventAugments = DrawAugments(player, random, AugmentRules.InEvents);
	}

	// Events are only about those who still have a ship.
	public static bool CanAfford(PlayerState player, EventChoiceData choice)
	{
		return !player.HasShip || player.Credits + choice.Credits >= 0;
	}

	// Why this can't be chosen, null when it can. Player is the one who goes, for
	// choices that are only for one.
	public string FindProblem(EventChoiceData choice, long playerId)
	{
		string[] poor = Players.Values
			.Where(player => !CanAfford(player, choice))
			.Select(player => player.Name)
			.ToArray();

		if (poor.Length > 0)
			return Words.T($"Not enough credits: {string.Join(", ", poor):raw}");

		if (choice.NeedsItems.Length > 0 && !Players.Values.Any(player =>
			player.HasShip &&
			player.Equipped.Values.Any(item => choice.NeedsItems.Contains(GameData.GetItem(item).ItemId))))
		{
			return Words.T($"Nobody has {choice.NeedName}");
		}

		if (choice.ForOnePlayer && !(Players.TryGetValue(playerId, out PlayerState picked) && picked.HasShip))
			return "Nobody can go";

		return null;
	}

	// False when the choice doesn't exist or isn't possible.
	public bool CanChoose(int index, long playerId)
	{
		var choices = GameData.GetEvent(EventId).GetChoices(EventPage);

		return !IsEventDecided && index >= 0 && index < choices.Count && FindProblem(choices[index], playerId) == null;
	}

	public bool TryChoose(int index, long playerId, Random random)
	{
		if (!CanChoose(index, playerId))
			return false;

		EventChoiceData choice = GameData.GetEvent(EventId).GetChoices(EventPage)[index];

		// The price has to be paid either way
		EventFailed = choice.Fails != null && random.NextDouble() < choice.FailChance;

		if (EventFailed)
			choice = choice.Fails;

		EventStartsFight = random.NextDouble() < choice.FightChance;
		EventNote = EventStartsFight ? choice.FightResult : choice.Result;

		if (EventStartsFight)
		{
			// An ambush instead of everything else
			EventChoice = index;
			_eventFight = choice.FightId;
			EventThreat = choice.FightThreat;

			// When the fight is certain, the money was the reason for it
			if (choice.FightChance >= 1f)
			{
				foreach (PlayerState player in Players.Values.Where(player => player.HasShip))
					player.Credits = Math.Max(player.Credits + choice.Credits, 0);
			}

			DuelistId = choice.IsDuel ? playerId : 0;
			Remember(choice.Remembers);
			return true;
		}

		CanSkipRow |= choice.SkipsRow;
		MarketPrices = choice.MarketPrices;
		Remember(choice.Remembers);

		foreach (var pair in Players.Where(pair =>
			pair.Value.HasShip && (!choice.ForOnePlayer || pair.Key == playerId)))
		{
			ApplyChoice(pair.Value, choice, random);
		}

		if (choice.NextPage > 0)
			EventPage = choice.NextPage;
		else
			EventChoice = index;

		if (IsEventDecided && _hasEventAugment)
			OfferEventAugments(random);

		return true;
	}

	private void Remember(EventMemory memory)
	{
		if (memory == EventMemory.Mechanic)
			_mechanicStops = MechanicStops;
		else if (memory != EventMemory.None)
			_memories.Add((int)memory);
	}

	private void ApplyChoice(PlayerState player, EventChoiceData choice, Random random)
	{
		player.Credits = Math.Max(player.Credits + choice.Credits, 0);
		player.FireRateBonus += choice.FireRatePercent;

		if (choice.MaxHull != 0)
			ChangeMaxHull(player, choice.MaxHull);

		// Events can hurt a ship but not destroy it
		int change = player.MaxHull * choice.HullPercent / 100;
		player.Hull = Math.Clamp(player.Hull + change, 1, player.MaxHull);

		if (choice.AmmoPercent != 0)
			RestoreAmmo(player, choice.AmmoPercent);

		if (!choice.GivesItem)
			return;

		GiveBetterItem(player, PickItem(player, random), choice.ItemLevel, random);
	}

	// What the winner of a duel gets on top
	public void GiveDuelPrize(Random random)
	{
		if (!Players.TryGetValue(DuelistId, out PlayerState player))
			return;

		GiveBetterItem(player, PickItem(player, random), 1, random);
	}

	public void EndDuel() => DuelistId = 0;

	// What hurt the Nemesis the most, see there
	public DamageKind NemesisKind { get; private set; }

	public void RememberNemesis(DamageKind kind)
	{
		NemesisKind = kind;
		_memories.Add((int)EventMemory.Nemesis);
	}

	// With two bosses the party gets a moment to breathe. Nobody gets a ship back.
	private const int BetweenBosses = 50;

	public void GoToNextBoss()
	{
		BossesBeaten++;

		foreach (PlayerState player in Players.Values)
		{
			RestoreAmmo(player, BetweenBosses);

			if (player.HasShip)
				player.Hull = Math.Min(player.Hull + player.MaxHull * BetweenBosses / 100, player.MaxHull);
		}
	}

	// =========================
	// THE NEXT SECTOR
	// =========================

	private const int BossRewards = 3;

	// A new map, and everything is repaired. Destroyed ships stay destroyed.
	public void EnterNextSector(Random random)
	{
		int next = Sector + 1;

		Map = CreateMap(random, next);
		Visited.Clear();
		BossesBeaten = 0;
		EarnedBonus = 0;
		CanSkipRow = false;
		_memories.Remove((int)EventMemory.BossPlans);

		EarnedCredits = BossCredits;

		Random augments = CreateRandom(SeedUse.Augments);

		OfferToAll(player =>
		{
			player.Credits += BossCredits;
			player.Rewards.Clear();
			OfferAugments(player, augments);

			if (!player.HasShip)
				return;

			player.Hull = player.MaxHull;
			player.HullWear = 0f;
			RestoreAmmo(player, 100);

			// Only the best, and less rare ones when there aren't enough of those
			player.Rewards.AddRange(Rarities.Shuffle(GetItemsFor(player), random)
				.OrderByDescending(item => item.Rarity)
				.Take(BossRewards)
				.Select(item => new Reward(RewardKind.Item, WithUpgrades(player, item.ItemId))));
		});
	}

	private const int BossCredits = 400;

	// =========================
	// MARKET
	// =========================

	// Everyone gets their own items, always at the normal prices. Part is for the markets
	// of events that are cheaper.
	public void OpenMarkets(Random random, float part = 1f)
	{
		_marketPart = part;

		Random augments = CreateRandom(SeedUse.MarketAugments);

		OfferToAll(player =>
		{
			player.LastShip = ShipCopy.Take(player, false);
			player.IsFittingOut = false;
			player.MarketGift = player.HasSeenMarket ? 0 : Unlocks.MarketCredits;
			player.HasSeenMarket = true;
			player.Credits += player.MarketGift;
			OfferMarketAugments(player, augments);
			OpenMarket(player, random);
		});
	}

	private void OpenMarket(PlayerState player, Random random)
	{
		player.Market.Clear();

		ItemData[] items = Rarities.Shuffle(GetItemsFor(player), random);

		OfferShips(player, random);

		// Its rolls depend on what the player has, so everything else is rolled before
		OfferUpgrade(player, random);

		// Always a small weapon, because ships have many mounts for them, and a bigger
		// one. An offer can be bought again and again.
		WeaponData[] small = items.OfType<WeaponData>()
			.OrderBy(weapon => weapon.SlotType == SlotType.Small ? 0 : 1)
			.Take(1)
			.ToArray();
		IEnumerable<ItemData> weapons = small.Concat(items.OfType<WeaponData>()
			.Except(small)
			.OrderBy(weapon => weapon.SlotType == SlotType.Small ? 1 : 0)
			.Take(MarketWeapons - 1));

		ItemData[] always = weapons
			.Concat(items.OfType<UtilityData>().Take(MarketUtilities))
			.ToArray();

		// When there aren't enough of one kind, others take their place
		int left = MarketWeapons + MarketUtilities + MarketRandom - always.Length -
			(player.MarketUpgrade != None ? 1 : 0) -
			player.MarketAugments.Count;
		IEnumerable<ItemData> offers = always.Concat(items.Except(always).Take(left));

		foreach (ItemData item in offers)
		{
			player.Market.Add(new MarketOffer(WithUpgrades(player, item.ItemId), PickPrice(item)));
		}
	}

	private float _marketPart = 1f;

	// Never less than what selling it gives, or players could buy and sell for profit in
	// cheap markets
	private int PickPrice(ItemData item) =>
		Math.Max((int)(item.Price * _marketPart), GetSellPrice(item));

	// Those that can't be had any other way, and not the kind the player has
	private void OfferShips(PlayerState player, Random random)
	{
		ShipData[] ships = GameData.Ships.Ships
			.Where(ship => !ship.IsStarter && ship.ShipId != player.ShipId && IsAvailable(ship))
			.ToArray();

		random.Shuffle(ships);
		player.ShipsForSale = ships.Take(MarketShips).Select(ship => ship.ShipId).ToList();
	}

	// The old one is a part of the payment. The same everywhere, without the prices of the
	// market. Never less than what selling the weapons on it gives.
	public static int GetShipPrice(PlayerState player, ShipData ship)
	{
		return Math.Max(
			ship.Price - GameData.GetShip(player.ShipId).Price,
			ship.ComesWith.Sum(itemId => GetSellPrice(GameData.GetItem(itemId)))
		);
	}

	// For something of their own, instead of one of the random items
	private void OfferUpgrade(PlayerState player, Random random)
	{
		player.MarketUpgrade = None;

		if (random.NextDouble() >= UpgradeChance || FindUpgradable(player, random).FirstOrDefault() is not { } item)
			return;

		PrepareOffer(player, item.ItemId);
		player.MarketUpgrade = item.ItemId;
		player.MarketUpgradePrice =
			(int)(item.Price * UpgradePrice * _marketPart) / 10 * 10;
	}

	// False when there is none or the player can't pay
	public bool TryBuyUpgrade(long playerId, int choice)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			player.MarketUpgrade == None ||
			player.Credits < player.MarketUpgradePrice ||
			!TryUpgrade(player, player.MarketUpgrade, choice))
		{
			return false;
		}

		player.Credits -= player.MarketUpgradePrice;
		player.MarketUpgrade = None;
		return true;
	}

	// False when the player can't buy this, and then nothing changes.
	public bool TryBuy(long playerId, int offerIndex)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			!player.HasShip ||
			offerIndex < 0 ||
			offerIndex >= player.Market.Count)
		{
			return false;
		}

		MarketOffer offer = player.Market[offerIndex];

		if (player.Credits < offer.Price)
			return false;

		player.Credits -= offer.Price;
		AddItem(player, offer.ItemId);
		return true;
	}

	// Markets sell one to everybody, and everything they own moves to it. Whoever has lost
	// theirs can always get a new starter, also after a fight. False when it isn't for sale
	// or the player can't pay. WithItems is for those who want back what was on the lost one.
	public bool TryBuyShip(long playerId, int shipId, bool isMarket, bool withItems, Random random)
	{
		ShipData ship = GameData.GetShip(shipId);

		if (ship == null ||
			!Players.TryGetValue(playerId, out PlayerState player))
		{
			return false;
		}

		if (!player.HasShip)
			return TryReplaceShip(player, ship, withItems, random);

		if (!isMarket || !player.ShipsForSale.Contains(shipId) || player.Credits < GetShipPrice(player, ship))
			return false;

		player.Credits -= GetShipPrice(player, ship);
		player.ShipsForSale.Remove(shipId);
		MoveToShip(player, ship);
		return true;
	}

	// With everything that they own, and the new one is whole
	private static void MoveToShip(PlayerState player, ShipData ship)
	{
		player.MaxHull += ship.MaxHull - GameData.GetShip(player.ShipId).MaxHull;
		player.ShipId = ship.ShipId;
		player.Hull = player.MaxHull;
		player.HullWear = 0f;
		MoveEquipment(player);

		foreach (int itemId in ship.ComesWith)
			AddItem(player, itemId);

		// The armor of the old ship comes along
		player.Armor = Math.Max(Math.Min(player.Armor, GetMaxArmor(player)), ship.StartingArmor + player.ExtraArmor);
		player.ArmorWear = 0f;
	}

	// What a new ship costs with everything that was on the lost one. The credits that come
	// with an empty one are a part of the payment, so this is below 0 when there was little on
	// it, and then the player gets the rest.
	public static int GetRestoredPrice(PlayerState player, ShipData ship)
	{
		return ship.Price + player.Wreck.Values.Sum(itemId => GameData.GetItem(itemId).Price) - NewShipCredits;
	}

	// How many of those items have a mount on the new ship. The others go into the storage.
	public static int CountRestored(PlayerState player, ShipData ship)
	{
		SlotType[] mounts = GetMounts(ship.ShipId, player.HasLargeMount).Values.ToArray();

		return player.Wreck.Values
			.GroupBy(itemId => GameData.GetItem(itemId).SlotType)
			.Sum(items => Math.Min(items.Count(), mounts.Count(type => type == items.Key)));
	}

	// Somebody has lost theirs. The new one is always a starter, and comes with a shop. It is
	// either empty and comes with credits, or has everything that was on the old one. Upgrades
	// and an opened large mount stay, because they belong to the player.
	private bool TryReplaceShip(PlayerState player, ShipData ship, bool withItems, Random random)
	{
		// Before the price, because it writes down what was on the wreck
		LoseEverything(player);

		if (!ship.IsStarter || (withItems && player.Wreck.Count == 0))
			return false;

		int price = withItems ? GetRestoredPrice(player, ship) : ship.Price;

		if (player.Credits < price)
			return false;

		player.Credits -= withItems ? price : price - NewShipCredits;
		player.ShipId = ship.ShipId;
		player.MaxHull = ship.MaxHull + Unlocks.ExtraHull;
		player.Hull = player.MaxHull;
		player.HullWear = 0f;
		player.Armor = ship.StartingArmor + player.ExtraArmor;
		player.ArmorWear = 0f;

		if (withItems)
			RestoreWreck(player);

		player.Wreck.Clear();
		player.WreckAugments.Clear();
		player.Equipped.TryAdd(GameData.ShieldMount, StartingShieldId);
		AddBuiltIns(player);

		player.IsFittingOut = true;
		player.Rewards.Clear();
		player.ShipsForSale.Clear();
		player.MarketUpgrade = None;
		player.MarketAugments.Clear();
		player.Market.Clear();

		foreach (ItemData item in StartingOffers.Pick(random, ship.ShipId, false, Unlocks))
		{
			if (item is not EngineData)
				player.Market.Add(new MarketOffer(WithUpgrades(player, item.ItemId), item.Price));
		}

		return true;
	}

	// Everything back to where it was, for a ship with nothing on it yet. What has no mount of
	// its own there goes to a free one, or into the storage.
	private static void RestoreWreck(PlayerState player)
	{
		var mounts = GetMounts(player);

		bool IsSame(int mountId, int itemId) =>
			mounts.TryGetValue(mountId, out SlotType type) && type == GameData.GetItem(itemId).SlotType;

		// Those with the same mount first, so that nothing else takes it
		foreach (var (oldMount, wreckId) in player.Wreck.OrderBy(pair => IsSame(pair.Key, pair.Value) ? 0 : 1).ToArray())
		{
			// A utility item can have been upgraded since then
			int itemId = WithUpgrades(player, wreckId);
			int? mountId = IsSame(oldMount, itemId) ? oldMount : FindFreeMount(player, GameData.GetItem(itemId));

			if (mountId is not int place)
			{
				player.Storage.Add(itemId);
				player.FullPlatings += IsPlating(itemId) ? 1 : 0;
				continue;
			}

			player.Equipped[place] = itemId;

			// They were in the storage since the ship was lost. Some can be thrown away by now.
			foreach (Augment augment in player.WreckAugments.GetValueOrDefault(oldMount, new List<Augment>()))
			{
				if (player.StoredAugments.Remove(augment))
					PutOn(player, place, augment);
			}
		}

		FitWeapons(player);

		// It was paid like new
		RestoreAmmo(player, 100);
		FillPlating(player);
	}

	// What was on a wreck is gone, unless its owner pays for it. An opened large mount stays,
	// like upgrades and augments.
	private static void LoseEverything(PlayerState player)
	{
		// Only once for every lost ship, because this is called again after every fight
		if (player.Wreck.Count == 0)
		{
			foreach (var (mountId, itemId) in player.Equipped)
			{
				// Every ship has these for free
				if (!IsBuiltIn(itemId) && GameData.GetItem(itemId).ItemId != StartingShieldId)
					player.Wreck[mountId] = WithoutAugments(itemId);
			}

			player.WreckAugments = player.Augments.ToDictionary(pair => pair.Key, pair => pair.Value.ToList());
		}

		StoreAllAugments(player);
		player.Equipped.Clear();
		player.Storage.Clear();
		player.FullPlatings = 0;
		player.FireRateBonus = 0;
	}

	// After every fight
	public void ClearWrecks()
	{
		foreach (PlayerState player in Players.Values.Where(player => !player.HasShip))
			LoseEverything(player);
	}

	// Whether somebody can buy and sell outside of a market
	public bool IsFittingOut(long playerId)
	{
		return Players.TryGetValue(playerId, out PlayerState player) && player.IsFittingOut;
	}

	// Another kind of ship has other mounts. What doesn't fit goes to a free
	// one, or into the storage.
	private static void MoveEquipment(PlayerState player)
	{
		// It stays with the old ship
		if (IsBuiltIn(player.Equipped.GetValueOrDefault(GameData.EngineMount, None)))
			player.Equipped.Remove(GameData.EngineMount);

		MoveWhatDoesNotFit(player);
		AddBuiltIns(player);
	}

	private static void MoveWhatDoesNotFit(PlayerState player)
	{
		var mounts = GetMounts(player);

		foreach (var pair in player.Equipped.ToArray())
		{
			ItemData item = GameData.GetItem(pair.Value);

			if (mounts.TryGetValue(pair.Key, out SlotType type) && type == item.SlotType)
				continue;

			player.Equipped.Remove(pair.Key);

			// Augments go with their weapon
			player.Augments.Remove(pair.Key, out List<Augment> augments);

			if (FindFreeMount(player, item) is int mountId)
			{
				player.Equipped[mountId] = pair.Value;

				if (augments != null)
					player.Augments[mountId] = augments;
			}
			else
			{
				player.Storage.Add(pair.Value);
				player.StoredAugments.AddRange(augments ?? new List<Augment>());
			}
		}

		FitWeapons(player);
	}

	// A ship without any other engine or reactor has the one it comes with
	private static void AddBuiltIns(PlayerState player)
	{
		player.Equipped.TryAdd(GameData.ReactorMount, GameData.BasicReactor);
		player.Equipped.TryAdd(
			GameData.EngineMount,
			GameData.GetShip(player.ShipId).EngineId
		);
	}

	// Part of the ship, so it can't be sold or stored. Another engine takes its
	// place, and it is back when that one is gone.
	public static bool IsBuiltIn(int itemId)
	{
		return GameData.GetItem(itemId) is EngineData { ComesWithShip: true } or ReactorData { CanBeFound: false };
	}

	// False when there is nothing to send or nobody to send it to.
	public bool TrySendCredits(long fromId, long toId)
	{
		if (fromId == toId ||
			!Players.TryGetValue(fromId, out PlayerState from) ||
			!Players.TryGetValue(toId, out PlayerState to) ||
			from.Credits <= 0)
		{
			return false;
		}

		int amount = Math.Min(from.Credits, SendAmount);

		from.Credits -= amount;
		to.Credits += amount;
		return true;
	}

	// Price of the next points of armor or hull, 0 when nothing is missing or
	// there is no ship.
	public static int GetArmorPrice(PlayerState player)
	{
		if (!player.HasShip)
			return 0;

		return Math.Min(GetMaxArmor(player) - player.Armor, ServiceAmount) * ArmorPointPrice;
	}

	public static int GetRepairPrice(PlayerState player)
	{
		if (!player.HasShip)
			return 0;

		return Math.Min(player.MaxHull - player.Hull, ServiceAmount) * HullPointPrice;
	}

	private const int ResupplyPrice = 100;

	// What filling up all weapons costs, also the stored ones. 0 when none is missing
	// anything or there is no ship.
	public static int GetResupplyPrice(PlayerState player)
	{
		bool isMissing = player.Equipped.Values
			.Concat(player.Storage)
			.Any(itemId => GameData.GetAmmo(itemId) < GameData.GetMaxAmmo(itemId));

		return player.HasShip && isMissing ? ResupplyPrice : 0;
	}

	// False when all are full or the player can't pay.
	public bool TryBuyResupply(long playerId)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player))
			return false;

		int price = GetResupplyPrice(player);

		if (price <= 0 || player.Credits < price)
			return false;

		player.Credits -= price;
		RestoreAmmo(player, 100);
		return true;
	}

	// What a market asks for opening the large mount, the same everywhere
	public const int LargeMountPrice = 400;

	// Whether the ship has a large mount that is still closed
	public static bool CanOpenLargeMount(PlayerState player)
	{
		return player.HasShip && !player.HasLargeMount && GameData.GetLockedMount(player.ShipId) != null;
	}

	// False when there is none or the player can't pay.
	public bool TryOpenLargeMount(long playerId)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			!CanOpenLargeMount(player) ||
			player.Credits < LargeMountPrice)
		{
			return false;
		}

		player.Credits -= LargeMountPrice;
		player.HasLargeMount = true;
		return true;
	}

	// False when the player has all of it or can't pay.
	public bool TryBuyArmor(long playerId)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player))
			return false;

		int price = GetArmorPrice(player);

		if (price <= 0 || player.Credits < price)
			return false;

		player.Credits -= price;
		player.Armor = Math.Min(player.Armor + ServiceAmount, GetMaxArmor(player));
		return true;
	}

	public bool TryBuyRepair(long playerId)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player))
			return false;

		int price = GetRepairPrice(player);

		if (price <= 0 || player.Credits < price)
			return false;

		player.Credits -= price;
		RepairShip(playerId, ServiceAmount);
		return true;
	}

	// False when there is nothing on that mount.
	public bool TrySell(long playerId, int mountId)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			!TryTakeOff(player, mountId, out int itemId))
		{
			return false;
		}

		player.Credits += GetSellPrice(GameData.GetItem(itemId));
		return true;
	}

	// False when there is no such item in the player's storage.
	public bool TrySellStored(long playerId, int itemId)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			!player.Storage.Remove(itemId))
		{
			return false;
		}

		player.FullPlatings = Math.Min(player.FullPlatings, player.Storage.Count(IsPlating));
		player.Credits += GetSellPrice(GameData.GetItem(itemId));
		return true;
	}

	public static int GetSellPrice(ItemData item)
	{
		return item.Price * SellPercent / 100;
	}

	// =========================
	// EQUIPMENT
	// =========================

	// Mount ID -> slot type, for everything this player can use.
	public static SortedDictionary<int, SlotType> GetMounts(PlayerState player)
	{
		return GetMounts(player.ShipId, player.HasLargeMount);
	}

	// The same for any ship, also one that the player doesn't have yet
	public static SortedDictionary<int, SlotType> GetMounts(int shipId, bool hasLargeMount)
	{
		var mounts = new SortedDictionary<int, SlotType>(GameData.GetMounts(shipId));

		if (hasLargeMount && GameData.GetLockedMount(shipId) is int mountId)
			mounts[mountId] = SlotType.Large;

		return mounts;
	}

	// Doesn't grow with the hull that rewards add.
	public static int GetMaxArmor(PlayerState player)
	{
		return (int)(GameData.GetShip(player.ShipId).MaxHull * ArmorPart) + GetPlating(player) + player.ExtraArmor;
	}

	// The armor that armor plating makes room for, 0 without it. Only the best
	// one counts.
	private static int GetPlating(PlayerState player)
	{
		float part = player.Equipped.Values
			.Where(IsPlating)
			.Select(itemId => GameData.GetUtilityOption(itemId) == UtilityOption.First ? ThickPlatingPart : PlatingPart)
			.DefaultIfEmpty(0f)
			.Max();

		return (int)(GameData.GetShip(player.ShipId).MaxHull * part);
	}

	private static bool HasSparePlates(PlayerState player)
	{
		return player.Equipped.Values.Any(itemId =>
			IsPlating(itemId) && GameData.GetUtilityOption(itemId) == UtilityOption.Second);
	}

	// Without its plating a ship can't hold all of its armor any more.
	private static void LimitArmor(PlayerState player)
	{
		player.Armor = Math.Min(player.Armor, GetMaxArmor(player));
	}

	// Everything that is unlocked, can be found or bought by now and fits the player's
	// ship
	private IEnumerable<ItemData> GetItemsFor(PlayerState player, int rowsAhead = 0)
	{
		var mounts = GetMounts(player);

		return GameData.Items.Where(item => IsAvailable(item, rowsAhead) && mounts.ContainsValue(item.SlotType));
	}

	// For any ship
	private bool IsAvailable(ItemData item, int rowsAhead = 0)
	{
		return item.CanBeFound &&
			Unlocks.Has(item) &&
			item.FirstRow <= Depth + rowsAhead &&
			(Players.Count > 1 || !item.NeedsTeammate);
	}

	private bool IsAvailable(ShipData ship) => Unlocks.Has(ship) && ship.FirstRow <= Depth;

	// Goes on the ship when there is a free mount. With only one mount of that
	// kind it replaces what is there, otherwise it goes into the storage. Unless the player
	// has said where they want it (ToMount, ToStorage). Returns its mount, null in the storage.
	private static int? AddItem(PlayerState player, int itemId, int choice = 0)
	{
		itemId = WithUpgrades(player, itemId);

		ItemData item = GameData.GetItem(itemId);

		int? mountId = GetFittingMounts(player, item).Contains(choice - 1)
			? choice - 1
			: FindFreeMount(player, item) ?? FindReplaced(player, item);

		if (mountId != null && choice != ToStorage)
		{
			Equip(player, itemId, mountId);

			// New plating comes with its armor. Not when it is equipped again,
			// or taking it off and on would be free armor.
			if (IsPlating(itemId))
				FillPlating(player);
		}
		else
		{
			mountId = null;
			player.Storage.Add(itemId);
			player.FullPlatings += IsPlating(itemId) ? 1 : 0;
		}

		FitWeapons(player);
		return mountId;
	}

	// Has to be called after every change of what is on the ship. Which augments its weapons
	// have, and how much ammo everything can hold, also what is stored. Only the best magazine
	// counts.
	private static void FitWeapons(PlayerState player)
	{
		FitAugments(player);

		float factor = player.Equipped.Values
			.Select(itemId => GameData.GetItem(itemId) is UtilityData { Kind: UtilityKind.ExtradimensionalMagazine } magazine
				? UtilityUpgrades.GetNumbers(magazine, GameData.GetUtilityOption(itemId)).Strength
				: 1f)
			.DefaultIfEmpty(1f)
			.Max();

		foreach (int mountId in player.Equipped.Keys.ToArray())
			player.Equipped[mountId] = GameData.WithMagazine(player.Equipped[mountId], factor);

		for (int i = 0; i < player.Storage.Count; i++)
			player.Storage[i] = GameData.WithMagazine(player.Storage[i], factor);
	}

	private static bool IsPlating(int itemId)
	{
		return GameData.GetItem(itemId) is UtilityData { Kind: UtilityKind.ArmorPlating };
	}

	private static void FillPlating(PlayerState player)
	{
		player.Armor += GetPlating(player);
		LimitArmor(player);
	}

	// The mount whose item a new one would replace, null when it wouldn't.
	public static int? FindReplaced(PlayerState player, ItemData item)
	{
		int[] fitting = GetFittingMounts(player, item);

		return fitting.Length == 1 && player.Equipped.ContainsKey(fitting[0])
			? fitting[0]
			: null;
	}

	// Without a mount it takes the first free one, or the first one that fits. What was
	// there goes into the storage.
	private static void Equip(PlayerState player, int itemId, int? wanted = null)
	{
		ItemData item = GameData.GetItem(itemId);
		int mountId = wanted ?? FindFreeMount(player, item) ?? GetFittingMounts(player, item)[0];

		if (player.Equipped.TryGetValue(mountId, out int oldItemId) && !IsBuiltIn(oldItemId))
			player.Storage.Add(oldItemId);

		player.Equipped[mountId] = itemId;
		LimitArmor(player);
		FitWeapons(player);
	}

	// False when there is nothing on that mount.
	public bool TryStore(long playerId, int mountId)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			!TryTakeOff(player, mountId, out int itemId))
		{
			return false;
		}

		player.Storage.Add(itemId);
		return true;
	}

	// False when there is nothing that can be taken off.
	private static bool TryTakeOff(PlayerState player, int mountId, out int itemId)
	{
		if (!player.Equipped.TryGetValue(mountId, out itemId) || IsBuiltIn(itemId))
			return false;

		itemId = WithoutAugments(itemId);
		player.Equipped.Remove(mountId);
		LimitArmor(player);
		AddBuiltIns(player);
		FitWeapons(player);
		return true;
	}

	// False when the item isn't in the storage or doesn't fit. Place is ToMount, or 0 when
	// the player hasn't said where.
	public bool TryEquip(long playerId, int itemId, int place = 0)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			!player.Storage.Contains(itemId) ||
			GetFittingMounts(player, GameData.GetItem(itemId)).Length == 0)
		{
			return false;
		}

		player.Storage.Remove(itemId);
		Equip(
			player,
			itemId,
			GetFittingMounts(player, GameData.GetItem(itemId)).Contains(place - 1) ? place - 1 : null
		);

		if (IsPlating(itemId) && player.FullPlatings > 0)
		{
			player.FullPlatings--;
			FillPlating(player);
		}

		return true;
	}

	// Where an item can be, other than on a mount
	public const int ItemStorage = -1;

	// From and to are a mount or the storage
	public static bool CanMoveItem(PlayerState player, int itemId, int from, int to)
	{
		if (from == to || !player.HasShip)
			return false;

		bool isThere = from == ItemStorage
			? player.Storage.Contains(itemId)
			: player.Equipped.TryGetValue(from, out int there) && there == itemId && !IsBuiltIn(itemId);

		return isThere &&
			(to == ItemStorage || GetFittingMounts(player, GameData.GetItem(itemId)).Contains(to));
	}

	// What is already there goes into the storage, or to the mount where this one comes from
	public bool TryMoveItem(long playerId, int itemId, int from, int to)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) || !CanMoveItem(player, itemId, from, to))
			return false;

		if (from == ItemStorage)
			return TryEquip(playerId, itemId, ToMount(to));

		if (to == ItemStorage)
			return TryStore(playerId, from);

		// Augments go with their weapon
		Swap(player.Equipped, from, to);
		Swap(player.Augments, from, to);
		FitWeapons(player);
		return true;
	}

	private static void Swap<T>(IDictionary<int, T> all, int first, int second)
	{
		bool hasFirst = all.Remove(first, out T one);
		bool hasSecond = all.Remove(second, out T two);

		if (hasFirst)
			all[second] = one;

		if (hasSecond)
			all[first] = two;
	}

	public static int[] GetFittingMounts(PlayerState player, ItemData item)
	{
		return GetMounts(player)
			.Where(mount => mount.Value == item.SlotType)
			.Select(mount => mount.Key)
			.ToArray();
	}

	// The empty mount a new item would go on, null when there is none.
	public static int? FindFreeMount(PlayerState player, ItemData item)
	{
		foreach (int mountId in GetFittingMounts(player, item))
		{
			if (!player.Equipped.ContainsKey(mountId))
				return mountId;
		}

		return null;
	}

	// =========================
	// SENDING AND SAVING
	// =========================

	public Godot.Collections.Dictionary ToDictionary()
	{
		var players = new Godot.Collections.Dictionary();

		foreach (var pair in Players)
			players[pair.Key] = WritePlayer(pair.Value);

		var away = new Godot.Collections.Array();

		foreach (AwayPlayer other in _away)
			away.Add(WritePlayer(other.Player));

		return new Godot.Collections.Dictionary
		{
			["map"] = Map.ToDictionary(),
			["difficulty"] = (int)Difficulty,
			["level"] = Level,
			["meridian"] = Unlocks.Meridian,
			["skarn"] = Unlocks.Skarn,
			["clues"] = Unlocks.Clues,
			["run_id"] = RunId,
			["daily"] = DailyDate,
			["destroyed"] = Destroyed.Keys.ToArray(),
			["destroyed_counts"] = Destroyed.Values.ToArray(),
			["bad_ship"] = BadShip?.ToDictionary() ?? new Godot.Collections.Dictionary(),
			["clue_stops"] = _clueStops,
			["found_clues"] = _foundClues,
			["finished"] = FinishedStops,
			["surprise"] = (int)Surprise,
			["condition"] = (int)Condition,
			["goal"] = (int)Goal,
			["last_surprise"] = (int)_lastSurprise,
			["last_condition"] = (int)_lastCondition,
			["bonus"] = EarnedBonus,
			["visited"] = Visited.ToArray(),
			["players"] = players,
			["away"] = away,
			["encounter"] = EncounterId,
			["fighters"] = _fighters.ToArray(),
			["layout"] = LayoutId,
			["layout_seed"] = LayoutSeed,
			["event"] = EventId,
			["event_choice"] = EventChoice,
			["event_fight"] = EventStartsFight,
			["event_page"] = EventPage,
			["event_note"] = EventNote,
			["event_failed"] = EventFailed,
			["event_prices"] = MarketPrices,
			["duelist"] = DuelistId,
			["memories"] = _memories.ToArray(),
			["mechanic"] = _mechanicStops,
			["nemesis"] = (int)NemesisKind,
			["bosses"] = _bosses,
			["bosses_beaten"] = BossesBeaten,
			["skip_row"] = CanSkipRow,
			["earned"] = EarnedCredits,
			["place_ids"] = Places.Keys.ToArray(),
			["places"] = Places.Values.Select(place => place.Position).ToArray(),
			["place_turns"] = Places.Values.Select(place => place.Rotation).ToArray(),
			["won"] = IsWon,
			["seen_encounters"] = _seenEncounters.ToArray(),
			["seen_events"] = _seenEvents.ToArray(),
			["invasion"] = IsInvasion,
			["no_invaders"] = AreInvadersOut,
			["invaders"] = WriteInvaders()
		};
	}

	private static Godot.Collections.Dictionary WritePlayer(PlayerState player)
	{
		var data = new Godot.Collections.Dictionary
		{
			["name"] = player.Name,
			["ship"] = player.ShipId,
			["hull"] = player.Hull,
			["max_hull"] = player.MaxHull,
			["armor"] = player.Armor,
			["extra_armor"] = player.ExtraArmor,
			["seen_market"] = player.HasSeenMarket,
			["market_gift"] = player.MarketGift,
			["full_platings"] = player.FullPlatings,
			["credits"] = player.Credits,
			["fitting_out"] = player.IsFittingOut,
			["mounts"] = player.Equipped.Keys.ToArray(),
			["items"] = player.Equipped.Values.ToArray(),
			["wreck_mounts"] = player.Wreck.Keys.ToArray(),
			["wreck_items"] = player.Wreck.Values.ToArray(),
			["storage"] = player.Storage.ToArray(),
			["upgraded"] = player.Upgrades.Keys.ToArray(),
			["upgrades"] = player.Upgrades.Values.ToArray(),
			["offered"] = player.UpgradeOffers.Keys.ToArray(),
			["offers"] = player.UpgradeOffers.Values.ToArray(),
			["market_upgrade"] = player.MarketUpgrade,
			["market_upgrade_price"] = player.MarketUpgradePrice,
			["reward_kinds"] = player.Rewards.Select(reward => (int)reward.Kind).ToArray(),
			["reward_values"] = player.Rewards.Select(reward => reward.Value).ToArray(),
			["package_kinds"] = player.Packages.Select(package => (int)package.Kind).ToArray(),
			["package_sizes"] = player.Packages.Select(package => package.Parts.Count).ToArray(),
			["part_kinds"] = player.Packages.SelectMany(package => package.Parts).Select(part => (int)part.Kind).ToArray(),
			["part_values"] = player.Packages.SelectMany(package => package.Parts).Select(part => part.Value).ToArray(),
			["market_items"] = player.Market.Select(offer => offer.ItemId).ToArray(),
			["market_prices"] = player.Market.Select(offer => offer.Price).ToArray(),
			["ships_for_sale"] = player.ShipsForSale.ToArray(),
			["large_mount"] = player.HasLargeMount,
			["fire_rate"] = player.FireRateBonus,
			["event_item"] = player.EventItem,
			["last_ship"] = player.LastShip?.ToDictionary() ?? new Godot.Collections.Dictionary(),
			["damage"] = player.DamageDealt,
			["kills"] = player.EnemiesDestroyed,
			["shot_down"] = player.ShotDown,
			["blocked"] = player.DamageBlocked,
			["shield_given"] = player.ShieldGiven
		};

		WriteAugments(player, data);
		return data;
	}

	public static RunState FromDictionary(Godot.Collections.Dictionary data)
	{
		var state = new RunState
		{
			Map = RunMap.FromDictionary(data["map"].AsGodotDictionary()),
			EncounterId = data["encounter"].AsInt32(),
			Difficulty = (Difficulty)data["difficulty"].AsInt32(),
			Level = data["level"].AsInt32(),
			BadShip = ShipCopy.Read(data, "bad_ship"),
			Surprise = (TwistKind)data["surprise"].AsInt32(),
			Condition = (TwistKind)data["condition"].AsInt32(),
			Goal = (BonusGoal)data["goal"].AsInt32(),
			_lastSurprise = (TwistKind)data["last_surprise"].AsInt32(),
			_lastCondition = (TwistKind)data["last_condition"].AsInt32(),
			EarnedBonus = data["bonus"].AsInt32(),
			LayoutId = data["layout"].AsInt32(),
			LayoutSeed = data["layout_seed"].AsInt32(),
			EventId = data["event"].AsInt32(),
			EventChoice = data["event_choice"].AsInt32(),
			EventStartsFight = data["event_fight"].AsBool(),
			EventPage = data["event_page"].AsInt32(),
			EventNote = data["event_note"].AsString(),
			EventFailed = data["event_failed"].AsBool(),
			DuelistId = data["duelist"].AsInt64(),
			_mechanicStops = data["mechanic"].AsInt32(),
			NemesisKind = (DamageKind)data["nemesis"].AsInt32(),
			BossesBeaten = data["bosses_beaten"].AsInt32(),

			// Older saves are from when every sector had only one, which is still the first
			_bosses = data.TryGetValue("bosses", out var bosses)
				? bosses.AsInt32Array()
				: Enumerable.Range(0, Sectors.Count).Select(sector => GetBosses(sector)[0]).ToArray(),
			CanSkipRow = data["skip_row"].AsBool(),
			EarnedCredits = data["earned"].AsInt32(),
			IsWon = data["won"].AsBool()
		};

		state.Visited.AddRange(data["visited"].AsInt32Array());

		// Older saves don't have it
		if (data.TryGetValue("event_prices", out var prices))
			state.MarketPrices = prices.AsSingle();

		// Older saves are never from a daily run, and have nothing of this
		if (data.TryGetValue("daily", out var daily))
		{
			state.DailyDate = daily.AsInt32();

			string[] destroyed = data["destroyed"].AsStringArray();
			int[] counts = data["destroyed_counts"].AsInt32Array();

			for (int i = 0; i < destroyed.Length; i++)
				state.Destroyed[destroyed[i]] = counts[i];
		}

		// Saves from before the factions don't have these. They are always from the map,
		// where the last stop is finished, and the ID is saved right after this.
		if (data.TryGetValue("run_id", out var runId))
		{
			state.RunId = runId.AsInt32();
			state.FinishedStops = data["finished"].AsInt32();
			state.Unlocks = new FactionLevels(
				data["meridian"].AsInt32(),
				data["skarn"].AsInt32(),
				data.TryGetValue("clues", out var clues) ? clues.AsInt32() : 0
			);
		}
		else
		{
			state.RunId = new Random().Next(1, int.MaxValue);
			state.FinishStop();
		}

		// Older saves had the names of lost ships instead
		if (data.TryGetValue("clue_stops", out var clueStops))
		{
			state._clueStops = clueStops.AsInt32Array();
			state._foundClues = data["found_clues"].AsInt32();
		}
		else if (!state.IsArena)
			state._clueStops = PickClueStops(new Random(state.RunId));

		state._seenEncounters.UnionWith(data["seen_encounters"].AsInt32Array());
		state._seenEvents.UnionWith(data["seen_events"].AsInt32Array());
		state._memories.AddRange(data["memories"].AsInt32Array());

		// Older saves don't have it, and the next fight sets it anyway
		if (data.TryGetValue("fighters", out var fighters))
			state._fighters.UnionWith(fighters.AsInt64Array());

		// Older saves don't have it
		if (data.TryGetValue("place_ids", out var placeIds))
		{
			long[] ids = placeIds.AsInt64Array();
			Vector2[] places = data["places"].AsVector2Array();
			float[] turns = data["place_turns"].AsFloat32Array();

			for (int i = 0; i < ids.Length; i++)
				state.Places[ids[i]] = (places[i], turns[i]);
		}

		foreach (var pair in data["players"].AsGodotDictionary())
			state.Players[pair.Key.AsInt64()] = ReadPlayer(pair.Value.AsGodotDictionary());

		// Older saves don't have it
		state.ReadInvaders(data);

		if (data.TryGetValue("away", out var away))
		{
			foreach (Godot.Variant player in away.AsGodotArray())
				state._away.Add(new AwayPlayer { Player = ReadPlayer(player.AsGodotDictionary()) });
		}

		return state;
	}

	// An older save can have something that isn't in the game any more
	private static bool IsKnown(int itemId) => GameData.GetItem(itemId) != null;

	private static PlayerState ReadPlayer(Godot.Collections.Dictionary data)
	{
		var player = new PlayerState
		{
			Name = data["name"].AsString(),
			ShipId = data["ship"].AsInt32(),
			Hull = data["hull"].AsInt32(),
			MaxHull = data["max_hull"].AsInt32(),
			Armor = data["armor"].AsInt32(),

			// Saves from before the factions don't have these
			ExtraArmor = data.TryGetValue("extra_armor", out var extra) ? extra.AsInt32() : 0,
			HasSeenMarket = data.TryGetValue("seen_market", out var seen) && seen.AsBool(),
			MarketGift = data.TryGetValue("market_gift", out var gift) ? gift.AsInt32() : 0,

			// Older saves don't have it
			FullPlatings = data.TryGetValue("full_platings", out var full) ? full.AsInt32() : 0,
			Credits = data["credits"].AsInt32(),
			IsFittingOut = data["fitting_out"].AsBool(),
			HasLargeMount = data["large_mount"].AsBool(),
			FireRateBonus = data["fire_rate"].AsInt32(),
			EventItem = data["event_item"].AsInt32(),
			LastShip = ShipCopy.Read(data, "last_ship"),
			MarketUpgrade = data["market_upgrade"].AsInt32(),
			MarketUpgradePrice = data["market_upgrade_price"].AsInt32(),

			// Older saves don't have it
			ShipsForSale = data.TryGetValue("ships_for_sale", out var forSale)
				? forSale.AsInt32Array().ToList()
				: new List<int>(),
			DamageDealt = data.TryGetValue("damage", out var damage) ? damage.AsSingle() : 0f,
			EnemiesDestroyed = data.TryGetValue("kills", out var kills) ? kills.AsInt32() : 0,
			ShotDown = data.TryGetValue("shot_down", out var shotDown) ? shotDown.AsInt32() : 0,
			DamageBlocked = data.TryGetValue("blocked", out var blocked) ? blocked.AsSingle() : 0f,
			ShieldGiven = data.TryGetValue("shield_given", out var given) ? given.AsSingle() : 0f
		};

		int[] mounts = data["mounts"].AsInt32Array();
		int[] items = data["items"].AsInt32Array();
		int[] rewardKinds = data["reward_kinds"].AsInt32Array();
		int[] rewardValues = data["reward_values"].AsInt32Array();
		int[] marketItems = data["market_items"].AsInt32Array();
		int[] marketPrices = data["market_prices"].AsInt32Array();

		for (int i = 0; i < mounts.Length; i++)
		{
			if (IsKnown(items[i]))
				player.Equipped[mounts[i]] = items[i];
		}

		// Older saves don't have it
		if (data.TryGetValue("wreck_mounts", out var wreckMounts))
		{
			foreach (var (mountId, itemId) in wreckMounts.AsInt32Array().Zip(data["wreck_items"].AsInt32Array()))
			{
				if (IsKnown(itemId))
					player.Wreck[mountId] = itemId;
			}
		}

		player.Storage.AddRange(data["storage"].AsInt32Array().Where(IsKnown));

		void ReadPairs(Dictionary<int, int> pairs, string keys, string values)
		{
			int[] ids = data[keys].AsInt32Array();
			int[] numbers = data[values].AsInt32Array();

			for (int i = 0; i < ids.Length; i++)
				pairs[ids[i]] = numbers[i];
		}

		ReadPairs(player.Upgrades, "upgraded", "upgrades");
		ReadPairs(player.UpgradeOffers, "offered", "offers");

		for (int i = 0; i < rewardKinds.Length; i++)
		{
			var kind = (RewardKind)rewardKinds[i];

			if (kind != RewardKind.Item || IsKnown(rewardValues[i]))
				player.Rewards.Add(new Reward(kind, rewardValues[i]));
		}

		ReadPackages(player, data);

		for (int i = 0; i < marketItems.Length; i++)
		{
			if (IsKnown(marketItems[i]))
				player.Market.Add(new MarketOffer(marketItems[i], marketPrices[i]));
		}

		if (player.EventItem != None && !IsKnown(player.EventItem))
			player.EventItem = None;

		ReadAugments(player, data);

		// Older saves don't have any engines or reactors, and hangars where guns are now
		MoveWhatDoesNotFit(player);
		AddBuiltIns(player);
		return player;
	}
}
