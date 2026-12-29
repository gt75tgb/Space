using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The options: sound, screen and keys. Opens from the title screen and from the
// Esc menu. Everything is saved right away, and only for this player.
public partial class OptionsMenu : CanvasLayer
{
	// Above the Esc menu
	private const int MenuLayer = 60;

	private const float Width = 780f;
	private const float PageHeight = 408f;
	private const float NameWidth = 190f;
	private const float KeyWidth = 150f;

	private static readonly Color DimColor = new(0f, 0f, 0.02f, 0.75f);

	private readonly List<(Button Tab, Control Page)> _tabs = new();
	private readonly Dictionary<string, (Button Key, Button Reset)> _keys = new();

	// The keys: which action waits for one, and what has to be decided
	private string _waitingFor;
	private Label _message;
	private Button _swapButton;
	private Button _cancelButton;
	private Action _swap;

	private const int ScreenTab = 1;

	private int _firstTab;
	private PadPage _padPage;

	public static void Open(Node parent, int firstTab = 0)
	{
		parent.AddChild(new OptionsMenu { Layer = MenuLayer, _firstTab = firstTab });
		Sounds.Play(Sound.PopupOpen);
	}

	public override void _Ready()
	{
		var dim = new ColorRect { Color = DimColor };
		dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(dim);

		var center = new PopupRoom();
		AddChild(center);

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(Width, 0f) };
		panel.ThemeTypeVariation = "PopupBox";
		center.AddChild(panel);

		var rows = new VBoxContainer();
		rows.AddThemeConstantOverride("separation", 14);
		panel.AddChild(rows);

		Label title = CreateLabel("Options", 24, Colors.White);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		rows.AddChild(title);

		var tabs = new HBoxContainer();
		var pages = new MarginContainer { CustomMinimumSize = new Vector2(0f, PageHeight) };

		tabs.AddThemeConstantOverride("separation", 8);
		rows.AddChild(tabs);
		rows.AddChild(pages);

		AddTab(tabs, pages, "Sound", CreateSoundPage());
		AddTab(tabs, pages, "Screen", CreateScreenPage());
		AddTab(tabs, pages, "Controls", FightInput.IsTouch ? CreateTouchPage() : CreateKeyPage());

		if (!FightInput.IsTouch)
			AddTab(tabs, pages, "Controller", _padPage = new PadPage());

		if (Seats.IsSplit)
			tabs.AddChild(PadSigns.CreateTabHint(14));

		ShowTab(_firstTab);

		Button close = CreateButton("Close", 160f);
		close.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
		close.Pressed += Close;
		rows.AddChild(close);
	}

	private void Close()
	{
		Sounds.Play(Sound.PopupClose);
		QueueFree();
	}

	public static Label CreateLabel(string text, int size, Color color)
	{
		var label = new Label { Text = text };

		label.AddThemeFontSizeOverride("font_size", size);

		if (size >= UiLook.TitleSize)
			label.ThemeTypeVariation = "TitleLabel";

		UiStyle.SetTextColor(label, color);
		return label;
	}

	// Without focus, because Space and Enter can be keys that are being chosen
	public static Button CreateButton(string text, float width)
	{
		return new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(width, 32f),
			FocusMode = Control.FocusModeEnum.None
		};
	}

	// =========================
	// TABS
	// =========================

	private void AddTab(HBoxContainer tabs, MarginContainer pages, string name, Control page)
	{
		Button tab = CreateButton(name, 0f);
		int index = _tabs.Count;

		tab.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		tab.ToggleMode = true;
		tab.AddToGroup(PadCursor.TabGroup);
		tab.Pressed += () => ShowTab(index);
		tabs.AddChild(tab);
		pages.AddChild(page);
		_tabs.Add((tab, page));
	}

	private void ShowTab(int index)
	{
		if (!FightInput.IsTouch)
			StopWaiting();

		_padPage?.StopWaiting();

		for (int i = 0; i < _tabs.Count; i++)
		{
			_tabs[i].Tab.SetPressedNoSignal(i == index);
			_tabs[i].Page.Visible = i == index;
		}
	}

	private static VBoxContainer CreatePage()
	{
		var page = new VBoxContainer();

		page.AddThemeConstantOverride("separation", 14);
		return page;
	}

	// =========================
	// SOUND
	// =========================

	private static Control CreateSoundPage()
	{
		VBoxContainer page = CreatePage();

		AddVolume(page, "Everything", Sounds.MasterBus, () => Sounds.Play(Sound.Click));
		AddVolume(page, "Menus", Sounds.UiBus, () => Sounds.Play(Sound.Buy));
		AddVolume(page, "Fights", Sounds.CombatBus, Sounds.TryFight);
		AddVolume(page, "Music", Sounds.MusicBus, null);

		var mute = new CheckButton
		{
			Text = "Silent while another window is in front",
			ButtonPressed = Settings.MutesInBackground,
			FocusMode = Control.FocusModeEnum.None
		};
		mute.Toggled += isOn => Settings.MutesInBackground = isOn;

		// A phone is always silent then
		if (!FightInput.IsTouch)
			page.AddChild(mute);

		page.AddChild(CreateLabel(
			"Music by congusbongus, SRG774, yd and Juhani Junkala, from opengameart.org (CC0)",
			14,
			UiStyle.Quiet
		));
		return page;
	}

	private static void AddVolume(VBoxContainer page, string name, string bus, Action tryIt)
	{
		var row = new HBoxContainer();
		Label label = CreateLabel(name, 16, Colors.White);
		Label percent = CreateLabel("", 16, UiStyle.Quiet);
		HSlider slider = CreateSlider(0.0, 1.0, 0.05, Settings.GetVolume(bus));

		label.CustomMinimumSize = new Vector2(NameWidth, 0f);
		percent.CustomMinimumSize = new Vector2(60f, 0f);
		percent.HorizontalAlignment = HorizontalAlignment.Right;
		percent.Text = $"{slider.Value * 100:0}%";

		slider.ValueChanged += value =>
		{
			Settings.SetVolume(bus, (float)value);
			Sounds.ApplyVolumes();
			percent.Text = $"{value * 100:0}%";
		};

		row.AddThemeConstantOverride("separation", 14);
		row.AddChild(label);
		row.AddChild(slider);
		row.AddChild(percent);
		page.AddChild(row);

		Button listen = CreateButton("Listen", 90f);

		listen.Disabled = tryIt == null;
		row.AddChild(listen);

		if (tryIt == null)
			return;

		listen.Pressed += tryIt;

		// Also after moving it, to hear how loud it is now
		slider.DragEnded += _ => tryIt();
	}

	private static HSlider CreateSlider(double min, double max, double step, double value)
	{
		return new HSlider
		{
			MinValue = min,
			MaxValue = max,
			Step = step,
			Value = value,
			CustomMinimumSize = new Vector2(0f, 24f),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			FocusMode = Control.FocusModeEnum.None
		};
	}

	// =========================
	// SCREEN
	// =========================

	private Control CreateScreenPage()
	{
		VBoxContainer page = CreatePage();

		var fullscreen = new CheckButton
		{
			Text = "Fullscreen",
			ButtonPressed = Settings.IsFullscreen,
			FocusMode = Control.FocusModeEnum.None
		};
		fullscreen.Toggled += isOn =>
		{
			Settings.IsFullscreen = isOn;
			ApplyFullscreen(GetWindow());
		};

		if (!FightInput.IsTouch)
			page.AddChild(fullscreen);

		page.AddChild(CreateLanguageRow());
		page.AddChild(CreateStyleRow());

		var row = new HBoxContainer();
		Label label = CreateLabel("Size of the fight screen", 16, Colors.White);
		Label percent = CreateLabel($"{Settings.HudScale * 100f:0}%", 16, UiStyle.Quiet);
		HSlider slider = CreateSlider(0.8, FightInput.IsTouch ? 1.6 : 1.3, 0.1, Settings.HudScale);

		label.CustomMinimumSize = new Vector2(NameWidth, 0f);
		percent.CustomMinimumSize = new Vector2(60f, 0f);
		slider.ValueChanged += value =>
		{
			Settings.HudScale = (float)value;
			percent.Text = $"{value * 100:0}%";
		};

		row.AddThemeConstantOverride("separation", 14);
		row.AddChild(label);
		row.AddChild(slider);
		row.AddChild(percent);
		page.AddChild(row);

		AddSwitch(
			page,
			"A thin line shows where big weapons point",
			Settings.ShowsAimLine,
			isOn => Settings.ShowsAimLine = isOn
		);
		AddSwitch(
			page,
			"The screen shakes when something big fires or explodes",
			Settings.HasCameraShake,
			isOn => Settings.HasCameraShake = isOn
		);
		AddSwitch(
			page,
			FightInput.IsTouch ? "Fewer effects, for slow phones" : "Fewer effects, for slow computers",
			Settings.HasFewerEffects,
			isOn => Settings.HasFewerEffects = isOn
		);
		AddSwitch(
			page,
			FightInput.IsTouch ? "Explain the controls in the next fight" : "Explain the keys in the next fight",
			!Settings.KnowsControls,
			isOn => Settings.KnowsControls = !isOn
		);
		return page;
	}

	// Changes right away. This page is opened again, and the screens behind it write their
	// texts again.
	private Control CreateLanguageRow()
	{
		var row = new HBoxContainer();
		Label label = CreateLabel("Language", 16, Colors.White);
		var group = new ButtonGroup();

		label.CustomMinimumSize = new Vector2(NameWidth, 0f);
		row.AddThemeConstantOverride("separation", 14);
		row.AddChild(label);

		foreach (var (code, name) in Words.Languages)
		{
			Button button = CreateButton(name, 110f);

			button.ToggleMode = true;
			button.ButtonGroup = group;
			button.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
			button.SetPressedNoSignal(Words.Language == code);
			button.Pressed += () =>
			{
				if (Words.Language == code)
					return;

				Settings.Language = code;
				Words.Apply(GetWindow());
				GetNode<LobbyManager>("/root/LobbyManager").RefreshTexts();
				GetNode<RunManager>("/root/RunManager").RefreshTexts();
				Open(GetParent(), ScreenTab);
				QueueFree();
			};
			row.AddChild(button);
		}

		return row;
	}

	private static readonly (string Style, string Name)[] Styles =
	{
		(VisualStyle.Classic, "Classic"),
		(VisualStyle.Workshop, "Workshop")
	};

	// Changes right away, also what is behind this page
	private Control CreateStyleRow()
	{
		var row = new HBoxContainer();
		Label label = CreateLabel(FightInput.IsTouch ? "Style of the pictures" : "Style", 16, Colors.White);
		var group = new ButtonGroup();

		label.CustomMinimumSize = new Vector2(NameWidth, 0f);
		row.AddThemeConstantOverride("separation", 14);
		row.AddChild(label);

		foreach (var (style, name) in Styles)
		{
			Button button = CreateButton(name, 130f);

			button.ToggleMode = true;
			button.ButtonGroup = group;
			button.SetPressedNoSignal(Settings.Style == style);
			button.Pressed += () =>
			{
				if (Settings.Style == style)
					return;

				Settings.Style = style;
				VisualStyle.Apply(GetWindow());
			};
			row.AddChild(button);
		}

		return row;
	}

	public static void AddSwitch(Container page, string text, bool isOn, Action<bool> change)
	{
		var button = new CheckButton
		{
			Text = text,
			ButtonPressed = isOn,
			FocusMode = Control.FocusModeEnum.None
		};

		button.Toggled += value => change(value);
		page.AddChild(button);
	}

	public static void ApplyFullscreen(Window window)
	{
		window.Mode = Settings.IsFullscreen
			? Window.ModeEnum.Fullscreen
			: Window.ModeEnum.Windowed;
	}

	// =========================
	// KEYS
	// =========================

	// Instead of the keys on a touch screen
	private static Control CreateTouchPage()
	{
		VBoxContainer page = CreatePage();
		Label help = CreateLabel(DescribeTouch(), 16, UiStyle.Quiet);

		page.AddChild(CreateAimRow(help));
		AddSlider(page, "Help with aiming", 0.0, 14.0, 1.0, Settings.AimHelp,
			value => value <= 0.0 ? "off" : $"{value:0}°", value => Settings.AimHelp = value);
		AddSlider(page, "Size of the sticks", 0.7, 1.4, 0.1, Settings.TouchScale,
			value => $"{value * 100:0}%", value => Settings.TouchScale = value);
		AddSwitch(page, "Fly with the right thumb, and aim with the left one",
			Settings.HasSticksSwapped, isOn => Settings.HasSticksSwapped = isOn);
		AddSwitch(page, "Let go above or below the left stick: keep flying",
			Settings.HasCruise, isOn => Settings.HasCruise = isOn);
		page.AddChild(help);
		return page;
	}

	private static string DescribeTouch()
	{
		return Words.T("Left stick: up and down flies, left and right turns.\n") +
			(Settings.AimsByTouch
				? Words.T("Aim: move a finger anywhere. The aim turns with it, from where it was.\n" +
					"Fire: tap, also with another finger while you aim. Hold it or FIRE to keep firing.\n")
				: Words.T("Right stick: aims. Its outer ring fires.\n")) +
			Words.T("Tap the squares below to use an item or only that gun. Hold a gun to link it.\n" +
			"Zoom: move two fingers apart or together.\n" +
			"MARK, WINGS and hangars: tap it, and then what it is about.\n" +
			"In menus, hold a finger on something to read about it.");
	}

	private static Control CreateAimRow(Label help)
	{
		var row = new HBoxContainer();
		Label label = CreateLabel("Aim with", 16, Colors.White);
		var group = new ButtonGroup();

		label.CustomMinimumSize = new Vector2(NameWidth, 0f);
		row.AddThemeConstantOverride("separation", 14);
		row.AddChild(label);

		foreach (var (isByTouch, name) in new[] { (true, "Touching the screen"), (false, "Second stick") })
		{
			Button button = CreateButton(name, 190f);

			button.ToggleMode = true;
			button.ButtonGroup = group;
			button.SetPressedNoSignal(Settings.AimsByTouch == isByTouch);
			button.Pressed += () =>
			{
				Settings.AimsByTouch = isByTouch;
				help.Text = DescribeTouch();
			};
			row.AddChild(button);
		}

		return row;
	}

	public static void AddSlider(
		Container page,
		string name,
		double min,
		double max,
		double step,
		double value,
		Func<double, string> describe,
		Action<float> change)
	{
		var row = new HBoxContainer();
		Label label = CreateLabel(name, 16, Colors.White);
		Label number = CreateLabel(describe(value), 16, UiStyle.Quiet);
		HSlider slider = CreateSlider(min, max, step, value);

		label.CustomMinimumSize = new Vector2(NameWidth, 0f);
		number.CustomMinimumSize = new Vector2(60f, 0f);
		slider.ValueChanged += now =>
		{
			change((float)now);
			number.Text = describe(now);
		};

		row.AddThemeConstantOverride("separation", 14);
		row.AddChild(label);
		row.AddChild(slider);
		row.AddChild(number);
		page.AddChild(row);
	}

	private Control CreateKeyPage()
	{
		VBoxContainer page = CreatePage();
		var grid = new GridContainer { Columns = 2 };

		page.AddThemeConstantOverride("separation", 4);
		grid.AddThemeConstantOverride("h_separation", 22);
		grid.AddThemeConstantOverride("v_separation", 0);
		page.AddChild(grid);

		// Down the first column and then down the second one
		int half = (KeyBindings.Actions.Length + 1) / 2;

		for (int i = 0; i < half; i++)
		{
			grid.AddChild(CreateKeyRow(KeyBindings.Actions[i].Action));

			if (i + half < KeyBindings.Actions.Length)
				grid.AddChild(CreateKeyRow(KeyBindings.Actions[i + half].Action));
		}

		Button resetAll = CreateButton("All back to normal", 0f);

		resetAll.Pressed += () =>
		{
			StopWaiting();

			foreach (var (action, _) in KeyBindings.Actions)
				KeyBindings.Reset(action);

			ShowKeys();
		};
		grid.AddChild(resetAll);

		var cruise = new CheckButton
		{
			Text = "Fly key twice: keep flying",
			TooltipText = "Press forward or backward twice quickly, and the ship keeps going.\nPress one of them again to stop that.",
			ButtonPressed = Settings.HasCruise,
			FocusMode = Control.FocusModeEnum.None
		};
		cruise.Toggled += isOn => Settings.HasCruise = isOn;
		grid.AddChild(cruise);

		var bottom = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 36f) };

		_message = CreateLabel("", 15, UiStyle.Quiet);
		_message.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		_message.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
		_swapButton = CreateButton("Swap them", 110f);
		_swapButton.Pressed += () => _swap?.Invoke();
		_cancelButton = CreateButton("Cancel", 90f);
		_cancelButton.Pressed += StopWaiting;

		bottom.AddThemeConstantOverride("separation", 8);
		bottom.AddChild(_message);
		bottom.AddChild(_swapButton);
		bottom.AddChild(_cancelButton);
		page.AddChild(bottom);

		StopWaiting();
		return page;
	}

	private HBoxContainer CreateKeyRow(string action)
	{
		var row = new HBoxContainer();
		Label label = CreateLabel(KeyBindings.GetLabel(action), 15, Colors.White);
		Button key = CreateButton("", KeyWidth);
		Button reset = CreateButton("↺", 34f);

		label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		label.CustomMinimumSize = new Vector2(150f, 0f);
		key.ClipText = true;
		key.Pressed += () => WaitFor(action);
		reset.TooltipText = "Back to the normal key";
		reset.Pressed += () => ResetOne(action);

		row.AddThemeConstantOverride("separation", 6);
		row.AddChild(label);
		row.AddChild(key);
		row.AddChild(reset);
		_keys[action] = (key, reset);
		return row;
	}

	private void ShowKeys()
	{
		foreach (var pair in _keys)
		{
			bool isWaiting = pair.Key == _waitingFor;

			pair.Value.Key.Text = isWaiting ? "Press a key..." : KeyBindings.GetKeyName(pair.Key);
			UiStyle.SetTextColor(pair.Value.Key, isWaiting ? UiStyle.Credits : Colors.White);
			pair.Value.Reset.Disabled = KeyBindings.IsNormal(pair.Key);
		}
	}

	private void ShowMessage(string text, Color color, Action swap)
	{
		_message.Text = text;
		UiStyle.SetTextColor(_message, color);
		_swap = swap;
		_swapButton.Visible = swap != null;
		_cancelButton.Visible = swap != null || _waitingFor != null;
	}

	private void WaitFor(string action)
	{
		_waitingFor = action;
		ShowMessage(
			Words.T($"Press a key or mouse button for \"{KeyBindings.GetLabel(action)}\". Esc cancels."),
			UiStyle.Credits,
			null
		);
		ShowKeys();
	}

	private void StopWaiting()
	{
		_waitingFor = null;
		ShowMessage("Click a key to change it. Esc always opens the menu.", UiStyle.Quiet, null);
		ShowKeys();
	}

	// Its normal key can be used by something else now
	private void ResetOne(string action)
	{
		InputEvent[] before = KeyBindings.Get(action);

		KeyBindings.Reset(action);

		string other = KeyBindings.Get(action)
			.Select(@event => KeyBindings.FindOther(action, @event))
			.FirstOrDefault(found => found != null);

		StopWaiting();

		if (other != null)
		{
			KeyBindings.Set(other, before);
			ShowMessage(
				Words.T($"\"{KeyBindings.GetLabel(other)}\" had that key, so it got the old one"),
				UiStyle.Credits,
				null
			);
		}

		ShowKeys();
	}

	private void Choose(string action, InputEvent key)
	{
		if (!KeyBindings.CanUse(action, key))
		{
			ShowMessage("The wheel doesn't work for that. Press something else.", UiStyle.Bad, null);
			return;
		}

		if (KeyBindings.FindOther(action, key) is { } other)
		{
			_waitingFor = null;
			ShowKeys();
			UiStyle.SetTextColor(_keys[other].Key, UiStyle.Bad);
			ShowMessage(
				Words.T($"{KeyBindings.GetName(key)} is already used for \"{KeyBindings.GetLabel(other)}\"."),
				UiStyle.Bad,
				() =>
				{
					// The other one gets what this one had
					KeyBindings.Set(other, KeyBindings.Get(action));
					KeyBindings.Set(action, key);
					StopWaiting();
				}
			);
			return;
		}

		KeyBindings.Set(action, key);
		StopWaiting();
	}

	// Before the buttons and the menus below get it
	public override void _Input(InputEvent @event)
	{
		bool isEsc = @event.IsActionPressed("ui_cancel");

		if (_waitingFor == null)
		{
			if (!isEsc)
				return;

			GetViewport().SetInputAsHandled();

			if (_padPage?.IsWaiting == true)
				_padPage.StopWaiting();
			else
				Close();

			return;
		}

		if (isEsc)
		{
			GetViewport().SetInputAsHandled();
			StopWaiting();
			return;
		}

		// The click of a controller is no key
		if (@event.Device == Gamepad.EventDevice || KeyBindings.Simplify(@event) is not { } key)
			return;

		// A click on Cancel is a click, not a key
		if (@event is InputEventMouseButton && _cancelButton.GetGlobalRect().HasPoint(GetViewport().GetMousePosition()))
			return;

		GetViewport().SetInputAsHandled();
		Sounds.Play(Sound.Equip);
		Choose(_waitingFor, key);
	}
}
