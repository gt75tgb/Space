using Godot;

// Where a controller aims in a fight, and the dot that shows it, because the mouse is hidden
// then. The direction stays when the stick is let go.
public partial class PadAim : Control
{
	// A stick jumps back when it is let go, and that must not turn the aim
	private const float TurnFrom = 0.3f;

	// How far out it aims while nobody pushes the stick
	private const float RestStrength = 0.7f;

	private readonly FightView _view;
	private readonly StickAim _aim;
	private Vector2 _way;

	public PadAim(FightView view)
	{
		_view = view;
		_aim = new StickAim(view);
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	// Godot creates one of these without arguments when it loads the script
	public PadAim()
	{
	}

	// The point in the arena
	public Vector2 Aim { get; private set; }

	// Whether a large weapon fires with the button, and one that doesn't fly to one point
	public (bool IsLarge, bool HasRing) Dot { get; set; }

	public override void _EnterTree() => _view.Controls.Pad = this;

	public override void _ExitTree()
	{
		if (_view.Controls.Pad == this)
			_view.Controls.Pad = null;
	}

	// For a new fight
	public void Reset()
	{
		_way = Vector2.Zero;
		_aim.Reset();
	}

	public override void _Process(double delta)
	{
		Visible = FightInput.Device == InputDevice.Pad;

		if (!Visible)
			return;

		_aim.Watch((float)delta);

		Vector2 stick = _view.Seat.Pad.AimStick;
		float strength = stick.Length();

		if (strength > TurnFrom)
			_way = stick / strength;

		if (_view.OwnEnemy is { } own)
			Aim = _aim.FindForInvader(own, _way, strength > TurnFrom ? strength : 1f, Settings.PadAimHelp);
		else
			Aim = _view.OwnShip is { } ship
			? _aim.Find(ship, _way, strength > TurnFrom ? strength : RestStrength, Settings.PadAimHelp, GetFarthest())
			: _view.ViewCenter;
		QueueRedraw();
	}

	// To the corner of the screen
	private float GetFarthest()
	{
		return GetViewportRect().Size.Length() / 2f / GetViewport().CanvasTransform.Scale.X;
	}

	public override void _Draw()
	{
		if (!_view.Controls.IsFighting || _view.OwnBody == null)
			return;

		var (dot, area) = Pointer.GetDot(Dot.IsLarge, Dot.HasRing);
		Vector2 place = GetViewport().CanvasTransform * Aim;

		area *= _view.PartScale;
		DrawTextureRect(dot, new Rect2(place - area / 2f, area), false);
	}
}
