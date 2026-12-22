using System.Collections.Generic;
using System.Linq;

// The list of all twists. ThreatShare is how much of the threat of a fight they
// take, so that they don't simply make it harder. NeedsRocks is for those that
// need cover, and NeedsPlain for those that only fit when everything has to be
// destroyed.
public static class Twists
{
	public readonly record struct Twist(
		TwistKind Kind,
		string Name,
		string Text,
		int FirstRow,
		float ThreatShare = 0f,
		bool NeedsRocks = false,
		bool NeedsPlain = false)
	{
		// Those that do already are what comes in the middle of a fight
		public bool BringsEnemies => ThreatShare >= 0.25f;

		public bool IsCondition => Kind >= TwistKind.MeteorShower;

		public bool Fits(EncounterData fight, int row)
		{
			return FirstRow <= row &&
				(IsCondition || fight.HasSurprises) &&
				(!NeedsPlain || fight.IsPlain) &&
				(!NeedsRocks || fight.UsesLayouts) &&
				(!fight.IsBuilt || Kind is TwistKind.DarkSpace or TwistKind.IonStorm);
		}
	}

	private const int NeverByChance = 1000;

	private static readonly Twist[] All =
	{
		new(TwistKind.Wormhole, "Wormhole", "", 1, 0.35f),
		new(TwistKind.Veteran, "Veteran", "", 1, 0.25f),
		new(TwistKind.FallingBack, "Falling back", "", 1, 0f, false, true),
		new(TwistKind.Friend, "A friend", "", 1),
		new(TwistKind.Wreck, "Wreck", "", 1),
		new(TwistKind.Overload, "Overload", "", 1),
		new(TwistKind.CutOff, "Cut off", "", 2, 0.3f),

		new(TwistKind.Nemesis, "Nemesis", "", NeverByChance, 0.35f),

		new(TwistKind.MeteorShower, "Meteor shower",
			"Leave the red lanes. Meteors hit enemies too", 2, 0f),
		new(TwistKind.SolarFlare, "Solar flare",
			"Every 40 seconds shields break, unless you are behind a rock", 2, 0f, true),
		new(TwistKind.JumpGate, "Jump gate",
			"Enemies keep coming until the gate is destroyed", 2, 0.3f, false, true),
		new(TwistKind.DarkSpace, "Dark space",
			"You only see what is close or what fires", 2, 0.1f),
		new(TwistKind.IonStorm, "Ion storm",
			"Energy weapons need half the power, but shields charge half as fast", 2)
	};

	public static Twist Get(TwistKind kind) => All.First(twist => twist.Kind == kind);

	public static IEnumerable<Twist> Surprises => All.Where(twist => !twist.IsCondition);
	public static IEnumerable<Twist> Conditions => All.Where(twist => twist.IsCondition);
}
