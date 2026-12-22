using Godot;

// Arrows around the middle of the screen toward everything that can't be seen:
// enemies, teammates and what the party protects. They are on an oval, so they
// never cover the rest of the fight screen. What the fight is about has a bigger
// yellow one with the distance, and a mark above it when it is on the screen.
public partial class EnemyArrows : Control
{
	// Space for what is at the sides, above and below
	private const float SideMargin = 70f;
	private const float TopMargin = 95f;
	private const float BottomMargin = 165f;

	private static readonly Color ArrowColor = new(1f, 0.42f, 0.34f, 0.9f);
	private static readonly Color FriendColor = new(0.8f, 0.95f, 1f, 0.95f);
	private static readonly Vector2[] Arrow = { new(14f, 0f), new(-8f, -9f), new(-8f, 9f) };

	// How much bigger the ones are that show where the first enemies come from,
	// and the ring when that place is already on the screen
	private const float FirstScale = 2.2f;
	private const float RingRadius = 34f;

	private const float TargetScale = 1.9f;

	// How far the distance is from its arrow, toward the middle
	private const float TextDistance = 34f;
	private const int TextSize = 15;

	// How high the mark is above a target, in the arena, and how it moves
	private const float MarkHeight = 100f;
	private const float MarkMove = 5f;

	private Run _run;

	public override void _Ready()
	{
		_run = GetOwner<Run>();
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		foreach (Enemy enemy in _run.Enemies)
		{
			if (enemy.IsAlive && !enemy.IsUnseen && enemy.HasArrow && !IsTarget(enemy) && (enemy.IsFriendly || HasArrows))
				Point(enemy, enemy.IsFriendly ? FriendColor : ArrowColor);
		}

		foreach (Ship ship in _run.Ships)
			Point(ship, ship.PlayerColor);

		// Above all others
		foreach (Enemy enemy in _run.Enemies)
		{
			if (enemy.IsAlive && !enemy.IsUnseen && IsTarget(enemy))
				ShowTarget(enemy);
		}

		if (_run.Encounter?.GoalPlace is Vector2 goal)
			Point(goal, UiStyle.Target, TargetScale);

		ShowFocus();
		ShowPings();
		ShowFirstPlaces();
		DrawSetTransform(Vector2.Zero);
	}

	// What the small weapons of this player go for while the key is held
	private void ShowFocus()
	{
		if (_run.OwnShip is not { } ship || _run.IsPaused || !Input.IsActionPressed("focus"))
			return;

		if (_run.FindFocus(ship.GetGlobalMousePosition()) is { } enemy)
			DrawRing(enemy.GlobalPosition, enemy.Size + FocusRoom, ship.PlayerColor, 1.5f);
	}

	private void ShowPings()
	{
		foreach (Run.PingMark ping in _run.Pings)
		{
			if (_run.GetPlace(ping) is not Vector2 place || Point(place, ping.Color, TargetScale))
				continue;

			// The ring gets smaller at first, so that it catches the eye
			float start = Mathf.Max((float)ping.TimeLeft - 4.4f, 0f) * 160f;
			float size = _run.FindEnemy(ping.EnemyId)?.Size ?? 0f;

			DrawRing(place, size + PingRoom + start, ping.Color, 3f);

			if (ping.EnemyId != 0)
				continue;

			Vector2 middle = GetViewport().GetCanvasTransform() * place;

			DrawLine(middle + new Vector2(-9f, 0f), middle + new Vector2(9f, 0f), ping.Color, 3f);
			DrawLine(middle + new Vector2(0f, -9f), middle + new Vector2(0f, 9f), ping.Color, 3f);
		}
	}

	private const float FocusRoom = 12f;
	private const float PingRoom = 26f;

	// Place and radius are in the arena
	private void DrawRing(Vector2 place, float radius, Color color, float width)
	{
		Transform2D view = GetViewport().GetCanvasTransform();

		DrawSetTransform(Vector2.Zero);
		DrawArc(view * place, radius * view.Scale.X, 0f, Mathf.Tau, 48, color, width, true);
	}

	private bool HasArrows => _run.Encounter?.Condition?.HasArrows != false;

	private bool IsTarget(Enemy enemy) => _run.Encounter?.IsTarget(enemy) == true;

	private void ShowTarget(Enemy enemy)
	{
		if (!Point(enemy.GlobalPosition, UiStyle.Target, TargetScale))
		{
			DrawMark(enemy);
			return;
		}

		// From the own ship, or the middle of the screen without one
		Vector2 from = _run.ViewCenter;
		Vector2 direction = (enemy.GlobalPosition - from).Normalized();
		string text = $"{from.DistanceTo(enemy.GlobalPosition):0}";
		Font font = GetThemeDefaultFont();
		Vector2 size = font.GetStringSize(text, fontSize: TextSize);
		Vector2 place = GetEdge(enemy.GlobalPosition) - direction * TextDistance +
			new Vector2(-size.X / 2f, TextSize * 0.35f);

		DrawSetTransform(Vector2.Zero);
		DrawStringOutline(font, place, text, fontSize: TextSize, size: 5, modulate: Colors.Black);
		DrawString(font, place, text, fontSize: TextSize, modulate: UiStyle.Target);
	}

	// Points down at it
	private void DrawMark(Enemy enemy)
	{
		Transform2D view = GetViewport().GetCanvasTransform();
		float move = MarkMove * Mathf.Sin(Time.GetTicksMsec() / 250f);
		Vector2 place =
			view * (enemy.GlobalPosition + Vector2.Up * (enemy.Size + MarkHeight)) +
			Vector2.Up * move;

		// Not above the screen when the target is at its top
		place.Y = Mathf.Max(place.Y, TopMargin);

		DrawSetTransform(place, Mathf.Pi / 2f, Vector2.One * TargetScale * 0.8f);
		DrawColoredPolygon(Arrow, UiStyle.Target);
	}

	// While the game is paused before a fight
	private void ShowFirstPlaces()
	{
		float pulse = 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 120f);
		var color = new Color(ArrowColor, 0.55f + 0.45f * pulse);

		foreach (Vector2 place in _run.FirstPlaces)
		{
			if (Point(place, color, FirstScale))
				continue;

			Vector2 position = GetViewport().GetCanvasTransform() * place;
			float radius = RingRadius + 8f * pulse;

			DrawSetTransform(Vector2.Zero);
			DrawArc(position, radius, 0f, Mathf.Tau, 40, color, 4f);
		}
	}

	private void Point(Node2D target, Color color)
	{
		Point(target.GlobalPosition, color, 1f);
	}

	// False when that place is on the screen, where it needs no arrow
	private bool Point(Vector2 place, Color color, float scale)
	{
		Vector2 position = GetViewport().GetCanvasTransform() * place;

		if (new Rect2(Vector2.Zero, Size).HasPoint(position))
			return false;

		DrawSetTransform(
			GetEdge(place),
			(position - Size / 2f).Angle(),
			Vector2.One * scale
		);
		DrawColoredPolygon(Arrow, color);
		return true;
	}

	// Where the line from the middle of the screen crosses the oval
	private Vector2 GetEdge(Vector2 place)
	{
		Vector2 direction = GetViewport().GetCanvasTransform() * place - Size / 2f;
		var oval = new Vector2(
			Size.X / 2f - SideMargin,
			Size.Y / 2f - (direction.Y < 0f ? TopMargin : BottomMargin)
		);

		return Size / 2f + direction / (direction / oval).Length();
	}
}
