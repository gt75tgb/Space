using System;
using Godot;

// A bar with one or more colors and an optional text on it, for example the
// hull, armor and shield of a ship in one.
public partial class StatBar : Control
{
	private const int FontSize = 14;

	private static readonly Color BackColor = new(0.02f, 0.03f, 0.055f, 0.85f);
	private static readonly Color EdgeColor = new(0.3f, 0.42f, 0.56f, 0.7f);

	// Points of hull or anything else, before it gets too small
	private const float BlockWorth = 5f;
	private const float SmallestBlock = 6f;
	private const float BlockGap = 1.5f;

	private string _text = "";
	private float _max = 1f;
	private (float Value, Color Color)[] _parts = { };

	public StatBar()
	{
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public void Show(string text, float max, params (float Value, Color Color)[] parts)
	{
		text = Words.T(text);
		max = Mathf.Max(max, 0.001f);

		// Called in every frame of a fight, and drawing it takes a while
		if (text == _text && max == _max && parts.AsSpan().SequenceEqual(_parts))
			return;

		_text = text;
		_max = max;
		_parts = parts;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (UiLook.IsLogbook)
			DrawPencil();
		else if (UiLook.IsGunmetal)
			DrawBlocks();
		else
			DrawPlain();

		if (_text != "")
			DrawText();
	}

	private void DrawPlain()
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
	}

	// Colored with a pencil
	private void DrawPencil()
	{
		var whole = new Rect2(Vector2.Zero, Size);
		Rect2 inside = whole.Grow(-1.5f);
		float left = inside.Position.X;

		DrawRect(whole, UiLook.Card);

		foreach (var (value, color) in _parts)
		{
			float width = Mathf.Min(inside.Size.X * Mathf.Clamp(value / _max, 0f, 1f), inside.End.X - left);

			if (width < 0.5f)
				continue;

			var part = new Rect2(left, inside.Position.Y, width, inside.Size.Y);

			DrawRect(part, UiLook.Shade(color));
			Hatch.Draw(GetCanvasItem(), part, 5f, 1.6f, UiLook.Stroke(color));
			left += width;

			if (left < inside.End.X - 1f)
				DrawRect(new Rect2(left - 0.7f, 0f, 1.4f, Size.Y), UiLook.Ink);
		}

		DrawRect(whole.Grow(-0.7f), UiLook.Ink, false, 1.4f);
	}

	// Every block is worth the same, so that a bar can be counted
	private void DrawBlocks()
	{
		var whole = new Rect2(Vector2.Zero, Size);
		Rect2 inside = whole.Grow(-2f);
		float worth = BlockWorth;

		// Not smaller than the eye can count
		for (int i = 0; inside.Size.X * worth / _max < SmallestBlock; i++)
			worth *= i % 3 == 1 ? 2.5f : 2f;

		int count = Mathf.Max(Mathf.RoundToInt(_max / worth), 1);
		float step = (inside.Size.X + BlockGap) / count;

		DrawRect(whole, UiLook.DarkEdge);

		for (int i = 0; i < count; i++)
		{
			var block = new Rect2(inside.Position.X + i * step, inside.Position.Y, step - BlockGap, inside.Size.Y);

			DrawRect(block, UiLook.Unlit);
			FillBlock(block, _max * i / count, _max / count);
		}
	}

	// The last one is only lit as far as it goes
	private void FillBlock(Rect2 block, float from, float worth)
	{
		float start = 0f;

		foreach (var (value, color) in _parts)
		{
			float end = start + value;
			float low = Mathf.Clamp((start - from) / worth, 0f, 1f);
			float high = Mathf.Clamp((end - from) / worth, 0f, 1f);

			start = end;

			if (high - low < 0.02f)
				continue;

			var part = new Rect2(block.Position.X + block.Size.X * low, block.Position.Y, block.Size.X * (high - low), block.Size.Y);

			DrawRect(part, color.Darkened(0.06f));
			DrawRect(new Rect2(part.Position, part.Size.X, 1.5f), color.Lightened(0.3f));
		}
	}

	private void DrawText()
	{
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
			UiLook.IsLogbook ? 6 : 5,
			UiLook.IsPlain ? new Color(0f, 0f, 0f, 0.9f) : UiLook.Halo
		);
		DrawString(font, baseline, _text, HorizontalAlignment.Center, Size.X, FontSize, UiLook.OverPicture);
	}
}
