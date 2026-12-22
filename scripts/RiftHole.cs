using System.Linq;
using Godot;

// A tiny black hole that grows for a second and then explodes. It pulls enemies and
// their shots toward it, from nothing at first to a little at the end. That is mostly for
// the feeling, so it hardly changes where anything is. Never pulls the party.
public partial class RiftHole : Node2D
{
	private const float GrowTime = 1f;

	private const float FirstRadius = 1f;
	private const float LastRadius = 5.5f;

	// How far something with a mass of 1 is moved over the whole time, and what the
	// lightest things are moved at the most
	private const float PullPerMass = 1.8f;
	private const float MostPull = 30f;

	// How much weaker it is at the edge
	private const float EdgePart = 0.5f;

	private static readonly Color HoleColor = new(0.02f, 0f, 0.05f);
	private static readonly Color RimColor = new(0.62f, 0.32f, 1.7f);

	private readonly Explosion _explosion;
	private readonly bool _pulls;

	private float _age;

	// Explosion is what comes at the end. Pulls is false for one that was sent back.
	public RiftHole(Explosion explosion, bool pulls)
	{
		_explosion = explosion;
		_pulls = pulls;
		Position = explosion.Position;
		ZIndex = 1;
	}

	// Godot creates one of these without arguments when it loads the script
	public RiftHole()
	{
	}

	public override void _Ready()
	{
		FightSounds.Play(FightSound.Rift, GlobalPosition);
	}

	public override void _PhysicsProcess(double delta)
	{
		_age += (float)delta;
		QueueRedraw();

		if (_age >= GrowTime)
		{
			GetParent().AddChild(_explosion);
			QueueFree();
			return;
		}

		if (_pulls)
			Pull((float)delta);
	}

	private void Pull(float delta)
	{
		// Its sum over the whole time is 1
		float part = 2f * _age / GrowTime * delta / GrowTime;

		// Every machine moves the shots that it draws, and only the host moves enemies
		foreach (Bullet shot in GetParent().GetChildren().OfType<Bullet>().Where(shot => shot.OwnerId == 0))
			shot.GlobalPosition += GetPull(shot) * part;

		if (!_explosion.DealsDamage)
			return;

		foreach (Enemy enemy in Nearby.Find(this, GlobalPosition, _explosion.Radius, Layers.Enemies).OfType<Enemy>())
			enemy.Drag(GetPull(enemy) * part);
	}

	private Vector2 GetPull(Node2D body)
	{
		Vector2 way = GlobalPosition - body.GlobalPosition;
		float distance = way.Length();
		float reach = _explosion.Radius;

		// The middle of something big can be outside, even when its edge is not
		if (distance < 1f || (body is Bullet && distance > reach))
			return Vector2.Zero;

		float most = Mathf.Min(PullPerMass / GameData.GetMass(body), MostPull);
		float strength = Mathf.Lerp(1f, EdgePart, Mathf.Min(distance / reach, 1f));

		return way.Normalized() * Mathf.Min(most * strength, distance);
	}

	public override void _Draw()
	{
		float radius = Mathf.Lerp(FirstRadius, LastRadius, Mathf.Min(_age / GrowTime, 1f));

		DrawCircle(Vector2.Zero, radius, RimColor);
		DrawCircle(Vector2.Zero, radius * 0.72f, HoleColor);
	}

	// The fight is over before it could explode
	public override void _Notification(int what)
	{
		if (what == NotificationPredelete && IsInstanceValid(_explosion) && !_explosion.IsInsideTree())
			_explosion.Free();
	}
}
