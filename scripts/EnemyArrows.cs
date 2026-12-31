using System.Collections.Generic;
using System.Linq;
using Godot;

// Arrows around the middle of the screen toward everything that is outside of it:
// enemies that the party has found, teammates and what the party protects. They are on an oval, so they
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

	private const float TargetScale = 1.9f;

	// How far the distance is from its arrow, toward the middle
	private const float TextDistance = 34f;
	private const int TextSize = 15;

	// How high the mark is above a target, in the arena, and how it moves
	private const float MarkHeight = 100f;
	private const float MarkMove = 5f;

	private FightView _view;
	private Run _run;

	public override void _Ready()
	{
		_view = GetOwner<FightView>();
		_run = _view.Run;
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	// =========================
	// WHO WAS FOUND
	// =========================

	// How far a ship of the party finds an enemy that nothing solid hides, and for how many
	// seconds everybody still knows where it is after that
	private const float Sight = 1100f;
	private const double Memory = 4.0;
	private const double LookInterval = 0.25;

	// The last few always have an arrow after this many seconds, so that nobody has to
	// search a whole arena for them
	private const int LastFew = 3;
	private const double LastFewAfter = 20.0;

	// Until when we know where it is. Every machine works it out by itself.
	private readonly Dictionary<long, double> _found = new();
	private double _lookIn;
	private bool _areFew;

	// After this many seconds in which no enemy was found or has fired, all of them are shown,
	// also hidden ones, until something happens again
	private const double QuietTime = 10.0;
	private double _lastAction;
	private bool _isQuiet;

	public override void _PhysicsProcess(double delta)
	{
		_lookIn -= delta;

		if (_lookIn > 0.0 || _run.Encounter == null)
			return;

		_lookIn = LookInterval;

		foreach (long id in _found.Keys.Where(id => _found[id] < _run.Time || _run.FindEnemy(id) == null).ToArray())
			_found.Remove(id);

		// Nothing happens during the pause before a fight
		bool isAction = _run.IsPaused;

		foreach (Enemy enemy in _run.Enemies)
		{
			bool hasToBeFound = HasToBeFound(enemy);

			if ((!hasToBeFound && !IsCounted(enemy)) || enemy.IsUnseen || !(enemy.HasJustFired || IsInSight(enemy)))
				continue;

			// Targets count too, because somebody may be busy with them
			isAction = true;

			if (hasToBeFound)
				_found[enemy.Id] = _run.Time + Memory;
		}

		if (isAction)
			_lastAction = _run.Time;

		_isQuiet = _run.Time - _lastAction > QuietTime;

		_areFew = _run.FightTime > LastFewAfter && _run.Enemies.Count(IsCounted) <= LastFew;
	}

	private bool IsInSight(Enemy enemy)
	{
		return _run.Ships.Any(ship =>
			ship.GlobalPosition.DistanceTo(enemy.GlobalPosition) - enemy.Size < Sight &&
			_run.Encounter.HasClearView(enemy, ship.GlobalPosition));
	}

	// What flies at somebody to hit them is always shown, and what the fight is about too
	private bool HasToBeFound(Enemy enemy)
	{
		return enemy.IsAlive && !enemy.IsFriendly && (enemy.Counts || enemy is WingCraft) && !IsTarget(enemy);
	}

	private bool IsFound(Enemy enemy) => _areFew || _isQuiet || !HasToBeFound(enemy) || _found.ContainsKey(enemy.Id);

	// Cloaked or in a cloud, which only helps while there is something going on
	private bool IsHidden(Enemy enemy) => enemy.IsUnseen && !_isQuiet;

	private static bool IsCounted(Enemy enemy)
	{
		return enemy.IsAlive && enemy.Counts && !enemy.IsFriendly && !enemy.IsObstacle;
	}

	// All enemies that are here, and how many of them nobody can point at
	public (int All, int Lost) CountEnemies()
	{
		Enemy[] all = _run.Enemies.Where(IsCounted).ToArray();
		return (all.Length, all.Count(enemy => IsHidden(enemy) || !IsFound(enemy)));
	}

	public override void _Draw()
	{
		if (_view.IsInvader)
		{
			DrawForInvader();
			return;
		}

		foreach (Enemy enemy in _run.Enemies)
		{
			if (enemy.IsAlive && !IsHidden(enemy) && enemy.HasArrow && !IsTarget(enemy) && IsFound(enemy) && (enemy.IsFriendly || HasArrows || _isQuiet))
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
		DrawSetTransform(Vector2.Zero);
	}

	// The ships of the party, unless they are cloaked, what the fight is about, and what the
	// other invaders fly
	private void DrawForInvader()
	{
		foreach (Ship ship in _run.Ships.Where(ship => !ship.IsHidden))
			Point(ship, ship.PlayerColor);

		foreach (Enemy enemy in _run.Enemies.Where(enemy => enemy.IsAlive && enemy != _view.OwnEnemy))
		{
			if (IsTarget(enemy))
				ShowTarget(enemy);
			else if (_run.FindFlier(enemy) != "")
				Point(enemy, FlierColor);
		}

		ShowPings();
		DrawSetTransform(Vector2.Zero);
	}

	private static readonly Color FlierColor = new(1f, 0.62f, 0.66f, 0.95f);

	// What the small weapons of this player go for while the key is held
	private void ShowFocus()
	{
		if (_view.OwnShip is not { } ship || _run.IsPaused || !_view.Controls.IsPressed("focus"))
			return;

		if (_run.FindFocus(_view.Aim) is { } enemy)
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
		Vector2 from = _view.ViewCenter;
		Vector2 direction = (enemy.GlobalPosition - from).Normalized();
		string text = $"{from.DistanceTo(enemy.GlobalPosition):0}";
		Font font = GetThemeDefaultFont();
		int size = Mathf.RoundToInt(TextSize * _view.PartScale);
		float width = font.GetStringSize(text, fontSize: size).X;
		Vector2 place = GetEdge(enemy.GlobalPosition) - direction * TextDistance * _view.PartScale +
			new Vector2(-width / 2f, size * 0.35f);

		DrawSetTransform(Vector2.Zero);
		DrawStringOutline(font, place, text, fontSize: size, size: 5, modulate: Colors.Black);
		DrawString(font, place, text, fontSize: size, modulate: UiStyle.Target);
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

		DrawSetTransform(place, Mathf.Pi / 2f, Vector2.One * TargetScale * 0.8f * _view.PartScale);
		DrawColoredPolygon(Arrow, UiStyle.Target);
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
			Vector2.One * scale * _view.PartScale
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
