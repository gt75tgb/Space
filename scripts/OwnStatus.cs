using System.Collections.Generic;
using System.Linq;
using Godot;

// Your own ship during a fight: a red ball that is as full as the hull, with the
// shield as a half moon on its left and the armor on its right. All of them fill
// up from below. The power is a bar of its own.
public partial class OwnStatus : Control
{
	private const float BallRadius = 31f;

	// From the middle of the ball to the inside of the half moons, and how thick
	// those are in the middle and at their ends
	private const float MoonRadius = 37f;
	private const float MoonWidth = 12f;
	private const float MoonEnd = 2.5f;

	// How far each of them goes, in radians. A bit less than half a circle, so
	// that they don't touch.
	private const float MoonAngle = 2.8f;
	private const int MoonPieces = 28;
	private const int BallPieces = 40;

	// What all of it is on, in the looks of the PC
	private const float DiscRadius = 52f;

	// Gunmetal has lamps instead of half moons
	private const int RingLamps = 11;
	private const float RingGap = 0.025f;

	// What the ball needs without the power below it
	private const float BallHeight = 100f;

	private const int BigFont = 20;
	private const int NormalFont = 15;
	private const int SmallFont = 12;

	// The room for the numbers next to the half moons
	private const float TextGap = 6f;
	private const float TextWidth = 60f;

	// How much darker the shield is while it doesn't charge, and while it is
	// broken and stops nothing
	private const float RestingShade = 0.3f;
	private const float BrokenShade = 0.55f;

	private static readonly Color BackColor = new(0.02f, 0.03f, 0.055f, 0.85f);
	private static readonly Color EdgeColor = new(0.3f, 0.42f, 0.56f, 0.8f);
	private static readonly Color OutlineColor = new(0f, 0f, 0f, 0.9f);

	[Export]
	public StatBar PowerBar;

	private int _hull;
	private int _maxHull = 1;
	private int _armor;
	private int _maxArmor;
	private float _shield;
	private float _maxShield;
	private Color _shieldColor = UiStyle.Shield;
	private string _shieldNote = "";
	private int _cruise;
	private bool _hasPowerBar;

	// What was drawn last
	private string _shown;

	// On a phone the power is right below the ball, because that isn't in the middle there
	public void TakePowerBar()
	{
		CustomMinimumSize = new Vector2(CustomMinimumSize.X, BallHeight + PowerBar.CustomMinimumSize.Y + 2f);
		PowerBar.GetParent().RemoveChild(PowerBar);
		AddChild(PowerBar);
		PowerBar.Position = new Vector2(0f, BallHeight + 2f);
		PowerBar.Size = PowerBar.CustomMinimumSize;
		_hasPowerBar = true;
	}

	// Cruise is 1 or -1 while the ship keeps flying by itself, see Cruise
	public void Show(Ship ship, int hull, int maxHull, int armor, int maxArmor, int cruise)
	{
		_cruise = cruise;
		_hull = hull;
		_maxHull = Mathf.Max(maxHull, 1);
		_armor = armor;
		_maxArmor = maxArmor;
		ReadShield(ship);

		// It is made of many pieces, so only when something on it has changed
		string shown = $"{hull}/{_maxHull} {armor}/{maxArmor} {_shield:0.0}/{_maxShield} {_shieldColor} {_shieldNote} {cruise} {Settings.Style} {Words.Language}";

		if (shown != _shown)
		{
			_shown = shown;
			QueueRedraw();
		}

		PowerBar.Show(
			Words.T($"Power {Mathf.FloorToInt(ship.Power.Current)}/{ship.Power.Max:0}"),
			ship.Power.Max,
			(ship.Power.Current, UiStyle.Power)
		);
	}

	// The same picture without a ship, for explaining it. Uses its own colors.
	public void ShowExample(
		(int Now, int Max) hull,
		(int Now, int Max) shield,
		(int Now, int Max) armor,
		bool isCharging = true
	)
	{
		(_hull, _maxHull) = hull;
		(_shield, _maxShield) = shield;
		(_armor, _maxArmor) = armor;
		_shieldColor = UiStyle.Shield.Darkened(isCharging ? 0f : RestingShade);
		_shieldNote = isCharging ? "" : "off";
		QueueRedraw();
	}

	private void ReadShield(Ship ship)
	{
		if (ship.Shield is not { } shield)
		{
			_shield = _maxShield = 0f;
			_shieldNote = "no shield";
			return;
		}

		float shade = shield.IsBroken
			? BrokenShade
			: ship.ShieldMode == ShieldMode.Charging ? 0f : RestingShade;

		_shield = shield.Current;
		_maxShield = shield.Max;
		_shieldColor = UiStyle.Shield.Darkened(shade);

		// Only what isn't normal
		_shieldNote = ship.ShieldMode switch
		{
			ShieldMode.Off => "off",
			ShieldMode.NoPower => "no power",
			ShieldMode.Jammed => "jammed",
			_ => shield.IsBroken ? "broken" : ""
		};
	}

	public override void _Draw()
	{
		Vector2 middle = _hasPowerBar ? new Vector2(Size.X, BallHeight) / 2f : Size / 2f;

		float hull = (float)_hull / _maxHull;
		float shield = _maxShield > 0f ? _shield / _maxShield : 0f;
		float armor = _maxArmor > 0 ? (float)_armor / _maxArmor : 0f;

		if (UiLook.IsLogbook)
			DrawPencilBall(middle, hull);
		else if (UiLook.IsGunmetal)
			DrawGauge(middle, hull);
		else
			DrawBall(middle, hull);

		if (UiLook.IsGunmetal)
		{
			DrawRing(middle, -1f, shield, _shieldColor);
			DrawRing(middle, 1f, armor, UiStyle.Armor);
		}
		else
		{
			DrawMoon(middle, -1f, shield, _shieldColor);
			DrawMoon(middle, 1f, armor, UiStyle.Armor);
		}

		Color text = UiLook.OverPicture;
		Color halo = UiLook.IsPlain ? OutlineColor : UiLook.Halo;

		Write(_hull.ToString(), middle - new Vector2(BallRadius, 3f), BallRadius * 2f, BigFont, HorizontalAlignment.Center, text, halo);
		Write($"/{_maxHull}", middle + new Vector2(-BallRadius, 13f), BallRadius * 2f, SmallFont, HorizontalAlignment.Center, text, halo);

		float beside = MoonRadius + MoonWidth + TextGap;
		Vector2 left = middle - new Vector2(beside + TextWidth, 0f);
		Vector2 right = middle + new Vector2(beside, 0f);

		if (_maxShield > 0f)
			Write(Words.T($"{Mathf.CeilToInt(_shield)}/{_maxShield:0}"), left, TextWidth, NormalFont, HorizontalAlignment.Right);

		Write(Words.T(_shieldNote), left + new Vector2(0f, 16f), TextWidth, SmallFont, HorizontalAlignment.Right);
		Write(Words.T($"{_armor}/{_maxArmor}"), right, TextWidth, NormalFont, HorizontalAlignment.Left);

		if (_cruise != 0)
		{
			Write(
				Words.T(_cruise > 0 ? "flying ▲" : "flying ▼"),
				right + new Vector2(0f, 16f),
				TextWidth,
				SmallFont,
				HorizontalAlignment.Left
			);
		}
	}

	// =========================
	// LOGBOOK
	// =========================

	// Paper with everything on it, and as much red pencil as there is hull
	private void DrawPencilBall(Vector2 middle, float part)
	{
		DrawCircle(middle, DiscRadius, UiLook.Paper, antialiased: true);
		DrawArc(middle, DiscRadius, 0f, Mathf.Tau, 64, UiLook.Ink, 1.2f, true);
		DrawCircle(middle, BallRadius, UiLook.Card, antialiased: true);
		FillBall(middle, part, UiLook.Shade(UiStyle.Hull));
		part = Mathf.Clamp(part, 0f, 1f);
		Hatch.DrawCircle(GetCanvasItem(), middle, BallRadius - 1f, part * 2f - 1f, 5f, 1.7f, UiLook.Stroke(UiStyle.Hull));
		DrawArc(middle, BallRadius, 0f, Mathf.Tau, 64, UiLook.Ink, 1.8f, true);
	}

	// =========================
	// GUNMETAL
	// =========================

	private void DrawGauge(Vector2 middle, float part)
	{
		DrawCircle(middle, DiscRadius, UiLook.DarkEdge, antialiased: true);
		DrawCircle(middle, BallRadius, UiLook.Well, antialiased: true);
		FillBall(middle, part, UiStyle.Hull.Darkened(0.15f));

		// The surface of what is in it
		if (part is > 0.04f and < 0.98f)
		{
			float level = 1f - 2f * part;
			float half = Mathf.Sqrt(1f - level * level) * (BallRadius - 1f);
			var surface = new Vector2(half, level * (BallRadius - 1f));

			DrawLine(middle + surface * new Vector2(-1f, 1f), middle + surface, UiStyle.Hull.Lightened(0.55f), 1.5f, true);
		}

		DrawArc(middle, BallRadius, 0f, Mathf.Tau, 64, UiLook.LightEdge, 1.5f, true);
	}

	// Lamps that go on from below. The last one is as bright as what is left of it.
	private void DrawRing(Vector2 middle, float side, float part, Color color)
	{
		float step = MoonAngle / RingLamps;

		for (int i = 0; i < RingLamps; i++)
		{
			float lit = Mathf.Clamp(part * RingLamps - i, 0f, 1f);
			float from = MoonAngle / 2f - step * i - RingGap;
			float to = MoonAngle / 2f - step * (i + 1) + RingGap;
			var lamp = new[]
			{
				GetRingPoint(middle, side, from, MoonRadius + 1f),
				GetRingPoint(middle, side, from, MoonRadius + MoonWidth),
				GetRingPoint(middle, side, to, MoonRadius + MoonWidth),
				GetRingPoint(middle, side, to, MoonRadius + 1f)
			};

			DrawColoredPolygon(lamp, UiLook.Unlit.Lerp(color, lit));
		}
	}

	private static Vector2 GetRingPoint(Vector2 middle, float side, float angle, float radius)
	{
		return middle + new Vector2(Mathf.Cos(angle) * side, Mathf.Sin(angle)) * radius;
	}

	// =========================
	// BOTH AND PHONES
	// =========================

	private void DrawBall(Vector2 middle, float part)
	{
		DrawCircle(middle, BallRadius, BackColor);
		FillBall(middle, part, UiStyle.Hull.Darkened(0.15f));

		// Light from above makes it look round
		for (int i = 0; i < 4; i++)
		{
			DrawCircle(
				middle - new Vector2(0f, 9f + i * 2f),
				BallRadius * (0.62f - i * 0.12f),
				new Color(1f, 0.85f, 0.8f, 0.05f)
			);
		}

		DrawArc(middle, BallRadius, 0f, Mathf.Tau, 64, EdgeColor, 1.5f, true);
	}

	private void FillBall(Vector2 middle, float part, Color color)
	{
		part = Mathf.Clamp(part, 0f, 1f);

		if (part > 0.01f)
		{
			// The part of the circle below the level, like water in a glass
			float angle = Mathf.Acos(1f - 2f * part);
			var water = new Vector2[BallPieces + 1];

			for (int i = 0; i <= BallPieces; i++)
			{
				float at = Mathf.Pi / 2f - angle + 2f * angle * i / BallPieces;
				water[i] = middle + Vector2.FromAngle(at) * (BallRadius - 1f);
			}

			// The first and the last point of a full one are the same
			if (part > 0.99f)
				DrawCircle(middle, BallRadius - 1f, color, true, -1f, true);
			else
				DrawColoredPolygon(water, color);
		}
	}

	// Side is -1 for the left one and 1 for the right one
	private void DrawMoon(Vector2 middle, float side, float part, Color color)
	{
		var inner = new Vector2[MoonPieces + 1];
		var outer = new Vector2[MoonPieces + 1];
		part = Mathf.Clamp(part, 0f, 1f);

		// From below to above
		for (int i = 0; i <= MoonPieces; i++)
		{
			float along = (float)i / MoonPieces;
			float angle = MoonAngle * (0.5f - along);
			float width = Mathf.Lerp(MoonEnd, MoonWidth, Mathf.Sin(along * Mathf.Pi));
			var way = new Vector2(Mathf.Cos(angle) * side, Mathf.Sin(angle));

			inner[i] = middle + way * MoonRadius;
			outer[i] = middle + way * (MoonRadius + width);
		}

		FillMoon(inner, outer, 1f, UiLook.IsLogbook ? UiLook.Card : BackColor);
		FillMoon(inner, outer, part, UiLook.IsLogbook ? UiLook.Shade(color) : color);

		for (int i = 0; UiLook.IsLogbook && i < MoonPieces; i += 2)
		{
			if (part * MoonPieces - i > 0.9f)
				DrawLine(inner[i], outer[i + 1], UiLook.Stroke(color), 1.5f, true);
		}

		var edge = new Vector2[MoonPieces * 2 + 3];

		for (int i = 0; i <= MoonPieces; i++)
		{
			edge[i] = inner[i];
			edge[^(i + 2)] = outer[i];
		}

		edge[^1] = inner[0];
		DrawPolyline(edge, UiLook.IsLogbook ? UiLook.Ink : EdgeColor, UiLook.IsLogbook ? 1.3f : 1f, true);
	}

	// In one piece, from below up to this part of it
	private void FillMoon(Vector2[] inner, Vector2[] outer, float part, Color color)
	{
		float end = part * MoonPieces;
		int whole = Mathf.Min((int)end, MoonPieces);
		float rest = end - whole;

		if (end <= 0.02f)
			return;

		var inside = new List<Vector2>(inner[..(whole + 1)]);
		var outside = new List<Vector2>(outer[..(whole + 1)]);

		if (whole < MoonPieces && rest > 0.02f)
		{
			inside.Add(inner[whole].Lerp(inner[whole + 1], rest));
			outside.Add(outer[whole].Lerp(outer[whole + 1], rest));
		}

		if (inside.Count < 2)
			return;

		outside.Reverse();
		DrawColoredPolygon(inside.Concat(outside).ToArray(), color);
	}

	private void Write(string text, Vector2 place, float width, int size, HorizontalAlignment alignment)
	{
		// Next to the ball there is space, or a plate
		Write(text, place, width, size, alignment, UiLook.IsPlain ? Colors.White : UiLook.SpaceText, OutlineColor);
	}

	private void Write(string text, Vector2 place, float width, int size, HorizontalAlignment alignment, Color color, Color outline)
	{
		if (text == "")
			return;

		Font font = GetThemeDefaultFont();
		Vector2 baseline =
			place + new Vector2(0f, (font.GetAscent(size) - font.GetDescent(size)) / 2f);

		// Sharp letters when it is drawn larger than in a fight. 0 is the normal one.
		float sharpness = Scale.X > 1f ? Scale.X * GetViewport().GetOversampling() : 0f;

		DrawStringOutline(
			font, baseline, text, alignment, width, size, 5, outline, oversampling: sharpness
		);
		DrawString(font, baseline, text, alignment, width, size, color, oversampling: sharpness);
	}
}
