using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// A torn cable across a corridor. Every few seconds it flickers and then sparks
// from one wall to the other, which hurts ships and enemies alike. It depends only
// on the time of the fight, so every machine shows the same and nothing is sent.
public partial class LiveCable : Node2D
{
	private const double Period = 8.0;
	private const double WarnTime = 1.2;
	private const double ArcTime = 0.6;

	private const float Damage = 15f;

	// How close to the line a hull has to be
	private const float Reach = 24f;

	private static readonly Color PostColor = new(0.3f, 0.28f, 0.3f);
	private static readonly Color CableColor = new(0.22f, 0.2f, 0.22f);
	private static readonly Color SparkColor = new(1.1f, 1.6f, 2.6f);

	private Run _run;
	private Vector2 _to;
	private double _offset;

	// Hit in this round already, host only
	private readonly HashSet<ulong> _hit = new();
	private long _round = -1;
	private bool _wasSparking;
	private readonly Random _jitter = new();

	// From is where it is, to is the other end in the arena
	public void Setup(Run run, Vector2 from, Vector2 to, double offset)
	{
		_run = run;
		Position = from;
		_to = to - from;
		_offset = offset;
	}

	private double Phase => (_run.Time + _offset) % Period;

	private bool IsSparking => Phase >= Period - ArcTime;
	private bool IsWarning => !IsSparking && Phase >= Period - ArcTime - WarnTime;

	public override void _Process(double delta)
	{
		QueueRedraw();

		if (_run.IsPaused)
			return;

		if (IsSparking && !_wasSparking)
			FightSounds.Play(FightSound.Zap, GlobalPosition + _to / 2f);

		_wasSparking = IsSparking;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_run.IsPaused || !Multiplayer.IsServer() || !IsSparking)
			return;

		long round = (long)((_run.Time + _offset) / Period);

		if (round != _round)
		{
			_round = round;
			_hit.Clear();
		}

		Vector2 from = GlobalPosition;
		Vector2 to = from + _to;

		foreach (Ship ship in _run.Ships.ToArray())
		{
			if (IsTouching(ship.GlobalPosition, ship.Radius, from, to) && _hit.Add(ship.GetInstanceId()))
				ship.TakeDamage(Damage, DamageKind.Energy);
		}

		foreach (Enemy enemy in _run.Enemies.ToArray())
		{
			if (enemy.IsAlive &&
				!enemy.IsObstacle &&
				enemy.Speed > 0f &&
				IsTouching(enemy.GlobalPosition, enemy.Size, from, to) &&
				_hit.Add(enemy.GetInstanceId()))
			{
				enemy.TakeDamage(Damage, DamageKind.Energy);
			}
		}
	}

	private static bool IsTouching(Vector2 point, float size, Vector2 from, Vector2 to)
	{
		return Geometry2D.GetClosestPointToSegment(point, from, to).DistanceTo(point) < size + Reach;
	}

	public override void _Draw()
	{
		Vector2 side = _to.Orthogonal().Normalized();

		if (IsSparking)
		{
			// A new zigzag every frame
			var points = new List<Vector2> { Vector2.Zero };

			for (int i = 1; i < 12; i++)
				points.Add(_to * i / 12f + side * (_jitter.NextSingle() - 0.5f) * 34f);

			points.Add(_to);
			DrawPolyline(points.ToArray(), SparkColor, 5f);
			DrawPolyline(points.ToArray(), new Color(SparkColor, 0.3f), 14f);
		}
		else
		{
			// It hangs a bit, and swings
			float sag = 26f + Mathf.Sin((float)(_run.Time + _offset) * 1.3f) * 8f;
			var points = new Vector2[9];

			for (int i = 0; i < points.Length; i++)
			{
				float part = i / (points.Length - 1f);
				points[i] = _to * part + side * Mathf.Sin(part * Mathf.Pi) * sag;
			}

			bool isBright = IsWarning && (int)(Phase * 10.0) % 2 == 0;
			DrawPolyline(points, isBright ? SparkColor : CableColor, isBright ? 3f : 4f);
		}

		foreach (Vector2 end in new[] { Vector2.Zero, _to })
		{
			DrawCircle(end, 16f, PostColor);
			DrawCircle(end, 7f, IsWarning || IsSparking ? SparkColor : CableColor);
		}
	}
}
