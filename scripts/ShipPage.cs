using Godot;

// The page "Your ship": the weapons with their augments (AugmentScreen), and everything that is
// on the ship and in the storage (GearPanel). There any time but in a fight, see ShipButton.
public partial class ShipPage : Control
{
	private static readonly Vector2 GearPlace = new(85f, 60f);
	private static readonly Vector2 HintPlace = new(0f, 12f);

	private readonly RunManager _run;
	private readonly AugmentScreen _augments;
	private readonly Control _gearPage = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly GearPanel _gear;
	private readonly Button _augmentTab;
	private readonly Button _gearTab;

	// Godot creates one of these without arguments when it loads the script
	public ShipPage()
	{
	}

	private ShipPage(RunManager run, Button augmentTab, Button gearTab, bool showsGear)
	{
		_run = run;
		_augmentTab = augmentTab;
		_gearTab = gearTab;
		CustomMinimumSize = AugmentScreen.PanelSize;

		_augments = new AugmentScreen(run);
		AddChild(_augments);

		_gear = new GearPanel(null, false, true) { Position = GearPlace, OpensAugments = () => Show(false) };

		Label hint = Popup.CreateLabel(
			FightInput.IsTouch || !Seats.IsSplit
				? FightInput.Adapt("Drag things between the ship and your storage, or click one")
				: "Pick something to move it",
			14,
			UiStyle.Quiet
		);

		hint.Position = HintPlace;
		hint.Size = new Vector2(AugmentScreen.PanelSize.X, 22f);
		hint.HorizontalAlignment = HorizontalAlignment.Center;
		_gearPage.AddChild(hint);
		_gearPage.AddChild(_gear);
		AddChild(_gearPage);

		augmentTab.Pressed += () => Show(false);
		gearTab.Pressed += () => Show(true);
		Show(showsGear);
	}

	public static Popup Open(Node parent, RunManager run, bool showsGear = false)
	{
		var buttons = new HBoxContainer();
		Button augments = AddTab(buttons, "Weapons and augments");
		Button gear = AddTab(buttons, "Equipment and storage");
		var close = new Button { Text = "Close", CustomMinimumSize = new Vector2(140f, 36f) };

		buttons.AddThemeConstantOverride("separation", 10);
		buttons.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
		buttons.AddChild(close);

		Popup popup = Popup.Open(parent, "Your ship", new ShipPage(run, augments, gear, showsGear), buttons, true);

		close.Pressed += popup.Close;
		return popup;
	}

	private static Button AddTab(HBoxContainer row, string text)
	{
		var tab = new Button
		{
			Text = text,
			ToggleMode = true,
			FocusMode = FocusModeEnum.None,
			CustomMinimumSize = new Vector2(220f, 36f)
		};

		tab.AddToGroup(PadCursor.TabGroup);
		row.AddChild(tab);
		return tab;
	}

	private void Show(bool showsGear)
	{
		_augments.Visible = !showsGear;
		_gearPage.Visible = showsGear;
		_augmentTab.SetPressedNoSignal(!showsGear);
		_gearTab.SetPressedNoSignal(showsGear);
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

	private void Refresh()
	{
		if (!IsInsideTree() || _run.State?.Players.TryGetValue(Seats.IdOf(this), out RunState.PlayerState player) != true)
			return;

		_gear.ShowPlayer(
			player,
			UiStyle.GetPlayerColor(_run.State.Players.Keys, Seats.IdOf(this)),
			_run.State.Depth,
			_run.State.Unlocks
		);
	}
}
