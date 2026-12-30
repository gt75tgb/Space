using System.Collections.Generic;
using System.Linq;
using Godot;

// Puts what happens in a fight into short lines, so that players know what comes
// and from where.
public static class Radio
{
	private static readonly Dictionary<string, string> Squads = new()
	{
		["Swarm"] = "A swarm of drones",
		["Patrol"] = "Gunships",
		["Raiders"] = "Raiders. Watch out for what is inside of the big ones",
		["Bombers"] = "Torpedo bombers",
		["Missile nest"] = "Missile ships",
		["Missile line"] = "Missile frigates",
		["Wall"] = "Bulwarks. Get behind them",
		["Hunters"] = "Phantoms, they jump",
		["Miners"] = "Minelayers",
		["Brood"] = "A carrier",
		["Jammer guard"] = "A jammer with guards",
		["Strike wing"] = "Bombers in formation. Leave their lane",
		["Boarders"] = "Boarding craft. Don't let them get close",
		["Screen"] = "A screener. It shoots down missiles",
		["Fog"] = "Ships that hide in smoke",
		["Fire ships"] = "Fire ships! Keep them away",
		["Cruiser"] = "A cruiser",
		["Aegis"] = "A big shield. Fly into it, or break it",
		["Battery"] = "Heavy artillery. Keep moving",
		["Assault"] = "Assault gunships. Get to their sides",
		["Flares"] = "Swarm frigates. Stay out of their fans",
		["Tether"] = "Two ships with a beam between them. Destroy one",
		["Battle carrier"] = "A battle carrier. Its turrets stop missiles",
		["Bandits"] = "Bandits. Their beams get stronger",
		["Shards"] = "Shards, a swarm of splinters",
		["Flints"] = "Flints. They come in fast runs",
		["Basalts"] = "A Basalt. Watch out for its Spikes",
		["Obelisks"] = "Obelisks. Leave their line when it turns bright",
		["Monoliths"] = "Monoliths. Get behind their wall",
		["Geode"] = "A Geode, full of Shards",
		["Cairn"] = "A Cairn. Break it before it is close",
		["Barbs"] = "Barbs. Small, but each one has a laser",
		["Sickles"] = "Sickles. Get out of their beams",
		["Pincers"] = "A Pincer. One of its two lasers is always ready",
		["Spindles"] = "Spindles. Leave the red line, or hide",
		["Husk"] = "A Husk. Fly into its shield, or break it",
		["Harrow"] = "A Harrow, full of Barbs"
	};

	private static readonly string[] Directions =
	{
		"east", "southeast", "south", "southwest", "west", "northwest", "north", "northeast"
	};

	// On the screen north is up
	public static string GetDirection(Vector2 from, Vector2 to)
	{
		int eighth = Mathf.RoundToInt(from.AngleToPoint(to) / (Mathf.Pi / 4f));
		return Directions[Mathf.PosMod(eighth, Directions.Length)];
	}

	// In English, because the host sends it. Words.Read knows how it is put together.
	public static string Describe(PlannedWave wave, IReadOnlyCollection<Arrival> arrivals, Vector2 party)
	{
		string who = wave.IsHeavy
			? "Heavy ships"
			: Squads.GetValueOrDefault(wave.Squad.SquadName, wave.Squad.SquadName);

		string where = wave.Kind switch
		{
			ArrivalKind.TwoSides => "From two sides",
			ArrivalKind.Around => "All around us",
			ArrivalKind.Ambush => "Behind the rocks",
			ArrivalKind.Hangar => "Out of the hangar",
			_ when arrivals.Count == 0 => "Incoming",
			_ => Capitalize(GetDirection(
				party,
				arrivals.Aggregate(Vector2.Zero, (sum, arrival) => sum + arrival.Position) / arrivals.Count
			))
		};

		return $"{where}: {char.ToLower(who[0])}{who[1..]}";
	}

	private static string Capitalize(string text) => char.ToUpper(text[0]) + text[1..];
}
