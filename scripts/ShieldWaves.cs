using System.Collections.Generic;
using Godot;

// The waves that run over a ShieldBubble from where something hit it. Only for the
// eyes, so every machine makes its own.
public partial class ShieldWaves : Node2D
{
	// The same number as in the shader
	private const int Most = 8;

	// How far waves run and how long they can be seen, for weak hits and for strong ones
	private const float ShortWay = 80f;
	private const float LongWay = 300f;
	private const float ShortTime = 0.45f;
	private const float LongTime = 0.95f;

	// From one edge to the other, in parts of the radius
	private const float WholeWay = 2.1f;

	private const float Width = 3.5f;
	private const float NarrowestWidth = 0.02f;
	private const float WidestWidth = 0.1f;

	private const float FaintLight = 0.1f;
	private const float WeakLight = 0.4f;
	private const float StrongLight = 0.8f;

	// Up to the first strength a hit makes a single wave that can hardly be seen, and
	// from the second one on it has all of its light and others that follow it
	private const float SmallUntil = 0.45f;
	private const float BigFrom = 0.85f;

	// A hit that takes this part of the whole shield makes the strongest wave
	private const float StrongHit = 0.25f;

	// Hits this close together, in seconds and in parts of the bubble, share a wave.
	// Otherwise fast guns and beams would cover all of it.
	private const float ShareTime = 0.13f;
	private const float ShareDistance = 0.5f;

	private class Wave
	{
		// 1 is the edge of the bubble
		public Vector2 Place;
		public float Strength;
		public float Age;

		public float Duration => Mathf.Lerp(ShortTime, LongTime, Strength);
	}

	private readonly List<Wave> _waves = new();
	private readonly Vector4[] _shown = new Vector4[Most];
	private readonly Vector2[] _shapes = new Vector2[Most];
	private readonly Vector2 _radius;
	private readonly float _size;
	private readonly ShaderMaterial _material;

	public ShieldWaves(Vector2 radius, Color color)
	{
		_radius = radius;
		_size = (radius.X + radius.Y) / 2f;
		_material = new ShaderMaterial { Shader = Effects.LoadShader("res://weapons/effects/shield_waves.gdshader") };
		_material.SetShaderParameter("radius", radius);
		_material.SetShaderParameter("color", new Vector3(color.R, color.G, color.B));
		Material = _material;
		Visible = false;
	}

	// Godot creates one of these without arguments when it loads the script
	public ShieldWaves()
	{
	}

	// Share is how much of the whole shield the hit takes
	public static float GetStrength(float share) => Mathf.Sqrt(Mathf.Clamp(share / StrongHit, 0f, 1f));

	// From 0 for a small hit to 1 for a big one
	public static float GetBigness(float strength) => Mathf.SmoothStep(SmallUntil, BigFrom, strength);

	public void Add(Vector2 place, float share)
	{
		float strength = GetStrength(share);

		foreach (Wave other in _waves)
		{
			if (other.Age > ShareTime || other.Place.DistanceTo(place) > ShareDistance)
				continue;

			other.Strength = Mathf.Max(other.Strength, strength);
			return;
		}

		// The first one is the oldest
		if (_waves.Count == Most)
			_waves.RemoveAt(0);

		_waves.Add(new Wave { Place = place, Strength = strength });
		Visible = true;
	}

	public override void _Process(double delta)
	{
		if (_waves.Count == 0)
			return;

		foreach (Wave wave in _waves)
			wave.Age += (float)delta;

		_waves.RemoveAll(wave => wave.Age >= wave.Duration);
		Visible = _waves.Count > 0;

		for (int i = 0; i < _waves.Count; i++)
		{
			Wave wave = _waves[i];
			float left = 1f - wave.Age / wave.Duration;
			float way = Mathf.Min(Mathf.Lerp(ShortWay, LongWay, wave.Strength) / _size, WholeWay);

			// Fast at first and then slower and slower
			float front = way * (1f - left * left);
			float bigness = GetBigness(wave.Strength);
			float light = left *
				Mathf.Lerp(FaintLight, Mathf.Lerp(WeakLight, StrongLight, wave.Strength), bigness);

			_shown[i] = new Vector4(wave.Place.X, wave.Place.Y, front, light);
			_shapes[i] = new Vector2(
				Mathf.Clamp(Width * (1f + wave.Strength) / _size, NarrowestWidth, WidestWidth),
				bigness
			);
		}

		_material.SetShaderParameter("count", _waves.Count);
		_material.SetShaderParameter("waves", _shown);
		_material.SetShaderParameter("shapes", _shapes);
	}

	// The shader does the rest
	public override void _Draw()
	{
		DrawRect(new Rect2(-_radius, _radius * 2f), Colors.White);
	}
}
