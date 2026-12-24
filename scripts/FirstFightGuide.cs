using System;
using Godot;

// Explains a fight to somebody who hasn't finished one yet: one short line at a
// time, and each one goes away once it was done.
public partial class FirstFightGuide : PanelContainer
{
	// How far below the top of the screen it is
	private const float Top = 128f;

	// Seconds that something has to be held down, that a line stays after it was
	// done, and that one stays at the most
	private const double HoldTime = 0.7;
	private const double DoneTime = 1.0;
	private const double LongestTime = 25.0;

	// A line with the way to see that it was done. Without one it just stays for
	// a moment.
	private readonly record struct Step(Func<string> Text, Func<Ship, bool> IsDone, double Seconds = 6.0);

	private static string Key(string action) => KeyBindings.GetName(action, true);

	private static readonly Step[] Steps =
	{
		new(() => $"Fly with {Key("thrust_forward")} and {Key("thrust_reverse")}. Ships are heavy, so brake early",
			_ => Input.IsActionPressed("thrust_forward") || Input.IsActionPressed("thrust_reverse")),
		new(() => $"Turn with {Key("rotate_left")} and {Key("rotate_right")}",
			_ => Input.IsActionPressed("rotate_left") || Input.IsActionPressed("rotate_right")),
		new(() => "Red arrows point at enemies that you can't see yet", null),
		new(() => "Small weapons aim and fire by themselves", null),
		new(() => $"Hold {Key("focus")} and point at an enemy: all small weapons fire at it",
			_ => Input.IsActionPressed("focus")),
		new(() => $"Fire the big weapon with {Key("fire")}. The thin line shows where it points",
			_ => Input.IsActionPressed("fire")),
		new(() => $"The shield takes power to charge. {Key("toggle_shield")} turns that off and on",
			_ => Input.IsActionPressed("toggle_shield")),
		new(() => $"Utility items are on {Key("utility_1")} to {Key("utility_4")}",
			ship => Array.TrueForAll(ship.Utilities, slot => slot == null) ||
				Input.IsActionPressed("utility_1") || Input.IsActionPressed("utility_2") ||
				Input.IsActionPressed("utility_3") || Input.IsActionPressed("utility_4")),
		new(() => $"Your fighters follow orders: {Key("wing_order")} on an enemy or on a friend",
			ship => !ship.Mounts.Exists(mount => mount.Gun is Hangar) || Input.IsActionPressed("wing_order")),
		new(() => $"{Key("help")} shows all keys again. Good luck!", null)
	};

	// For whoever flies the Wraith and has never hidden, also long after the first fight
	private static readonly Step[] CloakSteps =
	{
		new(() => $"Cloak with {Key("ship_special")}: your guns are off, and after 3 s enemies lose sight of you",
			_ => Input.IsActionPressed("ship_special")),
		new(() => $"Press {Key("ship_special")} again and fire your big weapon right away: double damage",
			_ => Input.IsActionPressed("ship_special"))
	};

	private Step[] _steps = Steps;
	private Label _label;
	private int _step = int.MaxValue;
	private double _time;
	private double _heldFor;
	private double _doneLeft;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Visible = false;

		_label = new Label { HorizontalAlignment = HorizontalAlignment.Center };
		_label.AddThemeFontSizeOverride("font_size", 17);
		AddChild(_label);
	}

	public void Begin() => Start(Steps);

	public void BeginCloak() => Start(CloakSteps);

	private void Start(Step[] steps)
	{
		_steps = steps;
		_step = 0;
		_time = _heldFor = _doneLeft = 0.0;
	}

	public void Stop() => _step = int.MaxValue;

	// Called every frame during a fight
	public void Show(Run run, Ship ship, bool isWaiting, double delta)
	{
		Visible = _step < _steps.Length && ship != null && !isWaiting;

		if (!Visible)
			return;

		Step step = _steps[_step];

		_time += delta;
		_label.Text = step.Text();
		Size = GetCombinedMinimumSize();
		Position = new Vector2((GetViewportRect().Size.X - Size.X) / 2f, Top);

		if (_doneLeft > 0.0)
		{
			_label.Modulate = UiStyle.Good;
			_doneLeft -= delta;

			if (_doneLeft <= 0.0)
				GoOn();

			return;
		}

		_label.Modulate = Colors.White;

		if (step.IsDone == null)
		{
			if (_time >= step.Seconds)
				GoOn();

			return;
		}

		_heldFor += step.IsDone(ship) ? delta : 0.0;

		if (_heldFor >= HoldTime || (_heldFor > 0.0 && !step.IsDone(ship)))
		{
			_doneLeft = DoneTime;

			// Only once they have also come out again
			if (_steps == CloakSteps && _step == CloakSteps.Length - 1)
				Settings.KnowsCloak = true;
		}
		else if (_time > LongestTime)
			GoOn();
	}

	private void GoOn()
	{
		_step++;
		_time = _heldFor = _doneLeft = 0.0;
	}
}
