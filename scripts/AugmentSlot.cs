using System;
using Godot;

// One place for an augment on the AugmentScreen: a slot of a weapon, or a place in the storage.
// What is in there can be dragged to another one, or clicked first and then the other place.
public partial class AugmentSlot : Button
{
	private const float MarkWidth = 2f;
	private static readonly Color OtherColor = new(1f, 1f, 1f, 0.35f);

	// The mount, or RunState.AugmentStorage
	public int Mount { get; }

	// None when it is empty
	public Augment Augment { get; }

	private readonly AugmentScreen _screen;
	private readonly Control _mark;
	private Color? _markColor;

	// Godot creates one of these without arguments when it loads the script
	public AugmentSlot()
	{
	}

	public AugmentSlot(AugmentScreen screen, int mount, Augment augment, float size)
	{
		_screen = screen;
		Mount = mount;
		Augment = augment;
		Flat = true;
		FocusMode = FocusModeEnum.None;
		CustomMinimumSize = Size = Vector2.One * size;

		var picture = new AugmentPicture(augment, size);
		picture.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(picture);

		_mark = new Control { MouseFilter = MouseFilterEnum.Ignore };
		_mark.SetAnchorsPreset(LayoutPreset.FullRect);
		_mark.Draw += DrawMark;
		AddChild(_mark);

		Pressed += () => _screen.Click(this);
		MouseEntered += () => _screen.Point(this);
	}

	// While something is on its way: whether it could go here. Null when nothing is.
	public void ShowTarget(bool? canTake, bool isPicked)
	{
		_markColor = isPicked ? UiStyle.Credits : canTake == true ? UiStyle.Good : null;
		Modulate = canTake == false && !isPicked ? OtherColor : Colors.White;
		_mark.QueueRedraw();
	}

	private void DrawMark()
	{
		if (_markColor is { } color)
			_mark.DrawRect(new Rect2(Vector2.Zero, _mark.Size).Grow(-MarkWidth / 2f), UiStyle.Ink(color), false, MarkWidth);
	}

	public override Variant _GetDragData(Vector2 place)
	{
		if (Augment == Augment.None)
			return default;

		// In the middle of the pointer, and as big as here, also on a phone
		float size = Size.X * GetGlobalTransform().Scale.X;
		var preview = new Control();

		preview.AddChild(new AugmentPicture(Augment, size) { Size = Vector2.One * size, Position = Vector2.One * -size / 2f });
		SetDragPreview(preview);
		_screen.Pick(this);
		return this;
	}

	public override bool _CanDropData(Vector2 place, Variant data) =>
		data.AsGodotObject() is AugmentSlot from && _screen.CanMove(from, this);

	public override void _DropData(Vector2 place, Variant data)
	{
		if (data.AsGodotObject() is AugmentSlot from)
			_screen.Move(from, this);
	}

	public override void _Notification(int what)
	{
		// Also when it was let go over nothing
		if (what == NotificationDragEnd && _screen != null && IsInsideTree())
			_screen.Pick(null);
	}
}
