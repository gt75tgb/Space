using Godot;

[GlobalClass]
public partial class EncounterDatabase : Resource
{
	[Export]
	public Godot.Collections.Array<EncounterData> Encounters { get; set; } = new();

	[Export]
	public Godot.Collections.Array<LayoutData> Layouts { get; set; } = new();
}
