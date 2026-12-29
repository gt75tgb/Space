using Godot;

// The cursor of one part of the split screen. Windows only has one, so this one only exists as a
// number, and its clicks go right into the view. What is seen of it is the ChosenFrame.
public partial class SeatCursor : PadCursor
{
	private readonly SeatView _view;

	// Godot creates one of these without arguments when it loads the script
	public SeatCursor()
	{
	}

	public SeatCursor(SeatView view) : base(Gamepad.IsChecking)
	{
		_view = view;
		Frame = new ChosenFrame(this);
	}

	public override Seat Holder => _view.Seat;

	// Everybody uses the big page
	public override bool ShowsName => _view.IsShared;

	protected override bool IsUsed => _view.Seat.Device >= 0 && !_view.Seat.Controls.IsFighting;

	public bool IsHolding => HoldsButton;

	public override bool Take(Seat seat) => _view.Take(seat);

	public override bool IsOf(Seat seat) => _view.Seat == seat;

	public override PauseMenu Menu => _view.Menu;

	public override void Release(Seat seat, MouseButton button)
	{
		// Somebody else may hold it
		if (_view.Seat == seat)
			base.Release(seat, button);
	}

	protected override void SendMove(Vector2 place, Vector2 step, MouseButtonMask held)
	{
		_view.Push(new InputEventMouseMotion
		{
			Device = Gamepad.EventDevice,
			Position = place,
			GlobalPosition = place,
			Relative = step,
			ButtonMask = held
		}, _view.Seat);
	}

	protected override void SendButton(MouseButton button, bool isPressed, Vector2 at, MouseButtonMask held)
	{
		_view.Push(new InputEventMouseButton
		{
			Device = Gamepad.EventDevice,
			Position = at,
			GlobalPosition = at,
			ButtonIndex = button,
			ButtonMask = held,
			Pressed = isPressed
		}, _view.Seat);
	}

	protected override void Send(string action)
	{
		_view.Push(Gamepad.CreateAction(action, true), _view.Seat);
		_view.Push(Gamepad.CreateAction(action, false), _view.Seat);
	}
}
