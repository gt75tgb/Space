using System;
using System.Linq;
using Godot;

// The run that the host can continue later. Saved every time the party is
// back on the map, or picks packages in an arena, and gone when the run ends.
public static class SavedRun
{
	// One of each can wait at the same time
	private static string GetPath(RunMode mode) => mode switch
	{
		RunMode.Arena => "user://arena.save",
		RunMode.Daily => "user://daily.save",
		RunMode.Invasion => "user://invasion.save",
		_ => "user://run.save"
	};

	// Raise this when old saves can't be read any more
	private const int Format = 17;

	// Arenas from before this had a map with markets
	private const int OldestArenaFormat = 10;

	// 6 is from before the factions, 7 from before a sector could have two bosses, 8 from
	// before there were arenas, 10 from before daily runs and lost ships, 11 from before
	// players could go back to a stop, 12 from
	// before augments, 13 from when weapons of a kind still got better together, 14 from
	// when there were lost ships instead of clues, 15 from before the items of a lost
	// ship could be bought back, and 16 from before there were invaders. What they
	// don't have is filled in when they are read.
	private const int OldestFormat = 6;

	public static void Save(RunState state)
	{
		using FileAccess file = FileAccess.Open(GetPath(state.Mode), FileAccess.ModeFlags.Write);

		if (file == null)
		{
			GD.PrintErr($"Could not save the run: {FileAccess.GetOpenError()}");
			return;
		}

		file.StoreVar(new Godot.Collections.Dictionary
		{
			["format"] = Format,
			["state"] = state.ToDictionary()
		});
	}

	// Null when there is nothing that can be continued.
	public static RunState Load(RunMode mode)
	{
		if (!FileAccess.FileExists(GetPath(mode)))
			return null;

		try
		{
			using FileAccess file = FileAccess.Open(GetPath(mode), FileAccess.ModeFlags.Read);
			var data = file.GetVar().AsGodotDictionary();

			int oldest = mode == RunMode.Arena ? OldestArenaFormat : OldestFormat;
			int format = data["format"].AsInt32();

			if (format < oldest || format > Format)
				return null;

			return RunState.FromDictionary(data["state"].AsGodotDictionary());
		}
		catch (Exception error)
		{
			// A damaged file must not keep anyone out of the lobby
			GD.PrintErr($"Could not read the saved run: {error.Message}");
			return null;
		}
	}

	public static void Delete(RunMode mode)
	{
		if (FileAccess.FileExists(GetPath(mode)))
			DirAccess.RemoveAbsolute(GetPath(mode));
	}

	// For example "stop 4 of 36, Hard, Anna, Ben". In an arena the wave that comes next.
	public static string Describe(RunState state)
	{
		string names = string.Join(", ", state.Players.Values.Select(player => player.Name));

		string where = state.IsArena
			? Words.T($"wave {state.BeatenWaves + 1}")
			: Sectors.DescribeStop(state.Stop);

		if (state.IsDaily)
			where = Words.T($"{DailyRun.Describe(state.DailyDate)}, {where}");

		return Words.T($"{where}, {state.Rules.Name}, {names:raw}");
	}
}
