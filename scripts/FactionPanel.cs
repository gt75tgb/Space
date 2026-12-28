using System.Collections.Generic;
using Godot;

// The two factions in the lobby. Every player picks the one that gets their XP, and
// everybody sees what the host has unlocked.
public partial class FactionPanel : Panel
{
	private const float Margin = 16f;
	private const float ButtonHeight = 78f;
	private const float EmblemSize = 46f;

	private readonly Dictionary<Faction, Button> _buttons = new();

	private LobbyManager _lobby;
	private Label _hostLabel;

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");

		var rows = new VBoxContainer
		{
			Position = new Vector2(Margin, 10f),
			Size = new Vector2(Size.X - Margin * 2f, Size.Y - 20f)
		};

		rows.AddThemeConstantOverride("separation", 8);
		AddChild(rows);
		rows.AddChild(Popup.CreateLabel("Pick who gets your XP", 16, UiStyle.Quiet));

		foreach (Faction faction in Factions.All)
			rows.AddChild(CreateButton(faction));

		_hostLabel = Popup.CreateLabel("", 13, UiStyle.Quiet);
		_hostLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;

		// Alone these are the own levels, which the buttons show already
		_hostLabel.Visible = !GetNode<NetworkManager>("/root/NetworkManager").IsAlone;
		rows.AddChild(_hostLabel);

		var list = new Button { Text = "All levels", CustomMinimumSize = new Vector2(0f, 34f) };
		list.Pressed += () => FactionList.Open(this);
		rows.AddChild(list);

		_lobby.LobbyUpdated += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		_lobby.LobbyUpdated -= Refresh;
	}

	private Button CreateButton(Faction faction)
	{
		int xp = Progress.GetXp(faction);
		string hint = FightInput.IsTouch ? "Keep holding"
			: FightInput.Device == InputDevice.Pad ? PadSigns.GetName(JoyButton.X)
			: "Right click";
		var button = new HoldButton
		{
			CustomMinimumSize = new Vector2(0f, ButtonHeight),
			SizeFlagsVertical = SizeFlags.ExpandFill,
			ToggleMode = true,
			ThemeTypeVariation = "CardButton",
			TooltipText = Words.T($"{Factions.GetText(faction)}\n{hint} to see what it unlocks"),
			Held = () => FactionPath.Open(this, faction)
		};

		var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
		margin.SetAnchorsPreset(LayoutPreset.FullRect);

		foreach (string side in new[] { "left", "top", "right", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", 9);

		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		var texts = new VBoxContainer
		{
			MouseFilter = MouseFilterEnum.Ignore,
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			Alignment = BoxContainer.AlignmentMode.Center
		};
		var bar = new FactionBar(faction, new Vector2(0f, 20f));

		row.AddThemeConstantOverride("separation", 12);
		button.AddChild(margin);
		margin.AddChild(row);
		row.AddChild(new FactionEmblem(faction, EmblemSize));
		row.AddChild(texts);
		texts.AddChild(CreateText(Words.T($"{Factions.GetName(faction)}, level {Factions.GetLevel(xp)}"), 16));
		texts.AddChild(bar);
		bar.ShowXp(xp);

		button.Pressed += () => _lobby.PickFaction(faction);
		button.GuiInput += @event =>
		{
			if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
				FactionPath.Open(this, faction);
		};
		_buttons[faction] = button;
		return button;
	}

	private static Label CreateText(string text, int size)
	{
		Label label = Popup.CreateLabel(text, size, Colors.White);

		label.MouseFilter = MouseFilterEnum.Ignore;
		return label;
	}

	private void Refresh()
	{
		foreach (var (faction, button) in _buttons)
		{
			bool isPicked = Progress.PickedFaction == faction;

			button.SetPressedNoSignal(isPicked);
			button.Modulate = isPicked || Progress.PickedFaction == Faction.None
				? Colors.White
				: new Color(1f, 1f, 1f, 0.6f);
		}

		FactionLevels levels = _lobby.Unlocks;

		_hostLabel.Text =
			Words.T($"Unlocked for all of you by the host: {Factions.GetName(Faction.Meridian)} level {levels.Meridian}, " +
			$"{Factions.GetName(Faction.Skarn)} level {levels.Skarn}");
	}
}
