using Godot;

// A bar with one or more colors and an optional text on it, for example the
// hull, armor and shield of a ship in one.
public partial class StatBar : Control
{
	private const int FontSize = 14;

	private static readonly Color BackColor = new(0.02f, 0.03f, 0.055f, 0.85f);
	private static readonly Color EdgeColor = new(0.3f, 0.42f, 0.56f, 0.7f);

	private string _text = "";
	private float _max = 1f;
	private (float Value, Color Color)[] _parts = { };

	public StatBar()
	{
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public void Show(string text, float max, params (float Value, Color Color)[] parts)
	{
		_text = text;
		_max = Mathf.Max(max, 0.001f);
		_parts = parts;
		QueueRedraw();
	}

	public override void _Draw()
	{
		var whole = new Rect2(Vector2.Zero, Size);
		Rect2 inside = whole.Grow(-2f);
		float left = inside.Position.X;

		DrawRect(whole, BackColor);

		foreach (var (value, color) in _parts)
		{
			float width = inside.Size.X * Mathf.Clamp(value / _max, 0f, 1f);

			// A lighter line on top makes it look less flat
			var part = new Rect2(left, inside.Position.Y, width, inside.Size.Y);

			DrawRect(part, color.Darkened(0.12f));
			DrawRect(new Rect2(part.Position, width, inside.Size.Y * 0.35f), color.Lightened(0.15f));
			left += width;
		}

		DrawRect(whole, EdgeColor, false, 1f);

		if (_text == "")
			return;

		Font font = GetThemeDefaultFont();
		var baseline = new Vector2(
			0f,
			(Size.Y + font.GetAscent(FontSize) - font.GetDescent(FontSize)) / 2f
		);

		DrawStringOutline(
			font,
			baseline,
			_text,
			HorizontalAlignment.Center,
			Size.X,
			FontSize,
			5,
			new Color(0f, 0f, 0f, 0.9f)
		);
		DrawString(font, baseline, _text, HorizontalAlignment.Center, Size.X, FontSize);
	}
}
