using System.Collections.Generic;
using System.Linq;

// How the ship of a player looked at some moment: what it was and what was on it. The elite
// BadShip is built from one.
public sealed class ShipCopy
{
	public string Name { get; private init; }
	public int ShipId { get; private init; }
	public int Armor { get; private init; }

	// There are packages instead of markets
	public bool IsFromArena { get; private init; }

	// Mount ID -> item ID, like in PlayerState
	public Dictionary<int, int> Equipped { get; private init; }

	// What everybody calls the enemy that flies it
	public string Title => Words.T($"Bad {Name:raw}");

	public static ShipCopy Take(RunState.PlayerState player, bool isArena)
	{
		return new ShipCopy
		{
			Name = player.Name,
			ShipId = player.ShipId,
			Armor = player.Armor,
			IsFromArena = isArena,
			Equipped = new Dictionary<int, int>(player.Equipped)
		};
	}

	public Godot.Collections.Dictionary ToDictionary()
	{
		return new Godot.Collections.Dictionary
		{
			["name"] = Name,
			["ship"] = ShipId,
			["armor"] = Armor,
			["arena"] = IsFromArena,
			["mounts"] = Equipped.Keys.ToArray(),
			["items"] = Equipped.Values.ToArray()
		};
	}

	// Null when there is none, also in older saves
	public static ShipCopy Read(Godot.Collections.Dictionary data, string key)
	{
		if (!data.TryGetValue(key, out var value) || value.AsGodotDictionary() is not { Count: > 0 } copy)
			return null;

		return new ShipCopy
		{
			Name = copy["name"].AsString(),
			ShipId = copy["ship"].AsInt32(),
			Armor = copy["armor"].AsInt32(),
			IsFromArena = copy["arena"].AsBool(),
			Equipped = copy["mounts"].AsInt32Array()
				.Zip(copy["items"].AsInt32Array())
				.Where(pair => GameData.GetItem(pair.Second) != null)
				.ToDictionary(pair => pair.First, pair => pair.Second)
		};
	}
}
