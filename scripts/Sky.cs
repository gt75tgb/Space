using System;
using Godot;

public enum SkyKind
{
	Planet,
	Clouds,
	RedClouds,
	Sun,
	BlackHole
}

// What is far behind the stars of a fight, so that every sector looks like a place of its
// own: a planet in the human worlds, clouds at the stone front, and red clouds in the last
// sector, with a dying sun over the nests and the black hole at the Loom. It is the same on every
// machine, and only there to be looked at.
//
// It is so far away that it hardly moves when a ship flies or the camera zooms. That is why
// all of its sizes and places are in pixels of the screen, and not in those of the arena.
public partial class Sky : Node2D
{
	// How many pixels it moves for each one that the camera flies. A ship moves 0.6 at the
	// closest zoom.
	private const float Move = 0.02f;

	// How much of the zoom it goes along with, as a power: 0 is nothing and 1 is all of it.
	// It has its normal size at the closest zoom.
	private const float ZoomShare = 0.08f;
	private const float NormalZoom = 0.6f;

	// How far from the middle of the screen it is when the camera is in the middle of the arena
	private const float NearestPlace = 150f;
	private const float FurthestPlace = 300f;

	private const float PlanetSize = 750f;
	private const float SunSize = 1500f;
	private const float BlackHoleSize = 2000f;

	// How much of the clouds is on the screen
	private const float CloudScale = 0.45f;

	private static readonly Color[] PlanetColors =
	{
		new(0.36f, 0.52f, 0.66f),
		new(0.5f, 0.46f, 0.42f),
		new(0.34f, 0.56f, 0.5f),
		new(0.58f, 0.4f, 0.36f)
	};

	// Only so that there is something to draw on
	private static ImageTexture _blank;

	// The part of the split screen that sees it, null for the whole window
	public SeatView Part { get; init; }

	private readonly SkyKind _kind;
	private readonly Vector2 _place;
	private readonly float _size;
	private readonly ShaderMaterial _material;

	private bool IsHaze => IsCloudy(_kind);

	// Fills the screen, instead of being somewhere
	public static bool IsCloudy(SkyKind kind) => kind is SkyKind.Clouds or SkyKind.RedClouds;

	// The others only add their light to what is behind them
	public static bool HidesStars(SkyKind kind) => kind is SkyKind.Planet or SkyKind.BlackHole;

	// From the back to the front
	public static SkyKind[] GetKinds(int depth) => Sectors.Get(depth) switch
	{
		0 => new[] { SkyKind.Planet },
		1 => new[] { SkyKind.Clouds },
		_ => new[] { SkyKind.RedClouds, Sectors.IsAtBlackHole(depth) ? SkyKind.BlackHole : SkyKind.Sun }
	};

	private static float GetSize(SkyKind kind) => kind switch
	{
		SkyKind.Planet => PlanetSize,
		SkyKind.BlackHole => BlackHoleSize,
		_ => SunSize
	};

	private static string GetShader(SkyKind kind) => kind switch
	{
		SkyKind.Planet => "planet",
		SkyKind.Sun => "sun",
		SkyKind.BlackHole => "black_hole",
		_ => "haze"
	};

	// Still is for clouds that don't drift
	public Sky(SkyKind kind, int seed, bool isStill = false)
	{
		var random = new Random(seed);
		float shift = random.NextSingle() * 50f;

		_kind = kind;
		_place = Vector2.FromAngle(random.NextSingle() * Mathf.Tau) *
			Mathf.Lerp(NearestPlace, FurthestPlace, random.NextSingle());
		_size = GetSize(kind) * Mathf.Lerp(0.8f, 1.2f, random.NextSingle());
		_material = CreateMaterial(kind, random, shift);
		Material = _material;

		if (isStill && IsHaze)
			_material.SetShaderParameter("drift", 0f);

		// The dust of the Starfield is in front of everything
		ShowBehindParent = true;
	}

	// Also for the way between two sectors, see SectorJump
	public static ShaderMaterial CreateMaterial(SkyKind kind, Random random, float shift = 0f)
	{
		var material = new ShaderMaterial
		{
			Shader = GD.Load<Shader>($"res://ui/{GetShader(kind)}.gdshader")
		};
		material.SetShaderParameter("seed", shift);

		if (kind == SkyKind.BlackHole)
			material.SetShaderParameter("picture", GD.Load<Texture2D>("res://ui/black_hole.png"));

		if (kind == SkyKind.RedClouds)
		{
			material.SetShaderParameter("tint", new Vector3(0.62f, 0.03f, 0.05f));
			material.SetShaderParameter("other", new Vector3(0.36f, 0.02f, 0.03f));
			material.SetShaderParameter("strength", 0.11f);
			material.SetShaderParameter("rest", 0.018f);
			material.SetShaderParameter("drift", 1.1f);
		}

		if (kind == SkyKind.Planet)
		{
			Color color = PlanetColors[random.Next(PlanetColors.Length)];

			material.SetShaderParameter("tint", new Vector3(color.R, color.G, color.B));
			material.SetShaderParameter("angle", random.NextSingle() * Mathf.Tau);
		}

		return material;
	}

	// Godot creates one of these without arguments when it loads the script
	public Sky()
	{
	}

	// For something that is drawn in pixels of the screen around its own middle. Place is where
	// it is on the screen when the camera is in the middle of the arena.
	public static void PutFarAway(Node2D node, Vector2 place, SeatView part)
	{
		if (FindCamera(node, part) is not { } camera)
			return;

		float zoom = camera.Zoom.X;
		float size = GetFarZoom(zoom);
		Vector2 center = camera.GetScreenCenterPosition();

		// Takes the zoom of the camera away again
		node.Scale = Vector2.One * size / zoom;
		node.Position = center + (place - center * Move) * size / zoom;
	}

	// Null while there is nobody to look
	private static Camera2D FindCamera(Node2D node, SeatView part)
	{
		// They can stop playing in the middle of a fight
		return part == null ? node.GetViewport().GetCamera2D() : IsInstanceValid(part) ? part.GetCamera2D() : null;
	}

	private Vector2 ScreenSize => Part == null ? GetViewportRect().Size : IsInstanceValid(Part) ? Part.GetVisibleRect().Size : _drawn;

	private static float GetFarZoom(float zoom) => Mathf.Pow(zoom / NormalZoom, ZoomShare);

	public override void _Process(double delta)
	{
		if (_material == null)
			return;

		if (!IsHaze)
		{
			PutFarAway(this, _place, Part);
			return;
		}

		if (FindCamera(this, Part) is not { } camera)
			return;

		// Always fills the screen, and only what it shows moves
		Vector2 center = camera.GetScreenCenterPosition();
		Vector2 size = ScreenSize;

		Position = center;
		Scale = Vector2.One / camera.Zoom.X;
		_material.SetShaderParameter("center", (center * Move - _place) / CloudScale);
		_material.SetShaderParameter("size", size * Margin / (CloudScale * GetFarZoom(camera.Zoom.X)));

		if (size != _drawn)
			QueueRedraw();
	}

	// The screen, for clouds. A bit more than that is drawn, because the camera shakes.
	private const float Margin = 1.1f;
	private Vector2 _drawn;

	public override void _Draw()
	{
		if (_material == null)
			return;

		_blank ??= ImageTexture.CreateFromImage(Image.CreateEmpty(2, 2, false, Image.Format.Rgba8));
		_drawn = ScreenSize;

		Vector2 size = IsHaze ? _drawn * Margin : Vector2.One * _size;
		DrawTextureRect(_blank, new Rect2(-size / 2f, size), false);
	}
}
