using Godot;

// Moves the camera a few pixels when a big weapon of this player fires, and when
// something big explodes close by. Every machine does it by itself, and every Seat has one.
public class CameraShake
{
	// In pixels of the screen
	private const float Most = 10f;
	private const float BlastStrength = 6f;

	// How fast it is over. After a quarter of a second hardly anything is left.
	private const float Fade = 12f;

	// Smaller explosions come from weapons that fire all the time
	private const float SmallestBlast = 90f;
	private const float BigBlast = 240f;

	// How far away one can still be felt, besides its own size
	private const float Reach = 900f;

	// Seconds that a controller shakes, which has a switch of its own
	private const float KickTime = 0.12f;
	private const float BlastTime = 0.3f;

	private Vector2 _push;
	private float _shake;
	private Vector2 _center;

	// For everybody here, who can be at different places
	public static void AddBlast(Vector2 place, float radius)
	{
		if (radius < SmallestBlast)
			return;

		foreach (Seat seat in Seats.All)
			seat.Shake.Feel(seat, place, radius);
	}

	public void Kick(Seat seat, Vector2 push)
	{
		seat.Pad.Rumble(push.Length() / Most, KickTime);

		if (Settings.HasCameraShake)
			_push = (_push + push).LimitLength(Most);
	}

	private void Feel(Seat seat, Vector2 place, float radius)
	{
		float closeness = 1f - place.DistanceTo(_center) / (Reach + radius * 2f);
		float strength = BlastStrength * Mathf.Min(radius / BigBlast, 1.6f) * closeness;

		seat.Pad.Rumble(strength / Most, BlastTime);

		if (!Settings.HasCameraShake)
			return;

		// Never adds up, or a fight with many explosions would never stand still
		_shake = Mathf.Max(_shake, strength);
	}

	// Called every frame. Center is what the camera looks at.
	public Vector2 Next(Vector2 center, double delta)
	{
		float left = Mathf.Exp(-Fade * (float)delta);

		_center = center;
		_push *= left;
		_shake *= left;

		if (_shake < 0.1f)
			_shake = 0f;

		return _push + Vector2.FromAngle(GD.Randf() * Mathf.Tau) * _shake;
	}

	public void Stop()
	{
		_push = Vector2.Zero;
		_shake = 0f;
	}
}
