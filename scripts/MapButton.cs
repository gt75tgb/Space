using Godot;

// Shows the map at every stop, only to look at. Not on the map itself, and an arena has none.
public partial class MapButton : CornerButton
{
	private const float Width = 80f;
	private const float TouchWidth = 110f;
	private const float Gap = 8f;

	// Godot creates one of these without arguments when it loads the script
	public MapButton()
	{
	}

	public MapButton(FightView view, RunManager run) : base(view, run, "Map")
	{
	}

	protected override bool CanOpen =>
		View.CanOpenShip &&
		!Run.State.IsArena &&
		(Run.CurrentPhase != RunManager.Phase.Map || Run.IsBack(View.PlayerId));

	protected override Popup CreatePopup() => MapScreen.OpenToLook(View);

	// Left of the one for the ship
	protected override void Refresh()
	{
		OffsetRight = ShipButton.GetRight(false) - (FightInput.IsTouch ? ShipButton.TouchWidth : ShipButton.Width) - Gap;
		OffsetLeft = OffsetRight - (FightInput.IsTouch ? TouchWidth : Width);
	}
}
