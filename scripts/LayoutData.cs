using Godot;

// The obstacles of an arena. Any fight that uses layouts can get any of them.
[GlobalClass]
public partial class LayoutData : Resource
{
	[Export]
	public int LayoutId { get; set; }

	[Export]
	public string LayoutName { get; set; }

	[Export]
	public PackedScene LayoutScene { get; set; }
}
