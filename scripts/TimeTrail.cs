using System.Collections.Generic;
using Godot;

// What only the Relic can do: it goes back to where it was four seconds ago, and gets back
// what it has lost since then. Every machine writes down where the ship was, for the outline,
// but only what the host has written down about its hull counts.
public class TimeTrail
{
	public readonly record struct Moment(
		Vector2 Position,
		float Rotation,
		Vector2 Velocity,
		float Hull,
		int Armor,
		float Shield,
		bool IsShieldUp);

	// How far back, and what it costs
	private const double Back = 4.0;
	public const float PowerCost = 40f;
	private const double Pause = 45.0;
	private const double FirstPause = 15.0;

	private const double Interval = 0.1;

	private readonly Queue<Moment> _moments = new();
	private double _nextIn;

	public double CooldownLeft { get; private set; } = FirstPause;
	public bool IsReady => CooldownLeft <= 0.0;

	// From 0 right after it was used to 1
	public float Progress => 1f - Mathf.Clamp((float)(CooldownLeft / Pause), 0f, 1f);

	// Null before the fight has begun. In its first seconds it is where the ship has started.
	public Moment? Oldest => _moments.Count > 0 ? _moments.Peek() : null;

	// A jammer only stops the cooldown
	public void Tick(Ship ship, float hull, int armor, double delta)
	{
		if (!ship.IsJammed)
			CooldownLeft -= delta;

		_nextIn -= delta;

		if (_nextIn > 0.0)
			return;

		_nextIn += Interval;
		_moments.Enqueue(new Moment(
			ship.Position,
			ship.Rotation,
			ship.LinearVelocity,
			hull,
			armor,
			ship.Shield?.Current ?? 0f,
			ship.Shield?.IsUp == true
		));

		while (_moments.Count > Back / Interval)
			_moments.Dequeue();
	}

	// It can't go back twice as far
	public void Use()
	{
		CooldownLeft = Pause;
		_moments.Clear();
		_nextIn = 0.0;
	}
}
