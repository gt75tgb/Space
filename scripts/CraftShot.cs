using Godot;

// What a fighter or a bomber fires: a few short tracers, two tiny missiles, or a thin
// laser that stays on for a moment. Only for the eyes, because the host has already
// decided what it hits.
public partial class CraftShot : Node2D
{
	private const float TracerSpeed = 950f;
	private const double TracerTime = 0.22;
	private const float MissileSpeed = 430f;
	private const double MissileTime = 0.45;

	// Like the Laser of the ships it gets wider, and ends at what it hits
	private const double LaserTime = 0.45;
	private const float LaserRange = 260f;
	private const float LaserWidth = 3f;
	private const float NoseLength = 8f;
	private const float LaserVolume = -9f;

	// Above 1, so that they glow
	private static readonly Color OwnColor = new(1f, 2.1f, 1.3f);
	private static readonly Color EnemyColor = new(2.4f, 0.8f, 0.45f);
	private static readonly Color SmokeColor = new(0.7f, 0.7f, 0.75f, 0.35f);

	private static readonly Color LaserColor = new(1.9f, 0.12f, 0.08f);

	private static AudioStream _tracerSound;
	private static AudioStream _missileSound;

	// Only with a laser, because that moves with the craft
	private readonly WingCraft _laserCraft;
	private float _laserLength;

	private readonly bool _isBomber;
	private readonly Color _color;
	private readonly long _ownerId;
	private double _age;

	public CraftShot(WingCraft craft)
	{
		_isBomber = craft.IsBomber;
		_color = craft.IsOwn ? OwnColor : EnemyColor;
		_ownerId = craft.OwnerId;
		_laserCraft = craft.HasLaser ? craft : null;
		Position = craft.Position;
		Rotation = craft.Rotation;
	}

	// Godot creates one of these without arguments when it loads the script
	public CraftShot()
	{
	}

	public override void _Ready()
	{
		if (_laserCraft != null)
		{
			var hum = new AudioStreamPlayer2D
			{
				PanningStrength = FightSounds.Panning,
				Bus = FightSounds.EffectsBus,
				Stream = GD.Load<AudioStream>("res://audio/fight/beam_laser.wav"),
				MaxDistance = 2200f,
				PitchScale = 1.5f,
				VolumeDb = FightSounds.GetVolume(_ownerId) + LaserVolume
			};

			AddChild(hum);
			hum.Play((float)GD.RandRange(0.0, 1.0));
			return;
		}

		_tracerSound ??= GD.Load<AudioStream>("res://audio/fight/gun_point_defense.wav");
		_missileSound ??= GD.Load<AudioStream>("res://audio/fight/gun_micro_missile.wav");
		FightSounds.PlayShot(_isBomber ? _missileSound : _tracerSound, GlobalPosition, _ownerId);
	}

	public override void _Process(double delta)
	{
		_age += delta;
		QueueRedraw();

		if (_age >= (_laserCraft != null ? LaserTime : _isBomber ? MissileTime : TracerTime))
			QueueFree();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_laserCraft == null)
			return;

		if (!IsInstanceValid(_laserCraft) || _laserCraft.IsQueuedForDeletion())
		{
			QueueFree();
			return;
		}

		Position = _laserCraft.Position;
		Rotation = _laserCraft.Rotation;

		Vector2 end = GlobalPosition + Vector2.Up.Rotated(GlobalRotation) * LaserRange;
		var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition, end, Layers.HitByEnemies & ~Layers.Gas);
		var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);

		_laserLength = hit.Count == 0 ? LaserRange : GlobalPosition.DistanceTo(hit["position"].AsVector2());
	}

	// Up is ahead
	public override void _Draw()
	{
		if (_laserCraft != null)
		{
			if (_laserLength <= NoseLength)
				return;

			float width = LaserWidth * Mathf.Lerp(0.3f, 1f, (float)(_age / LaserTime));

			DrawLine(new Vector2(0f, -NoseLength), new Vector2(0f, -_laserLength), LaserColor, width, true);
			DrawCircle(new Vector2(0f, -_laserLength), width * 0.9f, LaserColor, true, -1f, true);
			return;
		}

		if (_isBomber)
		{
			float flown = (float)_age * MissileSpeed;

			foreach (float side in new[] { -5f, 5f })
			{
				var nose = new Vector2(side, -10f - flown);

				DrawLine(nose + Vector2.Down * Mathf.Min(flown, 34f), nose, SmokeColor, 2f);
				DrawRect(new Rect2(nose - new Vector2(1.5f, 7f), new Vector2(3f, 7f)), _color);
			}

			return;
		}

		for (int i = 0; i < 3; i++)
		{
			float at = 10f + (float)_age * TracerSpeed - i * 26f;

			if (at < 10f)
				continue;

			foreach (float side in new[] { -3f, 3f })
				DrawLine(new Vector2(side, -at), new Vector2(side, -at - 11f), _color, 1.5f);
		}
	}
}
