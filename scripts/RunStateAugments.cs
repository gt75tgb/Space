using System;
using System.Collections.Generic;
using System.Linq;

// The augments of the players. Each one is on one weapon and works only for that, or it waits
// in the storage for augments. Only the host changes them.
//
// An augment belongs to the mount and not to the weapon: another weapon there keeps those
// that fit it. All others go into the storage by themselves (FitWeapons), so nothing on the
// ship is ever without a use.
public partial class RunState
{
	// What a market asks for one
	public readonly record struct AugmentOffer(Augment Augment, int Price);

	private static WeaponData GetWeaponOn(PlayerState player, int mountId) =>
		player.Equipped.TryGetValue(mountId, out int itemId) ? GameData.GetItem(itemId) as WeaponData : null;

	public static IReadOnlyList<Augment> GetAugments(PlayerState player, int mountId) =>
		player.Augments.TryGetValue(mountId, out List<Augment> augments) ? augments : Array.Empty<Augment>();

	// 0 for a mount without a weapon
	public static int CountSlots(PlayerState player, int mountId) =>
		GetWeaponOn(player, mountId) is { } weapon ? global::Augments.CountSlots(weapon) : 0;

	public static int CountFreeSlots(PlayerState player, int mountId) =>
		CountSlots(player, mountId) - GetAugments(player, mountId).Count;

	// The mounts whose weapon it fits and that don't have it yet, also those without a free slot
	public static int[] FindAugmentMounts(PlayerState player, Augment augment)
	{
		return player.Equipped.Keys
			.Where(mountId => global::Augments.Fits(augment, GetWeaponOn(player, mountId)) && !player.HasAugment(mountId, augment))
			.Order()
			.ToArray();
	}

	private static int CountFreeMounts(PlayerState player, Augment augment) =>
		FindAugmentMounts(player, augment).Count(mountId => CountFreeSlots(player, mountId) > 0);

	// Whether one from the storage could go on a weapon right now
	public static bool HasAugmentToPlace(PlayerState player) =>
		player.StoredAugments.Any(augment => CountFreeMounts(player, augment) > 0);

	// =========================
	// MOVING THEM
	// =========================

	// A new one. Choice is ToMount, ToStorage, or 0 when nobody has said where: then it goes on
	// the biggest weapon with room for it.
	private static void AddAugment(PlayerState player, Augment augment, int choice = 0)
	{
		int[] free = FindAugmentMounts(player, augment)
			.Where(mountId => CountFreeSlots(player, mountId) > 0)
			.OrderByDescending(mountId => CountSlots(player, mountId))
			.ToArray();

		if (choice == 0 && free.Length > 0)
			PutOn(player, free[0], augment);
		else if (free.Contains(choice - 1))
			PutOn(player, choice - 1, augment);
		else
			player.StoredAugments.Add(augment);

		FitWeapons(player);
	}

	// One that was found or bought, which can be two at once. Only the first goes where the
	// player wants, and the next one on another weapon with room for it.
	private static void GiveAugment(PlayerState player, Augment augment, int choice)
	{
		AddAugment(player, augment, choice);

		for (int i = 1; i < global::Augments.CountCopies(augment); i++)
			AddAugment(player, augment, choice == ToStorage ? ToStorage : 0);
	}

	private static void PutOn(PlayerState player, int mountId, Augment augment) =>
		ListAugments(player, mountId).Add(augment);

	// Nothing new goes into a full storage, unless the host decides about it
	private static bool IsRefused(PlayerState player, int choice) => choice == ToStorage && !HasStorageRoom(player);

	// Where one can be, other than on a mount
	public const int AugmentStorage = -1;

	// Only as the place where one goes: it is thrown away
	public const int AugmentWaste = -2;

	// Somebody without a ship has nowhere else to put them
	public static bool HasStorageRoom(PlayerState player) =>
		!player.HasShip || player.StoredAugments.Count < AugmentRules.StorageSize;

	private static bool HasAugmentAt(PlayerState player, int place, Augment augment) =>
		place == AugmentStorage ? player.StoredAugments.Contains(augment) : player.HasAugment(place, augment);

	// From and to are a mount or the storage. Without is the one whose place it takes, None for
	// a free one. That one goes where the first came from, or into the storage.
	public static bool CanMoveAugment(PlayerState player, Augment augment, int from, int to, Augment without)
	{
		if (from == to || !HasAugmentAt(player, from, augment))
			return false;

		if (to == AugmentWaste)
			return true;

		if (to != AugmentStorage && !FindAugmentMounts(player, augment).Contains(to))
			return false;

		if (without == Augment.None)
			return to == AugmentStorage ? HasStorageRoom(player) : CountFreeSlots(player, to) > 0;

		if (!HasAugmentAt(player, to, without))
			return false;

		return from == AugmentStorage || CanGoBack(player, without, from) || to != AugmentStorage && HasStorageRoom(player);
	}

	private static bool CanGoBack(PlayerState player, Augment augment, int mountId) =>
		FindAugmentMounts(player, augment).Contains(mountId);

	public bool TryMoveAugment(long playerId, Augment augment, int from, int to, Augment without)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) || !CanMoveAugment(player, augment, from, to, without))
			return false;

		if (to == AugmentWaste)
		{
			ListAugments(player, from).Remove(augment);
		}
		else if (without == Augment.None)
		{
			ListAugments(player, from).Remove(augment);
			ListAugments(player, to).Add(augment);
		}
		else
		{
			List<Augment> old = ListAugments(player, from);
			List<Augment> now = ListAugments(player, to);

			// Both stay in the same places, so that nothing else moves
			now[now.IndexOf(without)] = augment;

			if (from == AugmentStorage || CanGoBack(player, without, from))
			{
				old[old.IndexOf(augment)] = without;
			}
			else
			{
				old.Remove(augment);
				player.StoredAugments.Add(without);
			}
		}

		FitWeapons(player);
		return true;
	}

	private static List<Augment> ListAugments(PlayerState player, int place)
	{
		if (place == AugmentStorage)
			return player.StoredAugments;

		if (!player.Augments.TryGetValue(place, out List<Augment> augments))
			player.Augments[place] = augments = new List<Augment>();

		return augments;
	}

	// The ship is gone, but they belong to the player
	private static void StoreAllAugments(PlayerState player)
	{
		foreach (List<Augment> augments in player.Augments.Values)
			player.StoredAugments.AddRange(augments);

		player.Augments.Clear();
	}

	// Takes off what doesn't go with the weapon that is there now, and writes the others into
	// its item ID, where the guns find them. See FitWeapons.
	private static void FitAugments(PlayerState player)
	{
		foreach (int mountId in player.Augments.Keys.ToArray())
		{
			WeaponData weapon = GetWeaponOn(player, mountId);
			List<Augment> before = player.Augments[mountId];
			List<Augment> after = weapon == null
				? new List<Augment>()
				: before.Where(augment => global::Augments.Fits(augment, weapon)).Distinct().Take(global::Augments.CountSlots(weapon)).ToList();

			// Also when the last one was taken out, so that nothing empty stays
			if (after.Count == before.Count && after.Count > 0)
				continue;

			foreach (Augment augment in after)
				before.Remove(augment);

			player.StoredAugments.AddRange(before);

			if (after.Count > 0)
				player.Augments[mountId] = after;
			else
				player.Augments.Remove(mountId);
		}

		foreach (int mountId in player.Equipped.Keys.ToArray())
		{
			if (GetWeaponOn(player, mountId) is { } weapon)
			{
				player.Equipped[mountId] = GameData.AtLevel(
					player.Equipped[mountId],
					global::Augments.GetBits(weapon, GetAugments(player, mountId))
				);
			}
		}

		for (int i = 0; i < player.Storage.Count; i++)
			player.Storage[i] = WithoutAugments(player.Storage[i]);
	}

	private static int WithoutAugments(int itemId) =>
		GameData.GetItem(itemId) is WeaponData ? GameData.AtLevel(itemId, 0) : itemId;

	// =========================
	// OFFERS
	// =========================

	// What a player can choose from. The last one can be anything, so that there is sometimes
	// a reason to look for another weapon. All others fit on what is on the ship.
	private static List<Augment> DrawAugments(PlayerState player, Random random, int count, params Augment[] others)
	{
		List<Augment> drawn = DrawFittingAugments(player, random, count - 1, others);

		drawn.Add(global::Augments.Shuffle(random).First(augment => !drawn.Contains(augment) && !others.Contains(augment)));
		return drawn;
	}

	// Only those that somebody could put on something: first the ones that there is a free slot
	// for, and then the ones that would take the place of another. Without a ship it can be
	// anything.
	private static List<Augment> DrawFittingAugments(PlayerState player, Random random, int count, params Augment[] others)
	{
		Augment[] all = global::Augments.Shuffle(random).Where(augment => !others.Contains(augment)).ToArray();

		// Those that wait in the storage take up a place too
		int Waiting(Augment augment) => player.StoredAugments.Count(other => other == augment);

		Augment[] free = all.Where(augment => CountFreeMounts(player, augment) > Waiting(augment)).ToArray();
		Augment[] full = all.Where(augment => FindAugmentMounts(player, augment).Length > Waiting(augment)).ToArray();
		Augment[] fitting = free.Union(full).ToArray();

		return (fitting.Length > 0 ? fitting : all).Take(count).ToList();
	}

	// The one that everybody picks for free, after strong enemies
	private static void OfferAugments(PlayerState player, Random random)
	{
		player.AugmentOffers = DrawAugments(player, random, AugmentRules.Offers);
	}

	private void OfferMarketAugments(PlayerState player, Random random)
	{
		player.MarketAugments = DrawAugments(player, random, AugmentRules.InMarkets)
			.Select(augment => new AugmentOffer(augment, (int)(global::Augments.GetPrice(augment) * _marketPart)))
			.ToList();
	}

	// Whatever the last stop had is gone
	private static void LeaveAugments(PlayerState player)
	{
		player.AugmentOffers.Clear();
		player.MarketAugments.Clear();
		player.EventAugments.Clear();
	}

	// One of those after a fight. Choice is where it goes, for all of these.
	public bool TryPickAugment(long playerId, int index, int choice)
	{
		return Players.TryGetValue(playerId, out PlayerState player) && TryTake(player, player.AugmentOffers, index, choice);
	}

	// One that came with an event
	public bool TryTakeEventAugment(long playerId, int index, int choice)
	{
		return Players.TryGetValue(playerId, out PlayerState player) && TryTake(player, player.EventAugments, index, choice);
	}

	private static bool TryTake(PlayerState player, List<Augment> offers, int index, int choice)
	{
		if (index < 0 || index >= offers.Count || IsRefused(player, choice))
			return false;

		Augment augment = offers[index];

		offers.Clear();
		GiveAugment(player, augment, choice);
		return true;
	}

	public bool TryBuyAugment(long playerId, int index, int choice)
	{
		if (!Players.TryGetValue(playerId, out PlayerState player) ||
			index < 0 || index >= player.MarketAugments.Count ||
			player.Credits < player.MarketAugments[index].Price ||
			IsRefused(player, choice))
		{
			return false;
		}

		AugmentOffer offer = player.MarketAugments[index];

		player.MarketAugments.RemoveAt(index);
		player.Credits -= offer.Price;
		GiveAugment(player, offer.Augment, choice);
		return true;
	}

	// =========================
	// SENDING AND SAVING
	// =========================

	private static void WriteAugments(PlayerState player, Godot.Collections.Dictionary data)
	{
		data["augment_mounts"] = player.Augments.SelectMany(pair => pair.Value.Select(_ => pair.Key)).ToArray();
		data["augments"] = ToNumbers(player.Augments.Values.SelectMany(augments => augments));
		data["wreck_augment_mounts"] = player.WreckAugments.SelectMany(pair => pair.Value.Select(_ => pair.Key)).ToArray();
		data["wreck_augments"] = ToNumbers(player.WreckAugments.Values.SelectMany(augments => augments));
		data["stored_augments"] = ToNumbers(player.StoredAugments);
		data["augment_offers"] = ToNumbers(player.AugmentOffers);
		data["event_augments"] = ToNumbers(player.EventAugments);
		data["event_item_augments"] = ToNumbers(player.EventItemAugments);
		data["market_augments"] = ToNumbers(player.MarketAugments.Select(offer => offer.Augment));
		data["market_augment_prices"] = player.MarketAugments.Select(offer => offer.Price).ToArray();
	}

	private static int[] ToNumbers(IEnumerable<Augment> augments) => augments.Select(augment => (int)augment).ToArray();

	private static List<Augment> ReadAugments(Godot.Collections.Dictionary data, string key) =>
		data[key].AsInt32Array().Select(number => (Augment)number).Where(global::Augments.IsKnown).ToList();

	// After everything else of the player
	private static void ReadAugments(PlayerState player, Godot.Collections.Dictionary data)
	{
		if (!data.ContainsKey("augments"))
		{
			ReadOldUpgrades(player, data);
			return;
		}

		foreach (var (mountId, number) in data["augment_mounts"].AsInt32Array().Zip(data["augments"].AsInt32Array()))
		{
			if (global::Augments.IsKnown((Augment)number))
				PutOn(player, mountId, (Augment)number);
		}

		// Older saves don't have it
		if (data.TryGetValue("wreck_augment_mounts", out var wreckMounts))
		{
			foreach (var (mountId, number) in wreckMounts.AsInt32Array().Zip(data["wreck_augments"].AsInt32Array()))
			{
				if (!global::Augments.IsKnown((Augment)number))
					continue;

				player.WreckAugments.TryAdd(mountId, new List<Augment>());
				player.WreckAugments[mountId].Add((Augment)number);
			}
		}

		player.StoredAugments = ReadAugments(data, "stored_augments");
		player.AugmentOffers = ReadAugments(data, "augment_offers");
		player.EventAugments = ReadAugments(data, "event_augments");
		player.EventItemAugments = ReadAugments(data, "event_item_augments");

		foreach (var (number, price) in data["market_augments"].AsInt32Array().Zip(data["market_augment_prices"].AsInt32Array()))
		{
			if (global::Augments.IsKnown((Augment)number))
				player.MarketAugments.Add(new AugmentOffer((Augment)number, price));
		}
	}

	// In older saves all weapons of a kind got better together. Each of them keeps what it had.
	private static void ReadOldUpgrades(PlayerState player, Godot.Collections.Dictionary data)
	{
		static bool IsWeapon(int itemId) => GameData.GetItem(itemId) is not UtilityData;

		foreach (var pair in player.Equipped)
		{
			if (GameData.GetItem(pair.Value) is not WeaponData weapon)
				continue;

			foreach (Augment augment in global::Augments.FromBits(weapon, GameData.GetUpgradeBits(pair.Value)))
				PutOn(player, pair.Key, augment);
		}

		int[] equipped = player.Equipped.Values.Select(GetPlainId).ToArray();

		foreach (int itemId in player.Storage.DistinctBy(GetPlainId).Where(itemId => !equipped.Contains(GetPlainId(itemId))))
		{
			if (GameData.GetItem(itemId) is WeaponData weapon)
				player.StoredAugments.AddRange(global::Augments.FromBits(weapon, GameData.GetUpgradeBits(itemId)));
		}

		foreach (var pairs in new[] { player.Upgrades, player.UpgradeOffers })
		{
			foreach (int itemId in pairs.Keys.Where(IsWeapon).ToArray())
				pairs.Remove(itemId);
		}

		if (player.MarketUpgrade != None && IsWeapon(player.MarketUpgrade))
			player.MarketUpgrade = None;

		player.Rewards.RemoveAll(reward => reward.Kind == RewardKind.Upgrade && IsWeapon(reward.Value));

		for (int i = 0; i < player.Market.Count; i++)
			player.Market[i] = player.Market[i] with { ItemId = WithoutAugments(player.Market[i].ItemId) };

		// The bays and components were only there for a short while
		foreach (string key in new[] { "bays", "components" })
		{
			if (data.TryGetValue(key, out var numbers))
				player.StoredAugments.AddRange(numbers.AsInt32Array().Select(number => (Augment)number).Where(global::Augments.IsKnown));
		}

		foreach (Package package in player.Packages)
		{
			for (int i = 0; i < package.Parts.Count; i++)
			{
				Reward part = package.Parts[i];

				if (part.Kind == RewardKind.KnownUpgrade && GameData.GetItem(part.Value / 10) is WeaponData weapon)
					package.Parts[i] = new Reward(RewardKind.Augment, (int)global::Augments.FromPlace(weapon, part.Value % 10));
			}
		}
	}
}
