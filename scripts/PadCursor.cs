using System.Collections.Generic;
using System.Linq;
using Godot;
using Target = PadTargets.Target;

// Moves the real mouse cursor with a controller and clicks with it, so that hover, tooltips,
// dragging and right clicks work on every screen without doing anything for them.
public partial class PadCursor : Node
{
	// Where the cursor starts on a page, when that isn't its MainButton
	public const string FirstGroup = "pad_first";

	// Pixels per second with the stick pushed to its edge
	private const float Speed = 850f;

	// Seconds between two looks at what is open
	private const double WatchEvery = 0.1;

	// So long nothing can be clicked on a new page, or it would be gone by accident
	private const ulong QuietTime = 250;

	// How long a movement of the mouse can still be ours, in milliseconds, and how far away
	private const ulong EchoTime = 150;
	private const float EchoReach = 4f;

	private readonly bool _isChecking;

	private Vector2 _place;
	private ulong _front;
	private ulong _openedAt;
	private bool _needsPlace;
	private int _checked;
	private double _watchIn;
	private readonly HashSet<MouseButton> _held = new();

	// Where the cursor was on every page that is still open
	private readonly Dictionary<ulong, Vector2> _places = new();
	private readonly Queue<(Vector2 Place, ulong Time)> _moves = new();

	// Godot creates one of these without arguments when it loads the script
	public PadCursor()
	{
	}

	public PadCursor(bool isChecking) => _isChecking = isChecking;

	// The controller is used now and wasn't before. False when the cursor had to go somewhere
	// else first, because then nobody knows yet what they would click.
	public bool Begin()
	{
		_place = GetViewport().GetMousePosition();
		_places.Clear();

		var targets = new PadTargets(GetWindow());

		_front = targets.Front;

		// It can also be outside of the window
		if (targets.FindAt(_place) == null)
		{
			GoToFirst(targets);
			return false;
		}

		MoveTo(_place);
		return true;
	}

	// =========================
	// PAGES
	// =========================

	// A new page or popup puts the cursor on its first button, and one that is there again
	// where it was
	public void Watch(double delta)
	{
		_watchIn -= delta;

		if (_watchIn > 0.0)
			return;

		_watchIn = WatchEvery;

		var targets = new PadTargets(GetWindow());

		// Also when only the buttons on it have changed
		if (_isChecking && (targets.Front != _front || targets.All.Count != _checked))
			Check(targets);

		if (targets.Front == _front)
		{
			_places[_front] = _place;

			// Some buttons only come after a while
			if (_needsPlace)
				GoToFirst(targets);

			return;
		}

		_front = targets.Front;
		_openedAt = Time.GetTicksMsec();
		_needsPlace = false;

		foreach (ulong gone in _places.Keys.Where(page => page != 0 && !IsInstanceIdValid(page)).ToArray())
			_places.Remove(gone);

		if (_places.TryGetValue(_front, out Vector2 before))
			MoveTo(before);
		else
			GoToFirst(targets);
	}

	private void GoToFirst(PadTargets targets)
	{
		Target first = targets.FindFirst();

		_needsPlace = first == null;

		if (first != null)
			MoveTo(first.Place);
	}

	// Only for tests: writes down what the D-pad can never reach
	private void Check(PadTargets targets)
	{
		var front = InstanceFromId(targets.Front) as Node;
		string title = front?.GetParent().FindChildren("*", "Label", true, false).OfType<Label>().FirstOrDefault(label => label.IsVisibleInTree())?.Text;
		string page = $"{front?.GetPath()} \"{title}\"";
		var lost = targets.FindLost();

		_checked = targets.All.Count;

		GD.Print($"PAD {page}: {targets.All.Count} targets, {lost.Count} never reached");

		foreach (Target target in lost)
			GD.Print($"PAD   lost: {target.Control.GetPath()} {target.Area}");

		foreach (Control control in targets.FindCovered())
			GD.Print($"PAD   covered, lost: {control.GetPath()} {control.GetGlobalRect()}");
	}

	// =========================
	// MOVING
	// =========================

	public void Move(Vector2 push, double delta)
	{
		// The square makes small pushes exact
		MoveTo(_place + push * push.Length() * Speed * (float)delta);
	}

	public void Jump(Vector2I way)
	{
		var targets = new PadTargets(GetWindow());

		if (targets.OpenList != null)
		{
			if (way.Y != 0)
				Send(way.Y > 0 ? "ui_down" : "ui_up");

			return;
		}

		Target from = targets.FindAt(_place);

		if (from?.Control is Slider slider && way.X != 0)
		{
			slider.Value += Mathf.Max(slider.Step, 0.0001) * way.X;
			MoveTo(from.Area.Position + from.Area.Size * new Vector2((float)slider.Ratio, 0.5f));
			return;
		}

		if (targets.FindNext(from, _place, way) is { } next)
			MoveTo(next.Place);
	}

	private void MoveTo(Vector2 place)
	{
		Rect2 room = GetViewport().GetVisibleRect();
		Vector2 before = _place;
		ulong now = Time.GetTicksMsec();

		_place = place.Clamp(room.Position + Vector2.One, room.End - Vector2.One * 2f);
		_moves.Enqueue((_place, now));

		while (_moves.Count > 1 && now - _moves.Peek().Time > EchoTime)
			_moves.Dequeue();

		GetViewport().WarpMouse(_place);

		if (_held.Count == 0)
			return;

		// Windows doesn't know that a button is held, and without that nothing is dragged
		Transform2D window = GetWindow().GetFinalTransform();

		Input.ParseInputEvent(new InputEventMouseMotion
		{
			Device = Gamepad.EventDevice,
			Position = window * _place,
			GlobalPosition = window * _place,
			Relative = window.BasisXform(_place - before),
			ButtonMask = GetMask()
		});
	}

	// Moving the cursor looks like a real mouse to everybody else
	public bool HasMovedItself(InputEventMouseMotion motion)
	{
		return motion.Device == Gamepad.EventDevice ||
			motion.Relative == Vector2.Zero ||
			_moves.Any(move => move.Place.DistanceTo(motion.Position) <= EchoReach);
	}

	// =========================
	// CLICKING
	// =========================

	public void Press(MouseButton button)
	{
		if (Time.GetTicksMsec() - _openedAt < QuietTime)
			return;

		var targets = new PadTargets(GetWindow());

		if (button == MouseButton.Left && targets.OpenList != null)
		{
			Send("ui_accept");
			return;
		}

		if (button == MouseButton.Left && targets.FindAt(_place)?.Control is LineEdit line)
		{
			PadKeyboard.Open(line);
			return;
		}

		// Short scenes that anything can end
		if (targets.All.Count == 0)
			Send("ui_accept");

		// A real mouse may have moved a bit since
		MoveTo(_place);
		_held.Add(button);
		SendButton(button, true);
	}

	public void Release(MouseButton button)
	{
		if (_held.Remove(button))
			SendButton(button, false);
	}

	private void SendButton(MouseButton button, bool isPressed)
	{
		Vector2 place = GetWindow().GetFinalTransform() * _place;

		Input.ParseInputEvent(new InputEventMouseButton
		{
			Device = Gamepad.EventDevice,
			Position = place,
			GlobalPosition = place,
			ButtonIndex = button,
			ButtonMask = GetMask(),
			Pressed = isPressed
		});
	}

	private MouseButtonMask GetMask()
	{
		MouseButtonMask mask = 0;

		foreach (MouseButton button in _held)
			mask |= (MouseButtonMask)(1 << ((int)button - 1));

		return mask;
	}

	// Closes what is open like Esc, or presses "Back" when there is nothing. PauseMenu knows
	// the mark and doesn't open then.
	public void GoBack()
	{
		var targets = new PadTargets(GetWindow());

		if (targets.OpenList is { } list)
		{
			list.Hide();
			return;
		}

		if (targets.All.LastOrDefault(target => target.Control.Name == "BackButton" && target.IsEnabled) is { Control: BaseButton back })
		{
			back.EmitSignal(BaseButton.SignalName.Pressed);
			return;
		}

		Send("ui_cancel");
	}

	// An open list gets them before everything else
	private static void Send(string action)
	{
		Gamepad.SendAction(action, true);
		Gamepad.SendAction(action, false);
	}
}
