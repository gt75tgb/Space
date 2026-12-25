using System.Linq;
using Godot;

// Host only: finds ways around rocks, walls and wrecks for the enemies of a
// fight. Knows the arena as a grid of squares, and marks those that are too
// close to something solid.
public class PathFinder
{
	private const float CellSize = 80f;

	// Rocks drift and can be destroyed, so the grid is made again after this
	// many seconds
	private const double GridTime = 1.5;

	// How much room is left beside obstacles. Big enemies have a grid of their
	// own, otherwise small ones would never fly through a gap.
	private const float SmallRoom = 50f;
	private const float BigRoom = 150f;
	private const float BigSize = 75f;

	// How many points of a way it looks at to find a shortcut
	private const int Shortcuts = 10;

	private class Grid
	{
		public AStarGrid2D Cells;
		public double MadeAt = double.MinValue;
	}

	private readonly Run _run;
	private readonly CombatEncounter _encounter;
	private readonly Grid _small = new();
	private readonly Grid _big = new();

	public PathFinder(Run run, CombatEncounter encounter)
	{
		_run = run;
		_encounter = encounter;
	}

	// Where an enemy should fly next on its way to a goal. The goal itself when
	// nothing is in between, or when there is no way at all.
	public Vector2 FindNext(Enemy enemy, Vector2 goal)
	{
		Vector2 from = enemy.GlobalPosition;

		if (IsClear(enemy, goal))
			return goal;

		AStarGrid2D cells = GetCells(enemy.Size);

		// Also works when the goal is inside of a rock. Then it ends as close
		// to that as possible.
		Vector2[] way = cells.GetPointPath(GetCell(cells, from), GetCell(cells, goal), true);

		if (way.Length < 2)
			return goal;

		// The first point is where it is already. Further ones that it can see
		// make the way shorter and smoother.
		for (int i = Mathf.Min(way.Length - 1, Shortcuts); i > 1; i--)
		{
			if (IsClear(enemy, way[i]))
				return way[i];
		}

		return way[1];
	}

	// All points of the way there, empty without one. With isPartial it ends as close as
	// possible instead.
	public Vector2[] FindWay(Enemy enemy, Vector2 goal, bool isPartial = false)
	{
		AStarGrid2D cells = GetCells(enemy.Size);
		return cells.GetPointPath(GetCell(cells, enemy.GlobalPosition), GetCell(cells, goal), isPartial);
	}

	// How long the way there is, null without one
	public float? GetLength(Enemy enemy, Vector2 goal)
	{
		if (IsClear(enemy, goal))
			return enemy.GlobalPosition.DistanceTo(goal);

		Vector2[] way = FindWay(enemy, goal);

		if (way.Length == 0)
			return null;

		float length = 0f;

		for (int i = 1; i < way.Length; i++)
			length += way[i].DistanceTo(way[i - 1]);

		return length;
	}

	// Whether it has enough room there
	public bool IsFree(Enemy enemy, Vector2 point)
	{
		AStarGrid2D cells = GetCells(enemy.Size);
		return !cells.IsPointSolid(GetCell(cells, point));
	}

	// Looks along both sides of the body
	public static bool IsClear(Enemy enemy, Vector2 point)
	{
		Vector2 from = enemy.GlobalPosition;
		Vector2 edge = (point - from).Normalized().Orthogonal() * enemy.Size;
		PhysicsDirectSpaceState2D space = enemy.GetWorld2D().DirectSpaceState;

		foreach (Vector2 side in new[] { edge, -edge })
		{
			var ray = PhysicsRayQueryParameters2D.Create(
				from + side,
				point + side,
				Layers.Obstacles
			);

			if (space.IntersectRay(ray).Count > 0)
				return false;
		}

		return true;
	}

	private static Vector2I GetCell(AStarGrid2D cells, Vector2 point)
	{
		var cell = (Vector2I)(point / CellSize).Round();

		// Enemies arrive from outside of the arena
		return cell.Clamp(cells.Region.Position, cells.Region.End - Vector2I.One);
	}

	// =========================
	// THE GRID
	// =========================

	private AStarGrid2D GetCells(float size)
	{
		bool isBig = size > BigSize;
		Grid grid = isBig ? _big : _small;

		if (grid.Cells != null && _run.Time - grid.MadeAt < GridTime)
			return grid.Cells;

		grid.MadeAt = _run.Time;
		grid.Cells ??= CreateCells();
		MarkObstacles(grid.Cells, isBig ? BigRoom : SmallRoom);
		return grid.Cells;
	}

	private AStarGrid2D CreateCells()
	{
		var half = (Vector2I)(_encounter.ArenaSize / 2f / CellSize).Floor();

		var cells = new AStarGrid2D
		{
			Region = new Rect2I(-half, half * 2 + Vector2I.One),
			CellSize = Vector2.One * CellSize,

			// Not between two rocks that touch at a corner
			DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles
		};

		cells.Update();
		return cells;
	}

	private void MarkObstacles(AStarGrid2D cells, float room)
	{
		Rect2I region = cells.Region;

		for (int x = region.Position.X; x < region.End.X; x++)
		{
			for (int y = region.Position.Y; y < region.End.Y; y++)
			{
				var cell = new Vector2I(x, y);

				// Such as the hull of the boss
				cells.SetPointSolid(cell, !_encounter.IsInside((Vector2)cell * CellSize));
			}
		}

		// Drifting rocks count as static bodies too
		foreach (Node node in _encounter.FindChildren("*", "StaticBody2D", true, false))
		{
			if (node is StaticBody2D body)
				Mark(cells, body, room);
		}

		foreach (Enemy enemy in _run.Enemies.Where(enemy => enemy.IsObstacle))
			Mark(cells, enemy, room);
	}

	private static void Mark(AStarGrid2D cells, CollisionObject2D body, float room)
	{
		if ((body.CollisionLayer & Layers.Obstacles) == 0 ||
			body.GetNodeOrNull<CollisionShape2D>("CollisionShape2D")?.Shape is not { } shape)
		{
			return;
		}

		Vector2 half = shape.GetRect().Size / 2f;
		bool isRound = shape is CircleShape2D;
		float reach = half.Length() + room;
		Vector2I first = GetCell(cells, body.GlobalPosition - Vector2.One * reach);
		Vector2I last = GetCell(cells, body.GlobalPosition + Vector2.One * reach);

		for (int x = first.X; x <= last.X; x++)
		{
			for (int y = first.Y; y <= last.Y; y++)
			{
				var cell = new Vector2I(x, y);
				Vector2 point = body.ToLocal((Vector2)cell * CellSize);

				// How far that point is from the surface
				float distance = isRound
					? point.Length() - half.X
					: (point.Abs() - half).Max(Vector2.Zero).Length();

				if (distance < room)
					cells.SetPointSolid(cell);
			}
		}
	}
}
