using System;
using System.Linq;
using Godot;

// To try the tricks of prime enemies out without waiting for one. After "--" this gives
// that trick to every prime enemy that it fits, and there is one in every fight:
//
//     -- --prime=BattleOrders
//
// Only the host needs it. Does nothing in an exported game.
public static class TestPrimes
{
	private const string Start = "--prime=";

	private static bool _hasLooked;
	private static PrimeTrick? _trick;

	// Null without it
	public static PrimeTrick? Trick
	{
		get
		{
			if (!_hasLooked)
			{
				_hasLooked = true;
				_trick = Read();
			}

			return _trick;
		}
	}

	private static PrimeTrick? Read()
	{
		string name = OS.IsDebugBuild()
			? OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith(Start))?[Start.Length..]
			: null;

		if (name == null)
			return null;

		if (Enum.TryParse(name, out PrimeTrick trick) && trick != PrimeTrick.None)
			return trick;

		GD.PrintErr($"No trick with that name: {name}");
		return null;
	}
}
