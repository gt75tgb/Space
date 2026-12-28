using Godot;

// Where a controller aims in a fight, and the dot that shows it, because the mouse is hidden
// then. The direction stays when the stick is let go.
public partial class PadAim : Control
{
	// A stick jumps back when it is let go, and that must not turn the aim
	private const float TurnFrom = 0.3f;

	// How far out it aims while nobody pushes the stick
	private const float RestStrength = 0.7f;

	private readonly Run _run;
	private readonly StickAim _aim;
	private Vector2 _way;

	public PadAim(Run run)
	{
		_run = run;
		_aim = new StickAim(run);
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	// Godot creates one of these without arguments when it loads the script
	public PadAim()
	{
	}

	// The point in the arena
	public Vector2 Aim { get; private set; }

	public override void _EnterTree() => FightInput.Pad = this;

	public override void _ExitTree()
	{
		if (FightInput.Pad == this)
			FightInput.Pad = null;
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

		Vector2 stick = Gamepad.AimStick;
		float strength = stick.Length();

		if (strength > TurnFrom)
			_way = stick / strength;

		Aim = _run.OwnShip is { } ship
			? _aim.Find(ship, _way, strength > TurnFrom ? strength : RestStrength, Settings.PadAimHelp, GetFarthest())
			: _run.ViewCenter;
		QueueRedraw();
	}

	// To the corner of the screen
	private float GetFarthest()
	{
		return GetViewportRect().Size.Length() / 2f / _run.GetViewport().CanvasTransform.Scale.X;
	}

	public override void _Draw()
	{
		if (!FightInput.IsFighting || _run.OwnShip == null || Pointer.DotPicture is not { } dot)
			return;

		Vector2 place = _run.GetViewport().CanvasTransform * Aim;

		DrawTextureRect(dot, new Rect2(place - Pointer.DotArea / 2f, Pointer.DotArea), false);
	}
}
