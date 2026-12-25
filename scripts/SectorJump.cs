using System;
using System.Linq;
using Godot;

// Between two sectors: the ships of the party fly in formation through a gate, and come out
// below another sky. It lies over the new map, every machine shows it by itself, and a click
// ends it. Nothing waits for it.
public partial class SectorJump : Control
{
	private const float Duration = 7.6f;

	// The first ship reaches the gate, and everything is white
	private const float EnterAt = 1.9f;
	private const float FlashAt = 2.75f;
	private const float ArriveAt = 3.1f;
	private const float FadeAt = Duration - 0.6f;

	private const float GateScale = 2.1f;
	private const float GateHeight = 0.3f;

	// In a wedge. How far apart they are, and how much later the next row is.
	private const float RowGap = 88f;
	private const float ColumnGap = 150f;
	private const float RowDelay = 0.22f;

	private const float LongestShip = 120f;
	private const int StreakCount = 130;

	private static readonly Color GateLight = new(0.45f, 0.75f, 1f);

	private readonly record struct ShipPicture(Texture2D Picture, Color Color, float Scale, Vector2 Place, float Delay);

	private readonly ShipPicture[] _ships;
	private readonly Texture2D _gate = GD.Load<Texture2D>("res://sprites/Jump_gate.png");
	private readonly (Vector2 Place, float Light)[] _stars;
	private readonly int _sector;
	private readonly (ColorRect Picture, SkyKind Kind)[] _oldSky;
	private readonly (ColorRect Picture, SkyKind Kind)[] _newSky;
	private readonly Drawing _front = new();
	private float _age;
	private bool _hasEntered;
	private bool _hasArrived;

	// What is in front of the sky, because the sky is a node of its own
	private partial class Drawing : Control;

	// Sector is the new one
	public SectorJump(RunState state)
	{
		var random = new Random(state.RunId);

		_sector = state.Sector;
		MouseFilter = MouseFilterEnum.Stop;
		SetAnchorsPreset(LayoutPreset.FullRect);

		_ships = state.Players
			.Where(pair => pair.Value.HasShip)
			.OrderBy(pair => pair.Key)
			.Select((pair, index) => CreateShip(state, pair.Key, pair.Value, index))
			.ToArray();
		_stars = Enumerable.Range(0, StreakCount)
			.Select(_ => (new Vector2(random.NextSingle(), random.NextSingle()), random.NextSingle()))
			.ToArray();

		var back = new ColorRect { Color = new Color(0.004f, 0.006f, 0.016f), MouseFilter = MouseFilterEnum.Ignore };

		back.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(back);
		_oldSky = AddSky(_sector - 1, random);
		_newSky = AddSky(_sector, random);
		_front.SetAnchorsPreset(LayoutPreset.FullRect);
		_front.MouseFilter = MouseFilterEnum.Ignore;
		_front.Draw += DrawFront;
		AddChild(_front);
	}

	// Godot creates one of these without arguments when it loads the script
	public SectorJump()
	{
	}

	private static ShipPicture CreateShip(RunState state, long id, RunState.PlayerState player, int index)
	{
		Texture2D picture = GameData.GetShip(player.ShipId).Icon;

		// The first one is in front, and the others are to its left and right
		int row = (index + 1) / 2;
		int side = index % 2 == 0 ? 1 : -1;

		return new ShipPicture(
			picture,
			UiStyle.GetPlayerColor(state.Players.Keys, id),
			Mathf.Min(LongestShip / picture.GetHeight(), 1f),
			new Vector2(row * side * ColumnGap / 2f, row * RowGap),
			row * RowDelay
		);
	}

	// As it is at the first stop of a sector
	private (ColorRect, SkyKind)[] AddSky(int sector, Random random)
	{
		SkyKind[] kinds = Sky.GetKinds(sector * Sectors.Steps);

		return kinds.Select(kind => (AddSky(kind, random), kind)).ToArray();
	}

	private ColorRect AddSky(SkyKind kind, Random random)
	{
		var sky = new ColorRect
		{
			Material = Sky.CreateMaterial(kind, random),
			MouseFilter = MouseFilterEnum.Ignore,
			Visible = !Settings.HasFewerEffects
		};

		AddChild(sky);
		return sky;
	}

	// The planet is round, the clouds are everywhere, and only a part of the sun can be seen
	private void PlaceSky(ColorRect sky, SkyKind kind, float move)
	{
		bool isCloudy = Sky.IsCloudy(kind);
		Vector2 size = kind switch
		{
			_ when isCloudy => Size,
			SkyKind.Planet => Vector2.One * Size.Y * 1.15f,
			_ => Vector2.One * Size.Y * 2f
		};
		Vector2 middle = kind switch
		{
			_ when isCloudy => Size / 2f,
			SkyKind.Planet => new Vector2(Size.X * 0.2f, Size.Y * 0.62f),
			_ => new Vector2(Size.X * 0.84f, Size.Y * 0.3f)
		};

		if (isCloudy)
		{
			var material = (ShaderMaterial)sky.Material;

			material.SetShaderParameter("size", Size * 2.4f);
			material.SetShaderParameter("center", new Vector2(0f, -move));
		}

		sky.Size = size;
		sky.Position = middle - size / 2f + (isCloudy ? Vector2.Zero : new Vector2(0f, move));
	}

	private void ShowSky((ColorRect Picture, SkyKind Kind)[] sky, bool isVisible, float move)
	{
		foreach ((ColorRect picture, SkyKind kind) in sky)
		{
			picture.Modulate = isVisible ? Colors.White : Colors.Transparent;
			PlaceSky(picture, kind, move);
		}
	}

	public override void _Ready() => FightSounds.Play(FightSound.JumpWarning, Vector2.Zero);

	public override void _GuiInput(InputEvent input)
	{
		if (input is not InputEventMouseButton { Pressed: true })
			return;

		AcceptEvent();
		QueueFree();
	}

	public override void _Process(double delta)
	{
		_age += (float)delta;

		if (!_hasEntered && _age >= EnterAt)
		{
			_hasEntered = true;
			FightSounds.Play(FightSound.Jump, Vector2.Zero);
		}

		if (!_hasArrived && _age >= ArriveAt)
		{
			_hasArrived = true;
			FightSounds.Play(FightSound.Jump, Vector2.Zero, -4f);
		}

		if (_age >= Duration)
		{
			QueueFree();
			return;
		}

		bool isThere = _age >= FlashAt;

		ShowSky(_oldSky, !isThere, _age * 9f);
		ShowSky(_newSky, isThere, (_age - Duration) * 9f);
		Modulate = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(FadeAt, Duration, _age));
		_front.QueueRedraw();
	}

	// =========================
	// DRAWING
	// =========================

	private Vector2 GatePlace => new(Size.X / 2f, Size.Y * GateHeight);

	private void DrawFront()
	{
		DrawStars();

		if (_age < FlashAt)
			DrawWayIn();
		else
			DrawWayOut();

		// White for a moment, on both sides of the gate
		float flash = Mathf.SmoothStep(FlashAt - 0.4f, FlashAt, _age) * (1f - Mathf.SmoothStep(FlashAt, FlashAt + 0.55f, _age));

		_front.DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.82f, 0.92f, 1f, flash));

		if (_age > ArriveAt)
			DrawName(Mathf.SmoothStep(ArriveAt + 0.3f, ArriveAt + 0.9f, _age));
	}

	// Long lines close to the jump, and points far away from it
	private void DrawStars()
	{
		float near = Mathf.Exp(-Mathf.Abs(_age - FlashAt) * 1.7f);
		Color tint = Colors.White.Lerp(Sectors.GetColor(_age < FlashAt ? _sector - 1 : _sector), 0.5f);

		// The sum of the speed so far, so that nothing jumps
		float way = 26f * _age + 1500f * (_age < FlashAt ? near : 2f - near) / 1.7f;

		foreach ((Vector2 place, float light) in _stars)
		{
			float depth = 0.25f + light * 0.75f;
			float length = 1.5f + 230f * near * near * depth;
			float room = Size.Y + 260f;
			float y = Mathf.PosMod(place.Y * room + way * depth, room) - 130f;
			var from = new Vector2(place.X * Size.X, y);

			_front.DrawLine(from, from + Vector2.Up * length, new Color(tint, 0.2f + 0.55f * light), 1f + light, true);
		}
	}

	private void DrawWayIn()
	{
		float open = Mathf.SmoothStep(0.5f, EnterAt, _age);
		float closer = 1f + 0.5f * Mathf.SmoothStep(0f, FlashAt, _age);
		float radius = _gate.GetWidth() * 0.34f * GateScale * closer;
		float shine = 0.75f + 0.25f * Mathf.Sin(_age * 9f);

		for (int i = 8; i > 0; i--)
			_front.DrawCircle(GatePlace, radius * i / 8f, new Color(GateLight, 0.055f * open * shine));

		_front.DrawSetTransform(GatePlace, _age * 0.16f, Vector2.One * GateScale * closer);
		_front.DrawTexture(_gate, -_gate.GetSize() / 2f);
		_front.DrawSetTransform(Vector2.Zero);

		// The last ones are the first to be drawn, so that nobody flies below somebody behind them
		foreach (ShipPicture ship in _ships.Reverse())
		{
			float age = _age - ship.Delay;
			float part = Mathf.Clamp(age / EnterAt, 0f, 1f);

			// Slowly at first, and all of them go through the middle of the gate
			float way = part * part * (3f - 2f * part) * (0.55f + 0.45f * part);
			Vector2 start = new Vector2(Size.X / 2f, Size.Y + 90f) + ship.Place;
			Vector2 place = start.Lerp(GatePlace, way);
			float gone = Mathf.SmoothStep(EnterAt - 0.12f, EnterAt + 0.16f, age);

			place.X = Size.X / 2f + ship.Place.X * (1f - Mathf.SmoothStep(0.45f, 1f, part));

			if (gone < 1f)
				DrawShip(ship, place, ship.Scale * (1f - 0.55f * way), 1f - gone, 30f + 90f * way);

			// A ring for each one
			if (gone > 0f && age < EnterAt + 0.6f)
			{
				float ring = (age - EnterAt + 0.12f) / 0.72f;
				_front.DrawArc(GatePlace, radius * (0.2f + 0.9f * ring), 0f, Mathf.Tau, 48, new Color(GateLight, 1f - ring), 4f, true);
			}
		}
	}

	private void DrawWayOut()
	{
		foreach (ShipPicture ship in _ships.Reverse())
		{
			float age = _age - FlashAt - ship.Delay;

			if (age <= 0f)
				continue;

			// Very fast, and then they nearly stop
			float left = Mathf.Exp(-3.1f * age);
			Vector2 goal = new Vector2(Size.X / 2f, Size.Y * 0.42f) + ship.Place;
			Vector2 place = goal + new Vector2(0f, Size.Y * 0.95f * left - 12f * age);

			DrawShip(ship, place, ship.Scale, 1f, 26f + 420f * left);
		}
	}

	// With the light of its engine in the color of its player
	private void DrawShip(ShipPicture ship, Vector2 place, float scale, float alpha, float trail)
	{
		Vector2 size = ship.Picture.GetSize() * scale;
		Vector2 back = place + new Vector2(0f, size.Y * 0.44f);

		for (int i = 0; i < 5; i++)
		{
			float part = 1f - i / 5f;
			_front.DrawLine(back, back + Vector2.Down * trail * part, new Color(ship.Color, 0.16f * alpha), size.X * 0.3f * (1.1f - part), true);
		}

		_front.DrawTextureRect(ship.Picture, new Rect2(place - size / 2f, size), false, new Color(1f, 1f, 1f, alpha));
	}

	private void DrawName(float alpha)
	{
		Font font = GetThemeDefaultFont();
		float width = Size.X;

		_front.DrawString(font, new Vector2(0f, Size.Y * 0.79f), Words.T($"Sector {_sector + 1}"), HorizontalAlignment.Center, width, 20,
			new Color(Sectors.GetColor(_sector), alpha));
		_front.DrawString(font, new Vector2(0f, Size.Y * 0.79f + 58f), Words.T(Sectors.GetName(_sector)), HorizontalAlignment.Center, width, 54,
			new Color(1f, 1f, 1f, alpha));
		_front.DrawString(font, new Vector2(0f, Size.Y * 0.79f + 94f), Words.T(Sectors.GetLine(_sector)), HorizontalAlignment.Center, width, 18,
			new Color(0.82f, 0.88f, 1f, alpha * 0.9f));
	}
}
