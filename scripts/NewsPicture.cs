using Godot;

// A picture that explains something. It is drawn with the same code as the game
// itself, so it always looks like what players see there.
public abstract partial class NewsPicture : Control
{
	public static readonly Vector2 PictureSize = new(880f, 310f);

	private const float ArrowWidth = 2.5f;
	private const float TipLength = 11f;
	private const float TipWidth = 6f;

	protected NewsPicture()
	{
		Size = PictureSize;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	// The indicator of the own ship, around that place. Arrows are drawn over it.
	protected OwnStatus AddOwnStatus(Vector2 middle, float scale)
	{
		var size = new Vector2(230f, 100f);
		var status = new OwnStatus
		{
			Size = size,
			Scale = Vector2.One * scale,
			Position = middle - size * scale / 2f,
			MouseFilter = MouseFilterEnum.Ignore,
			ShowBehindParent = true
		};

		AddChild(status);
		return status;
	}

	protected void DrawArrow(Vector2 from, Vector2 to, Color color, float strength = 1f)
	{
		Vector2 way = (to - from).Normalized();
		Vector2 side = way.Orthogonal() * TipWidth * strength;
		Vector2 tip = to - way * TipLength * strength;

		DrawLine(from, tip, color, ArrowWidth * strength, true);
		DrawColoredPolygon(new[] { to, tip + side, tip - side }, color);
	}

	// Around that place
	protected void Write(string text, Vector2 middle, int size, Color color)
	{
		text = Words.T(text);

		Font font = GetThemeDefaultFont();
		float width = font.GetStringSize(text, fontSize: size).X;
		float height = (font.GetAscent(size) - font.GetDescent(size)) / 2f;

		DrawString(font, middle + new Vector2(-width / 2f, height), text, fontSize: size, modulate: color);
	}

	// Around that place, as large as fits into the square
	protected void DrawIcon(Texture2D picture, Vector2 middle, float size)
	{
		Texture2D icon = UiStyle.GetIcon(picture);
		Vector2 room = icon.GetSize();
		Vector2 shown = room * size / Mathf.Max(room.X, room.Y);

		DrawTextureRect(icon, new Rect2(middle - shown / 2f, shown), false);
	}
}
