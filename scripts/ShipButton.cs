using Godot;

// Opens the ShipPage from every screen of a run, but not in a fight or a short scene
public partial class ShipButton : CornerButton
{
	public const float Width = 140f;
	public const float TouchWidth = 164f;

	// Godot creates one of these without arguments when it loads the script
	public ShipButton()
	{
	}

	public ShipButton(FightView view, RunManager run) : base(view, run, "Your ship")
	{
	}

	protected override bool CanOpen => View.CanOpenShip;

	protected override Popup CreatePopup() => ShipPage.Open(View, Run);

	// Left of the credits, or in their place where there are none
	public static float GetRight(bool isArena) => FightInput.IsTouch
		? isArena ? -156f : -346f
		: isArena ? -125f : -260f;

	// Stands out while there is something to do
	protected override void Refresh()
	{
		if (!Run.State.Players.TryGetValue(View.PlayerId, out var player))
			return;

		OffsetRight = GetRight(Run.State.IsArena);
		OffsetLeft = OffsetRight - (FightInput.IsTouch ? TouchWidth : Width);

		bool hasNew = RunState.HasAugmentToPlace(player);

		ThemeTypeVariation = hasNew ? "MainButton" : "";
		TooltipText = hasNew ? "An augment in your storage fits on one of your weapons" : "";
	}
}
