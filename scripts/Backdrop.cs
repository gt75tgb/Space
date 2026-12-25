using Godot;

// What is behind every menu: slowly moving stars, a sheet of paper or the inside of a hull,
// see UiLook.
public partial class Backdrop : Control
{
	private const int StarCount = 170;

	// Pixels per second of the closest stars. Dim ones are further away.
	private const float Drift = 7f;

	private readonly (Vector2 Place, float Light)[] _stars = new (Vector2, float)[StarCount];
	private float _time;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;

		for (int i = 0; i < StarCount; i++)
			_stars[i] = (new Vector2(GD.Randf(), GD.Randf()), GD.Randf());
	}

	public override void _Process(double delta)
	{
		// The others don't move
		if (!UiLook.IsPlain && !HasStars)
			return;

		_time += (float)delta;

		if (IsVisibleInTree())
			QueueRedraw();
	}

	// Every sector looks a bit different
	public static Color Tint { get; set; } = new(0.75f, 0.87f, 1f);

	// The main menu of Gunmetal has a window
	public bool HasStars { get; set; }

	private const float GridSize = 24f;

	// The lines around a drawing
	private const float FrameEdge = 8f;

	private static readonly Color GridColor = new(0.2f, 0.33f, 0.55f, 0.1f);

	public override void _Draw()
	{
		if (UiLook.IsLogbook)
			DrawPaper();
		else if (UiLook.IsGunmetal && !HasStars)
			DrawPlates();
		else
			DrawStars();
	}

	private void DrawPaper()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), UiLook.Paper);

		for (float x = GridSize; x < Size.X; x += GridSize)
			DrawRect(new Rect2(x, 0f, 1f, Size.Y), GridColor);

		for (float y = GridSize; y < Size.Y; y += GridSize)
			DrawRect(new Rect2(0f, y, Size.X, 1f), GridColor);

		foreach (float x in new[] { FrameEdge, Size.X - FrameEdge })
			DrawRect(new Rect2(x - 0.8f, 0f, 1.6f, Size.Y), UiLook.Ink);

		foreach (float y in new[] { FrameEdge, Size.Y - FrameEdge })
			DrawRect(new Rect2(0f, y - 0.8f, Size.X, 1.6f), UiLook.Ink);
	}

	private void DrawPlates()
	{
		var whole = new Rect2(Vector2.Zero, Size);
		var ground = new PlateBox(UiLook.DarkEdge, new Color("211d1b"), UiLook.Ground, new Color("453f3a"), 16f);

		DrawRect(whole, UiLook.Ground);
		DrawStyleBox(ground, whole.Grow(-8f));
	}

	private void DrawStars()
	{
		if (UiLook.IsGunmetal)
			DrawRect(new Rect2(Vector2.Zero, Size), new Color("0b0a0c"));

		foreach (var (place, light) in _stars)
		{
			float x = Mathf.PosMod(place.X * Size.X - _time * Drift * (0.2f + light), Size.X);

			DrawCircle(
				new Vector2(x, place.Y * Size.Y),
				0.6f + 1.1f * light,
				new Color(Tint, 0.1f + 0.42f * light)
			);
		}
	}
}
