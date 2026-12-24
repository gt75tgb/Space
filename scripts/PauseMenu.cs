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
	private Button _quitButton;

	// Leaving needs a second click
	private bool _isLeaveSure;
	private bool _isQuitSure;

	public override void _Ready()
	{
		_network = GetNode<NetworkManager>("/root/NetworkManager");
		Layer = 50;
		Visible = false;
		Build();

		if (Settings.IsFullscreen)
			OptionsMenu.ApplyFullscreen(GetWindow());

		if (Settings.Style != VisualStyle.Classic)
			VisualStyle.Apply(GetWindow());
	}

	private void Build()
	{
		// Catches the clicks that miss the buttons
		var shade = new ColorRect { Color = new Color(0f, 0f, 0.02f, 0.6f) };
		shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(shade);

		var center = new CenterContainer();
		center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(center);

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(PanelWidth, 0f) };
		center.AddChild(panel);

		var list = new VBoxContainer();
		list.AddThemeConstantOverride("separation", 10);
		panel.AddChild(list);

		var title = new Label
		{
			Text = "Menu",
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
		_quitButton = AddButton(list, "");
		_quitButton.Pressed += OnQuitPressed;
	}

	private static Button AddButton(VBoxContainer list, string text)
	{
		var button = new Button { Text = text, CustomMinimumSize = new Vector2(0f, 38f) };
		list.AddChild(button);
		return button;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!@event.IsActionPressed("ui_cancel"))
			return;

		if (IsOpen)
			Close();
		else
			Open();

		GetViewport().SetInputAsHandled();
	}

	public void Open()
	{
		_isLeaveSure = false;
		_isQuitSure = false;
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
		_codeLabel.Text = $"Code of this party: {_network.Code}";
		_leaveButton.Visible = _network.IsInGame;

		string leave = Multiplayer.IsServer() ? "Leave (ends the game for everyone)" : "Leave the game";

		_leaveButton.Text = _isLeaveSure ? "Click again to leave" : leave;
		_quitButton.Text = _isQuitSure ? "Click again to close" : "Close Space";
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

	private void OnQuitPressed()
	{
		if (!_isQuitSure)
		{
			_isQuitSure = true;
			Refresh();
			return;
		}

		GetTree().Quit();
	}
}
