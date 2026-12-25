using System;
using Godot;

// Areas that are filled with a pencil: lines that go up to the right, for the Logbook
public static class Hatch
{
	public static void Draw(Rid canvas, Rect2 area, float gap, float width, Color color)
	{
		float left = area.Position.X;
		float right = area.End.X;
		float high = area.Size.Y;

		// Always from the same places, so that lines don't walk while a bar gets shorter
		for (float x = left - high + gap; x < right; x += gap)
		{
			float from = Mathf.Max(x, left);
			float to = Mathf.Min(x + high, right);

			if (to <= from)
				continue;

			RenderingServer.CanvasItemAddLine(
				canvas,
				new Vector2(from, area.End.Y - (from - x)),
				new Vector2(to, area.End.Y - (to - x)),
				color,
				width,
				true
			);
		}
	}

	// Below a line through a circle. Level is its height, from -1 at the bottom to 1.
	public static void DrawCircle(Rid canvas, Vector2 middle, float radius, float level, float gap, float width, Color color)
	{
		Vector2 along = new Vector2(1f, -1f).Normalized();
		Vector2 across = new Vector2(1f, 1f).Normalized();

		for (float at = -radius + gap / 2f; at < radius; at += gap)
		{
			float half = MathF.Sqrt(radius * radius - at * at);
			Vector2 low = middle + across * at - along * half;
			Vector2 high = middle + across * at + along * half;
			float top = middle.Y - level * radius;

			if (low.Y <= top)
				continue;

			if (high.Y < top)
				high = low.Lerp(high, (top - low.Y) / (high.Y - low.Y));

			RenderingServer.CanvasItemAddLine(canvas, low, high, color, width, true);
		}
	}
}
