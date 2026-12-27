using Godot;

// Opens the AugmentScreen from every screen of a run. It is a part of the run scene, like the
// button of the menu, and closes what it has opened when a fight or a short scene starts.
public partial class ShipButton : Button
{
	private readonly Run _scene;
	private readonly RunManager _run;
	private Popup _popup;

	// Godot creates one of these without arguments when it loads the script
	public ShipButton()
	{
	}

	public ShipButton(Run scene, RunManager run)
	{
		_scene = scene;
		_run = run;
		Text = "Your ship";
		FocusMode = FocusModeEnum.None;
		SetAnchorsPreset(LayoutPreset.TopRight);

		OffsetTop = 14f;
		OffsetBottom = FightInput.IsTouch ? 74f : 48f;

		if (FightInput.IsTouch)
			AddThemeFontSizeOverride("font_size", 20);

		Pressed += Open;
	}

	public override void _Ready()
	{
		_run.RunChanged += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		_run.RunChanged -= Refresh;
	}

	public override void _Process(double delta)
	{
		bool canOpen = _scene.CanOpenShip;

		if (Visible == canOpen)
			return;

		Visible = canOpen;

		if (!canOpen && IsInstanceValid(_popup))
			_popup.QueueFree();
	}

	// Stands out while there is something to do
	private void Refresh()
	{
		if (!IsInsideTree() || _run.State?.Players.TryGetValue(Multiplayer.GetUniqueId(), out var player) != true)
			return;

		// Left of the credits, or in their place where there are none
		OffsetRight = FightInput.IsTouch
			? _run.State.IsArena ? -156f : -346f
			: _run.State.IsArena ? -125f : -260f;
		OffsetLeft = OffsetRight - (FightInput.IsTouch ? 164f : 140f);

		bool hasNew = RunState.HasAugmentToPlace(player);

		ThemeTypeVariation = hasNew ? "MainButton" : "";
		TooltipText = hasNew ? "An augment in your storage fits on one of your weapons" : "";
	}

	private void Open()
	{
		if (!IsInstanceValid(_popup) || _popup.IsQueuedForDeletion())
			_popup = AugmentScreen.Open(_scene, _run);
	}
}
