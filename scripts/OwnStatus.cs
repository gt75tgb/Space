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
		QueueRedraw();

		PowerBar.Show(
			$"Power {Mathf.FloorToInt(ship.Power.Current)}/{ship.Power.Max:0}",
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

		DrawBall(middle, (float)_hull / _maxHull);
		DrawMoon(middle, -1f, _maxShield > 0f ? _shield / _maxShield : 0f, _shieldColor);
		DrawMoon(middle, 1f, _maxArmor > 0 ? (float)_armor / _maxArmor : 0f, UiStyle.Armor);

		Write(_hull.ToString(), middle - new Vector2(BallRadius, 3f), BallRadius * 2f, BigFont, HorizontalAlignment.Center);
		Write($"/{_maxHull}", middle + new Vector2(-BallRadius, 13f), BallRadius * 2f, SmallFont, HorizontalAlignment.Center);

		float beside = MoonRadius + MoonWidth + TextGap;
		Vector2 left = middle - new Vector2(beside + TextWidth, 0f);
		Vector2 right = middle + new Vector2(beside, 0f);

		if (_maxShield > 0f)
			Write($"{Mathf.CeilToInt(_shield)}/{_maxShield:0}", left, TextWidth, NormalFont, HorizontalAlignment.Right);

		Write(_shieldNote, left + new Vector2(0f, 16f), TextWidth, SmallFont, HorizontalAlignment.Right);
		Write($"{_armor}/{_maxArmor}", right, TextWidth, NormalFont, HorizontalAlignment.Left);

		if (_cruise != 0)
		{
			Write(
				_cruise > 0 ? "flying ▲" : "flying ▼",
				right + new Vector2(0f, 16f),
				TextWidth,
				SmallFont,
				HorizontalAlignment.Left
			);
		}
	}

	private void DrawBall(Vector2 middle, float part)
	{
		DrawCircle(middle, BallRadius, BackColor);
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
				DrawCircle(middle, BallRadius - 1f, UiStyle.Hull.Darkened(0.15f), true, -1f, true);
			else
				DrawColoredPolygon(water, UiStyle.Hull.Darkened(0.15f));
		}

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

		for (int i = 0; i < MoonPieces; i++)
		{
			float filled = Mathf.Clamp(part * MoonPieces - i, 0f, 1f);

			DrawPiece(inner, outer, i, 1f, BackColor);

			if (filled > 0.02f)
				DrawPiece(inner, outer, i, filled, color);
		}

		var edge = new Vector2[MoonPieces * 2 + 3];

		for (int i = 0; i <= MoonPieces; i++)
		{
			edge[i] = inner[i];
			edge[^(i + 2)] = outer[i];
		}

		edge[^1] = inner[0];
		DrawPolyline(edge, EdgeColor, 1f, true);
	}

	private void DrawPiece(Vector2[] inner, Vector2[] outer, int i, float part, Color color)
	{
		DrawColoredPolygon(
			new[]
			{
				inner[i],
				outer[i],
				outer[i].Lerp(outer[i + 1], part),
				inner[i].Lerp(inner[i + 1], part)
			},
			color
		);
	}

	// Place is the left end of the line, in the middle of its height
	private void Write(string text, Vector2 place, float width, int size, HorizontalAlignment alignment)
	{
		if (text == "")
			return;

		Font font = GetThemeDefaultFont();
		Vector2 baseline =
			place + new Vector2(0f, (font.GetAscent(size) - font.GetDescent(size)) / 2f);

		// Sharp letters when it is drawn larger than in a fight. 0 is the normal one.
		float sharpness = Scale.X > 1f ? Scale.X * GetViewport().GetOversampling() : 0f;

		DrawStringOutline(
			font, baseline, text, alignment, width, size, 5, OutlineColor, oversampling: sharpness
		);
		DrawString(font, baseline, text, alignment, width, size, oversampling: sharpness);
	}
}
