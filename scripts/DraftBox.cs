using Godot;

// A box on a drawing: its lines go on for a bit where they meet, like those that are
// drawn with a ruler. For the Logbook.
public partial class DraftBox : StyleBox
{
	private const float HatchGap = 5f;

	private static readonly Color HatchColor = new(0.145f, 0.14f, 0.17f, 0.13f);

	public Color Fill = Colors.Transparent;
	public Color Line = Colors.Transparent;
	public float Width = 1.6f;

	// How far the lines go on
	public float Over = 4f;
	public bool IsHatched;

	// Godot needs one without arguments
	public DraftBox()
	{
	}

	public DraftBox(Color fill, Color line, float width = 1.6f, bool isHatched = false, float over = 4f)
	{
		Fill = fill;
		Line = line;
		Width = width;
		IsHatched = isHatched;
		Over = over;
	}

	public DraftBox WithMargins(float side, float top)
	{
		ContentMarginLeft = ContentMarginRight = side;
		ContentMarginTop = ContentMarginBottom = top;
		return this;
	}

	public override void _Draw(Rid canvas, Rect2 rect)
	{
		Rect2 inside = rect.Grow(-Over);

		if (Fill.A > 0f)
			RenderingServer.CanvasItemAddRect(canvas, inside, Fill);

		if (IsHatched)
			Hatch.Draw(canvas, inside, HatchGap, 1.2f, HatchColor);

		if (Line.A <= 0f)
			return;

		float half = Width / 2f;

		foreach (float y in new[] { inside.Position.Y, inside.End.Y })
			RenderingServer.CanvasItemAddRect(canvas, new Rect2(rect.Position.X, y - half, rect.Size.X, Width), Line);

		foreach (float x in new[] { inside.Position.X, inside.End.X })
			RenderingServer.CanvasItemAddRect(canvas, new Rect2(x - half, rect.Position.Y, Width, rect.Size.Y), Line);
	}
}
