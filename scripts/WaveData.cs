using Godot;

// A group of enemies that arrives at the same time.
[GlobalClass]
public partial class WaveData : Resource
{
	[Export]
	public PackedScene Enemy { get; set; }

	[Export]
	public int Count { get; set; } = 1;

	// Middle of the group. The middle of the arena is (0, 0).
	[Export]
	public Vector2 Position { get; set; }

	// Where the group looks: 0 is up, 90 is right
	[Export]
	public float FacingDegrees { get; set; }

	// Distance between the enemies, which arrive side by side
	[Export]
	public float Spacing { get; set; } = 150f;

	// Seconds after the previous wave
	[Export]
	public float Delay { get; set; }

	// Only comes with at least this many players, or from this map row on. Rows
	// are counted from 0.
	[Export]
	public int MinPlayers { get; set; } = 1;

	// And at the most this many, 0 without a limit
	[Export]
	public int MaxPlayers { get; set; }

	[Export]
	public int FirstRow { get; set; }

	// How many more there are for every player after the first
	[Export]
	public int PerExtraPlayer { get; set; }

	// Part of the fight itself, such as a leader or a freighter. Always comes
	// like this and doesn't use up any threat budget.
	[Export]
	public bool IsFixed { get; set; }

	// Destroying it wins the fight
	[Export]
	public bool IsLeader { get; set; }

	// Which group of bodies it belongs to, see Enemy.Chain
	[Export]
	public int Chain { get; set; }

	// How much hull, armor and shield it has, as a part of the normal amount
	[Export]
	public float Toughness { get; set; } = 1f;

	// Comes from a random edge of the arena instead of Position
	[Export]
	public bool RandomSide { get; set; }

	// With more than one player, half of it comes from the opposite side
	[Export]
	public bool SplitsUp { get; set; }

	// Also comes a short moment after everything before it is destroyed
	[Export]
	public bool ComesWhenClear { get; set; }

	public bool IsFor(int players)
	{
		return players >= MinPlayers && (MaxPlayers <= 0 || players <= MaxPlayers);
	}
}
