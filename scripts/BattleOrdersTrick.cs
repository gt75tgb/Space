using System.Linq;

// Others close to it fire faster, and thin lines show which ones.
public class BattleOrdersTrick : Trick
{
	private const float Range = 500f;
	private const float Speed = 1.25f;

	// A bit longer than a tick, so that there is no gap
	private const double Holds = 0.2;

	public override void Tick(double delta)
	{
		foreach (Enemy other in Run.Enemies.Where(IsLed))
			other.FireFaster(Speed, Holds);
	}

	public override void Draw(EnemyStatus canvas)
	{
		foreach (Enemy other in Run.Enemies.Where(other => IsLed(other) && !other.IsUnseen))
			DrawLineTo(canvas, other, other.Size, 0.4f, 1.5f);
	}

	private bool IsLed(Enemy other) => IsMate(other) && GetDistance(other) < Range;
}
