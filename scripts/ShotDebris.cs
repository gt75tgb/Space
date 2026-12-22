using Godot;

// A shot that breaks apart: pieces of its own picture that bounce off what it has hit,
// spin and are gone after a moment. Every machine makes its own.
public partial class ShotDebris : Node2D
{
	private const float ShortestLife = 0.3f;
	private const float LongestLife = 0.65f;

	private const float SlowestSpeed = 45f;
	private const float FastestSpeed = 190f;

	// How far to each side they fly, and how quickly they slow down
	private const float Spread = 1.05f;
	private const float Drag = 2.5f;
	private const float FastestSpin = 14f;

	// How big a piece of a picture is about, and never smaller than the other one,
	// because nobody could see that
	private const float PieceLength = 5f;
	private const float SmallestPiece = 4f;

	// Bolts are only a glow, so they burst into smaller ones instead
	private const int Drops = 6;
	private const float DropPart = 0.55f;
	private const float SmallestDrop = 7f;
	private const float BiggestDrop = 26f;

	private struct Piece
	{
		public Rect2 Region;
		public Vector2 Size;
		public Vector2 Place;
		public Vector2 Speed;
		public float Angle;
		public float Spin;
		public float Life;
	}

	private readonly Texture2D _texture;
	private readonly Color _color;
	private readonly Piece[] _pieces;
	private float _age;

	// Way is where the pieces fly, and carried the speed of what was hit, because they
	// would stay behind it otherwise
	private ShotDebris(Sprite2D sprite, Color color, Vector2 place, Vector2 way, Vector2 carried)
	{
		Position = place;
		ZIndex = 1;
		Material = sprite.Material;
		_texture = sprite.Texture;
		_color = color * sprite.Modulate;
		_pieces = _texture is GradientTexture2D
			? CreateDrops(sprite)
			: CreatePieces(sprite);

		for (int i = 0; i < _pieces.Length; i++)
		{
			_pieces[i].Speed = carried +
				way.Rotated((float)GD.RandRange(-Spread, Spread)) * (float)GD.RandRange(SlowestSpeed, FastestSpeed);
			_pieces[i].Spin = (float)GD.RandRange(-FastestSpin, FastestSpin);
			_pieces[i].Life = (float)GD.RandRange(ShortestLife, LongestLife);
		}
	}

	// Godot creates one of these without arguments when it loads the script
	public ShotDebris()
	{
	}

	// Null when the shot has no picture. Call it while the shot is still in the tree.
	public static ShotDebris Create(Node2D shot, Vector2 place, Vector2 way, Vector2 carried = default)
	{
		return shot.GetNodeOrNull<Sprite2D>("Sprite2D") is { Texture: not null } sprite
			? new ShotDebris(sprite, shot.Modulate, place, way, carried)
			: null;
	}

	// Cuts the picture into a grid. Every piece starts where it was in the shot.
	private static Piece[] CreatePieces(Sprite2D sprite)
	{
		Vector2 size = sprite.Texture.GetSize();
		Vector2 scale = sprite.GlobalScale.Abs();
		int most = Settings.HasFewerEffects ? 2 : 5;
		int columns = Count(size.X, most);
		int rows = Count(size.Y, most);
		var cell = new Vector2(size.X / columns, size.Y / rows);
		var pieces = new Piece[columns * rows];

		for (int i = 0; i < pieces.Length; i++)
		{
			var region = new Rect2(new Vector2(i % columns, i / columns) * cell, cell);
			Vector2 fromMiddle = (region.GetCenter() - size / 2f) * scale;

			pieces[i] = new Piece
			{
				Region = region,
				Size = (cell * scale).Max(Vector2.One * SmallestPiece),
				Place = fromMiddle.Rotated(sprite.GlobalRotation),
				Angle = sprite.GlobalRotation
			};
		}

		return pieces;
	}

	private static int Count(float length, int most)
	{
		return Mathf.Clamp(Mathf.RoundToInt(length / PieceLength), length > PieceLength ? 2 : 1, most);
	}

	private static Piece[] CreateDrops(Sprite2D sprite)
	{
		Vector2 size = sprite.Texture.GetSize();
		Vector2 shown = size * sprite.GlobalScale.Abs();
		float drop = Mathf.Clamp(Mathf.Min(shown.X, shown.Y) * DropPart, SmallestDrop, BiggestDrop);
		var pieces = new Piece[Settings.HasFewerEffects ? Drops / 2 : Drops];

		for (int i = 0; i < pieces.Length; i++)
		{
			pieces[i] = new Piece
			{
				Region = new Rect2(Vector2.Zero, size),
				Size = Vector2.One * drop * (float)GD.RandRange(0.6, 1.1)
			};
		}

		return pieces;
	}

	public override void _Process(double delta)
	{
		if (_pieces == null)
			return;

		_age += (float)delta;

		if (_age >= LongestLife)
		{
			QueueFree();
			return;
		}

		float slower = Mathf.Exp(-Drag * (float)delta);

		for (int i = 0; i < _pieces.Length; i++)
		{
			ref Piece piece = ref _pieces[i];

			piece.Place += piece.Speed * (float)delta;
			piece.Angle += piece.Spin * (float)delta;
			piece.Speed *= slower;
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_pieces == null)
			return;

		foreach (Piece piece in _pieces)
		{
			float left = 1f - _age / piece.Life;

			if (left <= 0f)
				continue;

			// Whole at first, then they fade and get smaller
			Vector2 size = piece.Size * (0.5f + 0.5f * left);

			DrawSetTransform(piece.Place, piece.Angle);
			DrawTextureRectRegion(
				_texture,
				new Rect2(-size / 2f, size),
				piece.Region,
				new Color(_color, _color.A * Mathf.Min(left * 1.8f, 1f))
			);
		}
	}
}
