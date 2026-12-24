using Godot;

// What stands on the three decks of the Flagship: the craft that are being built, or what
// is left of a hangar. Every machine works it out by itself.
public partial class FlagshipDecks : Node2D
{
	// Between two craft, and two rows of them
	private static readonly Vector2 CraftGap = new(38f, 46f);
	private const int PerRow = 2;

	private static readonly Color BuildingColor = new(1f, 1f, 1f, 0.55f);

	[Export]
	public Texture2D Fighter;

	[Export]
	public Texture2D Bomber;

	[Export]
	public Texture2D HangarLost;

	[Export]
	public Texture2D DeckLost;

	// How big a craft is drawn, the same as in the air
	[Export]
	public float CraftScale = 1f;

	private Flagship _ship;

	public void Setup(Flagship ship) => _ship = ship;

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		if (_ship == null)
			return;

		for (int i = 0; i < Flagship.HangarPlaces.Length; i++)
		{
			Vector2 place = Flagship.HangarPlaces[i];
			bool isMiddle = i == Flagship.Middle;

			if (_ship.FindHangar(i) == null)
			{
				Texture2D lost = isMiddle ? DeckLost : HangarLost;
				DrawTexture(lost, place - lost.GetSize() / 2f);
				continue;
			}

			DrawCraft(place, isMiddle ? Bomber : Fighter, _ship.CraftPerWing - (_ship.FindWing(i)?.Count ?? 0));
		}
	}

	private void DrawCraft(Vector2 place, Texture2D picture, int count)
	{
		int rows = (_ship.CraftPerWing + PerRow - 1) / PerRow;
		Vector2 size = picture.GetSize() * CraftScale;

		// A long wing has to stand closer together
		float gap = Mathf.Min(CraftGap.Y, 150f / rows);

		for (int i = 0; i < count; i++)
		{
			Vector2 middle = place + new Vector2(
				(i % PerRow - (PerRow - 1) / 2f) * CraftGap.X,
				(i / PerRow - (rows - 1) / 2f) * gap
			);

			DrawTextureRect(picture, new Rect2(middle - size / 2f, size), false, BuildingColor);
		}
	}
}
