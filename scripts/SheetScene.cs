using Godot;

// On the root of a scene that is a screen of its own. On a phone only a part of it is
// shown at a time, see SheetView.
public partial class SheetScene : Node
{
	// The child with everything that is made for 1152 × 648
	[Export]
	public string Sheet = "UI";

	// Before the children are there, so none of them notices that it was moved
	public override void _EnterTree()
	{
		SheetView.WrapIn(this, Sheet);
	}
}
