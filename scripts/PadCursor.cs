using System.Collections.Generic;
using System.Linq;
using Godot;
using Target = PadTargets.Target;

// Moves the real mouse cursor with a controller and clicks with it, so that hover, tooltips,
// dragging and right clicks work on every screen without doing anything for them.
//
// In split screen nobody sees it, because the user wants menus like on a console there: one
// button is chosen and has a frame (ChosenFrame), and the stick goes from one to the next. The
// cursor is still there and always on that button, so pages don't have to know about it.
public partial class PadCursor : Node
{
	// Where the cursor starts on a page, when that isn't its MainButton
	public const string FirstGroup = "pad_first";

	// Buttons that LB and RB go through, and those that get a round frame
	public const string TabGroup = "pad_tab";
	public const string RoundGroup = "pad_round";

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

	// Only when something is chosen instead of pointed at. Where it was in the last frame tells
	// if the page has moved it.
	private Control _chosen;
	private Rect2 _chosenArea;

	// Whether this person has chosen something on this page. Until then the frame goes to the
	// best one to start with, also when that comes or opens later.
	private bool _isTouched;

	// Frames until it looks again after something has changed. New buttons have no place in the
	// first one.
	private int _lookIn = -1;
	private const int LookAfter = 2;
	private const float SamePlace = 6f;

	private Vector2 _place;
	protected Vector2 Place => _place;
	private ulong _front;
	private ulong _openedAt;
	private bool _needsPlace = true;

	// Where it was put on a page that has just opened, until the next look: some pages only
	// find out then where their buttons are
	private Vector2? _firstPlace;
	private int _checked;
	private double _watchIn;
	private readonly HashSet<MouseButton> _held = new();

	protected bool HoldsButton => _held.Count > 0;

	// Whether this person may use it now. A shared one belongs to whoever has used it last.
	public virtual bool Take(Seat seat) => true;

	// Somebody else has it now
	public virtual bool IsOf(Seat seat) => true;

	public bool IsChoosing => Seats.IsSplit;

	public ChosenFrame Frame { get; protected set; }

	public ChosenFrame CreateFrame() => Frame = new ChosenFrame(this);

	// Whose color the frame has
	public virtual Seat Holder => Seats.All.FirstOrDefault(seat => seat.Device == Seats.First.Pad.Device) ?? Seats.First;

	public virtual bool ShowsName => false;

	// Every part has one of its own as soon as there are parts
	protected virtual bool IsUsed =>
		SplitScreen.Open == null && FightInput.Device == InputDevice.Pad && !Gamepad.IsMouseShown;

	// The button with the frame, null without one
	public Rect2? GetChosen(out bool isRound)
	{
		isRound = false;

		if (!IsChoosing || !IsUsed || _chosen == null)
			return null;

		// The page puts another one there in a moment
		if (!IsThere(_chosen))
			return _lookIn >= 0 ? _chosenArea : null;

		isRound = _chosen.IsInGroup(RoundGroup);
		return GetArea(_chosen);
	}

	private static bool IsThere(Control control) =>
		IsInstanceValid(control) && control.IsInsideTree() && !control.IsQueuedForDeletion() && control.IsVisibleInTree();

	private static Rect2 GetArea(Control control) =>
		control.GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, control.Size);

	// The menu that Start opens
	public virtual PauseMenu Menu => GetNode<PauseMenu>("/root/PauseMenu");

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

		var targets = new PadTargets(GetViewport());

		_front = targets.Front;
		_isTouched = false;

		// It can also be outside of the window
		if (targets.FindAt(_place) == null)
		{
			GoToFirst(targets);
			return false;
		}

		_needsPlace = false;

		if (IsChoosing)
			Choose(targets.FindAt(_place));
		else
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

		if (IsChoosing)
			WatchChosen();

		if (_watchIn > 0.0)
			return;

		_watchIn = WatchEvery;

		var targets = new PadTargets(GetViewport());

		// Also when only the buttons on it have changed
		if (_isChecking && (targets.Front != _front || targets.All.Count != _checked))
			Check(targets);

		if (IsChoosing)
		{
			Follow(targets);
			return;
		}

		if (targets.Front == _front)
		{
			// Some buttons only come after a while
			if (_needsPlace || _firstPlace == _place)
				GoToFirst(targets);

			_firstPlace = null;
			_places[_front] = _place;

			return;
		}

		_front = targets.Front;
		_openedAt = Time.GetTicksMsec();
		_needsPlace = false;

		foreach (ulong gone in _places.Keys.Where(page => page != 0 && !IsInstanceIdValid(page)).ToArray())
			_places.Remove(gone);

		_firstPlace = null;

		if (_places.TryGetValue(_front, out Vector2 before))
			MoveTo(before);
		else
		{
			GoToFirst(targets);
			_firstPlace = _place;
		}
	}

	private void GoToFirst(PadTargets targets)
	{
		Target first = targets.FindFirst();

		_needsPlace = first == null;

		if (first != null)
			MoveTo(first.Place);
	}

	// =========================
	// CHOOSING
	// =========================

	// Every frame, so it is quick and doesn't look for anything
	private void WatchChosen()
	{
		if (_lookIn > 0)
			_lookIn--;
		else if (_lookIn == 0)
		{
			_lookIn = -1;
			_watchIn = 0.0;
		}
		else if (_chosen != null && (!IsThere(_chosen) || GetArea(_chosen) != _chosenArea))
			_lookIn = LookAfter;
	}

	// Keeps something chosen, whatever happens to the page
	private void Follow(PadTargets targets)
	{
		bool isNew = targets.Front != _front;

		if (isNew)
		{
			foreach (ulong gone in _places.Keys.Where(page => page != 0 && !IsInstanceIdValid(page)).ToArray())
				_places.Remove(gone);

			_front = targets.Front;
			_openedAt = Time.GetTicksMsec();
			_isTouched = _places.TryGetValue(_front, out Vector2 before);

			if (_isTouched)
				_place = before;
		}

		Target now = isNew ? null : targets.All.Find(target => target.Control == _chosen);

		if (!_isTouched)
			now = targets.FindFirst() ?? now;

		// It stays there when it can't be pressed any more, so that whoever comes next on the big
		// page finds it where it was
		if (now == null && !isNew && _chosen != null && IsThere(_chosen) && GetViewport().GetVisibleRect().HasPoint(GetArea(_chosen).GetCenter()))
		{
			_chosenArea = GetArea(_chosen);
			return;
		}

		// Pages make their buttons again all the time, and then it is the one in the same place
		now ??= targets.FindNearest(_place);

		if (now == null)
		{
			_chosen = null;
			return;
		}

		if (now.Control != _chosen || now.Area != _chosenArea)
			Choose(now);

		if (_isTouched)
			_places[_front] = _place;
	}

	private void Choose(Target target)
	{
		_chosen = target.Control;
		_chosenArea = GetArea(target.Control);
		MoveTo(target.Place);
	}

	// The next or the one before of the pages with a name at the top
	public void StepTab(int step)
	{
		var tabs = new PadTargets(GetViewport()).All
			.Where(target => target.IsEnabled && target.Control.IsInGroup(TabGroup))
			.ToList();
		int now = tabs.FindIndex(target => target.Control is BaseButton { ButtonPressed: true });

		if (now < 0 || now + step < 0 || now + step >= tabs.Count)
			return;

		_isTouched = true;
		Choose(tabs[now + step]);
		Press(MouseButton.Left);
	}

	// All at once, so nothing is ever dragged by accident. Whatever can be dragged can also be
	// clicked.
	private void Click(MouseButton button, PadTargets targets)
	{
		// Something has just opened over it
		if (targets.Front != _front)
			return;

		// The page has just made its buttons again, for example for whoever has the big one now. It
		// only counts when there is one in the same place.
		if (_chosen != null && !IsThere(_chosen))
		{
			Vector2 before = _chosenArea.GetCenter();

			Follow(targets);

			if (_chosen == null || _chosenArea.GetCenter().DistanceTo(before) > SamePlace)
				return;
		}

		_lookIn = LookAfter;

		if (_chosen != null && targets.All.All(target => target.Control != _chosen))
			return;

		if (_chosen != null)
			_isTouched = true;

		Frame?.Press();

		if (button == MouseButton.Left)
		{
			// A click would change it
			if (_chosen is Slider)
				return;

			if (_chosen is OptionButton { Disabled: false } options)
			{
				options.ShowPopup();
				options.GetPopup().SetFocusedItem(options.Selected);
				return;
			}
		}

		MoveTo(_place);
		SendButton(button, true, _place, (MouseButtonMask)(1 << ((int)button - 1)));
		SendButton(button, false, _place, 0);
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
		var targets = new PadTargets(GetViewport());

		if (targets.OpenList != null)
		{
			if (way.Y != 0)
				Send(way.Y > 0 ? "ui_down" : "ui_up");

			return;
		}

		Target from = IsChoosing ? targets.All.Find(target => target.Control == _chosen) : targets.FindAt(_place);

		_isTouched = true;

		if (from?.Control is Slider slider && way.X != 0)
		{
			slider.Value += Mathf.Max(slider.Step, 0.0001) * way.X;
			MoveTo(from.Area.Position + from.Area.Size * new Vector2((float)slider.Ratio, 0.5f));
			return;
		}

		if (targets.FindNext(from, _place, way) is not { } next)
			return;

		if (IsChoosing)
			Choose(next);
		else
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

		SendMove(_place, _place - before, GetMask());
	}

	protected virtual void SendMove(Vector2 place, Vector2 step, MouseButtonMask held)
	{
		GetViewport().WarpMouse(place);

		if (held == 0)
			return;

		// Windows doesn't know that a button is held, and without that nothing is dragged
		Transform2D window = GetWindow().GetFinalTransform();

		Input.ParseInputEvent(new InputEventMouseMotion
		{
			Device = Gamepad.EventDevice,
			Position = window * place,
			GlobalPosition = window * place,
			Relative = window.BasisXform(step),
			ButtonMask = held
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

		var targets = new PadTargets(GetViewport());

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

		if (IsChoosing)
		{
			Click(button, targets);
			return;
		}

		// A real mouse may have moved a bit since
		MoveTo(_place);
		_held.Add(button);
		SendButton(button, true, _place, GetMask());
	}

	public virtual void Release(Seat seat, MouseButton button)
	{
		if (_held.Remove(button))
			SendButton(button, false, _place, GetMask());
	}

	protected virtual void SendButton(MouseButton button, bool isPressed, Vector2 at, MouseButtonMask held)
	{
		Vector2 place = GetWindow().GetFinalTransform() * at;

		Input.ParseInputEvent(new InputEventMouseButton
		{
			Device = Gamepad.EventDevice,
			Position = place,
			GlobalPosition = place,
			ButtonIndex = button,
			ButtonMask = held,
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
		var targets = new PadTargets(GetViewport());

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
	protected virtual void Send(string action)
	{
		Gamepad.SendAction(action, true);
		Gamepad.SendAction(action, false);
	}
}
