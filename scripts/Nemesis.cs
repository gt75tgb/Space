using System.Collections.Generic;
using System.Linq;
using Godot;

// Fights like an ace. The first time it flees when it is nearly destroyed, and
// comes back later in the run. Then it knows what hurt it the most.
public partial class Nemesis : Phantom
{
	public const string ScenePath = "res://enemies/nemesis.tscn";

	private const float FleeBelow = 0.25f;
	private const float ResistedPart = 0.5f;

	private readonly Dictionary<DamageKind, float> _hurtBy = new();

	// Host only. What it has learned, null the first time.
	public DamageKind? Resists { get; set; }

	private bool _hasFled;

	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
		_hurtBy[kind] = _hurtBy.GetValueOrDefault(kind) + damage;
		base.Hurt(kind == Resists ? damage * ResistedPart : damage, kind, ignoresShields);
	}

	protected override void OnHit()
	{
		if (Resists != null || _hasFled || Hull > MaxHull * FleeBelow)
			return;

		_hasFled = true;
		Run.RememberNemesis(_hurtBy.MaxBy(pair => pair.Value).Key);
		Run.Say("We are not done yet. I will remember this!", true);
		Run.JumpAway(this);
	}
}
