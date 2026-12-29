using Godot;

// Opens with Esc on every screen. The game goes on behind it, because the
// others are still playing. In split screen every part has one of its own besides.
public partial class PauseMenu : CanvasLayer
{
	private const float PanelWidth = 340f;

	public bool IsOpen => Visible;

	private NetworkManager _network;
	private Label _codeLabel;
	private Button _leaveButton;
	private Button _stopButton;

	// The part of the screen that it is for, null for the whole window
	private readonly SeatView _part;

	// Leaving needs a second click
	private bool _isLeaveSure;
	private bool _isStopSure;

	public PauseMenu()
	{
	}

	public PauseMenu(SeatView part) => _part = part;

	public override void _Ready()
	{
		_network = GetNode<NetworkManager>("/root/NetworkManager");
		Layer = 50;
		Visible = false;

		if (_part == null)
			PrepareGame();

		Build();

		if (FightInput.IsTouch)
			AddChild(new TouchTips());
	}

	// Only once, when the game starts
	private void PrepareGame()
	{
		Words.Apply(GetWindow());

		// First, because everything that is made in code asks for its colors
		if (Settings.Style == VisualStyle.Classic)
			UiLook.Apply(GetWindow());
		else
			VisualStyle.Apply(GetWindow());

		// Letters stay sharp when a screen is shown bigger, see SheetView
		if (FightInput.IsTouch)
			GetWindow().OversamplingOverride = 3f;

		if (Settings.IsFullscreen)
			OptionsMenu.ApplyFullscreen(GetWindow());
	}

	public override void _ExitTree()
	{
		_network.CodeChanged -= Refresh;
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

		_stopButton = AddButton(list, "");
		_stopButton.Pressed += OnStopPressed;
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
		_isLeaveSure = _isStopSure = false;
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
		_stopButton.Visible = _part != null && GetNode<RunManager>("/root/RunManager").CanLeaveSeat;
		_stopButton.Text = _isStopSure ? FightInput.Adapt("Click again to stop") : "Stop playing, the others go on";

		string leave = Seats.IsSplit ? "Leave (ends the game for everyone)"
			: _network.IsAlone ? "Leave to the main menu"
			: Multiplayer.IsServer() ? "Leave (ends the game for everyone)"
			: "Leave the game";

		_leaveButton.Text = _isLeaveSure ? FightInput.Adapt("Click again to leave") : leave;
	}

	// Only this person
	private void OnStopPressed()
	{
		if (!_isStopSure)
		{
			_isStopSure = true;
			Refresh();
			return;
		}

		// The view goes away with everything that is on it, so not in the middle of its click
		Seat seat = Seats.Of(this);
		var run = GetNode<RunManager>("/root/RunManager");

		Close();
		Callable.From(() => run.LeaveSeat(seat)).CallDeferred();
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
