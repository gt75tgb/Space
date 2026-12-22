using System;
using System.Linq;
using Godot;

// The run that the host can continue later. Saved every time the party is
// back on the map, and gone when the run ends.
public static class SavedRun
{
	private const string Path = "user://run.save";

	// Raise this when old saves can't be read any more
	private const int Format = 7;

	// Before the factions. What it doesn't have is filled in when it is read.
	private const int OldestFormat = 6;

	public static void Save(RunState state)
	{
		using FileAccess file = FileAccess.Open(Path, FileAccess.ModeFlags.Write);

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
	public static RunState Load()
	{
		if (!FileAccess.FileExists(Path))
			return null;

		try
		{
			using FileAccess file = FileAccess.Open(Path, FileAccess.ModeFlags.Read);
			var data = file.GetVar().AsGodotDictionary();

			if (data["format"].AsInt32() is < OldestFormat or > Format)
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

	public static void Delete()
	{
		if (FileAccess.FileExists(Path))
			DirAccess.RemoveAbsolute(Path);
	}

	// For example "stop 4 of 30, Anna and Ben"
	public static string Describe(RunState state)
	{
		string names = string.Join(", ", state.Players.Values.Select(player => player.Name));

		return $"{Sectors.DescribeStop(state.Depth)}, {state.Rules.Name}, {names}";
	}
}
