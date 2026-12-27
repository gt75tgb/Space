using System;
using System.Linq;
using Godot;

// To try augments out without finding them first. After "--" these go into the storage of
// everybody in a new run, where any weapon of theirs can get them:
//
//     -- --augments=PlasmaFire,Focus,HeavyRounds
//
// Only the host needs it. Does nothing in an exported game.
public static class TestAugments
{
	private const string Start = "--augments=";

	public static void Give(RunState state)
	{
		if (!OS.IsDebugBuild())
			return;

		string[] names = OS.GetCmdlineUserArgs()
			.Where(argument => argument.StartsWith(Start))
			.SelectMany(argument => argument[Start.Length..].Split(','))
			.ToArray();

		foreach (string name in names)
		{
			if (!Enum.TryParse(name, out Augment augment) || !Augments.IsKnown(augment))
			{
				GD.PrintErr($"No augment with that name: {name}");
				continue;
			}

			foreach (RunState.PlayerState player in state.Players.Values)
				player.StoredAugments.Add(augment);
		}
	}
}
