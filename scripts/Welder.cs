using System.Linq;
using Godot;

// Repairs the armor and then the hull of other enemies with a beam. Every
// machine works out by itself who that is, so nothing is sent for the beam.
public partial class Welder : Enemy
{
	private const float BeamRange = 360f;
	private const float MendPerSecond = 9f;
	private const float FollowDistance = 170f;

	// Above 1, so that it glows
	private static readonly Color BeamColor = new(1f, 1.8f, 0.5f);

	protected override void Move(double delta)
	{
		if (Target == null)
			return;

		FindPatient()?.Mend(MendPerSecond * (float)delta);

		// To whoever needs it the most, and behind them
		Enemy next = Run.Enemies
			.Where(CanHelp)
			.OrderByDescending(enemy => enemy.IsDamaged)
			.ThenBy(enemy => GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition))
			.FirstOrDefault();

		Vector2 center = next?.GlobalPosition ?? GlobalPosition;
		Vector2 away = (center - Target.GlobalPosition).Normalized();
		float distance = next == null ? 400f : next.Size + FollowDistance;

		FlyToward(Run.Encounter.KeepInside(center + away * distance), delta);
		TurnToward(center - GlobalPosition, delta);
	}

	private bool CanHelp(Enemy enemy)
	{
		return enemy != this && enemy.Counts && enemy.IsAlive && enemy is not Welder;
	}

	private Enemy FindPatient()
	{
		return Run.Enemies
			.Where(enemy =>
				CanHelp(enemy) &&
				enemy.IsDamaged &&
				GlobalPosition.DistanceTo(enemy.GlobalPosition) < BeamRange + enemy.Size)
			.MinBy(enemy => GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition));
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (!IsAlive || FindPatient() is not { } patient)
			return;

		Vector2 end = ToLocal(patient.GlobalPosition);

		DrawLine(Vector2.Zero, end, new Color(BeamColor, 0.25f), 12f);
		DrawLine(Vector2.Zero, end, BeamColor, 3f);
	}
}
