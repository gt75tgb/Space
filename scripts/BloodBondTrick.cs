using System.Linq;

// The closest other enemy takes half of its damage, and a thick line shows which one. The
// state is the number of that one, 0 for nobody.
public class BloodBondTrick : Trick
{
	private const float Range = 450f;
	private const float Shared = 0.5f;

	private const double LookInterval = 0.4;

	// Another one has to be this much closer, or it would jump around
	private const float Loyalty = 120f;

	private double _lookIn;

	private Enemy Partner => State == 0 ? null : Run.Enemies.FirstOrDefault(other => other.Id == -State && other.IsAlive);

	// Leaders would lose half of their hull to this
	private bool CanShare(Enemy other)
	{
		return IsMate(other) && !other.IsLeader && other.Stage == 0 && other.Trick is not BloodBondTrick && GetDistance(other) < Range;
	}

	public override void Tick(double delta)
	{
		_lookIn -= delta;

		if (_lookIn > 0.0)
			return;

		_lookIn = LookInterval;

		Enemy closest = Run.Enemies
			.Where(CanShare)
			.MinBy(other => GetDistance(other) - (other.Id == -State ? Loyalty : 0f));

		SetState(closest == null ? 0 : (int)-closest.Id);
	}

	public override float Share(float damage, DamageKind kind, Attacker attacker)
	{
		if (Partner is not { } partner || !CanShare(partner) || partner.IsProtected)
			return damage;

		partner.TakeShare(damage * Shared, kind, attacker);
		return damage * (1f - Shared);
	}

	public override void Draw(EnemyStatus canvas)
	{
		if (Partner is { IsUnseen: false } partner)
		{
			DrawLineTo(canvas, partner, partner.Size, 0.25f, 10f);
			DrawLineTo(canvas, partner, partner.Size, 0.8f, 3f);
		}
	}
}
