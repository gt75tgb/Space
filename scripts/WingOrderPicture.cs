using Godot;

// The two orders that wings understand: on the left they defend the own ship, and on the
// right they attack an enemy.
public partial class WingOrderPicture : NewsPicture
{
	private const float ShipSize = 130f;
	private const float CraftSize = 24f;

	private static readonly Vector2 OwnPlace = new(210f, 165f);
	private static readonly Vector2 EnemyPlace = new(720f, 165f);

	private Texture2D _ship;
	private Texture2D _enemy;
	private Texture2D _craft;
	private float _time;

	public override void _Ready()
	{
		_ship = GD.Load<Texture2D>("res://sprites/Guardian.png");
		_enemy = GD.Load<Texture2D>("res://sprites/Carrier.png");
		_craft = GD.Load<Texture2D>("res://sprites/Own_fighter.png");
	}

	public override void _Process(double delta)
	{
		_time += (float)delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		string key = KeyBindings.GetName("wing_order", true);

		DrawIcon(_ship, OwnPlace, ShipSize);
		DrawIcon(_enemy, EnemyPlace, ShipSize);

		Write(Words.T($"{key} on a friend: defend"), new Vector2(OwnPlace.X, 26f), 18, UiStyle.Good);
		Write(Words.T($"{key} on an enemy: attack"), new Vector2(EnemyPlace.X - 30f, 26f), 18, UiStyle.Bad);
		Write("They stop missiles and other craft", new Vector2(OwnPlace.X, 290f), 15, UiStyle.Quiet);
		Write("They come home when it is destroyed", new Vector2(EnemyPlace.X - 30f, 290f), 15, UiStyle.Quiet);
		DrawLine(new Vector2(430f, 20f), new Vector2(430f, 296f), new Color(UiStyle.Quiet, 0.4f), 1f);

		// A ring around the ship
		for (int i = 0; i < 5; i++)
		{
			float angle = _time * 0.5f + i * Mathf.Tau / 5f;
			DrawCraft(OwnPlace + Vector2.FromAngle(angle) * 98f, angle + Mathf.Pi);
		}

		// A V on its way to the enemy
		float way = Mathf.PosMod(_time * 0.22f, 1f);

		for (int i = 0; i < 5; i++)
		{
			int row = (i + 1) / 2;
			float side = i % 2 == 0 ? 1f : -1f;

			DrawCraft(
				new Vector2(490f + way * 140f - row * 20f, EnemyPlace.Y + side * row * 22f),
				Mathf.Pi / 2f,
				Mathf.Min(way, 1f - way) * 6f
			);
		}
	}

	private void DrawCraft(Vector2 place, float rotation, float strength = 1f)
	{
		Vector2 size = _craft.GetSize() / _craft.GetHeight() * CraftSize;

		DrawSetTransform(place, rotation);
		DrawTextureRect(_craft, new Rect2(-size / 2f, size), false, new Color(1f, 1f, 1f, Mathf.Clamp(strength, 0f, 1f)));
		DrawSetTransform(Vector2.Zero);
	}
}
