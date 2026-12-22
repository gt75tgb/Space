using Godot;

// Particles that cover a target for a while, such as frost. Every machine adds
// its own, so nothing is sent for them.
public partial class ClingingEffect : CpuParticles2D
{
	// How long new particles keep appearing
	[Export]
	public double Duration = 0.5;

	private double _timeLeft;

	// When the target already has this effect, its time starts over.
	// Duration is in seconds, and 0 means the normal one.
	public static ClingingEffect AddTo(Node2D target, PackedScene scene, double duration = 0.0)
	{
		string name = scene.GetState().GetNodeName(0);
		var effect = target.GetNodeOrNull<ClingingEffect>(name);

		if (effect == null)
		{
			effect = scene.Instantiate<ClingingEffect>();
			effect.Cover(target);
			target.AddChild(effect);
		}

		effect._timeLeft = duration > 0.0 ? duration : effect.Duration;
		effect.Emitting = true;
		return effect;
	}

	private void Cover(Node2D target)
	{
		var collision = target.GetNodeOrNull<CollisionShape2D>("CollisionShape2D");

		if (collision?.Shape == null)
			return;

		EmissionShape = EmissionShapeEnum.Rectangle;
		EmissionRectExtents = collision.Shape.GetRect().Size / 2f;
	}

	public override void _Process(double delta)
	{
		_timeLeft -= delta;

		if (_timeLeft > 0.0)
			return;

		Emitting = false;

		// Let the last particles fade out
		if (_timeLeft < -Lifetime)
			QueueFree();
	}
}
