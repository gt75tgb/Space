using System;
using System.Globalization;
using Godot;

// A picture for a page of the story, drawn with the pictures of the game and moving a little. Only for
// menus, so colors above 1 don't glow here.
public abstract partial class EndingPicture : Control
{
	public static readonly Vector2 PictureSize = new(860f, 300f);

	// The old paint of the Accord, and the light of what the first ones have left behind
	protected static readonly Color OldColor = new(0.45f, 0.86f, 0.95f);
	protected static readonly Color LampColor = new(1f, 0.82f, 0.5f);
	protected static readonly Color SkarnColor = new(0.95f, 0.16f, 0.13f);

	private const int StarCount = 130;
	private const double FadeTime = 1.2;

	// Seconds since the page was opened
	protected float Age { get; private set; }

	protected Vector2 Middle => PictureSize / 2f;

	protected EndingPicture()
	{
		Size = PictureSize;
		ClipContents = true;
		MouseFilter = MouseFilterEnum.Ignore;
		Modulate = Colors.Transparent;
	}

	public override void _Process(double delta)
	{
		Age += (float)delta;
		Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(Age / (float)FadeTime, 0f, 1f));
		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, PictureSize), new Color(0.016f, 0.024f, 0.045f));
		DrawStars();
		DrawPicture();
	}

	protected abstract void DrawPicture();

	private void DrawStars()
	{
		var random = new Random(41);

		for (int i = 0; i < StarCount; i++)
		{
			var place = new Vector2(random.NextSingle() * PictureSize.X, random.NextSingle() * PictureSize.Y);
			float light = random.NextSingle();

			place.X = Mathf.PosMod(place.X - Age * 5f * light, PictureSize.X);
			DrawCircle(place, 0.6f + light, new Color(0.8f, 0.9f, 1f, 0.12f + 0.4f * light));
		}
	}

	// Scale is of the normal picture
	protected void DrawThing(string name, Vector2 middle, float scale, float degrees, Color color)
	{
		var picture = GD.Load<Texture2D>($"res://sprites/{name}.png");

		DrawSetTransform(middle, Mathf.DegToRad(degrees), Vector2.One * scale);
		DrawTexture(picture, -picture.GetSize() / 2f, color);
		DrawSetTransform(Vector2.Zero);
	}

	// One of the eleven million mirrors of the Loom
	protected void DrawMirror(Vector2 middle, float size, float light) => DrawMirror(this, middle, size, light);

	protected static void DrawMirror(CanvasItem place, Vector2 middle, float size, float light)
	{
		place.DrawColoredPolygon(
			new[]
			{
				middle + new Vector2(0f, -size),
				middle + new Vector2(size * 0.7f, 0f),
				middle + new Vector2(0f, size),
				middle + new Vector2(-size * 0.7f, 0f)
			},
			new Color(1f, 0.93f, 0.8f, Mathf.Min(light, 1f))
		);
	}

	private static GradientTexture2D _glow;

	// A soft light without a hard edge
	protected void DrawGlow(Vector2 middle, float radius, Color color)
	{
		_glow ??= new GradientTexture2D
		{
			Width = 128,
			Height = 128,
			Fill = GradientTexture2D.FillEnum.Radial,
			FillFrom = Vector2.One / 2f,
			FillTo = new Vector2(1f, 0.5f),
			Gradient = new Gradient
			{
				Offsets = new[] { 0f, 0.5f, 1f },
				Colors = new[] { Colors.White, new Color(1f, 1f, 1f, 0.36f), new Color(1f, 1f, 1f, 0f) }
			}
		};
		DrawTextureRect(_glow, new Rect2(middle - Vector2.One * radius, Vector2.One * radius * 2f), false, color);
	}
}

// The Capital ship, and the windows of the city that is inside of it
public partial class WreckPicture : EndingPicture
{
	private const int Streets = 13;

	protected override void DrawPicture()
	{
		const float Turn = -4f;

		var random = new Random(40);
		Vector2 middle = Middle + new Vector2(20f - Age * 2.5f, 18f);

		DrawThing("Capital_ship", middle, 0.2f, Turn, new Color(0.34f, 0.35f, 0.4f));

		// House by house, from the middle to both ends
		for (int street = 0; street < Streets; street++)
		{
			float y = (street - (Streets - 1) / 2f) * 9f;
			float x = -HalfLength;

			while (x < HalfLength)
			{
				float width = 8f + random.NextSingle() * 26f;
				bool isDark = random.NextSingle() < 0.4f;
				float shown = Mathf.Clamp((Age - 1.2f - Mathf.Abs(x) / 130f - random.NextSingle() * 1.5f) / 0.5f, 0f, 1f);

				for (float window = x; !isDark && window < x + width - 4f; window += 4f)
				{
					float light = 0.35f + 0.65f * random.NextSingle();
					Vector2 place = middle + new Vector2(window, y).Rotated(Mathf.DegToRad(Turn));

					DrawRect(new Rect2(place, new Vector2(1.8f, 2.6f)), new Color(LampColor, light * shown));
				}

				x += width + 5f;
			}
		}

		for (int i = 0; i < 6; i++)
		{
			var place = new Vector2((random.NextSingle() - 0.5f) * 760f, (random.NextSingle() - 0.5f) * 110f);
			float flicker = 0.6f + 0.4f * Mathf.Sin(Age * (5f + i) + i * 2f);

			DrawGlow(middle + place, 20f, new Color(1f, 0.4f, 0.15f, 0.4f * flicker));
		}

		DrawThing("Interceptor", new Vector2(90f + Age * 9f, 262f), 0.18f, 90f, Colors.White);
	}

	private const float HalfLength = 400f;
}

// The Queen between the seats of the council, and the mirrors behind her
public partial class QueenPicture : EndingPicture
{
	private const int Rows = 4;
	private const int MirrorCount = 46;

	protected override void DrawPicture()
	{
		var random = new Random(12);
		Vector2 middle = Middle + new Vector2(0f, 6f);

		// Her breath gets slower and weaker, but it doesn't stop while somebody looks
		float life = 0.35f + 0.65f * Mathf.Exp(-Age / 14f);
		float breath = life * (0.75f + 0.25f * Mathf.Sin(Age * (0.6f + 0.9f * life)));

		for (int i = 0; i < MirrorCount; i++)
		{
			var place = new Vector2(random.NextSingle() * PictureSize.X, 8f + random.NextSingle() * 74f);
			float glint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Age * 0.7f + random.NextSingle() * Mathf.Tau), 6f);

			DrawMirror(place, 3f + random.NextSingle() * 4f, 0.18f + 0.8f * glint);
		}

		for (int row = 0; row < Rows; row++)
		{
			float radius = 172f + row * 44f;
			int seats = 13 + row * 4;

			for (int i = 0; i < seats; i++)
			{
				float from = Mathf.Lerp(0.06f, 0.94f, i / (float)seats) * Mathf.Pi;
				float to = from + Mathf.Pi * 0.88f / seats * 0.78f;

				// Some of them were broken when she came in
				if (random.NextSingle() < 0.16f)
					continue;

				DrawArc(middle + new Vector2(0f, -60f), radius, from, to, 6, new Color(0.2f, 0.2f, 0.26f), 9f, true);
			}
		}

		DrawGlow(middle, 210f, new Color(SkarnColor, 0.5f * breath));
		DrawThing("Maw", middle, 0.4f, 168f, new Color(0.3f, 0.2f, 0.22f).Lerp(new Color(0.9f, 0.6f, 0.6f), breath));
	}
}

// The letters from the front, and what was stamped on all of them
public partial class LetterPicture : EndingPicture
{
	private const int Count = 22;

	private static readonly Color PaperColor = new(0.78f, 0.76f, 0.68f);
	private static readonly Color InkColor = new(0.2f, 0.22f, 0.3f);
	private static readonly Color StampColor = new(0.78f, 0.1f, 0.08f);

	protected override void DrawPicture()
	{
		var random = new Random(4000);
		var size = new Vector2(136f, 92f);
		Font font = GetThemeDefaultFont();

		for (int i = 0; i < Count; i++)
		{
			// In columns, but nobody has put them there with care
			var place = new Vector2(
				60f + i % 8 * 106f + (random.NextSingle() - 0.5f) * 46f,
				60f + i / 8 * 92f + (random.NextSingle() - 0.5f) * 34f
			);
			float turn = (random.NextSingle() - 0.5f) * 0.5f;
			float stampTurn = (random.NextSingle() - 0.5f) * 0.5f - 0.15f;
			int lines = random.Next(3, 6);
			float bright = 0.62f + 0.38f * i / Count;

			DrawSetTransform(place, turn);
			DrawRect(new Rect2(-size / 2f + Vector2.One * 3f, size), new Color(0f, 0f, 0f, 0.4f));
			DrawRect(new Rect2(-size / 2f, size), PaperColor * new Color(bright, bright, bright));

			for (int line = 0; line < lines; line++)
			{
				float length = (0.5f + 0.4f * random.NextSingle()) * (size.X - 24f);
				var from = new Vector2(-size.X / 2f + 12f, -size.Y / 2f + 16f + line * 13f);

				DrawLine(from, from + new Vector2(length, 0f), new Color(InkColor, 0.5f), 2f, true);
			}

			// One after the other, and each one lands from above
			float age = Age - 0.9f - i * 0.17f;

			if (age <= 0f)
				continue;

			float fall = Mathf.Max(1f - age * 7f, 0f);
			var color = new Color(StampColor, 0.92f * (1f - fall));

			DrawSetTransform(place, turn + stampTurn, Vector2.One * (1f + 0.7f * fall));
			DrawRect(new Rect2(-42f, -17f, 84f, 34f), color, false, 3f);
			DrawString(font, new Vector2(-42f, 9f), Words.T("SOON"), HorizontalAlignment.Center, 84f, 24, color);
		}

		DrawSetTransform(Vector2.Zero);
	}
}

// Gate Eleven. After the last ending it has a lamp for each of the Clues, as many of them lit
// as were found, and somebody comes home who didn't get out before.
public partial class GatePicture : EndingPicture
{
	private readonly int _lit;

	public GatePicture(int lit)
	{
		_lit = lit;
	}

	// Godot creates one of these without arguments when it loads the script
	public GatePicture()
	{
	}

	protected override void DrawPicture()
	{
		const float Radius = 122f;

		int count = Clues.All.Length;
		float open = Mathf.SmoothStep(0.6f, 3f, Age);

		DrawGlow(Middle, 118f, new Color(0.5f, 0.78f, 1f, (0.5f + 0.1f * Mathf.Sin(Age * 2f)) * open));
		DrawThing("Jump_gate", Middle, 1.05f, Age * 3f, new Color(0.75f, 0.85f, 1f));

		for (int i = 0; i < count; i++)
		{
			Vector2 place = Middle + Vector2.Up.Rotated(Mathf.Tau * i / count) * Radius;
			float light = i < _lit ? Mathf.SmoothStep(3f, 4.5f, Age) : 0f;

			DrawCircle(place, 4f, new Color(0.16f, 0.17f, 0.2f));

			// The others wait
			DrawCircle(place, 1.6f, new Color(LampColor, 0.25f + 0.1f * Mathf.Sin(Age * 1.4f + i)));

			if (light <= 0f)
				continue;

			DrawGlow(place, 28f, new Color(LampColor, 0.9f * light));
			DrawCircle(place, 4f, new Color(LampColor, light));
		}

		if (_lit == 0)
			return;

		// The ship that wasn't there the last time, still far away
		float near = 1f - Mathf.Exp(-Mathf.Max(Age - 1.5f, 0f) / 9f);
		Vector2 ship = Middle.Lerp(new Vector2(200f, 210f), near);

		DrawGlow(ship + new Vector2(8f, -6f), 26f * near, new Color(LampColor, 0.6f * near));
		DrawThing("Transport", ship, 0.1f + 0.42f * near, -112f, new Color(OldColor.Lerp(Colors.White, 0.35f), Mathf.Min(near * 6f, 1f)));
	}
}

// The Eye goes out, and what is left is the ring of Daybreak
public partial class EyePicture : EndingPicture
{
	protected override void DrawPicture()
	{
		float light = Mathf.Clamp(1f - Age / 9f, 0f, 1f);
		float pulse = light * (0.75f + 0.25f * Mathf.Sin(Age * 3f));

		DrawGlow(Middle, 250f, new Color(1f, 0.35f, 0.25f, 0.6f * pulse));
		DrawThing("Ring_section", Middle + new Vector2(0f, -120f), 0.55f, 0f, new Color(0.3f, 0.32f, 0.38f));
		DrawThing("Ring_eye", Middle + new Vector2(0f, 22f), 0.52f, 0f, Colors.White.Lerp(new Color(0.25f, 0.27f, 0.32f), 1f - light));

		// It was there all the time, and the Skarn have only built around it
		DrawArc(Middle + new Vector2(0f, 22f), 104f, 0f, Mathf.Tau, 80, new Color(OldColor, 0.75f * (1f - light)), 2.5f, true);
	}
}

// The wall next to Daybreak, where somebody has counted every time
public partial class CountPicture : EndingPicture
{
	private const int Rows = 5;
	private const int Columns = 11;

	// The last group isn't full yet
	private const int LastGroup = 3;

	protected override void DrawPicture()
	{
		var random = new Random(41);
		int marks = (Rows * Columns - 1) * 5 + LastGroup;

		DrawRect(new Rect2(Vector2.Zero, PictureSize), new Color(0.11f, 0.13f, 0.16f));

		// The plates of the wall
		foreach (float x in new[] { 214f, 430f, 646f })
			DrawLine(new Vector2(x, 0f), new Vector2(x, PictureSize.Y), new Color(0.06f, 0.07f, 0.09f), 3f);

		for (int i = 0; i < marks; i++)
		{
			int group = i / 5;
			int line = i % 5;
			bool isLast = i == marks - 1;
			var start = new Vector2(48f + group % Columns * 71f, 20f + group / Columns * 54f);
			var wobble = new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 4f;

			// All of them are old, only one of them is made now
			float shown = isLast ? Mathf.Clamp((Age - 3f) * 1.6f, 0f, 1f) : 1f;
			Color color = isLast
				? new Color(LampColor, 0.8f + 0.2f * Mathf.Sin(Age * 3f))
				: new Color(OldColor, Mathf.Lerp(0.22f, 0.75f, (float)i / marks));

			if (shown <= 0f)
				continue;

			start += wobble;

			Vector2 from = line < 4 ? start + new Vector2(line * 11f, 0f) : start + new Vector2(-8f, 30f);
			Vector2 way = line < 4 ? new Vector2(wobble.Y, 38f) : new Vector2(50f, -22f);

			DrawLine(from + Vector2.One * 1.2f, from + way * shown + Vector2.One * 1.2f, new Color(0f, 0f, 0f, 0.5f), 2.5f, true);
			DrawLine(from, from + way * shown, color, 2.2f, true);
		}
	}
}

// The Loom: the mirrors around the black hole, with the same hole as in the last fights
public partial class LoomPicture : EndingPicture
{
	private const int MirrorCount = 330;
	private const float HoleSize = 800f;
	private const float Flat = 0.3f;
	private const float Lean = -0.1f;

	private readonly Control _front = new() { MouseFilter = MouseFilterEnum.Ignore };

	private float Shine => Mathf.SmoothStep(1f, 5f, Age);

	public override void _Ready()
	{
		AddChild(new ColorRect
		{
			Material = Sky.CreateMaterial(SkyKind.BlackHole, new Random(4018)),
			Size = Vector2.One * HoleSize,
			Position = Middle - Vector2.One * HoleSize / 2f,
			MouseFilter = MouseFilterEnum.Ignore
		});

		_front.Size = PictureSize;
		_front.Draw += () => DrawMirrors(_front, true);
		AddChild(_front);
	}

	protected override void DrawPicture()
	{
		DrawMirrors(this, false);
		_front.QueueRedraw();
	}

	// Those behind the hole are drawn before it
	private void DrawMirrors(CanvasItem place, bool isInFront)
	{
		var random = new Random(11);

		for (int i = 0; i < MirrorCount; i++)
		{
			float radius = 260f + 190f * random.NextSingle();
			float angle = random.NextSingle() * Mathf.Tau + Age * 9f / radius;
			float size = 1.6f + 2.6f * random.NextSingle();
			float phase = random.NextSingle() * Mathf.Tau;

			if (Mathf.Sin(angle) > 0f != isInFront)
				continue;

			// The closer ones are bigger
			float near = 1f + 0.4f * Mathf.Sin(angle);
			float glint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Age * 0.8f + phase), 8f);
			Vector2 spot = Middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * Flat).Rotated(Lean) * radius;

			DrawMirror(place, spot, size * near, 0.3f + 0.7f * glint * Shine);
		}
	}
}

// Nine seconds of light, and what is said in them. The last words come at the end.
public partial class VoicePicture : EndingPicture
{
	private const float Seconds = 9f;
	private const float StartAt = 1.2f;
	private const float NameAt = 6.2f;

	private const float Left = 90f;
	private const float Width = 680f;
	private const int Bars = 136;

	private readonly string _words;

	public VoicePicture(string words)
	{
		_words = Words.T(words);
	}

	// Godot creates one of these without arguments when it loads the script
	public VoicePicture()
	{
	}

	protected override void DrawPicture()
	{
		var random = new Random(9);
		Font font = GetThemeDefaultFont();
		float said = Mathf.Clamp(Age - StartAt, 0f, Seconds);

		for (int i = 0; i < Bars; i++)
		{
			float time = Seconds * i / Bars;
			bool isSaid = time < said;

			// Words, with short breaks between them
			float word = Mathf.Abs(Mathf.Sin(time * 2.9f)) * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(time * 7.3f + 1f)));
			float height = 3f + 58f * word * (0.5f + 0.5f * random.NextSingle());
			float fresh = Mathf.Max(1f - (said - time) * 1.5f, 0f);
			var middle = new Vector2(Left + Width * i / Bars, 118f);
			Color color = !isSaid
				? new Color(OldColor, 0.16f)
				: new Color((time < NameAt - StartAt ? OldColor : LampColor).Lerp(Colors.White, fresh), 0.9f);

			DrawLine(middle + Vector2.Up * height, middle + Vector2.Down * height, color, 2.6f, true);
		}

		// The light that is left
		string left = string.Create(CultureInfo.InvariantCulture, $"{Seconds - said:0.0} s");

		DrawString(font, new Vector2(Left, 34f), left, HorizontalAlignment.Right, Width, 18, new Color(LampColor, 0.9f));

		int letters = Mathf.Clamp((int)((Age - NameAt) * 9f), 0, _words?.Length ?? 0);

		if (letters == 0)
			return;

		float width = font.GetStringSize(_words, fontSize: 40).X;
		var start = new Vector2(Middle.X - width / 2f, 252f);

		DrawGlow(new Vector2(Middle.X, 238f), 90f, new Color(LampColor, 0.18f));
		DrawString(font, start, _words[..letters], fontSize: 40, modulate: LampColor);
	}
}

// The party on its way to Gate Eleven, with something warm on board
public partial class HomePicture : EndingPicture
{
	protected override void DrawPicture()
	{
		var gate = new Vector2(690f, 128f);
		float way = 1f - Mathf.Exp(-Age / 16f);

		DrawGlow(gate, 120f, new Color(0.5f, 0.78f, 1f, 0.45f));
		DrawThing("Jump_gate", gate, 0.62f, Age * 3f, new Color(0.75f, 0.85f, 1f));

		// Behind and beside the first one
		DrawShip("Ship.png", new Vector2(70f, 262f), gate, way, 0.24f);
		DrawShip("Wraith", new Vector2(120f, 120f), gate, way, 0.24f);

		Vector2 first = DrawShip("Interceptor", new Vector2(230f, 196f), gate, way, 0.52f);

		DrawGlow(first, 30f, new Color(LampColor, 0.55f + 0.15f * Mathf.Sin(Age * 1.8f)));
		DrawCircle(first, 3f, new Color(1f, 0.94f, 0.8f));
	}

	private Vector2 DrawShip(string name, Vector2 start, Vector2 gate, float way, float scale)
	{
		Vector2 place = start.Lerp(gate, way * 0.6f);
		Vector2 forward = start.DirectionTo(gate);
		float size = scale * (1f - 0.45f * way);

		for (int i = 1; i <= 5; i++)
			DrawLine(place, place - forward * 190f * size * i / 2f, new Color(0.5f, 0.8f, 1f, 0.09f), 22f * size, true);

		DrawThing(name, place, size, Mathf.RadToDeg(forward.Angle()) + 90f, Colors.White);
		return place;
	}
}

// What is left of the fleet on the other side of the gate, and those who have won
public partial class FallenPicture : EndingPicture
{
	private static readonly string[] Wrecks = { "Stranded_ship", "Transport", "Wreck_large", "Freighter", "Wreck_small", "Patrol_ship" };

	protected override void DrawPicture()
	{
		var random = new Random(18);

		DrawGlow(new Vector2(640f, 60f), 330f, new Color(SkarnColor, 0.3f));

		// Far away, in the order of insects
		for (int i = 0; i < 60; i++)
		{
			int row = i / 12;
			var place = new Vector2(500f + i % 12 * 26f + row * 11f - Age * 3f, 34f + row * 15f + 5f * Mathf.Sin(Age * 0.9f + i * 0.5f));

			DrawCircle(place, 1.7f, new Color(1f, 0.35f, 0.28f, 0.75f));
		}

		for (int i = 0; i < 15; i++)
		{
			var place = new Vector2(random.NextSingle() * 900f - 20f, 100f + random.NextSingle() * 190f);
			float near = 0.3f + 0.7f * (place.Y - 100f) / 190f;
			float turn = random.NextSingle() * 360f + Age * (random.NextSingle() - 0.5f) * 5f;
			string wreck = Wrecks[random.Next(Wrecks.Length)];

			place.X -= Age * 4f * near;
			DrawThing(wreck, place, 0.4f * near, turn, new Color(0.3f, 0.29f, 0.35f).Lerp(new Color(0.44f, 0.26f, 0.28f), random.NextSingle()));

			if (i % 3 != 0)
				continue;

			float flicker = 0.6f + 0.4f * Mathf.Sin(Age * (4f + i) + i);
			DrawGlow(place, 26f * near, new Color(1f, 0.42f, 0.16f, 0.45f * flicker));
		}

		DrawThing("Interceptor", new Vector2(110f + Age * 7f, 226f), 0.34f, 78f, Colors.White);
	}
}
