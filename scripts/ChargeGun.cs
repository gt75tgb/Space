using Godot;

// Grows a ball of plasma in front of its barrel for as long as the button is held, and
// fires what is in it when the button is let go. The longer it grows, the more power it
// takes. How much is in the ball is the shot that everyone gets, see ChargedBall.
public partial class ChargeGun : Gun
{
	// Seconds until the ball is full
	[Export]
	public float ChargeTime = 4f;

	// Seconds after a shot until the next ball can start
	[Export]
	public float RestTime = 1f;

	// Goes on while it charges
	[Export]
	public AudioStream ChargeSound;

	// Instead of the normal one, for balls without lightning
	[Export]
	public AudioStream WeakSound;

	// The power it takes at the beginning, as a part of the average. At the end it is as
	// much above the average as it is below it now. Keeping a full ball takes this too.
	private const float StartRate = 0.4f;

	// What a ship needs to start a ball, and to let it grow
	private const float LeastPower = 5f;
	private const float GrowingPower = 0.5f;

	// In what is sent to clients
	private const float StateSteps = 100f;

	// How fast the picture follows, because clients only hear about it now and then
	private const float GrowSpeed = 1f;
	private const float ShrinkSpeed = 5f;

	private const float FadeSpeed = 200f;
	private const float Silent = -60f;
	private const float QuietPart = -10f;

	private Sprite2D _ball;
	private Crackle _crackle;
	private AudioStreamPlayer2D _hum;
	private AudioStream _strongSound;

	// How long it has grown, from 0 to 1, and what of that can be seen
	private float _charge;
	private float _shown;

	// Host only
	private bool _isHeld;
	private double _restLeft;
	private float _owedPower;
	private float _fired;

	// From 0 to 1. Grows faster and faster, like the power that goes into it.
	public float Energy => GetEnergy(_charge);

	public override bool CanBeLinked => false;

	public bool IsCharging => _charge > 0f;

	private static float GetEnergy(float charge) =>
		StartRate * charge + (1f - StartRate) * charge * charge;

	// Whatever makes other weapons fire faster makes this one charge faster
	private float Speed => FireRate * (ChargeTime + RestTime);

	public override void _Ready()
	{
		base._Ready();

		_ball = GetNode<Sprite2D>("Muzzle/Ball");
		_crackle = GetNode<Crackle>("Muzzle/Ball/Crackle");
		_ball.Visible = false;
		_strongSound = FireSound;

		_hum = new AudioStreamPlayer2D
		{
			PanningStrength = FightSounds.Panning,
			Bus = FightSounds.EffectsBus,
			Stream = FightSounds.MakeLoop(ChargeSound),
			MaxDistance = 2200f,
			VolumeDb = Silent
		};
		AddChild(_hum);
	}

	public override void _Process(double delta)
	{
		base._Process(delta);

		_shown = Mathf.MoveToward(_shown, _charge, (_charge > _shown ? GrowSpeed : ShrinkSpeed) * (float)delta);
		ShowBall(GetEnergy(_shown));
		Hum((float)delta);
	}

	private void ShowBall(float energy)
	{
		_ball.Visible = _shown > 0f;

		if (!_ball.Visible)
			return;

		float size = ChargedBall.GetSize(energy);

		// It touches the barrel, however big it is
		_ball.Scale = Vector2.One * size;
		_ball.Position = Vector2.Up * _ball.Texture.GetHeight() * size / 2f;
		_crackle.Visible = energy >= ChargedBall.LightningEnergy;
	}

	// Louder and higher with the ball
	private void Hum(float delta)
	{
		float wanted = IsCharging ? FightSounds.GetVolume(OwnerId) + QuietPart * (1f - Energy) : Silent;

		_hum.VolumeDb = Mathf.MoveToward(_hum.VolumeDb, wanted, FadeSpeed * delta);
		_hum.PitchScale = 0.6f + 0.9f * GetEnergy(_shown);

		if (IsCharging && !_hum.Playing)
			_hum.Play((float)GD.RandRange(0.0, 1.0));
		else if (_hum.Playing && _hum.VolumeDb <= Silent)
			_hum.Stop();
	}

	public override int State
	{
		get => Mathf.CeilToInt(_charge * StateSteps);
		set => _charge = value / StateSteps;
	}

	// A full ball stays without any power
	public override float NeededPower => !IsCharging ? LeastPower : _charge < 1f ? GrowingPower : 0f;

	// It has paid for the ball while that was growing
	public override float GetStartPower(bool isFree) => 0f;

	public override float TakePower(double delta)
	{
		float owed = _owedPower;

		_owedPower = 0f;
		return owed;
	}

	// Without power it isn't told to fire any more, but the ball only leaves when the button
	// is let go
	public override void SeeTrigger(bool isHeld) => _isHeld = isHeld;

	public override bool TryFire(bool triggerHeld, double delta)
	{
		delta *= Speed;
		_restLeft -= delta;

		if (_isHeld)
		{
			if (triggerHeld && _restLeft <= 0.0)
				Grow((float)delta);

			return false;
		}

		if (!IsCharging)
			return false;

		_fired = Energy;
		_charge = 0f;
		_restLeft = RestTime;
		return true;
	}

	private void Grow(float delta)
	{
		if (_charge >= 1f)
		{
			_owedPower = PowerCost * StartRate / ChargeTime * delta;
			return;
		}

		float before = Energy;

		_charge = Mathf.Min(_charge + delta / ChargeTime, 1f);
		_owedPower = PowerCost * (Energy - before);
	}

	public override float GetShotValue(float distance) => _fired;

	// Distance is how much energy is in the ball
	public override void SpawnBullet(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance = 0f)
	{
		_shown = 0f;
		FireSound = distance >= ChargedBall.LightningEnergy ? _strongSound : WeakSound;
		base.SpawnBullet(parent, position, rotation, dealsDamage, distance);
		CooldownLeft = RestTime / Speed;
	}
}
