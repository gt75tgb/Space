using System.Collections.Generic;
using System.Linq;
using Godot;

// A star flares up every 40 seconds and breaks every shield that isn't in the
// shadow of a rock, also those of enemies. The shadows can be seen before.
public partial class SolarFlare : FightCondition
{
	private const double Pause = 35.0;
	private const double FirstPause = 18.0;
	private const double WarningTime = 5.0;
	private const double FlashTime = 0.9;

	private const float ShadowLength = 900f;

	// Each player sees rays at least this much further than their screen goes
	private const float RayRoom = 1000f;

	// Ships don't have to be in there completely
	private const float ShadowPart = 1.05f;

	private static readonly Color SunColor = new(1.5f, 0.95f, 0.45f);
	private static readonly Color ShadowColor = new(0.1f, 0.25f, 0.55f, 0.34f);

	// Host only
	private double _nextIn = FirstPause;
	private double? _flareIn;

	// The way the light goes
	private Vector2 _way = Vector2.Right;
	private double _warningLeft;
	private double _flashLeft;

	public override void _Ready()
	{
		ZIndex = -2;
	}

	public override void Prepare(ArrivalPlanner arrivals)
	{
		_way = Vector2.FromAngle(Run.Luck.Randf() * Mathf.Tau);
	}

	public override void Tick(double delta)
	{
		if (_flareIn is { } left)
		{
			_flareIn = left - delta;

			if (_flareIn > 0.0)
				return;

			_flareIn = null;
			_nextIn = Pause;
			Burn();
			Run.SendTwist(TwistView.Flare, _way, 0f, (float)FlashTime);
			return;
		}

		_nextIn -= delta;

		if (_nextIn > 0.0)
			return;

		_flareIn = WarningTime;
		Run.SendTwist(TwistView.FlareWarning, _way, 0f, (float)WarningTime);
		Run.Say("Solar flare in 5 seconds! Get into the shadow of a rock", true);
	}

	private void Burn()
	{
		foreach (Ship ship in Run.Ships.Where(ship => !IsCovered(ship.Position)))
			ship.Shield?.Drain();

		foreach (Enemy enemy in Run.Enemies.Where(enemy => enemy.IsAlive && !IsCovered(enemy.Position)))
			enemy.Shield?.Drain();
	}

	public override void Show(TwistView view, Vector2 place, float seconds)
	{
		_way = place;

		if (view == TwistView.FlareWarning)
		{
			_warningLeft = seconds;
			FightSounds.PlayWarning(FightSound.WarnFlare);
		}
		else if (view == TwistView.Flare)
		{
			_warningLeft = 0.0;
			_flashLeft = seconds;
			FightSounds.PlayWarning(FightSound.Flare);
		}
	}

	// Everything that is solid and gives a shadow
	private List<(Vector2 Position, float Size)> FindRocks()
	{
		return Encounter.SolidObstacles
			.Concat(Run.Enemies
				.Where(enemy => enemy.IsObstacle && (enemy.CollisionLayer & Layers.Obstacles) != 0)
				.Select(enemy => (enemy.GlobalPosition, enemy.Size)))
			.ToList();
	}

	private bool IsCovered(Vector2 point)
	{
		return FindRocks().Any(rock =>
		{
			Vector2 from = point - rock.Position;
			float along = from.Dot(_way);

			return along > 0f &&
				along < ShadowLength + rock.Size &&
				Mathf.Abs(from.Cross(_way)) < rock.Size * ShadowPart;
		});
	}

	public override void _Process(double delta)
	{
		_warningLeft -= delta;
		_flashLeft -= delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_warningLeft <= 0.0 && _flashLeft <= 0.0)
			return;

		Rect2 arena = new Rect2(-Encounter.ArenaSize / 2f, Encounter.ArenaSize).Grow(1500f);

		// The light gets stronger until the flare
		float strength = _flashLeft > 0.0
			? 0.75f * (float)(_flashLeft / FlashTime)
			: 0.05f + 0.1f * (1f - (float)(_warningLeft / WarningTime));

		DrawRect(arena, new Color(SunColor, strength));

		Vector2 side = _way.Orthogonal();

		foreach (var (position, size) in FindRocks())
		{
			Vector2 edge = side * size;
			Vector2 end = _way * (ShadowLength + size);

			DrawColoredPolygon(
				new[]
				{
					position + edge,
					position + edge * 0.85f + end,
					position - edge * 0.85f + end,
					position - edge
				},
				ShadowColor
			);
		}

		// Rays that show where it comes from
		float move = Mathf.PosMod(Time.GetTicksMsec() * 0.7f, 520f);
		var centers = new List<Vector2>();

		// Players who are close to each other see the same ones
		foreach (Vector2 center in Run.ViewCenters)
		{
			if (centers.TrueForAll(other => other.DistanceTo(center) > RayRoom))
				centers.Add(center);
		}

		foreach (Vector2 center in centers)
		{
			for (int x = -6; x <= 6; x++)
			{
				for (int y = -6; y <= 6; y++)
				{
					Vector2 from = side * x * 390f + _way * (y * 520f + move) + center;
					DrawLine(from, from + _way * 150f, new Color(SunColor, 0.16f), 2f);
				}
			}
		}
	}
}
