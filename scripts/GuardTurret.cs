using System.Linq;
using Godot;

// A point defence on a bigger ship. Shoots down missiles and craft of the players, and
// never fires at ships. Every machine does that by itself with what it shows, so nothing
// is sent, and only the host hurts craft.
public partial class GuardTurret : CruiserPart
{
	private const float Reach = 330f;
	private const double ShotPause = 1.6;
	private const double BeamTime = 0.14;
	private const float CraftDamage = 2.5f;

	// Radians per second
	private const float SpriteTurn = 9f;

	// Above 1, so that it glows
	private static readonly Color BeamColor = new(0.6f, 1.4f, 2.6f);

	private Sprite2D _sprite;
	private double _shotIn;
	private double _beamLeft;
	private Vector2 _beamTo;

	public override void _Ready()
	{
		base._Ready();
		_sprite = GetNode<Sprite2D>("Sprite2D");

		// So that they don't all fire at once
		_shotIn = ShotPause * Mathf.PosMod(Id, 4) / 4.0;
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);

		_shotIn -= delta;

		if (_beamLeft > 0.0)
		{
			_beamLeft -= delta;
			QueueRedraw();
		}

		Aim(delta);

		if (_shotIn > 0.0 || !IsAlive || IsStunned || Run.IsPaused)
			return;

		if (FindMissile() is { } missile)
		{
			Fire(missile.GlobalPosition);
			missile.ShootDown();
		}
		else if (Run.Wings.FindOwnCraft(GlobalPosition, Reach) is { } craft)
		{
			Fire(craft.GlobalPosition);

			if (Multiplayer.IsServer())
				craft.TakeDamage(CraftDamage);
		}
	}

	private Bullet FindMissile()
	{
		return Run.Shots
			.Where(shot => shot.CanBeShotDown && shot.GlobalPosition.DistanceTo(GlobalPosition) < Reach)
			.MinBy(shot => shot.GlobalPosition.DistanceSquaredTo(GlobalPosition));
	}

	private void Fire(Vector2 place)
	{
		_shotIn = ShotPause;
		_beamLeft = BeamTime;
		_beamTo = place;
	}

	// To where it has fired last, and back ahead after a while
	private void Aim(double delta)
	{
		float wanted = _shotIn > 0.0 && _beamTo != Vector2.Zero
			? ToLocal(_beamTo).Angle() + Mathf.Pi / 2f
			: 0f;

		_sprite.Rotation = Mathf.RotateToward(_sprite.Rotation, wanted, SpriteTurn * (float)delta);
	}

	public override void _Draw()
	{
		if (_beamLeft <= 0.0)
			return;

		Vector2 end = ToLocal(_beamTo);

		DrawLine(Vector2.Zero, end, new Color(BeamColor, 0.3f), 7f);
		DrawLine(Vector2.Zero, end, BeamColor, 2f);
	}
}
