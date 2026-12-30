using System.Collections.Generic;
using System.Linq;
using Godot;

// The enemies in the logbook: which ones there are, and one line about each that isn't
// about how to beat it, because that is the Tip in its scene. A new enemy needs a line here.
public static class EnemyBook
{
	public sealed record Entry(string Scene, string Lore, bool IsLeader = false)
	{
		public PackedScene Load() => GD.Load<PackedScene>($"res://enemies/{Scene}.tscn");
	}

	public sealed record Group(string Name, Entry[] Entries);

	public static readonly Group[] Groups =
	{
		new("Pirates and raiders", new Entry[]
		{
			new("drone", "Nobody builds them any more. They build each other, and every year they are a bit smaller."),
			new("strike_craft", "Four pilots, four engines, and one insurance policy."),
			new("dart", "The first ones were lifeboats. Somebody took out the seats."),
			new("leech", "Made to empty old batteries on scrapyards. It can't tell the difference."),
			new("breacher", "The clamp is from a harbor crane. The person inside of it used to be a dentist."),
			new("cutter", "The Unsung cut wrecks with these. A few of their pilots don't like to wait for the wreck."),
			new("fire_ship", "Nobody is on board. Whoever sends it always says a few words first, just in case."),
			new("thief", "Takes one crate, and has never fired a gun. In the camps of the refugees they name children after the first one."),
			new("gunship", "Accord police, until nine days ago. The badge below the paint still answers to its number."),
			new("missile_frigate", "Every missile costs more than the ship. That is why they fire them from so far away."),
			new("lancer", "A mining beam on an engine. It needs a while to warm up, and so does the pilot."),
			new("minelayer", "They write down where every mine is. They sell the maps, and then they lay new ones."),
			new("shield_tender", "Most of the crew are nurses. They are paid by the hour and never ask by whom."),
			new("welder", "Repairs everything that is broken. Some of them have repaired both sides of the same fight."),
			new("screener", "Its gunners train on hail. On some moons they are heroes."),
			new("veil", "The smoke is burnt coffee, mostly. Nobody has found anything that works better."),
			new("torpedo_bomber", "Every torpedo has a name on it. It is never the name of the one it hits."),
			new("bulwark", "The plate is a piece of a gate that is not needed any more. It has already seen worse."),
			new("splitter", "Four drones share one hull, because it is cheaper. They don't get along."),
			new("escort_carrier", "Its fighters fly home for lunch. Nothing in space is more punctual."),
			new("phantom", "Its engine jumps before the pilot decides to. They only find out where when they are there."),
			new("jammer", "Plays one note on every channel. The crew has not heard anything else for years."),
			new("corsair", "Captains who were famous once. They collect the guns of those who still are."),
			new("bandit", "Its laser was made to melt ice. Every village out here has a story about one."),
			new("trebuchet", "The bomb leaves here and arrives there. Nobody likes to think about where it is in between."),
			new("carrier", "Forty pilots live in there, and nine craft. They draw straws every morning."),
			new("cruiser", "Built by the Accord to end the war. Then the money was needed for something else, so it was sold."),
			new("assault_gunship", "The same badge as the small ones. This one says: Harbor police, crowd control."),
			new("swarm_frigate", "Ten missiles for the price of one. All ten of them are a bit offended by that."),
			new("monitor", "It has never seen what it hits. The crew asks on the radio, and is always polite."),
			new("aegis", "The bubble was made for a city. The city moved out and forgot to turn it off."),
			new("battle_carrier", "The first thing it does in a new system is to ask for a berth. The answer is always yes."),
			new("tether_pair", "Two brothers who don't talk to each other. The beam is the only thing they still agree on."),
			new("freighter", "Everything on board belongs to somebody else. That also goes for the captain."),
			new("siege_platform", "It was towed here to guard something. The something was stolen a long time ago.")
		}),
		new("Lithoids", new Entry[]
		{
			new("shard", "A splinter of somebody. It repeats one note of the song, as loudly as it can."),
			new("flint", "They were the scouts of the Accord. It still flies its old patrol, only for the other side."),
			new("obelisk", "Two shots, then a pause, so that the others could run. There are no others any more."),
			new("basalt", "Cut one open and you find rings, like in a tree. The last one is black."),
			new("monolith", "It stood in front of a human city for sixty years, and nobody got past it. It thinks that it still does."),
			new("geode", "If you hold an ear against it, you hear names. It still calls its pilots home every evening."),
			new("cairn", "Six of them held on to each other when the tuning began. They still do, for as long as they can.")
		}),
		new("Insectoids", new Entry[]
		{
			new("barb", "It lives for one day. It never uses more than a few minutes of it."),
			new("sickle", "It flies ahead of the Choir and makes room for it. Where it has been, it is very quiet."),
			new("spindle", "It spins its beam out of the light of Ananke. This close to the Loom it never has to stop."),
			new("pincer", "One arm holds the light, the other one waits. It is the same with their queens."),
			new("husk", "There is nothing in there any more. The shield goes on without it."),
			new("harrow", "A nest that has learned to fly. It hums, and the Barbs know every word.")
		}),
		new("Caretakers", new Entry[]
		{
			new("tick", "Five of them share one moment, and all of them are very punctual."),
			new("pendulum", "It sweeps the same place twice. The second time it isn't there any more."),
			new("sundial", "There is no sun where it works. The shadow comes anyway, and it is always on time."),
			new("hourglass", "It can turn everybody back but itself. The others never say thank you, because for them it hasn't happened."),
			new("escapement", "It lets time through, one step after the other. Somebody has to.")
		}),
		new("Bosses", new Entry[]
		{
			new("vanguard", "It was built to keep the Skarn out. When the shells ran out and nobody sent more, it opened the gate.", true),
			new("flagship", "Three captains gave up, so that their families may live. None of them has asked since then if they do.", true),
			new("hive_head", "It eats its way through the worlds of the lithoids. One of its heads is always a second late.", true),
			new("kraken", "It lives between the stars, and comes when something big dies. It has never had so much to eat as in this war.", true),
			new("capital_core", "Below the black shell there are windows.", true),
			new("ring_eye", "The Skarn think that it is a heater. They have put a gun into it, and their eggs next to it.", true)
		}),
		new("Elites", new Entry[]
		{
			new("minefield_captain", "Has counted the mines so often that the captain dreams of numbers. None of them is missing.", true),
			new("warden", "It guards a road that nobody uses. Asking it why makes it very angry.", true),
			new("ace", "Paints a line on the wing for every win. The wings have been replaced twice, because they were full.", true),
			new("foundry_core", "It was told to build until somebody says stop. Whoever was meant to say it has retired.", true),
			new("harvester", "It eats what is left of battles. When there are none, it starts one.", true),
			new("silent_one", "Its crew has not spoken for eleven years. They won't even complain when you win.", true),
			new("siegebreaker", "It won the siege. Then everybody went home, and nobody told it.", true),
			new("mirror", "The plates were polished for a wedding. It was a very short one.", true),
			new("commander", "Gives orders on nine channels at once. Eight of them are music.", true),
			new("binary", "One engine, one mind, two ships. Never ask which of them is the first one.", true),
			new("reaver", "Whatever it takes from you, somebody else has lost before. It keeps the receipts.", true),
			new("colossus", "It led the armies of the Accord for sixty years and never lost a battle. It asked for help until the end.", true),
			new("nemesis", "It collects wrecks that nobody has lost. All of them have your colors, and it knows every one by heart.", true),
			new("maw", "The insectoids don't fear it. They feed it, and they are very careful with the spoon.", true),
			new("midnight", "It has a list, and your name is on every page of it. It isn't angry.", true),
			new(BadShip.SceneName, "One of your mornings didn't close behind you. It flies like you, it has your guns, and it wants to go home, too.", true)
		})
	};

	private static readonly Dictionary<string, Entry> Entries =
		Groups.SelectMany(group => group.Entries).ToDictionary(entry => entry.Scene);

	// Both ships of a pair are the same line
	private static readonly Dictionary<string, string> Others = new() { ["tether_partner"] = "tether_pair" };

	// The name in the logbook for the scene of an enemy, null for all that aren't in there
	public static string Find(string scenePath)
	{
		string scene = scenePath.GetFile().GetBaseName();

		scene = Others.GetValueOrDefault(scene, scene);
		return Entries.ContainsKey(scene) ? scene : null;
	}

	// Leaders are counted by the fights that were won against them, all others one by one
	public static int CountDestroyed(Entry entry)
	{
		return entry.IsLeader
			? GetFights(entry).Sum(fight => Progress.CountBeaten(fight.EncounterId))
			: Progress.CountDestroyed(entry.Scene);
	}

	// Leaders have the name of their fight, because parts of a boss have strange ones
	public static string GetName(Entry entry)
	{
		return GetFights(entry).FirstOrDefault()?.EncounterName ?? Enemy.GetName(entry.Scene);
	}

	private static IEnumerable<EncounterData> GetFights(Entry entry)
	{
		return !entry.IsLeader
			? Enumerable.Empty<EncounterData>()
			: GameData.Encounters.Encounters.Where(fight =>
				fight.Type is NodeType.Elite or NodeType.Boss &&
				fight.Targets.Count > 0 &&
				Find(fight.Targets.Last().ResourcePath) == entry.Scene);
	}
}
