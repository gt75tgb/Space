using Godot;

// One of the utility items on a ship, and when it can be used again.
public class UtilitySlot
{
	// How long the second jump of a teleporter is free, and how long it has to wait, so
	// that holding the key doesn't use it at once
	private const double SecondJumpTime = 3.0;
	private const double SecondJumpPause = 0.5;

	public UtilityData Data { get; }
	public UtilityOption Option { get; }

	// With what its option changes
	public UtilityNumbers Numbers { get; }

	public double CooldownLeft { get; private set; }

	// For items that only work once a fight. Every fight has new slots.
	public bool IsUsedUp { get; private set; }

	public bool IsReady => !IsUsedUp && CooldownLeft <= 0.0;

	// Shorter on some ships
	private readonly float _cooldownFactor;

	// Above 0 while the second jump is free
	private double _secondLeft;

	public UtilitySlot(UtilityData data, UtilityOption option, float cooldownFactor)
	{
		Data = data;
		Option = option;
		Numbers = UtilityUpgrades.GetNumbers(data, option);
		_cooldownFactor = cooldownFactor;
	}

	public bool Has(UtilityKind kind, UtilityOption option) => Data.Kind == kind && Option == option;

	// What it takes when it is used now
	public float PowerCost => _secondLeft > 0.0 ? 0f : Data.PowerCost;

	private double Cooldown => Numbers.Cooldown * _cooldownFactor;

	// How long it has to rest when it is used now, nothing before a free second jump. Not for
	// items that only work once.
	public double NextCooldown => _secondLeft > 0.0 ? 0.0 : Cooldown;

	public void StartCooldown()
	{
		if (Data.IsOncePerFight)
		{
			IsUsedUp = true;
			return;
		}

		if (Has(UtilityKind.Teleport, UtilityOption.First) && _secondLeft <= 0.0)
		{
			_secondLeft = SecondJumpTime;
			CooldownLeft = SecondJumpPause;
			return;
		}

		_secondLeft = 0.0;
		CooldownLeft = Cooldown;
	}

	public void Tick(double delta)
	{
		CooldownLeft = Mathf.Max(CooldownLeft - delta, 0.0);

		if (_secondLeft <= 0.0)
			return;

		_secondLeft -= delta;

		// Nobody wanted the second jump
		if (_secondLeft <= 0.0)
			CooldownLeft = Mathf.Max(Cooldown - SecondJumpTime, 0.0);
	}
}
