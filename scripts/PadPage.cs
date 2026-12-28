using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The page of the options for a controller: which button does what in a fight, and how the
// sticks feel. Like the page for the keys, but the buttons come from Gamepad.
public partial class PadPage : VBoxContainer
{
	private const float ButtonWidth = 150f;

	private readonly Dictionary<string, (Button Key, Button Reset)> _rows = new();
	private readonly Label _message = OptionsMenu.CreateLabel("", 15, UiStyle.Quiet);
	private readonly Button _swapButton = OptionsMenu.CreateButton("Swap them", 110f);
	private readonly Button _cancelButton = OptionsMenu.CreateButton("Cancel", 90f);

	private string _waitingFor;
	private Action _swap;

	public bool IsWaiting => _waitingFor != null;

	public PadPage()
	{
		var grid = new GridContainer { Columns = 2 };
		string[] actions = PadBindings.Actions.ToArray();
		int half = (actions.Length + 1) / 2;

		AddThemeConstantOverride("separation", 4);
		grid.AddThemeConstantOverride("h_separation", 22);
		grid.AddThemeConstantOverride("v_separation", 0);
		AddChild(grid);

		// Down the first column and then down the second one
		for (int i = 0; i < half; i++)
		{
			grid.AddChild(CreateRow(actions[i]));

			if (i + half < actions.Length)
				grid.AddChild(CreateRow(actions[i + half]));
		}

		OptionsMenu.AddSlider(grid, "Help with aiming", 0.0, 14.0, 1.0, Settings.PadAimHelp,
			value => value <= 0.0 ? "off" : $"{value:0}°", value => Settings.PadAimHelp = value);
		OptionsMenu.AddSlider(grid, "Dead zone of the sticks", 0.05, 0.5, 0.05, Settings.PadDeadZone,
			value => $"{value * 100:0}%", value => Settings.PadDeadZone = value);
		OptionsMenu.AddSwitch(grid, "Swap the sticks", Settings.HasPadSwapped, isOn =>
		{
			Settings.HasPadSwapped = isOn;
			KeyBindings.RefreshNames();
		});
		OptionsMenu.AddSwitch(grid, "Rumble", Settings.HasRumble, isOn => Settings.HasRumble = isOn);

		var bottom = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 36f) };
		Button resetAll = OptionsMenu.CreateButton("All back to normal", 0f);

		_message.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_message.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		_swapButton.Pressed += () => _swap?.Invoke();
		_cancelButton.Pressed += StopWaiting;
		resetAll.Pressed += () =>
		{
			foreach (string action in actions)
				PadBindings.Reset(action);

			StopWaiting();
		};

		bottom.AddThemeConstantOverride("separation", 8);
		bottom.AddChild(_message);
		bottom.AddChild(_swapButton);
		bottom.AddChild(_cancelButton);
		bottom.AddChild(resetAll);
		AddChild(bottom);
		StopWaiting();
	}

	// Other controllers have other names
	public override void _EnterTree() => KeyBindings.Changed += ShowButtons;

	public override void _ExitTree()
	{
		KeyBindings.Changed -= ShowButtons;
		Gamepad.Waiting = null;
	}

	private HBoxContainer CreateRow(string action)
	{
		var row = new HBoxContainer();
		Label label = OptionsMenu.CreateLabel("", 15, Colors.White);
		Button key = OptionsMenu.CreateButton("", ButtonWidth);
		Button reset = OptionsMenu.CreateButton("↺", 34f);

		label.Text = FightInput.Adapt(PadBindings.GetLabel(action), isAlways: true);
		label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		label.CustomMinimumSize = new Vector2(150f, 0f);
		key.ClipText = true;
		key.Pressed += () => WaitFor(action);
		reset.TooltipText = "Back to the normal button";
		reset.Pressed += () => Choose(action, null);

		row.AddThemeConstantOverride("separation", 6);
		row.AddChild(label);
		row.AddChild(key);
		row.AddChild(reset);
		_rows[action] = (key, reset);
		return row;
	}

	private void ShowButtons()
	{
		foreach (var (action, row) in _rows)
		{
			bool isWaiting = action == _waitingFor;

			row.Key.Text = isWaiting ? "Press a button..." : PadBindings.GetName(PadBindings.Get(action));
			UiStyle.SetTextColor(row.Key, isWaiting ? UiStyle.Credits : Colors.White);
			row.Reset.Disabled = PadBindings.IsNormal(action);
		}
	}

	private void ShowMessage(string text, Color color, Action swap)
	{
		_message.Text = text;
		UiStyle.SetTextColor(_message, color);
		_swap = swap;
		_swapButton.Visible = swap != null;
		_cancelButton.Visible = swap != null || IsWaiting;
	}

	private void WaitFor(string action)
	{
		_waitingFor = action;
		Gamepad.Waiting = OnPressed;
		ShowMessage(Words.T($"Press a button. {PadSigns.GetName(JoyButton.Start)} cancels."), UiStyle.Credits, null);
		ShowButtons();
	}

	public void StopWaiting()
	{
		_waitingFor = null;
		Gamepad.Waiting = null;
		ShowMessage("Click a button to change it. Menus always have the same ones.", UiStyle.Quiet, null);
		ShowButtons();
	}

	private void OnPressed(PadKey? pressed)
	{
		if (pressed is not { } key)
		{
			StopWaiting();
			return;
		}

		// That one has to be held for the others, and only the next one counts
		if (_waitingFor == PadBindings.Second)
			key = new PadKey(key.Button);
		else if (key.Button == PadBindings.Get(PadBindings.Second).Button)
			return;

		Sounds.Play(Sound.Equip);
		Choose(_waitingFor, key);
	}

	// Null for the normal one
	private void Choose(string action, PadKey? key)
	{
		StopWaiting();

		PadKey chosen = key ?? PadBindings.GetNormal(action);

		if (PadBindings.FindOther(action, chosen) is not { } other)
		{
			PadBindings.Set(action, chosen);
			return;
		}

		UiStyle.SetTextColor(_rows[other].Key, UiStyle.Bad);
		ShowMessage(
			Words.T($"{PadBindings.GetName(chosen)} is already used for \"{PadBindings.GetLabel(other)}\"."),
			UiStyle.Bad,
			() =>
			{
				PadBindings.Swap(action, chosen, other);
				StopWaiting();
			}
		);
	}
}
