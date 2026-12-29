using Godot;

// The loadout in split screen: one ShipSetup in each part of the screen
public partial class SplitLoadout : Node
{
	public override void _Ready()
	{
		var split = new SplitScreen(isFight: false);

		AddChild(split);

		foreach (SeatView part in split.Parts)
			part.AddChild(GD.Load<PackedScene>("res://ShipSetup.tscn").Instantiate());
	}
}
