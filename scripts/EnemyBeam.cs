using Godot;

// A burning line between two enemies. Both kinds of pairs use it. Every machine draws it
// and shows the hits by itself, and only the host does damage.
public static class EnemyBeam
{
	private static readonly Color BeamColor = new(2.6f, 0.9f, 0.5f);
	private static readonly Color CoreColor = new(3f, 2.2f, 1.6f, 0.95f);

	// How much of the length of a ship counts, because it is longer than wide
	private const float ShipPart = 0.55f;

	// Damage is for this tick, and waves is whether shields show the hit now
	public static void Burn(Run run, Vector2 from, Vector2 to, float width, float damage, bool dealsDamage, bool waves, Attacker attacker = default)
	{
		foreach (Ship ship in run.Ships)
		{
			Vector2 closest = Geometry2D.GetClosestPointToSegment(ship.GlobalPosition, from, to);

			if (closest.DistanceTo(ship.GlobalPosition) >= ship.Radius * ShipPart + width)
				continue;

			if (waves)
				ShieldBubble.ShowHit(ship, closest, damage);

			if (dealsDamage)
				ship.TakeDamage(damage, DamageKind.Energy, attacker);
		}
	}

	// Heat goes from 0 to 1 until it burns. From is the middle of who draws it.
	public static void Draw(CanvasItem canvas, Vector2 end, float width, float heat, double time)
	{
		if (heat < 1f)
		{
			canvas.DrawLine(Vector2.Zero, end, new Color(BeamColor, 0.15f + 0.3f * heat), 2f);
			return;
		}

		float flicker = 0.85f + 0.15f * Mathf.Sin((float)time * 37f);

		canvas.DrawLine(Vector2.Zero, end, new Color(BeamColor, 0.12f * flicker), width * 3.5f);
		canvas.DrawLine(Vector2.Zero, end, new Color(BeamColor, 0.4f * flicker), width * 1.3f);
		canvas.DrawLine(Vector2.Zero, end, CoreColor, Mathf.Max(width * 0.28f, 2f));
	}
}
