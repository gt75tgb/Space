using Godot;

// One kind of enemy in a squad.
[GlobalClass]
public partial class SquadMember : Resource
{
	[Export]
	public PackedScene Enemy { get; set; }

	// How many a squad always has
	[Export]
	public int Count { get; set; } = 1;

	// How many it can have when there is threat left to spend
	[Export]
	public int Max { get; set; } = 1;

	// In the second row
	[Export]
	public bool IsBehind { get; set; }

	// On rows where this enemy doesn't come yet the squad does without it.
	// Otherwise the whole squad stays away.
	[Export]
	public bool IsOptional { get; set; }
}
