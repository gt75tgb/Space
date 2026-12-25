using Godot;

// A piece of a hull: the corners are cut off, and light falls on its upper edge. For the
// look Gunmetal.
public partial class PlateBox : StyleBox
{
	public Color Edge = Colors.Transparent;
	public Color Top = Colors.Transparent;
	public Color Bottom = Colors.Transparent;
	public Color Light = Colors.Transparent;
	public float Cut = 8f;
	public float EdgeWidth = 2f;

	// Godot needs one without arguments
	public PlateBox()
	{
	}

	public PlateBox(Color edge, Color top, Color bottom, Color light, float cut = 8f, float edgeWidth = 2f)
	{
		Edge = edge;
		Top = top;
		Bottom = bottom;
		Light = light;
		Cut = cut;
		EdgeWidth = edgeWidth;
	}

	public PlateBox WithMargins(float side, float top)
	{
		ContentMarginLeft = ContentMarginRight = side;
		ContentMarginTop = ContentMarginBottom = top;
		return this;
	}

	public override void _Draw(Rid canvas, Rect2 rect)
	{
		Rect2 inside = rect.Grow(-EdgeWidth);
		float cut = Mathf.Min(Cut, Mathf.Min(rect.Size.X, rect.Size.Y) / 3f);
		float innerCut = Mathf.Max(cut - EdgeWidth * 0.6f, 0f);
		Vector2[] outline = GetCorners(rect, cut);

		if (Edge.A > 0f)
		{
			RenderingServer.CanvasItemAddPolygon(canvas, outline, new[] { Edge });
			Smooth(canvas, GetCorners(rect.Grow(-0.5f), cut), Edge);
		}

		if (Top.A > 0f)
		{
			// The first two are above, then it goes around
			RenderingServer.CanvasItemAddPolygon(
				canvas,
				GetCorners(inside, innerCut),
				new[] { Top, Top, Top, Bottom, Bottom, Bottom, Bottom, Top }
			);
		}

		if (Light.A > 0f)
		{
			RenderingServer.CanvasItemAddRect(
				canvas,
				new Rect2(inside.Position.X + innerCut, inside.Position.Y, inside.Size.X - innerCut * 2f, 1.5f),
				Light
			);
		}
	}

	// From the upper left one, clockwise
	public static Vector2[] GetCorners(Rect2 rect, float cut)
	{
		Vector2 from = rect.Position;
		Vector2 to = rect.End;

		return new[]
		{
			new Vector2(from.X + cut, from.Y),
			new Vector2(to.X - cut, from.Y),
			new Vector2(to.X, from.Y + cut),
			new Vector2(to.X, to.Y - cut),
			new Vector2(to.X - cut, to.Y),
			new Vector2(from.X + cut, to.Y),
			new Vector2(from.X, to.Y - cut),
			new Vector2(from.X, from.Y + cut)
		};
	}

	// Slanted edges have steps without it
	private static void Smooth(Rid canvas, Vector2[] corners, Color color)
	{
		var line = new Vector2[corners.Length + 1];

		corners.CopyTo(line, 0);
		line[^1] = corners[0];
		RenderingServer.CanvasItemAddPolyline(canvas, line, new[] { color }, 1f, true);
	}
}
