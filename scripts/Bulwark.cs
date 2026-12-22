using Godot;

// A slow tank behind a thick plate. Shots from the front only hit the plate,
// and its armor is the plate. Everything that gets past it hits the hull.
public partial class Bulwark : ApproachingEnemy
{
	// A welder has to repair this much of a broken plate before it holds again
	private const float ReturnsAt = 0.35f;

	[Export]
	public Texture2D PlateTexture;

	[Export]
	public float PlateScale = 0.75f;

	// How far in front of its hull the plate is, before it is scaled
	[Export]
	public float PlateGap = 14f;

	private BulwarkPlate _plate;

	// Worked out on every machine from the armor
	private bool _isPlateUp = true;

	public override void _Ready()
	{
		base._Ready();

		_plate = new BulwarkPlate { Bulwark = this };
		_plate.Setup(PlateTexture, PlateScale, -Size - PlateGap * PlateScale);
		AddChild(_plate);
	}

	public override void _Process(double delta)
	{
		if (Armor <= 0f)
			_isPlateUp = false;
		else if (Armor >= MaxArmor * ReturnsAt)
			_isPlateUp = true;

		_plate.SetRaised(_isPlateUp);
	}

	// From the side or from behind
	protected override void Hurt(float damage, DamageKind kind, bool ignoresShields)
	{
		if (!CanBeHurt)
			return;

		if (Shield != null && !ignoresShields)
			damage = Shield.Absorb(damage, kind);

		HurtHull(damage, kind);
	}

	public void HitPlate(float damage, DamageKind kind, Attacker attacker)
	{
		if (!CanBeHurt)
			return;

		float before = Armor;

		HurtArmor(damage, kind);
		Run.CreditDamage(attacker, this, before - Armor);
	}
}
