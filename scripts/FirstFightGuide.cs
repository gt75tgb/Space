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
	private readonly record struct Step(Func<string> Text, Func<FightView, Ship, bool> IsDone, double Seconds = 6.0);

	private static string Key(string action) => KeyBindings.GetName(action, true);

	private static bool UsesPad => FightInput.Device == InputDevice.Pad;

	// Phones and controllers can't turn it off
	private static readonly Step ShieldStep = new(
		() => Words.T($"The shield takes power to charge. {Key("toggle_shield")} turns that off and on"),
		(view, _) => view.Controls.IsPressed("toggle_shield"));

	private static readonly Step[] Steps =
	{
		new(() => FightInput.IsTouch
				|| (UsesPad && !Settings.HasPadSwapped)
				? "Fly with the left stick: up is forward, down is backward. Ships are heavy, so brake early"
				: UsesPad ? "Fly with the right stick: up is forward, down is backward. Ships are heavy, so brake early"
				: Words.T($"Fly with {Key("thrust_forward")} and {Key("thrust_reverse")}. Ships are heavy, so brake early"),
			(view, _) => view.Controls.IsPressed("thrust_forward") || view.Controls.IsPressed("thrust_reverse")),
		new(() => FightInput.IsTouch || UsesPad
				? "Push it to the left or right to turn"
				: Words.T($"Turn with {Key("rotate_left")} and {Key("rotate_right")}"),
			(view, _) => view.Controls.IsPressed("rotate_left") || view.Controls.IsPressed("rotate_right")),
		new(() => "Red arrows point at enemies that were found. The others can be anywhere", null),
		new(() => "Small weapons aim and fire by themselves", null),
		new(() => FightInput.IsTouch
				? "Tap FOCUS and aim at an enemy: all small weapons fire at it. Tap it again to stop"
				: UsesPad ? Words.T($"Hold {Key("focus")} and aim at an enemy: all small weapons fire at it")
				: Words.T($"Hold {Key("focus")} and point at an enemy: all small weapons fire at it"),
			(view, _) => view.Controls.IsPressed("focus")),
		new(() => FightInput.IsTouch
				? Settings.AimsByTouch
					? "Move a finger around your ship to turn the aim. Tap to fire the big weapon, or hold FIRE"
					: "The right stick aims. Push it to its outer ring to fire the big weapon"
				: UsesPad ? Settings.HasPadSwapped
					? Words.T($"Aim with the left stick and fire the big weapon with {Key("fire")}. The thin line shows where it points")
					: Words.T($"Aim with the right stick and fire the big weapon with {Key("fire")}. The thin line shows where it points")
				: Words.T($"Fire the big weapon with {Key("fire")}. The thin line shows where it points"),
			(view, _) => view.Controls.IsPressed("fire")),
		ShieldStep,
		new(() => FightInput.IsTouch
				? "Tap the squares below to use utility items, or to change the weapon"
				: UsesPad ? Words.T($"Utility items are on {Key("utility_1")}, {Key("utility_2")}, {Key("utility_3")} and {Key("utility_4")}")
				: Words.T($"Utility items are on {Key("utility_1")} to {Key("utility_4")}"),
			(view, ship) => Array.TrueForAll(ship.Utilities, slot => slot == null) ||
				view.Controls.IsPressed("utility_1") || view.Controls.IsPressed("utility_2") ||
				view.Controls.IsPressed("utility_3") || view.Controls.IsPressed("utility_4")),
		new(() => FightInput.IsTouch
				? "Your fighters follow orders: tap a hangar or WINGS, and then an enemy or a friend"
				: Words.T($"Your fighters follow orders: {Key("wing_order")} on an enemy or on a friend"),
			(view, ship) => !ship.Mounts.Exists(mount => mount.Gun is Hangar) || view.Controls.IsPressed("wing_order")),
		new(() => FightInput.IsTouch
				? Settings.AimsByTouch
					? "Hold a finger on things that lie around to see what they are. Good luck!"
					: "Tap things that lie around to see what they are. Good luck!"
				: UsesPad ? Words.T($"{Key("help")} shows all buttons again. Good luck!")
				: Words.T($"{Key("help")} shows all keys again. Good luck!"), null)
	};

	// For whoever flies the Wraith and has never hidden, also long after the first fight
	private static readonly Step[] CloakSteps =
	{
		new(() => Words.T($"Cloak with {Key("ship_special")}: your guns are off, and after 3 s enemies lose sight of you"),
			(view, _) => view.Controls.IsPressed("ship_special")),
		new(() => Words.T($"Press {Key("ship_special")} again and fire your big weapon right away: double damage"),
			(view, _) => view.Controls.IsPressed("ship_special"))
	};

	// For whoever flies the Relic and has never gone back
	private static readonly Step[] TurnBackSteps =
	{
		new(() => FightInput.IsTouch
				? "The pale outline is you, 4 seconds ago. REWIND takes you back there, with the hull from then"
				: Words.T($"The pale outline is you, 4 seconds ago. {Key("ship_special")} takes you back there, with the hull from then"),
			(_, ship) => ship.Trail is { Progress: > 0f and < 0.5f })
	};

	// For whoever has more than one big gun for the first time
	private static readonly Step[] LinkSteps =
	{
		new(() => FightInput.IsTouch
				? "Hold a finger on another gun below: both fire together. A tap uses only one"
				: UsesPad ? Words.T($"Hold {Key("link_weapons")} to link your big guns: all of them fire together. Again for only one")
				: Words.T($"{Key("link_weapons")} links your big guns: all of them fire together. Again for only one"),
			(view, ship) => view.HasLinkedGuns)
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

	public void Begin() => Start(FightInput.IsTouch ? Array.FindAll(Steps, step => step != ShieldStep) : Steps);

	public void BeginCloak() => Start(CloakSteps);

	public void BeginTurnBack() => Start(TurnBackSteps);

	public void BeginLinks() => Start(LinkSteps);

	private void Start(Step[] steps)
	{
		_steps = steps;
		_step = 0;
		_time = _heldFor = _doneLeft = 0.0;
	}

	public void Stop() => _step = int.MaxValue;

	// Called every frame during a fight
	public void Show(FightView view, Ship ship, bool isWaiting, double delta)
	{
		Visible = _step < _steps.Length && ship != null && !isWaiting;

		if (!Visible)
			return;

		Step step = _steps[_step];

		// Nothing to turn off, or no button for it
		if (step == ShieldStep && (UsesPad || ship.ShieldItem is { NeedsPower: false }))
		{
			GoOn();
			Visible = false;
			return;
		}

		_time += delta;
		_label.Text = step.Text();
		Size = GetCombinedMinimumSize();
		Position = new Vector2((GetViewportRect().Size.X - Size.X) / 2f, Top);

		if (_doneLeft > 0.0)
		{
			UiStyle.SetTextColor(_label, UiStyle.Good);
			_doneLeft -= delta;

			if (_doneLeft <= 0.0)
				GoOn();

			return;
		}

		UiStyle.SetTextColor(_label, Colors.White);

		if (step.IsDone == null)
		{
			if (_time >= step.Seconds)
				GoOn();

			return;
		}

		_heldFor += step.IsDone(view, ship) ? delta : 0.0;

		if (_heldFor >= HoldTime || (_heldFor > 0.0 && !step.IsDone(view, ship)))
		{
			_doneLeft = DoneTime;

			// Only once they have also come out again
			if (_steps == CloakSteps && _step == CloakSteps.Length - 1)
				Settings.KnowsCloak = true;
			else if (_steps == TurnBackSteps)
				Settings.KnowsTurnBack = true;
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
