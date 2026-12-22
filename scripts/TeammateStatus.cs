using Godot;

// The hull, armor and shield of a teammate above their ship, with the same bars
// that enemies have. Doesn't turn with the ship.
public partial class TeammateStatus : Node2D
{
	private readonly Ship _ship;
	private float _hull = 1f;
	private float _armor;

	public TeammateStatus(Ship ship)
	{
		_ship = ship;
		ZIndex = 1;
	}

	// Godot creates one of these without arguments when it loads the script
	public TeammateStatus()
	{
	}

	// As parts of the maximum
	public void Show(float hull, float armor)
	{
		_hull = hull;
		_armor = armor;
	}

	public override void _Process(double delta)
	{
		GlobalRotation = 0f;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_ship == null)
			return;

		ShieldCharge shield = _ship.Shield;

		// Full bars would only be in the way. Ships often have little or no
		// armor, so that alone doesn't count as damage.
		if (_hull >= 1f && (shield == null || shield.Current >= shield.Max))
			return;

		int row = 0;

		LifeBars.Draw(this, _ship.Radius, row++, _hull, LifeBars.Hull);

		if (_armor > 0f)
			LifeBars.Draw(this, _ship.Radius, row++, _armor, LifeBars.Armor);

		if (shield != null)
			LifeBars.Draw(this, _ship.Radius, row, shield.Current / shield.Max, LifeBars.Shield);
	}
}
