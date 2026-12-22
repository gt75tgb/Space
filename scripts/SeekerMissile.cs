using System.Linq;
using Godot;

// A small missile that flies to the biggest enemy it finds.
public partial class SeekerMissile : Bullet
{
	private const float LookInterval = 0.3f;
	private const float LaunchTime = 0.25f;

	[Export]
	public float SeekTurn = 2.6f;

	[Export]
	public float SeekRange = 900f;

	private Node2D _target;
	private float _age;
	private float _lookIn;

	protected override void Steer(float delta)
	{
		_age += delta;
		_lookIn -= delta;

		if (_age < LaunchTime)
			return;

		if (_lookIn <= 0f && !IsInstanceValid(_target))
		{
			_lookIn = LookInterval;

			// The same one on every machine
			_target = Nearby.Find(this, GlobalPosition, SeekRange, Layers.Enemies)
				.OfType<Enemy>()
				.Where(enemy =>
					enemy.IsAlive &&
					!enemy.IsObstacle &&
					!enemy.IsProtected &&
					enemy is not Missile and not Mine)
				.OrderByDescending(enemy => enemy.Size)
				.ThenByDescending(enemy => enemy.Id)
				.FirstOrDefault();
		}

		if (!IsInstanceValid(_target))
			return;

		float wanted = GlobalPosition.AngleToPoint(_target.GlobalPosition);

		GlobalRotation = Mathf.RotateToward(GlobalRotation, wanted, SeekTurn * delta);
	}
}
