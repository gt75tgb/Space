using System.Collections.Generic;
using Godot;

// Many small dots that are drawn in one go, such as stars. With DrawCircle the graphics card gets
// every single one as an order of its own, and in split screen that for every part.
public class Dots
{
	// They are only a few pixels wide
	private const int Corners = 10;

	private readonly List<Vector2> _points = new();
	private readonly List<Color> _colors = new();
	private readonly List<int> _triangles = new();

	public void Add(Vector2 place, float radius, Color color)
	{
		int first = _points.Count;

		for (int i = 0; i < Corners; i++)
		{
			_points.Add(place + Vector2.FromAngle(Mathf.Tau * i / Corners) * radius);
			_colors.Add(color);
		}

		for (int i = 2; i < Corners; i++)
			_triangles.AddRange(new[] { first, first + i - 1, first + i });
	}

	// From inside of a _Draw
	public void Draw(CanvasItem item)
	{
		RenderingServer.CanvasItemAddTriangleArray(item.GetCanvasItem(), _triangles.ToArray(), _points.ToArray(), _colors.ToArray());
	}
}
