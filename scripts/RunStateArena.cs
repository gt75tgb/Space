using System;
using System.Collections.Generic;
using System.Linq;
using Vector2 = Godot.Vector2;

// The part of a run that only an arena needs: packages instead of credits and markets, and
// the way from one wave to the next. Only the host calls what changes something.
public partial class RunState
{
	// What everything in a package is worth together, in credits of a normal run. That is
	// one good medium weapon with something small, or two or three small ones.
	public const int PackageWorth = 1000;

	// After a boss, because the strongest items cost up to 2,200 and would never come
	public const int BossPackageWorth = 2000;

	private const int PackageCount = 4;
	private const int MostParts = 4;

	// How much more than planned a part may cost, as a part of what the package is worth
	private const float Slack = 0.1f;

	// Less than this is only filled up with hull
	private const int SmallestPart = 150;

	// The weapon that a package is about costs at least this part of what is left
	private const float MainPart = 0.4f;

	// What things without a price are worth. Markets ask 4 for a point of hull and 5 for one
	// of armor.
	private const int MaxHullWorth = 25;
	private const int RepairWorth = 4;
	private const int ArmorWorth = 5;
	private const int LeastShipWorth = 200;

	// Repairs are only offered when at least this much is missing. Always when less than that
	// part of the hull is left, and otherwise like all the others.
	private const int LeastRepairs = 100;
	private const float DamagedHull = 0.85f;

	// The hull of a ship that comes back after it was destroyed, in percent
	private const int ReturnHull = 50;

	// Where the ships were when the last wave ended, because the next one starts there.
	// Empty when everybody starts together again.
	public Dictionary<long, (Vector2 Position, float Rotation)> Places { get; } = new();

	// The places of all who fight, in their order. Null when the wave starts somewhere new, or
	// somebody has none because they have just come back.
	public Vector2[] KeptPlaces =>
		CurrentNode?.Type is null or NodeType.Boss || !_fighters.All(Places.ContainsKey)
			? null
			: Players.Keys.Where(_fighters.Contains).Select(id => Places[id].Position).ToArray();

	public float GetKeptRotation(long playerId)
	{
		return KeptPlaces != null ? Places[playerId].Rotation : 0f;
	}

	// =========================
	// FROM WAVE TO WAVE
	// =========================

	// There is only one way to go
	public void GoToNextWave()
	{
		TravelTo(CurrentNode == null ? Map.Nodes.Keys.First() : CurrentNode.Next[0]);
	}

	// A wave was won. All ammo is back, and so are the ships that were destroyed.
	public void FinishWave(Random random)
	{
		foreach (PlayerState player in Players.Values.Concat(_away.Select(away => away.Player)))
		{
			if (!player.HasShip)
			{
				player.Hull = Math.Max(player.MaxHull * ReturnHull / 100, 1);
				player.HullWear = 0f;
			}

			RestoreAmmo(player, 100);

			if (HasSparePlates(player))
				player.Armor = Math.Max(Math.Min(player.Armor + SparePlates, GetMaxArmor(player)), player.Armor);
		}

		if (CurrentNode.Type == NodeType.Boss)
			EnterNextRound(random);

		OfferPackages(random);
	}

	// Another place, and everything is repaired
	private void EnterNextRound(Random random)
	{
		Map = CreateArena(random, Sector + 1);
		Visited.Clear();
		Places.Clear();

		foreach (PlayerState player in Players.Values.Concat(_away.Select(away => away.Player)))
		{
			player.Hull = player.MaxHull;
			player.HullWear = 0f;
		}
	}

	// =========================
	// PACKAGES
	// =========================

	// A saved arena still has those that everybody could pick from. Only missing leaves them.
	public void OfferPackages(Random random, bool onlyMissing = false)
	{
		_offer = player =>
		{
			player.LastShip = ShipCopy.Take(player, true);
			player.Packages = CreatePackages(player, random);
		};

		foreach (PlayerState player in Players.Values.Where(player => !onlyMissing || player.Packages.Count == 0))
			_offer(player);
	}

	private List<Package> CreatePackages(PlayerState player, Random random)
	{
		bool isStart = CurrentNode == null && Sector == 0;
		bool isAfterBoss = CurrentNode == null && Sector > 0;
		int worth = isAfterBoss ? BossPackageWorth : PackageWorth;

		// The first ones always come when they are possible
		var kinds = new List<PackageKind> { PackageKind.BigGuns };
		var others = new List<PackageKind>
		{
			PackageKind.SmallGuns, PackageKind.Systems, PackageKind.Upgrades, PackageKind.Ship
		};

		if (isStart)
		{
			kinds.Add(PackageKind.SmallGuns);
			others.Remove(PackageKind.SmallGuns);
		}
		else if (player.Hull < player.MaxHull * DamagedHull)
		{
			kinds.Insert(0, PackageKind.Repairs);
		}
		else
		{
			others.Add(PackageKind.Repairs);
		}

		if (isAfterBoss)
			kinds.Add(PackageKind.LargeMount);

		PackageKind[] shuffled = others.ToArray();
		random.Shuffle(shuffled);
		kinds.AddRange(shuffled);

		// When nothing else is left
		kinds.AddRange(Enumerable.Repeat(PackageKind.BigGuns, PackageCount));

		var packages = new List<Package>();
		var used = new HashSet<int>();

		foreach (PackageKind kind in kinds)
		{
			if (packages.Count < PackageCount && Pack(player, kind, worth, used, random) is { } package)
				packages.Add(package);
		}

		return packages;
	}

	// Null when there is nothing for that kind. Used are the items that other packages are
	// about, so that there is a real choice.
	private Package Pack(PlayerState player, PackageKind kind, int worth, HashSet<int> used, Random random)
	{
		var parts = new List<Reward>();
		int left = worth;
		int slack = (int)(worth * Slack);
		ItemData[] items = Rarities.Shuffle(GetItemsFor(player), random);

		void Add(RewardKind part, int value)
		{
			parts.Add(new Reward(part, value));
			left -= GetWorth(player, parts[^1]);
		}

		bool Has(ItemData item) => parts.Any(part => part.Kind == RewardKind.Item && GetPlainId(part.Value) == item.ItemId);

		// False when there was nothing that fits
		bool AddItem(IEnumerable<ItemData> options, bool isMain)
		{
			if (options.FirstOrDefault(item => item.Price <= left + slack && !Has(item)) is not { } item)
				return false;

			if (isMain)
				used.Add(item.ItemId);

			Add(RewardKind.Item, WithUpgrades(player, item.ItemId));
			return true;
		}

		int CountFree(SlotType type) => GetMounts(player).Count(mount =>
			mount.Value == type && !player.Equipped.ContainsKey(mount.Key)) -
			parts.Count(part => part.Kind == RewardKind.Item && GameData.GetItem(part.Value).SlotType == type);

		// Those that there is room for come first
		IEnumerable<ItemData> GetBigGuns(IEnumerable<ItemData> from) => from
			.Where(item => item is WeaponData && item.SlotType != SlotType.Small)
			.Where(item => !used.Contains(item.ItemId) && item.Price >= left * MainPart)
			.OrderBy(item => CountFree(item.SlotType) > 0 ? 0 : 1);

		bool AddSmallGun(bool isMain) => CountFree(SlotType.Small) > 0 &&
			AddItem(items.Where(item => item.SlotType == SlotType.Small), isMain);

		bool AddUtility(bool isMain) => (isMain || CountFree(SlotType.Utility) > 0) &&
			AddItem(items.Where(item => item is UtilityData && !Owns(player, item) && !used.Contains(item.ItemId)), isMain);

		// Each one only once. They are for what the player has now, and not for what else is in
		// the package.
		bool AddAugment()
		{
			Augment[] others = parts.Where(part => part.Kind == RewardKind.Augment).Select(part => (Augment)part.Value).ToArray();
			Augment augment = DrawFittingAugments(player, random, AugmentRules.Offers, others)
				.FirstOrDefault(augment => global::Augments.GetPrice(augment) <= left + slack);

			if (augment == Augment.None)
				return false;

			Add(RewardKind.Augment, (int)augment);
			return true;
		}

		bool AddUpgrade()
		{
			UtilityData item = FindUpgradable(player, random)
				.FirstOrDefault(item => GetUpgradeWorth(item) <= left + slack && !parts.Any(part =>
					part.Kind == RewardKind.KnownUpgrade && part.Value / 10 == item.ItemId));

			if (item == null)
				return false;

			Add(RewardKind.KnownUpgrade, item.ItemId * 10 + random.Next(2));
			return true;
		}

		switch (kind)
		{
			case PackageKind.BigGuns:
				while (parts.Count < 2 && left >= SmallestPart * 3 && AddItem(GetBigGuns(items), true))
				{
				}

				break;

			case PackageKind.SmallGuns:
				while (parts.Count < MostParts - 1 && AddSmallGun(true))
				{
					// Two are enough, unless there is a lot to spend
					if (parts.Count == 2 && worth < BossPackageWorth)
						break;
				}

				// One of them is nothing special
				if (parts.Count < 2)
					return null;

				break;

			case PackageKind.Systems:
				// Only what would be better than what the ship has
				AddItem(items.Where(item => item is not WeaponData and not UtilityData && IsBetter(player, item)), true);
				AddUtility(true);
				break;

			case PackageKind.Upgrades:
				while (parts.Count < MostParts - 1 && AddAugment())
				{
				}

				break;

			case PackageKind.Ship:
				ShipData own = GameData.GetShip(player.ShipId);
				ShipData[] ships = GameData.Ships.Ships
					.Where(ship => !ship.IsStarter && ship != own && ship.Price >= own.Price && IsAvailable(ship))
					.ToArray();

				if (ships.Length > 0)
					Add(RewardKind.Ship, ships[random.Next(ships.Length)].ShipId);

				break;

			case PackageKind.LargeMount:
				if (!CanOpenLargeMount(player))
					return null;

				Add(RewardKind.LargeMount, 0);
				AddItem(
					Rarities.Shuffle(
						GameData.Items.Where(item => item.SlotType == SlotType.Large && IsAvailable(item)),
						random
					),
					true
				);
				break;

			case PackageKind.Repairs:
				if (player.Hull < player.MaxHull)
					Add(RewardKind.Repair, Math.Max((player.MaxHull - player.Hull) * Rules.RepairPart / 100, 1));

				if (player.Armor < GetMaxArmor(player))
					Add(RewardKind.Armor, GetMaxArmor(player) - player.Armor);

				if (worth - left < LeastRepairs)
					return null;

				break;
		}

		if (parts.Count == 0)
			return null;

		// Fills it up. The last part is always hull, which can be worth anything.
		while (parts.Count < MostParts - 1 && left >= SmallestPart)
		{
			var fillers = new Func<bool>[] { () => AddSmallGun(false), () => AddUtility(false), AddAugment, AddUpgrade };

			random.Shuffle(fillers);

			if (!fillers.Any(add => add()))
				break;
		}

		int hull = left / MaxHullWorth;

		if (hull >= 3)
			Add(RewardKind.MaxHull, hull);

		return new Package(kind, parts);
	}

	private static bool Owns(PlayerState player, ItemData item)
	{
		return player.Equipped.Values.Concat(player.Storage).Any(id => GetPlainId(id) == item.ItemId);
	}

	// Than the one on the ship. All of them cost more when they are better, but engines are
	// only different.
	private static bool IsBetter(PlayerState player, ItemData item)
	{
		return !Owns(player, item) && (item is EngineData || !player.Equipped.Values
			.Select(GameData.GetItem)
			.Any(other => other.SlotType == item.SlotType && other.Price >= item.Price));
	}

	private static int GetUpgradeWorth(ItemData item) => (int)(item.Price * UpgradePrice);

	private static int GetWorth(PlayerState player, Reward part) => part.Kind switch
	{
		RewardKind.Item => GameData.GetItem(part.Value).Price,
		RewardKind.KnownUpgrade => GetUpgradeWorth(GameData.GetItem(part.Value / 10)),
		RewardKind.Augment => global::Augments.GetPrice((Augment)part.Value),
		RewardKind.Ship => Math.Max(GetShipPrice(player, GameData.GetShip(part.Value)), LeastShipWorth),
		RewardKind.LargeMount => LargeMountPrice,
		RewardKind.Repair => part.Value * RepairWorth,
		RewardKind.Armor => part.Value * ArmorWorth,
		RewardKind.MaxHull => part.Value * MaxHullWorth,
		_ => part.Value
	};

	public static int GetWorth(PlayerState player, Package package)
	{
		return package.Parts.Sum(part => GetWorth(player, part));
	}

	private static bool HasPlace(Reward part) => part.Kind is RewardKind.Item or RewardKind.Augment;

	// In the order in which they are handed out: first the items, because an augment could go
	// on a new weapon
	private static IEnumerable<Reward> InOrder(Package package) => package.Parts.OrderBy(part => part.Kind switch
	{
		RewardKind.Ship or RewardKind.LargeMount => 0,
		RewardKind.Augment => 2,
		_ => 1
	});

	// The items and augments of a package, in that order. Each of them goes somewhere.
	public static Reward[] GetPlaced(Package package) => InOrder(package).Where(HasPlace).ToArray();

	// What a player would have with that package, once as many of those as there are places
	// have been handed out. Nothing really changes.
	public PlayerState PreviewPackage(long playerId, int index, IReadOnlyList<int> places)
	{
		RunState copy = FromDictionary(ToDictionary());
		PlayerState player = copy.Players[playerId];

		copy.ApplyPackage(playerId, player, player.Packages[index], places, places.Count);
		return player;
	}

	// False when the player has nothing like that to pick. Places say where its items
	// and augments go (ToMount, ToStorage), and those without one go where the host thinks.
	public bool TryPickPackage(long playerId, int index, IReadOnlyList<int> places)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			index < 0 ||
			index >= player.Packages.Count)
		{
			return false;
		}

		Package package = player.Packages[index];
		player.Packages.Clear();
		ApplyPackage(playerId, player, package, places, int.MaxValue);
		return true;
	}

	private void ApplyPackage(
		long playerId,
		PlayerState player,
		Package package,
		IReadOnlyList<int> places,
		int mostPlaced)
	{
		int placed = 0;

		// First what makes room for the rest
		foreach (Reward part in InOrder(package))
		{
			if (HasPlace(part) && placed >= mostPlaced)
				continue;

			switch (part.Kind)
			{
				case RewardKind.Item:
					AddItem(player, part.Value, places.ElementAtOrDefault(placed++));
					break;

				case RewardKind.Augment:
					RunState.GiveAugment(player, (Augment)part.Value, places.ElementAtOrDefault(placed++));
					break;

				case RewardKind.KnownUpgrade:
					AddUpgrade(player, part.Value / 10, part.Value % 10);
					break;

				case RewardKind.Ship:
					MoveToShip(player, GameData.GetShip(part.Value));
					break;

				case RewardKind.LargeMount:
					player.HasLargeMount = true;
					break;

				case RewardKind.Repair:
					RepairShip(playerId, part.Value);
					break;

				case RewardKind.Armor:
					AddArmor(playerId, part.Value);
					break;

				case RewardKind.MaxHull:
					ChangeMaxHull(player, part.Value);
					break;
			}
		}
	}

	private static void ReadPackages(PlayerState player, Godot.Collections.Dictionary data)
	{
		// Older saves don't have it
		if (!data.TryGetValue("package_kinds", out var kinds))
			return;

		int[] sizes = data["package_sizes"].AsInt32Array();
		int[] partKinds = data["part_kinds"].AsInt32Array();
		int[] partValues = data["part_values"].AsInt32Array();
		int start = 0;

		foreach (var (kind, size) in kinds.AsInt32Array().Zip(sizes))
		{
			player.Packages.Add(new Package(
				(PackageKind)kind,
				Enumerable.Range(start, size)
					.Select(i => new Reward((RewardKind)partKinds[i], partValues[i]))
					.ToList()
			));
			start += size;
		}
	}
}
