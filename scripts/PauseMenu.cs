using Godot;

// Opens with Esc on every screen. The game goes on behind it, because the
// others are still playing.
public partial class PauseMenu : CanvasLayer
{
	private const float PanelWidth = 340f;

	public bool IsOpen => Visible;

	private NetworkManager _network;
	private Label _codeLabel;
	private Button _leaveButton;

	// Leaving needs a second click
	private bool _isLeaveSure;

	public override void _Ready()
	{
		_network = GetNode<NetworkManager>("/root/NetworkManager");
		Layer = 50;
		Visible = false;

		Words.Apply(GetWindow());

		// First, because everything that is made in code asks for its colors
		if (Settings.Style == VisualStyle.Classic)
			UiLook.Apply(GetWindow());
		else
			VisualStyle.Apply(GetWindow());

		Build();

		if (FightInput.IsTouch)
		{
			AddChild(new TouchTips());

			// Letters stay sharp when a screen is shown bigger, see SheetView
			GetWindow().OversamplingOverride = 3f;
		}

		if (Settings.IsFullscreen)
			OptionsMenu.ApplyFullscreen(GetWindow());

	}

	private void Build()
	{
		// Catches the clicks that miss the buttons
		var shade = new ColorRect { Color = new Color(0f, 0f, 0.02f, 0.6f) };
		shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(shade);

		var center = new PopupRoom();
		AddChild(center);

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(PanelWidth, 0f) };
		center.AddChild(panel);

		var list = new VBoxContainer();
		list.AddThemeConstantOverride("separation", 10);
		panel.AddChild(list);

		var title = new Label
		{
			Text = "Menu",
			ThemeTypeVariation = "TitleLabel",
			HorizontalAlignment = HorizontalAlignment.Center
		};
		title.AddThemeFontSizeOverride("font_size", 24);
		list.AddChild(title);

		// Whoever lost the connection may need it again
		_codeLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
		list.AddChild(_codeLabel);
		_network.CodeChanged += Refresh;

		AddButton(list, "Back to the game").Pressed += Close;

		AddButton(list, "Options").Pressed += () => OptionsMenu.Open(this);
		_leaveButton = AddButton(list, "");
		_leaveButton.Pressed += OnLeavePressed;
		AddButton(list, "Quit game").Pressed += () => GetTree().Quit();
	}

	private static Button AddButton(VBoxContainer list, string text)
	{
		var button = new Button { Text = text, CustomMinimumSize = new Vector2(0f, 38f) };
		list.AddChild(button);
		return button;
	}

	// Milliseconds
	private const ulong SameBack = 250;
	private ulong _lastBack;

	// The back button of a phone does what Esc does: closes what is open, or opens this menu
	public override void _Notification(int what)
	{
		if (what != NotificationWMGoBackRequest)
			return;

		// Some phones report one press twice, which would close the menu again
		if (Time.GetTicksMsec() - _lastBack < SameBack)
			return;

		_lastBack = Time.GetTicksMsec();

		foreach (bool isPressed in new[] { true, false })
			Input.ParseInputEvent(new InputEventAction { Action = "ui_cancel", Pressed = isPressed });
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!@event.IsActionPressed("ui_cancel"))
			return;

		if (IsOpen)
			Close();

		// B on a controller only closes, and Start opens it
		else if (@event.Device != Gamepad.EventDevice)
			Open();

		GetViewport().SetInputAsHandled();
	}

	public void Open()
	{
		_isLeaveSure = false;
		Refresh();
		Visible = true;
		Sounds.Play(Sound.PopupOpen);
	}

	private void Close()
	{
		Visible = false;
		Sounds.Play(Sound.PopupClose);
	}

	private void Refresh()
	{
		_codeLabel.Visible = _network.IsInGame && _network.Code != "";
		_codeLabel.Text = Words.T($"Code of this party: {_network.Code}");
		_leaveButton.Visible = _network.IsInGame;

		string leave = _network.IsAlone ? "Leave to the main menu"
			: Multiplayer.IsServer() ? "Leave (ends the game for everyone)"
			: "Leave the game";

		_leaveButton.Text = _isLeaveSure ? "Click again to leave" : leave;
	}

	private void OnLeavePressed()
	{
		if (!_isLeaveSure)
		{
			_isLeaveSure = true;
			Refresh();
			return;
		}

		Close();
		_network.LeaveGame();
	}
}
