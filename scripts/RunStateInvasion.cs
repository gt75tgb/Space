using System.Collections.Generic;
using System.Linq;

// The part of the state that is about invaders: the players of an invasion who fly the enemies.
//
// They are never in Players. Votes, rewards, credits, the size of a fight and "is the whole
// party destroyed" all go through that, and none of it is about them.
public partial class RunState
{
	public class InvaderState
	{
		public string Name;

		// Stays the same for the whole run, and says whose shot has hit, see Attacker
		public int Number;

		// During the whole run, shown at the end
		public float Damage;
		public int ShipsDestroyed;
		public int EnemiesFlown;

		// The most damage that one enemy has done, and which one
		public float BestDamage;
		public string BestEnemy = "";

		// Host only: the one that they fly now, and what it has done
		public string CurrentEnemy = "";
		public float CurrentDamage;
	}

	public bool IsInvasion { get; private set; }

	// By the ID of the player, like Players
	public Dictionary<long, InvaderState> Invaders { get; } = new();

	// Those who have lost the connection. The game flies their enemies.
	private readonly List<InvaderState> _awayInvaders = new();

	// Those who are away too, in the order in which they came
	public IEnumerable<InvaderState> AllInvaders => Invaders.Values.Concat(_awayInvaders).OrderBy(invader => invader.Number);

	// Like FindAway
	public string FindAwayInvader(string name)
	{
		return name == "" && _awayInvaders.Count == 1 && _away.Count == 0
			? _awayInvaders[0].Name
			: AwayInvaders.FirstOrDefault(other => other == name);
	}

	public IEnumerable<string> AwayInvaders => _awayInvaders.Select(invader => invader.Name);

	// Nobody flies an enemy in the current fight: in a duel, and in the first fight of somebody
	// who has never fought before
	public bool AreInvadersOut { get; private set; }

	public InvaderState FindInvader(int number)
	{
		return Invaders.Values.Concat(_awayInvaders).FirstOrDefault(invader => invader.Number == number);
	}

	// Host only, before the run begins. Somebody who was an invader in a saved run keeps what
	// they have done. Whoever isn't here can still come later.
	public void SetInvaders(IEnumerable<LobbyManager.PlayerInfo> invaders)
	{
		_awayInvaders.AddRange(Invaders.Values);
		Invaders.Clear();

		foreach (LobbyManager.PlayerInfo invader in invaders)
			ReturnInvader(invader.Id, invader.Name);
	}

	// False when this player is no invader
	public bool SetInvaderAway(long id)
	{
		if (!Invaders.Remove(id, out InvaderState invader))
			return false;

		_awayInvaders.Add(invader);
		return true;
	}

	// A new one when nobody with that name is missing
	public void ReturnInvader(long id, string name)
	{
		InvaderState invader = _awayInvaders.Find(other => other.Name == name);

		if (invader == null)
		{
			int[] taken = Invaders.Values.Concat(_awayInvaders).Select(other => other.Number).ToArray();

			invader = new InvaderState { Name = name, Number = Enumerable.Range(0, taken.Length + 1).First(number => !taken.Contains(number)) };
		}

		_awayInvaders.Remove(invader);
		Invaders[id] = invader;
	}

	private Godot.Collections.Array WriteInvaders()
	{
		var all = new Godot.Collections.Array();

		foreach (var (id, invader) in Invaders
			.Select(pair => (pair.Key, pair.Value))
			.Concat(_awayInvaders.Select(invader => (0L, invader))))
		{
			all.Add(new Godot.Collections.Dictionary
			{
				["id"] = id,
				["name"] = invader.Name,
				["number"] = invader.Number,
				["damage"] = invader.Damage,
				["ships"] = invader.ShipsDestroyed,
				["flown"] = invader.EnemiesFlown,
				["best"] = invader.BestDamage,
				["best_enemy"] = invader.BestEnemy
			});
		}

		return all;
	}

	// Older saves have none
	private void ReadInvaders(Godot.Collections.Dictionary data)
	{
		if (!data.TryGetValue("invaders", out var all))
			return;

		IsInvasion = data["invasion"].AsBool();
		AreInvadersOut = data["no_invaders"].AsBool();

		foreach (var entry in all.AsGodotArray())
		{
			Godot.Collections.Dictionary read = entry.AsGodotDictionary();
			long id = read["id"].AsInt64();
			var invader = new InvaderState
			{
				Name = read["name"].AsString(),
				Number = read["number"].AsInt32(),
				Damage = read["damage"].AsSingle(),
				ShipsDestroyed = read["ships"].AsInt32(),
				EnemiesFlown = read["flown"].AsInt32(),
				BestDamage = read["best"].AsSingle(),
				BestEnemy = read["best_enemy"].AsString()
			};

			if (id != 0)
				Invaders[id] = invader;
			else
				_awayInvaders.Add(invader);
		}
	}
}
