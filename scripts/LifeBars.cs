using Godot;

// The small bars above enemies and teammates. Row 0 is the closest to the ship.
public static class LifeBars
{
	public static readonly Color Hull = new(0.9f, 0.3f, 0.25f);
	public static readonly Color Armor = new(0.85f, 0.8f, 0.6f);
	public static readonly Color Shield = new(0.35f, 0.65f, 1f);

	// As wide as the ship, but never too small to read
	private const float MinWidth = 40f;
	private const float MaxWidth = 90f;
	private const float BigHeight = 8f;
	private const float SmallHeight = 5f;
	private const float SmallSize = 45f;

	// How far they are above the ship
	public const float Gap = 14f;

	// Size is how far the ship reaches from its middle
	public static void Draw(CanvasItem item, float size, int row, float fill, Color color)
	{
		Rect2 bar = GetBar(size, row);

		item.DrawRect(bar, new Color(0f, 0f, 0f, 0.6f));
		item.DrawRect(
			new Rect2(bar.Position, new Vector2(bar.Size.X * Mathf.Clamp(fill, 0f, 1f), bar.Size.Y)),
			color
		);
	}

	// Where a full one is, from the middle of the ship
	public static Rect2 GetBar(float size, int row)
	{
		float width = Mathf.Clamp(size * 1.6f, MinWidth, MaxWidth);
		float height = size < SmallSize ? SmallHeight : BigHeight;

		return new Rect2(-width / 2f, -size - Gap - row * (height + 3f), width, height);
	}
}
