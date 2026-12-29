using System;
using Godot;

// The mouse cursor on a PC: a normal arrow in a color that belongs to the look, and the bar
// over fields for text. The one of Windows is white, which is hard to find on paper. The edge
// has the opposite brightness of the inside, because the same cursor is also used over space.
// In a fight it is a red dot instead, the same in every look, that shows what is fired.
public static class Pointer
{
	private static readonly Vector2I ArrowSize = new(24, 28);
	private static readonly Vector2I BarSize = new(16, 26);
	private static readonly Vector2I DotSize = new(24, 24);

	// Where the cursor points
	private static readonly Vector2 ArrowTip = new(2f, 2f);
	private static readonly Vector2 BarMiddle = new(8f, 13f);
	private static readonly Vector2 DotMiddle = new(12f, 12f);

	private const string Arrow = "M2.5 2.5V20.2L6.7 16.4L9.5 22.8L12.7 21.4L9.9 15.2L15.6 14.9Z";
	private const string Bar = "M4 3.5H12M8 3.5V22.5M4 22.5H12";

	// The thin rings around it are for bright ships and for clouds that are red too
	private const string Dot =
		"<circle cx='12' cy='12' r='7' fill='#140506'/>" +
		"<circle cx='12' cy='12' r='6' fill='#ffffff'/>" +
		"<circle cx='12' cy='12' r='4.8' fill='#ff1f1f'/>";

	// For what doesn't fly to one point. The outer ring is see-through, because it is large
	// enough to hide something.
	private const string RingedDot =
		"<g opacity='0.5' fill='none'>" +
		"<circle cx='12' cy='12' r='9.5' stroke='#140506' stroke-width='3.4'/>" +
		"<circle cx='12' cy='12' r='9.5' stroke='#ff2a2a' stroke-width='1.8'/></g>" +
		"<circle cx='12' cy='12' r='5.4' fill='#140506'/>" +
		"<circle cx='12' cy='12' r='4.6' fill='#ffffff'/>" +
		"<circle cx='12' cy='12' r='3.6' fill='#ff1f1f'/>";

	// How much bigger it is for a large weapon
	private const float LargeDot = 1.35f;

	private static float _scale = 1f;
	private static (bool IsLarge, bool HasRing) _dot;

	private static bool _isAiming;

	// True while the mouse aims in a fight, and false for everything that is clicked
	public static bool IsAiming
	{
		get => _isAiming;
		set
		{
			if (_isAiming == value || FightInput.IsTouch)
				return;

			_isAiming = value;
			Input.SetDefaultCursorShape(value ? Input.CursorShape.Cross : Input.CursorShape.Arrow);
		}
	}

	// What the dot looks like, from the weapons that fire with the button
	public static void SetDot(bool isLarge, bool hasRing)
	{
		if (_dot == (isLarge, hasRing) || FightInput.IsTouch)
			return;

		_dot = (isLarge, hasRing);
		DrawDot();
	}

	// The same dot for a controller, which has no mouse: drawn at the aim, with this size
	public static (ImageTexture Picture, Vector2 Area) GetDot(bool isLarge, bool hasRing)
	{
		if (!_pictures.TryGetValue(hasRing, out ImageTexture picture))
			_pictures[hasRing] = picture = ImageTexture.CreateFromImage(Draw(DotSize, PictureScale, hasRing ? RingedDot : Dot));

		return (picture, (Vector2)DotSize * (isLarge ? LargeDot : 1f));
	}

	private static readonly System.Collections.Generic.Dictionary<bool, ImageTexture> _pictures = new();

	// Bigger than it is shown, so that it stays sharp in a big window
	private const float PictureScale = 3f;

	private static void DrawDot()
	{
		Set(Input.CursorShape.Cross, DotSize, DotMiddle, _scale * (_dot.IsLarge ? LargeDot : 1f),
			_dot.HasRing ? RingedDot : Dot);
	}

	// What the screen of a normal PC has. Windows makes its own cursor bigger on sharper ones,
	// but not one from a game.
	private const float NormalDpi = 96f;

	public static void Apply(Window window, Color inside, Color edge)
	{
		_scale = Mathf.Clamp(DisplayServer.ScreenGetDpi(window.CurrentScreen) / NormalDpi, 1f, 3f);

		Set(Input.CursorShape.Arrow, ArrowSize, ArrowTip, _scale,
			Line(Arrow, edge, 4f, edge) + Line(Arrow, inside, 1f, inside));
		Set(Input.CursorShape.Ibeam, BarSize, BarMiddle, _scale,
			Line(Bar, edge, 5f) + Line(Bar, inside, 2f));
		DrawDot();
	}

	private static string Line(string path, Color color, float width, Color? fill = null)
	{
		string inside = fill is Color filled ? $"#{filled.ToHtml(false)}" : "none";

		return $"<path d='{path}' fill='{inside}' stroke='#{color.ToHtml(false)}' " +
			FormattableString.Invariant($"stroke-width='{width}' stroke-linejoin='round' stroke-linecap='round'/>");
	}

	private static void Set(Input.CursorShape shape, Vector2I size, Vector2 point, float scale, string shapes)
	{
		Input.SetCustomMouseCursor(Draw(size, scale, shapes), shape, point * scale);
	}

	private static Image Draw(Vector2I size, float scale, string shapes)
	{
		var image = new Image();

		image.LoadSvgFromString(
			$"<svg xmlns='http://www.w3.org/2000/svg' width='{size.X}' height='{size.Y}'>{shapes}</svg>", scale);
		return image;
	}
}
