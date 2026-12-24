using System;
using System.Collections.Generic;
using Godot;

// Tiny pixels that leak out of damaged ships, of players and of enemies: a few
// gray ones at first, and many with sparks when the hull is nearly gone. One
// node draws all of them, and every machine makes its own.
public partial class HullLeaks : Node2D
{
	// How many pixels there can be, and how many leaks that are active at once
	private const int MostPixels = 900;

	// Enemies up to this size only have a third of the leaks
	private const float SmallSize = 45f;

	// How far from the middle a leak can be, as a part of the body
	private const float Spread = 0.36f;

	private static readonly Color[] SmokeColors =
	{
		new(0.75f, 0.78f, 0.82f), new(0.52f, 0.54f, 0.58f), new(0.36f, 0.36f, 0.4f)
	};

	// Above 1, so that they glow a bit
	private static readonly Color SparkColor = new(2f, 1.1f, 0.35f);
	private static readonly Color FireColor = new(1.5f, 0.5f, 0.2f);

	private struct Pixel
	{
		public Vector2 Position;
		public Vector2 Speed;
		public float Size;
		public float Age;
		public float Life;
		public Color Color;
	}

	private readonly List<Pixel> _pixels = new();
	private readonly Run _run;

	public HullLeaks(Run run)
	{
		_run = run;
		ZIndex = 1;
	}

	// Godot creates one of these without arguments when it loads the script
	public HullLeaks()
	{
	}

	public void Clear() => _pixels.Clear();

	// How many leaks a hull has with this part of it left
	public static int CountLeaks(float share, bool isSmall)
	{
		int leaks = share switch
		{
			> 0.6f => 0,
			> 0.4f => 1,
			> 0.2f => 3,
			> 0.1f => 6,
			_ => 9
		};

		return isSmall ? (leaks + 2) / 3 : leaks;
	}

	public override void _Process(double delta)
	{
		if (_run == null)
			return;

		Age((float)delta);

		if (_run.Encounter != null && !_run.IsPaused)
			Leak((float)delta);

		QueueRedraw();
	}

	private void Leak(float delta)
	{
		foreach (Ship ship in _run.Ships)
		{
			if (!ship.IsHidden)
				LeakFrom(ship, ship.OwnerId, ship.BodyShape.GetRect().Size, ship.LinearVelocity, _run.GetHullShare(ship.OwnerId), delta);
		}

		foreach (Enemy enemy in _run.Enemies)
		{
			if (enemy.LeavesWake && enemy.IsAlive)
				LeaveWake(enemy, delta);

			if (enemy.Leaks && enemy.IsAlive && !enemy.IsLostInCloud)
				LeakFrom(enemy, enemy.Id, enemy.BodySize, enemy.Velocity, enemy.Hull / enemy.MaxHull, delta);
		}
	}

	private const float WakePerSecond = 16f;
	private static readonly Color WakeColor = new(0.35f, 0.55f, 0.8f, 0.4f);

	// What betrays somebody that can't be seen
	private void LeaveWake(Enemy enemy, float delta)
	{
		if (GD.Randf() > WakePerSecond * delta || _pixels.Count >= MostPixels)
			return;

		_pixels.Add(new Pixel
		{
			Position = enemy.ToGlobal(new Vector2(
				(float)GD.RandRange(-0.35, 0.35) * enemy.BodySize.X,
				enemy.BodySize.Y * 0.45f
			)),
			Speed = Vector2.FromAngle(GD.Randf() * Mathf.Tau) * 9f,
			Size = 2.6f,
			Life = (float)GD.RandRange(1.2, 2.6),
			Color = WakeColor
		});
	}

	private void LeakFrom(Node2D body, long id, Vector2 size, Vector2 speed, float share, float delta)
	{
		int leaks = CountLeaks(share, Mathf.Max(size.X, size.Y) / 2f < SmallSize);

		if (leaks == 0 || _pixels.Count >= MostPixels)
			return;

		float perSecond = Mathf.Lerp(11f, 4f, Mathf.Min(share / 0.6f, 1f));
		float sparks = share > 0.4f ? 0f : share > 0.2f ? 0.12f : 0.35f;

		if (Settings.HasFewerEffects)
			perSecond /= 2f;

		for (int i = 0; i < leaks; i++)
		{
			if (GD.Randf() > perSecond * delta)
				continue;

			Vector2 place = GetPlace(id, i, size);
			Vector2 away = place.Normalized().Rotated(body.GlobalRotation + (float)GD.RandRange(-0.6, 0.6));
			bool isSpark = GD.Randf() < sparks;
			bool isFire = !isSpark && share <= 0.1f && GD.Randf() < 0.4f;

			_pixels.Add(new Pixel
			{
				Position = body.ToGlobal(place),

				// Some of the speed of the ship stays in what leaves it
				Speed = speed * 0.25f + away * (float)GD.RandRange(10.0, isSpark ? 75.0 : 28.0),
				Size = isSpark ? 2f : (float)GD.RandRange(2.0, 4.2),
				Life = (float)(isSpark ? GD.RandRange(0.2, 0.5) : GD.RandRange(0.7, 1.7)),
				Color = isSpark
					? SparkColor
					: isFire ? FireColor : SmokeColors[GD.Randi() % (uint)SmokeColors.Length]
			});
		}
	}

	// Always the same ones for the same ship, also on the other machines
	private static Vector2 GetPlace(long id, int index, Vector2 size)
	{
		var random = new Random(unchecked((int)(id * 7919 + index * 104729)));
		float angle = random.NextSingle() * Mathf.Tau;
		float distance = 0.45f + 0.55f * random.NextSingle();

		return Vector2.FromAngle(angle) * size * Spread * distance;
	}

	private void Age(float delta)
	{
		for (int i = _pixels.Count - 1; i >= 0; i--)
		{
			Pixel pixel = _pixels[i];

			pixel.Age += delta;
			pixel.Position += pixel.Speed * delta;
			pixel.Speed *= 1f - 0.8f * delta;
			_pixels[i] = pixel;

			if (pixel.Age < pixel.Life)
				continue;

			// The order doesn't matter, so the last one takes its place
			_pixels[i] = _pixels[^1];
			_pixels.RemoveAt(_pixels.Count - 1);
		}
	}

	public override void _Draw()
	{
		foreach (Pixel pixel in _pixels)
		{
			float left = 1f - pixel.Age / pixel.Life;
			var color = new Color(pixel.Color, 0.85f * pixel.Color.A * Mathf.Min(left * 2f, 1f));

			DrawRect(new Rect2(pixel.Position - Vector2.One * pixel.Size / 2f, Vector2.One * pixel.Size), color);
		}
	}
}
