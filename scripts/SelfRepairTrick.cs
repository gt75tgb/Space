using Godot;

// Repairs itself when nothing has hit it for a while. The state is 1 while it does.
public class SelfRepairTrick : Trick
{
	private const double Pause = 2.0;

	// Of its hull and armor, every second
	private const float Speed = 0.04f;

	private const int Sparks = 6;

	private double _sinceHit;

	public override void OnHurt(float damage, DamageKind kind, Attacker attacker)
	{
		_sinceHit = 0.0;
		SetState(0);
	}

	public override void Tick(double delta)
	{
		_sinceHit += delta;

		if (_sinceHit < Pause || !Enemy.IsDamaged)
		{
			SetState(0);
			return;
		}

		SetState(1);
		Enemy.Mend((Enemy.MaxHull + Enemy.MaxArmor) * Speed * (float)delta);
	}

	// Small crosses that rise from it
	public override void Draw(EnemyStatus canvas)
	{
		if (State == 0)
			return;

		for (int i = 0; i < Sparks; i++)
		{
			float age = Mathf.PosMod((float)Run.Time * 0.8f + i / (float)Sparks, 1f);
			var place = new Vector2(Mathf.Sin(i * 2.4f) * Enemy.Size * 0.8f, Enemy.Size * (0.7f - 1.5f * age));
			var color = new Color(SignColor, 0.9f * Mathf.Sin(age * Mathf.Pi));

			canvas.DrawLine(place + Vector2.Left * 5f, place + Vector2.Right * 5f, color, 2.5f);
			canvas.DrawLine(place + Vector2.Up * 5f, place + Vector2.Down * 5f, color, 2.5f);
		}
	}
}
