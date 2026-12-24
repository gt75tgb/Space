using System;
using Godot;

// What is far behind the stars of a fight, so that every sector looks like a place of its
// own: a planet at the border, clouds in the deep and a dying sun at the core. It is the
// same on every machine, and only there to be looked at.
public partial class Sky : Node2D
{
	// How much of the way of the camera it goes along, so that it looks far away
	private const float Follow = 0.88f;

	// How far from the middle of the arena it can be
	private const float NearestPlace = 350f;
	private const float FurthestPlace = 750f;

	private const float PlanetSize = 1500f;
	private const float SunSize = 3000f;

	private static readonly Color[] PlanetColors =
	{
		new(0.36f, 0.52f, 0.66f),
		new(0.5f, 0.46f, 0.42f),
		new(0.34f, 0.56f, 0.5f),
		new(0.58f, 0.4f, 0.36f)
	};

	// Only so that there is something to draw on
	private static ImageTexture _blank;

	private readonly int _sector;
	private readonly Vector2 _place;
	private readonly float _size;
	private readonly ShaderMaterial _material;

	private bool IsHaze => _sector == 1;

	public Sky(int sector, int seed)
	{
		var random = new Random(seed);
		float shift = random.NextSingle() * 50f;

		_sector = sector;
		_place = Vector2.FromAngle(random.NextSingle() * Mathf.Tau) *
			Mathf.Lerp(NearestPlace, FurthestPlace, random.NextSingle());
		_size = (sector == 0 ? PlanetSize : SunSize) * Mathf.Lerp(0.8f, 1.2f, random.NextSingle());
		_material = new ShaderMaterial
		{
			Shader = GD.Load<Shader>($"res://ui/{sector switch { 0 => "planet", 1 => "haze", _ => "sun" }}.gdshader")
		};
		_material.SetShaderParameter("seed", shift);

		if (sector == 0)
		{
			Color color = PlanetColors[random.Next(PlanetColors.Length)];

			_material.SetShaderParameter("tint", new Vector3(color.R, color.G, color.B));
			_material.SetShaderParameter("angle", random.NextSingle() * Mathf.Tau);
		}

		Material = _material;
	}

	// Godot creates one of these without arguments when it loads the script
	public Sky()
	{
	}

	public override void _Process(double delta)
	{
		if (_material == null || GetViewport().GetCamera2D() is not { } camera)
			return;

		Vector2 center = camera.GetScreenCenterPosition();

		if (!IsHaze)
		{
			Position = center * Follow + _place;
			return;
		}

		// Always fills the screen, and only what it shows moves
		Vector2 size = GetViewportRect().Size / camera.Zoom * 1.1f;

		Position = center;
		_material.SetShaderParameter("center", center * (1f - Follow) + _place);
		_material.SetShaderParameter("size", size);

		if (size.DistanceSquaredTo(_drawn) > 1f)
			QueueRedraw();
	}

	private Vector2 _drawn = new(6000f, 6000f);

	public override void _Draw()
	{
		if (_material == null)
			return;

		_blank ??= ImageTexture.CreateFromImage(Image.CreateEmpty(2, 2, false, Image.Format.Rgba8));

		if (IsHaze && GetViewport().GetCamera2D() is { } camera)
			_drawn = GetViewportRect().Size / camera.Zoom * 1.1f;

		Vector2 size = IsHaze ? _drawn : Vector2.One * _size;
		DrawTextureRect(_blank, new Rect2(-size / 2f, size), false);
	}
}
