using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using Godot;

// Writes down what happens in a run, to balance the game with real numbers: how long
// every fight took, what each weapon did, what it cost, and which upgrades were picked.
// Only the host has one. It never changes anything in the game.
//
// One file for every run in user://runs, and tools/read_runs.py adds them all up. A run
// that is continued later gets a new file.
public class RunLog
{
	private const string Folder = "user://runs";

	// Raise this when the script can't read old files any more
	private const int Format = 1;

	// Names stay readable. It is never shown on a website, where that would matter.
	private static readonly JsonSerializerOptions Options = new()
	{
		WriteIndented = true,
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
	};

	private class RunEntry
	{
		public int Format { get; set; }
		public string Version { get; set; }
		public string Started { get; set; }
		public string Difficulty { get; set; }
		public int Level { get; set; }

		// "Run" or "Arena". Older files don't have it and are runs.
		public string Mode { get; set; }
		public bool IsContinued { get; set; }

		// "won", "lost" or "stopped". Null when the host has left before the end.
		public string Result { get; set; }

		public List<FightEntry> Fights { get; set; } = new();
		public List<UpgradeEntry> Upgrades { get; set; } = new();

		// Older files don't have it
		public List<AugmentEntry> Augments { get; set; } = new();
	}

	private class FightEntry
	{
		// Counted from 1 over the whole run. In an arena the stop of a run that is as hard.
		public int Stop { get; set; }

		// Counted from 1. Older files don't have it, and ten stops in every sector.
		public int Sector { get; set; }

		// 0 outside of an arena
		public int Wave { get; set; }
		public string Name { get; set; }
		public string Type { get; set; }
		public string Condition { get; set; }
		public bool IsWon { get; set; }

		// Without the pause before it
		public double Seconds { get; set; }

		public List<PlayerEntry> Players { get; set; } = new();

		// Older files don't have it
		public List<PrimeEntry> Primes { get; set; } = new();

		// Only in an invasion: every kind once for the game and once for the invaders
		public List<EnemyEntry> Enemies { get; set; } = new();
	}

	private class EnemyEntry
	{
		public string Name { get; set; }
		public bool IsFlown { get; set; }

		// One that was taken over in the middle of a fight counts in both
		public int Count { get; set; }

		// All of them together
		public double Seconds { get; set; }
		public double Damage { get; set; }
		public int Destroyed { get; set; }
	}

	private class PrimeEntry
	{
		public string Name { get; set; }
		public string Trick { get; set; }

		// From when it came until it was destroyed, or the end of the fight
		public double Seconds { get; set; }
		public bool IsDestroyed { get; set; }
	}

	private class PlayerEntry
	{
		public string Name { get; set; }
		public string Ship { get; set; }

		// Until the ship was destroyed, or the whole fight
		public double Seconds { get; set; }
		public bool IsDestroyed { get; set; }

		public int MaxHull { get; set; }
		public double HullBefore { get; set; }
		public double HullLost { get; set; }

		// The part of it that came from collisions
		public double HullLostToCollisions { get; set; }
		public double ArmorLost { get; set; }

		// Shield, engine, reactor and utility items
		public List<string> Gear { get; set; } = new();
		public List<WeaponEntry> Weapons { get; set; } = new();
	}

	// All weapons with the same name together. Also for utility items and collisions,
	// with a count of 0.
	private class WeaponEntry
	{
		public string Name { get; set; }
		public string Size { get; set; }
		public int Count { get; set; }

		// The augments of all of them together. The same name comes once for each weapon that
		// has it.
		public List<string> Upgrades { get; set; } = new();

		// What it has really taken away, so nothing on top of what was left
		public double Damage { get; set; }
		public int Destroyed { get; set; }

		// Missiles, mines and craft
		public int ShotDown { get; set; }
	}

	private class UpgradeEntry
	{
		public int Stop { get; set; }
		public string Player { get; set; }

		// "reward", "station", "market" or "event"
		public string Source { get; set; }
		public string Item { get; set; }

		// The name of the item. In older files also the firing type of a weapon.
		public string Type { get; set; }
		public string Picked { get; set; }
		public string Refused { get; set; }
	}

	private class AugmentEntry
	{
		public int Stop { get; set; }
		public string Player { get; set; }

		// "free", "reward", "station", "market" or "event"
		public string Source { get; set; }
		public string Picked { get; set; }
		public List<string> Offered { get; set; } = new();
	}

	private readonly RunEntry _run;
	private readonly string _path;

	// The current fight, null outside of one
	private FightEntry _fight;
	private readonly Dictionary<long, PlayerEntry> _players = new();
	private readonly Dictionary<Attacker, WeaponEntry> _weapons = new();

	// Those that are still there, and when they came
	private readonly Dictionary<long, (PrimeEntry Entry, double Since)> _primes = new();

	// The same for those of an invasion
	private readonly Dictionary<long, (EnemyEntry Entry, double Since)> _enemies = new();

	public RunLog(RunState state, bool isContinued)
	{
		DateTime now = DateTime.Now;

		_path = $"{Folder}/run_{now:yyyy-MM-dd_HH-mm-ss}.json";
		_run = new RunEntry
		{
			Format = Format,
			Version = ProjectSettings.GetSetting("application/config/version").AsString(),
			Started = now.ToString("s"),
			Difficulty = state.Difficulty.ToString(),
			Level = state.Level,
			Mode = state.Mode.ToString(),
			IsContinued = isContinued
		};
	}

	// =========================
	// FIGHTS
	// =========================

	// When the fight is picked, before anything is spawned
	public void BeginFight(RunState state)
	{
		EncounterData data = GameData.GetEncounter(state.EncounterId);

		_players.Clear();
		_weapons.Clear();
		_primes.Clear();
		_enemies.Clear();
		_fight = new FightEntry
		{
			Stop = state.Stop + 1,
			Sector = state.Sector + 1,
			Wave = state.IsArena ? state.Wave : 0,
			Name = data.EncounterName,
			Type = data.Type.ToString(),
			Condition = state.Condition.ToString()
		};

		foreach (var (id, player) in state.Players)
		{
			if (player.HasShip && state.IsFighter(id))
				AddPlayer(id, player);
		}
	}

	private void AddPlayer(long id, RunState.PlayerState player)
	{
		var entry = new PlayerEntry
		{
			Name = player.Name,
			Ship = GameData.GetShip(player.ShipId).ShipName,
			MaxHull = player.MaxHull,
			HullBefore = GetHull(player)
		};

		_players[id] = entry;
		_fight.Players.Add(entry);

		foreach (var (mountId, itemId) in player.Equipped.OrderBy(pair => pair.Key))
		{
			ItemData item = GameData.GetItem(itemId);

			if (item is not WeaponData)
			{
				int level = GameData.GetLevel(itemId);

				// Always in English, so that the files of all players fit together
				entry.Gear.Add(level > 0 ? $"{item.ItemName} +{level}" : item.ItemName);
				continue;
			}

			WeaponEntry weapon = FindWeapon(new Attacker(id, item.ItemId));

			weapon.Count++;
			weapon.Upgrades.AddRange(RunState.GetAugments(player, mountId).Select(AugmentTexts.GetName));
		}
	}

	// Null for enemies, and for somebody who doesn't fight
	private WeaponEntry FindWeapon(Attacker attacker)
	{
		if (_fight == null || !_players.TryGetValue(attacker.PlayerId, out PlayerEntry player))
			return null;

		attacker = attacker with { ItemId = Attacker.WithoutMount(attacker.ItemId) };

		if (_weapons.TryGetValue(attacker, out WeaponEntry weapon))
			return weapon;

		ItemData item = attacker.ItemId >= 0 ? GameData.GetItem(attacker.ItemId) : null;

		weapon = new WeaponEntry
		{
			Name = item?.ItemName ?? attacker.ItemId switch
			{
				Attacker.Ramming => "Ramming",
				Attacker.OwnFighters => "Own fighters",
				Attacker.Augment => "Augments",
				_ => "Other"
			},
			Size = item is WeaponData ? item.SlotType.ToString() : ""
		};
		_weapons[attacker] = weapon;
		player.Weapons.Add(weapon);
		return weapon;
	}

	public void AddDamage(Attacker attacker, float damage)
	{
		if (damage > 0f && FindWeapon(attacker) is { } weapon)
			weapon.Damage += damage;
	}

	public void AddKill(Attacker attacker, bool counts)
	{
		if (FindWeapon(attacker) is not { } weapon)
			return;

		if (counts)
			weapon.Destroyed++;
		else
			weapon.ShotDown++;
	}

	// Without the part of the hull that is already gone
	public static float GetHull(RunState.PlayerState player) => player.Hull - player.HullWear;
	public static float GetArmor(RunState.PlayerState player) => player.Armor - player.ArmorWear;

	public void AddHullLoss(long playerId, float hull, float armor, bool isCollision)
	{
		if (_fight == null || !_players.TryGetValue(playerId, out PlayerEntry player))
			return;

		player.HullLost += Math.Max(hull, 0f);
		player.ArmorLost += Math.Max(armor, 0f);

		if (isCollision)
			player.HullLostToCollisions += Math.Max(hull, 0f);
	}

	public void AddDestroyed(long playerId, double seconds)
	{
		if (_fight == null || !_players.TryGetValue(playerId, out PlayerEntry player))
			return;

		player.IsDestroyed = true;
		player.Seconds = seconds;
	}

	public void AddPrime(Enemy enemy, double seconds)
	{
		if (_fight == null)
			return;

		var entry = new PrimeEntry
		{
			Name = Enemy.GetName(enemy.SceneFilePath),
			Trick = enemy.TrickKind.ToString()
		};

		_primes[enemy.Id] = (entry, seconds);
		_fight.Primes.Add(entry);
	}

	public void EndPrime(Enemy enemy, double seconds)
	{
		if (!_primes.Remove(enemy.Id, out var prime))
			return;

		prime.Entry.Seconds = seconds - prime.Since;
		prime.Entry.IsDestroyed = true;
	}

	private EnemyEntry FindEnemy(string name, bool isFlown)
	{
		EnemyEntry entry = _fight.Enemies.Find(other => other.Name == name && other.IsFlown == isFlown);

		if (entry == null)
			_fight.Enemies.Add(entry = new EnemyEntry { Name = name, IsFlown = isFlown });

		return entry;
	}

	// When it comes, and when an invader takes it over or leaves it
	public void WatchEnemy(Enemy enemy, bool isFlown, double seconds)
	{
		if (_fight == null)
			return;

		if (_enemies.TryGetValue(enemy.Id, out var last))
			last.Entry.Seconds += seconds - last.Since;

		EnemyEntry entry = FindEnemy(Enemy.GetName(enemy.SceneFilePath), isFlown);

		entry.Count++;
		_enemies[enemy.Id] = (entry, seconds);
	}

	public void LoseEnemy(Enemy enemy, double seconds)
	{
		if (!_enemies.Remove(enemy.Id, out var last))
			return;

		last.Entry.Seconds += seconds - last.Since;

		if (!enemy.IsAlive)
			last.Entry.Destroyed++;
	}

	public void AddEnemyDamage(string name, bool isFlown, float damage)
	{
		if (_fight != null)
			FindEnemy(name, isFlown).Damage += damage;
	}

	// What still happens after this doesn't count
	public void EndFight(bool isWon, double seconds)
	{
		if (_fight == null)
			return;

		_fight.IsWon = isWon;
		_fight.Seconds = seconds;

		foreach (PlayerEntry player in _fight.Players.Where(player => !player.IsDestroyed))
			player.Seconds = seconds;

		foreach (var (entry, since) in _primes.Values)
			entry.Seconds = seconds - since;

		foreach (var (entry, since) in _enemies.Values)
			entry.Seconds += seconds - since;

		_primes.Clear();
		_enemies.Clear();
		_run.Fights.Add(_fight);
		_fight = null;
		Save();
	}

	// =========================
	// UPGRADES
	// =========================

	// Offer is the places of the two, see RunState.GetOffer
	public void AddUpgrade(
		RunState state,
		long playerId,
		string source,
		int itemId,
		(int First, int Second) offer,
		int choice)
	{
		ItemData item = GameData.GetItem(itemId);
		string first = ItemUpgrades.Get(item, offer.First).Name;
		string second = ItemUpgrades.Get(item, offer.Second).Name;

		_run.Upgrades.Add(new UpgradeEntry
		{
			Stop = state.Stop + 1,
			Player = state.Players[playerId].Name,
			Source = source,
			Item = item.ItemName,
			Type = item.ItemName,
			Picked = choice == 0 ? first : second,
			Refused = choice == 0 ? second : first
		});
		Save();
	}

	public void AddAugment(RunState state, long playerId, string source, IEnumerable<Augment> offered, Augment picked)
	{
		_run.Augments.Add(new AugmentEntry
		{
			Stop = state.Stop + 1,
			Player = state.Players[playerId].Name,
			Source = source,
			Picked = AugmentTexts.GetName(picked),
			Offered = offered.Select(AugmentTexts.GetName).ToList()
		});
		Save();
	}

	// =========================
	// FILE
	// =========================

	public void End(string result)
	{
		_run.Result = result;
		Save();
	}

	// After everything that is worth keeping, so that it is there even when the game is
	// closed in the middle of a run
	private void Save()
	{
		DirAccess.MakeDirRecursiveAbsolute(Folder);

		using FileAccess file = FileAccess.Open(_path, FileAccess.ModeFlags.Write);

		if (file == null)
		{
			GD.PrintErr($"Could not write the log of the run: {FileAccess.GetOpenError()}");
			return;
		}

		file.StoreString(JsonSerializer.Serialize(_run, Options));
	}
}
