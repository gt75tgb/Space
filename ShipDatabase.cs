using Godot;

[GlobalClass]
public partial class ShipDatabase : Resource
{
	[Export]
	public Godot.Collections.Array<ShipData> Ships { get; set; } = new();
}
