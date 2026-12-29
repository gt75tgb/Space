using Godot;

// A gun with one steady beam instead of bullets. The fire rate is how many
// times per second the beam works on what it touches.
public partial class BeamGun : Gun
{
	// How fast it starts and stops, in decibels per second
	private const float FadeSpeed = 320f;
	private const float Silent = -60f;

	private Beam _beam;
	private AudioStreamPlayer2D _hum;
	private double _humLeft;

	public override void _Ready()
	{
		base._Ready();

		_beam = BulletScene.Instantiate<Beam>();

		// Guns are drawn pointing up
		_beam.Rotation = -Mathf.Pi / 2;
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

	public override void _Process(double delta)
	{
		base._Process(delta);
		_humLeft -= delta;

		float wanted = _humLeft > 0.0 ? FightSounds.GetVolume(OwnerId) : Silent;

		_hum.VolumeDb = Mathf.MoveToward(_hum.VolumeDb, wanted, FadeSpeed * (float)delta);

		if (_humLeft > 0.0 && !_hum.Playing)
			_hum.Play((float)GD.RandRange(0.0, 1.0));
		else if (_hum.Playing && _hum.VolumeDb <= Silent)
			_hum.Stop();
	}

	public override void SpawnBullet(
		Node parent,
		Vector2 position,
		float rotation,
		bool dealsDamage,
		float distance = 0f)
	{
		// Long enough that it doesn't flicker when the next pulse is late
		_humLeft = 2.0 / FireRate;
		_beam.Pulse(
			dealsDamage,
			2.0 / FireRate,
			ShotMask,
			DamageFactor,
			Kind,
			new Attacker(OwnerId, ItemId),
			Upgrades,
			ReachFactor
		);
	}
}
