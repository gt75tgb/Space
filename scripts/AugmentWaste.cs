using Godot;

// Throws an augment away for good. The storage has an end, so there has to be a way to make
// room.
public partial class AugmentWaste : Button
{
	private readonly AugmentScreen _screen;

	// Godot creates one of these without arguments when it loads the script
	public AugmentWaste()
	{
	}

	public AugmentWaste(AugmentScreen screen)
	{
		_screen = screen;
		Text = "Throw away";
		FocusMode = FocusModeEnum.None;
		Pressed += () => _screen.ThrowAway(_screen.Picked);
	}

	public override bool _CanDropData(Vector2 place, Variant data) => data.AsGodotObject() is AugmentSlot;

	public override void _DropData(Vector2 place, Variant data) => _screen.ThrowAway(data.AsGodotObject() as AugmentSlot);
}
