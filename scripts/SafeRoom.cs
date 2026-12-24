using Godot;

// The part of the screen without the hole for the camera and the round corners of a phone,
// in the units that everything is drawn in.
public static class SafeRoom
{
	public static Rect2 Get(CanvasItem item)
	{
		Vector2 size = item.GetViewportRect().Size;
		var all = new Rect2(Vector2.Zero, size);

		if (!OS.HasFeature("mobile"))
			return all;

		Vector2 window = DisplayServer.WindowGetSize();
		Rect2I safe = DisplayServer.GetDisplaySafeArea();

		if (window.X <= 0f || window.Y <= 0f || safe.Size.X <= 0 || safe.Size.Y <= 0)
			return all;

		Vector2 scale = size / window;
		Rect2 room = all.Intersection(new Rect2(safe.Position * scale, safe.Size * scale));

		return room.HasArea() ? room : all;
	}
}
