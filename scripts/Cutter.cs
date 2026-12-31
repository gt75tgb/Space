using System.Collections.Generic;
using System.Linq;
using Godot;

// Holds on to the side of a ship and saws through the armor and the hull. The
// shield doesn't help, because it is already inside.
public partial class Cutter : ClingingEnemy
{
	private const float DamagePerSecond = 1.2f;

	// Seconds between two bites, so that not every tick counts as a hit
	private const double BiteTime = 0.5;

	// How far outside of the hull it sits. The blade reaches further than that.
	private const float Reach = 17f;

	// Sparks fly when a ship is this close to it, on every machine
	private const float SparkReach = 24f;

	// Beyond its own edge, and what it does to craft every second
	private const float CraftReach = 14f;
	private const float CraftDamage = 40f;

	private const float DeepestGap = 70f;
	private static readonly Dictionary<Texture2D, Image> _pictures = new();

	private const float SpinSpeed = 9f;
	private const float CuttingSpin = 22f;

	private double _biteIn = BiteTime;
	private Node2D _blade;
	private CpuParticles2D _sparks;

	public override void _Ready()
	{
		base._Ready();
		_blade = GetNode<Node2D>("Blade");
		_sparks = GetNode<CpuParticles2D>("Sparks");
	}

	public override void _Process(double delta)
	{
		bool isCutting = IsAlive && Run.Ships.Any(ship =>
			ship.BodyShape.GetRect().Grow(SparkReach).HasPoint(ship.ToLocal(GlobalPosition)));

		_sparks.Emitting = isCutting;
		_blade.Rotation += (isCutting ? CuttingSpin : SpinSpeed) * (float)delta;
	}

	// It also saws through craft that get too close
	protected override void Move(double delta)
	{
		base.Move(delta);
		Run.Wings.FindOwnCraft(GlobalPosition, Size + CraftReach)?.TakeDamage(CraftDamage * (float)delta);
	}

	// The closest side of the hull. Not the corners, because it would saw into
	// nothing there.
	protected override Vector2? PickPlace(Ship ship)
	{
		Vector2 half = ship.BodyShape.GetRect().Size / 2f;
		Vector2 place = ship.ToLocal(GlobalPosition);
		Vector2 part = place / half;

		place = Mathf.Abs(part.X) > Mathf.Abs(part.Y)
			? new Vector2(Mathf.Sign(place.X) * (half.X + Reach), Mathf.Clamp(place.Y, -half.Y * 0.6f, half.Y * 0.6f))
			: new Vector2(Mathf.Clamp(place.X, -half.X * 0.4f, half.X * 0.4f), Mathf.Sign(place.Y) * (half.Y + Reach));

		Vector2 inward = Mathf.Abs(part.X) > Mathf.Abs(part.Y)
			? new Vector2(-Mathf.Sign(place.X), 0f)
			: new Vector2(0f, -Mathf.Sign(place.Y));

		return ship.ToGlobal(place + inward * FindGap(ship, place + inward * Reach, inward));
	}

	// Most ships are narrower in some places than the box that collides. Returns how
	// far it is from there to the first pixel of the hull.
	private static float FindGap(Ship ship, Vector2 edge, Vector2 inward)
	{
		var sprite = ship.GetNode<Sprite2D>("Sprite2D");

		if (!_pictures.TryGetValue(sprite.Texture, out Image picture))
			_pictures[sprite.Texture] = picture = VisualStyle.GetImage(sprite.Texture);

		for (float gap = 0f; gap < DeepestGap; gap += 2f)
		{
			Vector2 pixel = sprite.ToLocal(ship.ToGlobal(edge + inward * gap)) + picture.GetSize() / 2;

			if (new Rect2(Vector2.Zero, picture.GetSize()).HasPoint(pixel) &&
				picture.GetPixelv((Vector2I)pixel).A > 0.5f)
			{
				return gap;
			}
		}

		return 0f;
	}

	protected override bool Cling(double delta)
	{
		_biteIn -= delta;

		if (_biteIn > 0.0)
			return true;

		_biteIn += BiteTime;
		Host.TakeDamage(DamagePerSecond * (float)BiteTime, attacker: AsAttacker, ignoresShields: true);
		return true;
	}
}
