using Godot;

// What this player has reached over all runs. In a file of its own, so that the
// options can be thrown away without losing it.
public static class Progress
{
	private const string Path = "user://progress.cfg";

	private static ConfigFile _file;

	private static ConfigFile File
	{
		get
		{
			if (_file != null)
				return _file;

			_file = new ConfigFile();
			_file.Load(Path);
			return _file;
		}
	}

	// The highest NG+ level that is open, 0 before the first won run
	public static int HighestLevel
	{
		get => Mathf.Clamp(File.GetValue("runs", "highest_level", 0).AsInt32(), 0, RunRules.MaxLevel);
		private set => Save("runs", "highest_level", value);
	}

	// The highest one that was beaten, -1 for none
	public static int BeatenLevel
	{
		get => File.GetValue("runs", "beaten_level", -1).AsInt32();
		private set => Save("runs", "beaten_level", value);
	}

	public static int WonRuns
	{
		get => File.GetValue("runs", "won", 0).AsInt32();
		private set => Save("runs", "won", value);
	}

	// How often an elite or a boss was beaten
	public static int CountBeaten(int encounterId)
	{
		return File.GetValue("beaten", encounterId.ToString(), 0).AsInt32();
	}

	public static void AddBeaten(int encounterId)
	{
		Save("beaten", encounterId.ToString(), CountBeaten(encounterId) + 1);
	}

	// Every machine calls this for itself when a run is won. Returns the level that
	// is open now and wasn't before, null when there is none.
	public static int? AddWin(RunRules rules)
	{
		WonRuns++;
		BeatenLevel = Mathf.Max(BeatenLevel, rules.Level);

		int next = rules.Level + 1;

		if (rules.Difficulty == Difficulty.Easy || next <= HighestLevel || next > RunRules.MaxLevel)
			return null;

		HighestLevel = next;
		return next;
	}

	// The most waves of an arena that were beaten, 0 without any
	public static int GetBestWave(Difficulty difficulty)
	{
		return File.GetValue("arena", difficulty.ToString(), 0).AsInt32();
	}

	// Every machine calls this for itself after every wave. Whether that is a new record.
	public static bool AddWaves(Difficulty difficulty, int waves)
	{
		if (waves <= GetBestWave(difficulty))
			return false;

		Save("arena", difficulty.ToString(), waves);
		return true;
	}

	// Which faction gets the XP, None until the first pick
	public static Faction PickedFaction
	{
		get => (Faction)File.GetValue("factions", "picked", (int)Faction.None).AsInt32();
		set => Save("factions", "picked", (int)value);
	}

	public static int GetXp(Faction faction)
	{
		return File.GetValue("factions", faction.ToString(), 0).AsInt32();
	}

	public static FactionLevels FactionLevels => new(
		Factions.GetLevel(GetXp(Faction.Meridian)),
		Factions.GetLevel(GetXp(Faction.Skarn))
	);

	// A saved run can only be continued by its host, so a few of them are enough
	private const int RememberedRuns = 30;

	// XP for the stops of a run that didn't give any yet. The same stop never counts
	// twice, also when a saved run is continued from before it. Returns the new XP.
	public static int AddStops(Faction faction, int runId, int stops)
	{
		string run = runId.ToString();
		int paid = File.GetValue("faction_runs", run, 0).AsInt32();

		if (faction == Faction.None || stops <= paid)
			return 0;

		int xp = (stops - paid) * Factions.XpPerStop;

		File.SetValue("factions", faction.ToString(), GetXp(faction) + xp);
		File.SetValue("faction_runs", run, stops);

		// The oldest one is the first
		string[] runs = File.GetSectionKeys("faction_runs");

		if (runs.Length > RememberedRuns)
			File.EraseSectionKey("faction_runs", runs[0]);

		File.Save(Path);
		return xp;
	}

	// Whether a page of News was shown before
	public static bool HasSeen(string newsId)
	{
		return File.GetValue("news", newsId, false).AsBool();
	}

	public static void SetSeen(string newsId)
	{
		Save("news", newsId, true);
	}

	private static void Save(string section, string key, Variant value)
	{
		File.SetValue(section, key, value);
		File.Save(Path);
	}
}
