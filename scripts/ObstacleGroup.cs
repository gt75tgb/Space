using Godot;

// A number of the same obstacles in a layout.
[GlobalClass]
public partial class ObstacleGroup : Resource
{
	[Export]
	public PackedScene Scene { get; set; }

	[Export]
	public int Count { get; set; } = 1;

	// How far it reaches from its middle, to keep enough room around it
	[Export]
	public float Size { get; set; } = 100f;

	// Only turned by quarters, for things that are built in straight lines
	[Export]
	public bool IsStraight { get; set; }
}
