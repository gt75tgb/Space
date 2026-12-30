using Godot;

// Gets stronger with every enemy that is destroyed close to it, up to three times. The state
// is how many those were.
public class AvengerTrick : Trick
{
	private const float Range = 600f;
	private const int Most = 3;

	// Each time, as a part of its hull and of its normal damage
	private const float Healed = 0.12f;
	private const float MoreDamage = 0.1f;

	public override void OnLoss(Enemy other)
	{
		if (State >= Most || GetDistance(other) > Range)
			return;

		foreach (GunMountScript mount in Enemy.Mounts)
		{
			if (mount.Gun != null)
				mount.Gun.DamageFactor *= (1f + MoreDamage * (State + 1)) / (1f + MoreDamage * State);
		}

		Enemy.Mend(Enemy.MaxHull * Healed);
		SetState(State + 1);
	}

	// A small wedge for each
	public override void Draw(EnemyStatus canvas)
	{
		for (int i = 0; i < Most; i++)
		{
			Vector2 away = Vector2.Down.Rotated((i - 1) * 0.5f);
			Vector2 side = away.Orthogonal() * 6f;
			Vector2 tip = away * (Enemy.Size * 1.15f + 6f);
			var wedge = new[] { tip, tip + away * 11f + side, tip + away * 11f - side };

			canvas.DrawColoredPolygon(wedge, new Color(SignColor, i < State ? 0.95f : 0.18f));
		}
	}
}
