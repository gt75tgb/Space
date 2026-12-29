using Godot;

// The bolt of the Echo blaster: flies through everything, turns around where it can't get
// any further, and flies back to its ship. It hits on both ways.
public partial class EchoBolt : Bullet, IFromShip
{
	// It follows the ship on its way back, and gives up after this many times the way there
	private const float BackTurn = 5f;
	private const float BackTime = 1.8f;

	// So close to the ship that it is back
	private const float Caught = 40f;

	public Node2D From { get; set; }

	private long _firedBy;
	private bool _isBack;
	private float _wayOut;

	public override void _Ready()
	{
		base._Ready();
		_firedBy = OwnerId;
		_wayOut = Lifetime;
	}

	protected override void Steer(float delta)
	{
		if (!_isBack)
		{
			base.Steer(delta);

			// Turned around by a mirror, it only flies where that has sent it
			if (Lifetime > delta || OwnerId != _firedBy)
				return;

			_isBack = true;
			Lifetime = _wayOut * BackTime;
			GlobalRotation += Mathf.Pi;
			HitAgain();
			return;
		}

		if (OwnerId != _firedBy || !IsInstanceValid(From))
			return;

		if (GlobalPosition.DistanceTo(From.GlobalPosition) < Caught)
		{
			Lifetime = 0f;
			return;
		}

		GlobalRotation = Mathf.RotateToward(
			GlobalRotation,
			GlobalPosition.AngleToPoint(From.GlobalPosition),
			BackTurn * delta
		);
	}
}
