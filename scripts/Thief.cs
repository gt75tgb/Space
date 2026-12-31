using System.Linq;
using Godot;

// Goes for crates instead of ships and flies away with them. Drops its crate
// when it is destroyed.
public partial class Thief : Enemy
{
	// It only knows how to steal
	public override bool CanBeFlown => false;

	private const float GrabDistance = 45f;
	private const float DragDistance = 55f;

	// Slower with something to carry
	private const float LoadedSpeed = 0.42f;

	// How far outside of the arena it is gone
	private const float EscapeDistance = 90f;

	// It has its own way to leave
	public override bool IsSmall => false;

	private Crate _crate;

	private bool HasCrate => IsInstanceValid(_crate) && _crate.Thief == this;

	protected override void Move(double delta)
	{
		if (HasCrate)
		{
			Escape(delta);
			return;
		}

		Crate closest = Run.Enemies
			.OfType<Crate>()
			.Where(crate => crate.IsFree)
			.MinBy(crate => crate.GlobalPosition.DistanceSquaredTo(GlobalPosition));

		if (closest == null)
		{
			Escape(delta);
			return;
		}

		SpeedFactor = 1f;

		Vector2 way = closest.GlobalPosition - GlobalPosition;
		Fly(way.Normalized() * Speed, delta);
		TurnToward(way, delta);

		if (way.Length() > GrabDistance)
			return;

		_crate = closest;
		_crate.AttachTo(this);
	}

	// Straight to the closest edge
	private void Escape(double delta)
	{
		Vector2 half = Run.Encounter.ArenaSize / 2f;
		Vector2 toSide = half - GlobalPosition.Abs();
		Vector2 way = toSide.X < toSide.Y
			? new Vector2(Mathf.Sign(GlobalPosition.X), 0f)
			: new Vector2(0f, Mathf.Sign(GlobalPosition.Y));

		// Exactly in the middle of the arena
		if (way == Vector2.Zero)
			way = Vector2.Up;

		SpeedFactor = HasCrate ? LoadedSpeed : 1f;
		Fly(way * Speed * SpeedFactor, delta);
		TurnToward(way, delta);

		if (HasCrate)
			_crate.Position = Position - way * (Size + DragDistance);

		if (toSide.X > -EscapeDistance && toSide.Y > -EscapeDistance)
			return;

		if (HasCrate)
			Run.RemoveEnemy(_crate);

		Run.RemoveEnemy(this);
	}
}
