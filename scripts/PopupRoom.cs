using Godot;

// Puts a popup into the middle of the screen. On a touch screen and in the parts of a split screen
// it is also made as big as there is room, because everything is so small there.
public partial class PopupRoom : Container
{
	// Whatever is behind an open popup must not move, see SheetView
	public const string Group = "popups";

	private const float Biggest = 1.6f;
	private const float Margin = 10f;

	public PopupRoom()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
		AddToGroup(Group);
	}

	public override void _Notification(int what)
	{
		if (what != NotificationSortChildren)
			return;

		bool isBig = FightInput.IsTouch || GetViewport() is SeatView { IsShared: false };
		Rect2 room = isBig ? SafeRoom.Get(this).Grow(-Margin) : new Rect2(Vector2.Zero, Size);

		foreach (Node node in GetChildren())
		{
			if (node is not Control child)
				continue;

			Vector2 size = child.GetCombinedMinimumSize();
			float scale = isBig
				? Mathf.Min(Mathf.Min(room.Size.X / size.X, room.Size.Y / size.Y), Biggest)
				: 1f;

			FitChildInRect(child, new Rect2((room.GetCenter() - size * scale / 2f).Floor(), size));
			child.Scale = Vector2.One * scale;
		}
	}
}
