using System;
using System.Collections.Generic;
using Godot;

// Areas that are filled with a pencil: lines that go up to the right, for the Logbook
public static class Hatch
{
	// How far the soft edge of a line goes, the same as Godot has
	private const float Feather = 1.25f;

	private static readonly List<Vector2> _points = new();
	private static readonly List<Color> _colors = new();
	private static readonly List<int> _triangles = new();

	// Like CanvasItemAddLine with smooth edges, but all lines of an area are drawn in one go. In a
	// fight there are hundreds of them, for each part of a split screen.
	private static void AddLine(Vector2 from, Vector2 to, Color color, float width)
	{
		Vector2 side = (to - from).Orthogonal().Normalized();
		var clear = new Color(color, 0f);
		float inner = width / 2f;
		int first = _points.Count;

		foreach (var (at, tone) in new[] { (-inner - Feather, clear), (-inner, color), (inner, color), (inner + Feather, clear) })
		{
			_points.Add(from + side * at);
			_points.Add(to + side * at);
			_colors.Add(tone);
			_colors.Add(tone);
		}

		for (int i = first; i < first + 6; i += 2)
			_triangles.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
	}

	private static void DrawLines(Rid canvas)
	{
		if (_points.Count > 0)
			RenderingServer.CanvasItemAddTriangleArray(canvas, _triangles.ToArray(), _points.ToArray(), _colors.ToArray());

		_points.Clear();
		_colors.Clear();
		_triangles.Clear();
	}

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

			AddLine(
				new Vector2(from, area.End.Y - (from - x)),
				new Vector2(to, area.End.Y - (to - x)),
				color,
				width
			);
		}

		DrawLines(canvas);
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

			AddLine(low, high, color, width);
		}

		DrawLines(canvas);
	}
}
