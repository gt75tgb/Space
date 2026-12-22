using Godot;

// What is what in the indicator of the own ship, and in the bars above enemies
// and other players.
public partial class LifeIndicatorPicture : NewsPicture
{
	private const float OwnScale = 1.6f;

	// The bars are drawn larger than in the game, so that the arrows have room
	private const float BarScale = 1.6f;
	private const float ShipReach = 45f;
	private const float ShipSize = 100f;
	private const float LabelPitch = 30f;

	private static readonly Vector2 OwnPlace = new(205f, 165f);
	private static readonly Vector2 EnemyPlace = new(515f, 225f);
	private static readonly Vector2 MatePlace = new(785f, 225f);

	private const string EnemyPicture = "res://sprites/Ace.png";
	private const string MatePicture = "res://sprites/Ship.png.png";

	private readonly record struct Life(string Name, Color Color, float Enemy, float Mate);

	// From the ship upward, like LifeBars
	private static readonly Life[] Lives =
	{
		new("Hull", LifeBars.Hull, 0.75f, 0.9f),
		new("Armor", LifeBars.Armor, 0.5f, 0.6f),
		new("Shield", LifeBars.Shield, 0.35f, 0.45f)
	};

	public override void _Ready()
	{
		AddOwnStatus(OwnPlace, OwnScale).ShowExample((80, 100), (42, 60), (30, 50));

		// Like in a fight, where every player has a color
		Texture2D picture = GD.Load<Texture2D>(MatePicture);
		Sprite2D outline = UiStyle.CreateOutline(picture, UiStyle.GetPlayerColor(new long[] { 1 }, 1));

		outline.Position = MatePlace;
		outline.Scale = Vector2.One * ShipSize / UiStyle.GetIcon(picture).GetHeight();
		AddChild(outline);
	}

	public override void _Draw()
	{
		float middle = (EnemyPlace.X + MatePlace.X) / 2f;

		Write("Your ship", new Vector2(OwnPlace.X, 24f), 18, Colors.White);
		Write("Enemies and other players", new Vector2(middle, 24f), 18, Colors.White);
		DrawLine(new Vector2(410f, 20f), new Vector2(410f, 290f), new Color(UiStyle.Quiet, 0.4f), 1f);

		DrawOwn("Shield", new Vector2(70f, 75f), new Vector2(-72f, -42f), UiStyle.Shield);
		DrawOwn("Armor", new Vector2(340f, 75f), new Vector2(72f, -42f), UiStyle.Armor);
		DrawOwn("Hull", new Vector2(OwnPlace.X, 285f), new Vector2(0f, 38f), UiStyle.Hull);

		DrawShip(EnemyPicture, EnemyPlace, "Enemy", true);
		DrawShip(MatePicture, MatePlace, "Other player", false);

		for (int i = 0; i < Lives.Length; i++)
			DrawLabel(i, middle);
	}

	// Target is from the middle of the indicator
	private void DrawOwn(string name, Vector2 label, Vector2 target, Color color)
	{
		Vector2 to = OwnPlace + target;
		Vector2 from = label + (to - label).Normalized() * 20f;

		Write(name, label, 18, color);
		DrawArrow(from, to, Colors.White);
	}

	private void DrawShip(string picture, Vector2 place, string name, bool isEnemy)
	{
		DrawIcon(GD.Load<Texture2D>(picture), place, ShipSize);
		Write(name, place + new Vector2(0f, 68f), 15, UiStyle.Quiet);
		DrawSetTransform(place, 0f, Vector2.One * BarScale);

		for (int i = 0; i < Lives.Length; i++)
			LifeBars.Draw(this, ShipReach, i, isEnemy ? Lives[i].Enemy : Lives[i].Mate, Lives[i].Color);

		DrawSetTransform(Vector2.Zero);
	}

	// Between both ships, with an arrow to the same bar of each
	private void DrawLabel(int row, float middle)
	{
		Rect2 bar = LifeBars.GetBar(ShipReach, row);
		float height = EnemyPlace.Y + bar.GetCenter().Y * BarScale;
		float reach = bar.Size.X * BarScale / 2f + 5f;

		// Further apart than the bars, so that the words don't touch
		var label = new Vector2(middle, height + (1 - row) * (LabelPitch - bar.Size.Y * BarScale));

		Write(Lives[row].Name, label, 17, Lives[row].Color);

		foreach (float side in new[] { -1f, 1f })
		{
			float ship = side < 0f ? EnemyPlace.X : MatePlace.X;

			DrawArrow(
				label + new Vector2(side * 32f, 0f),
				new Vector2(ship - side * reach, height),
				Colors.White,
				0.8f
			);
		}
	}
}
