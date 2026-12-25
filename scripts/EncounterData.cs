using Godot;

[GlobalClass]
public partial class EncounterData : Resource
{
	[Export]
	public int EncounterId { get; set; }

	[Export]
	public string EncounterName { get; set; }

	// What the party has to do
	[Export]
	public string Objective { get; set; }

	// The enemies that this is about. They get yellow arrows, and those that
	// protect others here come first.
	[Export]
	public Godot.Collections.Array<PackedScene> Targets { get; set; } = new();

	// The kind of map stop where this can happen
	[Export]
	public NodeType Type { get; set; }

	// Not used before this depth, from 0 to 29, see RunMap.GetDepth
	[Export]
	public int FirstRow { get; set; }

	// And not after this one, for fights that belong to one sector
	[Export]
	public int LastRow { get; set; } = int.MaxValue;

	// CombatEncounter.tscn or a scene that inherits it
	[Export]
	public PackedScene EncounterScene { get; set; }

	// Can happen among the obstacles of any layout
	[Export]
	public bool UsesLayouts { get; set; }

	// Below the name of a boss when the camera shows it, see BossEntrance
	[Export]
	public string BossLine { get; set; } = "";

	// Nothing unexpected in fights that are already a race
	[Export]
	public bool HasSurprises { get; set; } = true;

	// Its layout is a BuiltLayout: walls and corridors everywhere, so only the
	// conditions that don't fly through the arena fit
	[Export]
	public bool IsBuilt { get; set; }

	// Everything has to be destroyed, or every target
	public bool IsPlain => SceneName is "CombatEncounter.tscn" or "HuntEncounter.tscn";

	public string SceneName => EncounterScene.ResourcePath.GetFile();

	// The threat budget for one player on the first row of this fight. It buys
	// the squads, and the waves that aren't fixed.
	[Export]
	public int Threat { get; set; }

	// How much of that can be drones
	[Export]
	public float DroneShare { get; set; } = 0.3334f;

	// What the fight is built from. The first one is always part of it.
	[Export]
	public Godot.Collections.Array<SquadData> Squads { get; set; } = new();

	// How many times squads arrive. With 0 the planner decides, which means two
	// or three.
	[Export]
	public int SquadCount { get; set; }

	// Squads come one after the other for the whole fight, because the party has to
	// hold out or protect something. In all other fights they are there from the
	// start, and more of them come once at the most.
	[Export]
	public bool KeepsComing { get; set; }

	// Seconds until the first one, and between them. These three are only for fights
	// that keep coming.
	[Export]
	public float FirstSquadDelay { get; set; }

	[Export]
	public float SquadDelay { get; set; } = 30f;

	// The next one also comes a short moment after everything is destroyed
	[Export]
	public bool SquadsComeWhenClear { get; set; } = true;

	// For fights that are too short for a long way: they start closer to the ships
	[Export]
	public bool ArrivesClose { get; set; }

	// Squads come out of the hangar of a boss
	[Export]
	public bool FromHangar { get; set; }

	// How the first squad comes when there are rocks to hide behind, AtPlace
	// for any way
	[Export]
	public ArrivalKind FirstArrival { get; set; }

	// For fights that are too short to wait until there is room: when more enemies
	// are planned than fit, some of these come instead of many small ones, for the
	// same threat. Empty for all other fights.
	[Export]
	public Godot.Collections.Array<PackedScene> Heavies { get; set; } = new();

	// What belongs to the fight itself, such as leaders and freighters
	[Export]
	public Godot.Collections.Array<WaveData> Waves { get; set; } = new();
}
