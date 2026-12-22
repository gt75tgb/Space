using Godot;

[GlobalClass]
public partial class EventDatabase : Resource
{
	[Export]
	public Godot.Collections.Array<EventData> Events { get; set; } = new();
}
