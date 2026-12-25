using System.Collections.Generic;
using System.Linq;
using Godot;

// The main menu on a PC: the name of the game in big letters, and the Dreadnought beside the
// buttons. In the Logbook it is a sheet with a drawing, in Gunmetal the view out of a window.
public partial class MenuArt : Control, ILooks
{
	// Places on a page of 1152 × 648
	private static readonly Vector2 PageSize = new(1152f, 648f);
	private const float Far = 3000f;

	// The middle of the lines of every letter, 140 high
	private const float LetterWidth = 117f;
	private const float LetterStroke = 27f;

	private static readonly Vector2[][][] Letters =
	{
		new[] { new Vector2[] { new(92, 14), new(26, 14), new(12, 28), new(12, 56), new(26, 70), new(78, 70), new(92, 84), new(92, 112), new(78, 126), new(12, 126) } },
		new[] { new Vector2[] { new(14, 139), new(14, 14), new(78, 14), new(92, 28), new(92, 62), new(78, 76), new(14, 76) } },
		new[] { new Vector2[] { new(12, 139), new(12, 32), new(30, 14), new(74, 14), new(92, 32), new(92, 139) }, new Vector2[] { new(12, 88), new(92, 88) } },
		new[] { new Vector2[] { new(92, 14), new(28, 14), new(12, 30), new(12, 110), new(28, 126), new(92, 126) } },
		new[] { new Vector2[] { new(92, 14), new(14, 14), new(14, 126), new(92, 126) }, new Vector2[] { new(14, 70), new(76, 70) } }
	};

	// Where the stencil of each letter is held together
	private static readonly float[] Bridges = { 49f, 48f, 48f, 50f, 48f };

	private const float ShipScale = 1.15f;
	private static readonly Vector2 ShipPlace = new(800f, 330f);

	private const string ShipName = "Dreadnought";

	private readonly ShipData _ship;

	// Kept, or it would be gone from the graphics card before it is drawn
	private Texture2D _bigShip;

	// The hatching of the letters, as pairs of points
	private static readonly List<(Vector2 From, Vector2 To)> _hatch = new();

	public MenuArt()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		ShowBehindParent = true;
		Size = PageSize;
		_ship = GameData.Ships.Ships.First(ship => ship.ShipName == ShipName);
	}

	public void RefreshLook() => QueueRedraw();

	public override void _Draw()
	{
		if (UiLook.IsLogbook)
			DrawSheet();
		else if (UiLook.IsGunmetal)
			DrawWindow();
	}

	private static string Version => Words.T($"Version {ProjectSettings.GetSetting("application/config/version")}");

	private void Write(string text, Vector2 place, int size, Color color, Font font = null)
	{
		font ??= GetThemeDefaultFont();
		DrawString(font, place + new Vector2(0f, font.GetAscent(size)), Words.T(text), fontSize: size, modulate: color);
	}

	// =========================
	// LOGBOOK
	// =========================

	private void DrawSheet()
	{
		int found = Enumerable.Range(0, LostShips.All.Length).Count(Progress.HasFound);

		DrawHatchedWord(new Vector2(64f, 74f), 0.67f);
		Write(Words.T($"Ships that stayed behind: {LostShips.All.Length}. Called home: {found}."), new Vector2(64f, 194f), 16, UiLook.Pencil);

		Texture2D picture = _ship.Icon;
		Vector2 size = picture.GetSize() * ShipScale;
		var place = new Rect2(ShipPlace - size / 2f, size);

		DrawMeasures(place, picture.GetHeight());
		DrawTextureRect(picture, place, false);

		DrawNote(_ship.Description, ShipPlace + new Vector2(66f, -100f), 172f);
		DrawNote(Words.T($"{_ship.MaxHull} hull"), ShipPlace + new Vector2(74f, -24f), 306f);
		DrawNote(Words.T($"{_ship.Price} credits in a market"), ShipPlace + new Vector2(52f, 180f), 456f);

		// The corner with the name, like on every drawing
		var corner = new Rect2(902f, 560f, 242f, 80f);

		DrawRect(corner, UiLook.Card);
		DrawRect(new Rect2(corner.Position, corner.Size.X, 1.6f), UiLook.Ink);
		DrawRect(new Rect2(corner.Position, 1.6f, corner.Size.Y), UiLook.Ink);
		Write(_ship.ShipName, corner.Position + new Vector2(14f, 5f), 21, UiLook.Ink, UiLook.TitleFont);
		Write("Ships of the Accord", corner.Position + new Vector2(14f, 34f), 13, UiLook.Pencil);
		Write(Version, corner.Position + new Vector2(14f, 53f), 13, UiLook.Pencil);
	}

	private void DrawMeasures(Rect2 ship, float length)
	{
		float left = ship.Position.X - 46f;
		float top = ship.Position.Y;
		float bottom = ship.End.Y;

		// Long and short pieces in turn
		for (float y = 56f; y < 604f; y += 29f)
		{
			DrawLine(new Vector2(ShipPlace.X, y), new Vector2(ShipPlace.X, y + 18f), UiLook.Pencil, 1f);
			DrawLine(new Vector2(ShipPlace.X, y + 23f), new Vector2(ShipPlace.X, y + 26f), UiLook.Pencil, 1f);
		}

		DrawLine(new Vector2(left - 14f, top), new Vector2(ShipPlace.X - 20f, top), UiLook.Pencil, 1f);
		DrawLine(new Vector2(left - 14f, bottom), new Vector2(ShipPlace.X - 60f, bottom), UiLook.Pencil, 1f);
		DrawLine(new Vector2(left, top), new Vector2(left, bottom), UiLook.Pencil, 1f);

		foreach (var (y, way) in new[] { (top, 1f), (bottom, -1f) })
		{
			DrawPolyline(
				new Vector2[] { new(left - 5f, y + 10f * way), new(left, y), new(left + 5f, y + 10f * way) },
				UiLook.Pencil,
				1.2f,
				true
			);
		}

		DrawSetTransform(new Vector2(left - 28f, ShipPlace.Y + 14f), -Mathf.Pi / 2f);
		Write($"{length:0}", Vector2.Zero, 14, UiLook.Pencil);
		DrawSetTransform(Vector2.Zero);
	}

	// A text on a line that points at a part of the ship
	private void DrawNote(string text, Vector2 part, float y)
	{
		const float Left = 934f;
		const float Right = 1118f;
		const float Edge = 1138f;
		Font font = GetThemeDefaultFont();
		int size = 14;
		text = Words.T(text);

		// Other languages need more room than English
		while (size > 10 && Left + font.GetStringSize(text, fontSize: size).X > Edge)
			size--;

		float width = font.GetStringSize(text, fontSize: size).X;

		DrawPolyline(new[] { part, new Vector2(Left, y), new Vector2(Mathf.Max(Right, Left + width), y) }, UiLook.Pencil, 1f, true);
		DrawCircle(part, 3f, UiLook.Ink, antialiased: true);
		Write(text, new Vector2(Left, y - 8f - size), size, UiLook.Ink);
	}

	private void DrawHatchedWord(Vector2 place, float scale)
	{
		if (_hatch.Count == 0)
			CreateHatch();

		DrawSetTransform(place, 0f, Vector2.One * scale);
		DrawLine(new Vector2(-40f, 0.5f), new Vector2(640f, 0.5f), UiLook.Pencil, 1.2f);
		DrawLine(new Vector2(-40f, 139.5f), new Vector2(640f, 139.5f), UiLook.Pencil, 1.2f);

		foreach (var (width, color) in new[] { (LetterStroke, UiLook.Ink), (LetterStroke - 5f, UiLook.Card) })
		{
			foreach (Vector2[] line in GetWord())
				DrawPolyline(line, color, width, true);
		}

		foreach (var (from, to) in _hatch)
			DrawLine(from, to, UiLook.Ink, 1.7f, true);

		DrawSetTransform(Vector2.Zero);
	}

	private static IEnumerable<Vector2[]> GetWord()
	{
		for (int i = 0; i < Letters.Length; i++)
		{
			var move = new Vector2(i * LetterWidth, 0f);

			foreach (Vector2[] line in Letters[i])
				yield return line.Select(point => point + move).ToArray();
		}
	}

	// Slanted lines, but only inside of the letters
	private static void CreateHatch()
	{
		foreach (Vector2[] line in GetWord())
		{
			var shapes = Geometry2D.OffsetPolyline(
				line,
				LetterStroke / 2f - 2.5f,
				Geometry2D.PolyJoinType.Miter,
				Geometry2D.PolyEndType.Butt
			);

			for (float x = -140f; x < LetterWidth * Letters.Length; x += 8.5f)
			{
				var pieces = new List<Vector2[]> { new[] { new Vector2(x, 140f), new Vector2(x + 140f, 0f) } };

				foreach (Vector2[] shape in shapes.Where(shape => !Geometry2D.IsPolygonClockwise(shape)))
					pieces = pieces.SelectMany(piece => Geometry2D.IntersectPolylineWithPolygon(piece, shape)).ToList();

				// The room inside of a letter
				foreach (Vector2[] hole in shapes.Where(shape => Geometry2D.IsPolygonClockwise(shape)))
					pieces = pieces.SelectMany(piece => Geometry2D.ClipPolylineWithPolygon(piece, hole)).ToList();

				_hatch.AddRange(pieces.Where(piece => piece.Length > 1).Select(piece => (piece[0], piece[^1])));
			}
		}
	}

	// =========================
	// GUNMETAL
	// =========================

	private static readonly Color HullColor = new("161413");

	private void DrawWindow()
	{
		// Much bigger than the one in the game, so it needs a picture of its own
		Texture2D picture = _bigShip ??= GD.Load<Texture2D>("res://ui/menu_dreadnought.png");
		Vector2 size = picture.GetSize();

		DrawSetTransform(new Vector2(960f, 270f), Mathf.DegToRad(-62f));
		DrawTextureRect(picture, new Rect2(-size / 2f, size), false, new Color(1.45f, 1.42f, 1.4f));
		DrawSetTransform(Vector2.Zero);

		// The wall around the window, also in a wider or higher one
		var edge = new Vector2[]
		{
			new(449f + 460f, -800f), new(449f, 0f), new(397f, 89f), new(397f, 421f), new(483f, 571f), new(483f, Far)
		};
		var wall = new List<Vector2>(edge) { new(-Far, Far), new(-Far, -800f) };

		DrawColoredPolygon(wall.ToArray(), HullColor);
		DrawPolyline(edge, UiLook.DarkEdge, 5f, true);
		DrawPolyline(edge, UiLook.LightEdge, 1.5f, true);

		DrawStencil(new Vector2(44f, 72f), 0.56f);
		Write(Opening.Greeting, new Vector2(44f, 172f), 16, UiLook.DimBone);
		Write(Version, new Vector2(44f, 598f), 13, UiLook.DimBone);
	}

	private void DrawStencil(Vector2 place, float scale)
	{
		DrawSetTransform(place, 0f, Vector2.One * scale);

		foreach (Vector2[] line in GetWord())
			DrawPolyline(line, UiLook.Bone, LetterStroke, true);

		for (int i = 0; i < Letters.Length; i++)
			DrawRect(new Rect2(i * LetterWidth + Bridges[i], -3f, 7f, 148f), HullColor);

		DrawSetTransform(Vector2.Zero);
	}
}
