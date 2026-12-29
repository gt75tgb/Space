using Godot;

// Fires a beam for as long as the button is held and the ship has power. It starts thin
// and weak. The longer it is on, the stronger it gets, the more power it takes, and the
// slower the weapon turns. The host sends a pulse again and again, and the beam ends when
// there are no more of them.
public partial class GrowingBeamGun : Gun
{
	// How many pulses its scene has per second. With more of them it is stronger.
	public const float NormalRate = 10f;

	// What a ship needs to start one, so that it isn't over at once
	private const float LeastPower = 10f;

	private const float FadeSpeed = 320f;
	private const float Silent = -60f;
	private const float QuietPart = -9f;

	private GrowingBeam _beam;
	private AudioStreamPlayer2D _hum;

	// Host only
	private bool _isFree;
	private bool _isEmpty;

	// On every machine
	public bool IsFiring => _beam.IsOn;

	// From 0 to 1
	public float Strength => _beam.Strength;

	// The same, but goes on up to GrowingBeam.MostGrowth
	public float FullStrength => _beam.Strength * _beam.Growth;

	public override float TurnFactor => _beam.IsOn ? _beam.Turning : 1f;

	// When it was empty, the button has to be let go first. Otherwise it would start again
	// and again with the little power that comes back.
	public override float NeededPower => _isEmpty ? float.MaxValue : _beam.IsOn ? 0.5f : LeastPower;

	public override void _Ready()
	{
		base._Ready();

		_beam = BulletScene.Instantiate<GrowingBeam>();

		// Guns are drawn pointing up
		_beam.Rotation = -Mathf.Pi / 2f;
		GetNode("Muzzle").AddChild(_beam);

		_hum = new AudioStreamPlayer2D
		{
			PanningStrength = FightSounds.Panning,
			Bus = FightSounds.EffectsBus,
			Stream = FightSounds.MakeLoop(FireSound),
			MaxDistance = 2200f,
			VolumeDb = Silent
		};
		AddChild(_hum);
	}

	// Louder and higher with the beam
	public override void _Process(double delta)
	{
		base._Process(delta);

		float wanted = _beam.IsOn
			? FightSounds.GetVolume(OwnerId) + QuietPart * (1f - Strength)
			: Silent;

		_hum.VolumeDb = Mathf.MoveToward(_hum.VolumeDb, wanted, FadeSpeed * (float)delta);
		_hum.PitchScale = 0.8f + 0.55f * Strength;

		if (_beam.IsOn && !_hum.Playing)
			_hum.Play((float)GD.RandRange(0.0, 1.0));
		else if (_hum.Playing && _hum.VolumeDb <= Silent)
			_hum.Stop();
	}

	public override void SeeTrigger(bool isHeld)
	{
		if (!isHeld)
			_isEmpty = false;
	}

	public override bool TryFire(bool triggerHeld, double delta)
	{
		if (!triggerHeld && _beam.IsOn)
		{
			// Only stays when the button was let go, see SeeTrigger
			_isEmpty = true;
			_beam.Stop();
		}

		// An overcharge makes others fire faster, and this one stronger
		_beam.Rate = (float)(delta / GetPhysicsProcessDeltaTime()) * FireRate / NormalRate;
		return base.TryFire(triggerHeld, delta);
	}

	public override float GetStartPower(bool isFree)
	{
		_isFree = isFree;
		return 0f;
	}

	public override float TakePower(double delta)
	{
		return _beam.IsOn && !_isFree ? PowerCost * _beam.PowerPart * (float)delta : 0f;
	}

	public override void SpawnBullet(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance = 0f)
	{
		// Long enough that it doesn't flicker when the next pulse is late
		_beam.Pulse(this, parent, dealsDamage, ShotMask, 2.5 / FireRate);
	}
}
