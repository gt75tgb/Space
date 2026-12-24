using Godot;

// The solid part of a directed shield, which enemy shots hit. Everything it
// stops comes off the charge.
public partial class ShieldBarrier : AnimatableBody2D, IDamageable
{
	public ShieldProjector Projector;

	public void TakeDamage(
		float damage,
		DamageKind kind = DamageKind.Normal,
		Attacker attacker = default,
		bool ignoresShields = false)
	{
		float before = Projector.Charge;

		Projector.Charge = Mathf.Max(Projector.Charge - damage, 0f);
		Projector.GetParent<Ship>().Run.CreditBlocked(Projector.OwnerId, before - Projector.Charge);
	}
}
